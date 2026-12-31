using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor;
using UnityEngine;

namespace ProjectZ.Editor
{
    /// <summary>
    /// Measures the running game twice, as it is and with a crowd of zombies, and writes what takes the
    /// time to a file. The editor is slower than a build, so the shares matter more than the frame rate. Not a
    /// component, because Unity adds none from an editor assembly.
    /// </summary>
    internal sealed class SpeedTest
    {
        private const string ReportPath = "docs/speed-test.txt";
        private const float SettleSeconds = 3f;
        private const float QuietSeconds = 8f;
        private const float CrowdSeconds = 20f;
        private const int CrowdSize = 110;
        private const int ShownParts = 40;

        /// <summary>Parts of Unity that are worth a look. Those that do not exist are skipped.</summary>
        private static readonly HashSet<string> Engine = new HashSet<string>
        {
            "Main Thread", "BehaviourUpdate", "LateBehaviourUpdate", "FixedBehaviourUpdate", "NavMeshManager",
            "AIUpdate", "Physics.Processing", "Physics.Simulate", "Physics.SyncColliderTransform", "MeshSkinning.Update",
            "SkinnedMeshRenderer.Update", "FinishFrameRendering", "PostLateUpdate.FinishFrameRendering",
            "RenderPipelineManager.DoRenderLoop_Internal()", "Inl_UniversalRenderTotal", "Culling", "Gfx.WaitForPresent",
            "Gfx.WaitForPresentOnGfxThread", "GC.Collect", "GC.Alloc", "ParticleSystem.Update", "UIR.DrawChain",
            "UIElementsUpdatePanels", "UpdatePanels", "GUI.Repaint", "CPU Render Thread Frame Time", "GPU Frame Time",
            "EditorLoop", "PlayerLoop"
        };

        private static readonly string[] Counters =
        {
            "Draw Calls Count", "SetPass Calls Count", "Batches Count", "Triangles Count", "Shadow Casters Count",
            "GC Allocated In Frame"
        };

        /// <summary>Nobody may die during the test, or the game would stop.</summary>
        private const float ExtraHealth = 100000f;

        private static bool isRunning;

        private readonly StringBuilder report = new StringBuilder();
        private readonly GameSession session;
        private readonly ZombieSpawner spawner;

        private SpeedTest(GameSession session, ZombieSpawner spawner)
        {
            this.session = session;
            this.spawner = spawner;
        }

        private sealed class Part
        {
            public string Name;
            public ProfilerRecorder Recorder;
            public double Sum;
        }

        [MenuItem("Project Z/Speed Test")]
        private static void Run()
        {
            GameObject game = Application.isPlaying ? GameObject.Find("Game Session") : null;
            GameObject zombies = GameObject.Find("Zombie Spawner");
            GameObject saves = GameObject.Find("Saves");
            // A game from the menu is saved, and the test changes the player.
            bool isSaved = saves != null && saves.GetComponent<GameSaver>().enabled;
            if (game == null || zombies == null || isSaved)
            {
                EditorUtility.DisplayDialog("Speed Test",
                    "Open the Town scene, press Play there and not in the menu, then run this again.", "OK");
                return;
            }

            if (isRunning) return;
            var session = game.GetComponent<GameSession>();
            session.StartCoroutine(new SpeedTest(session, zombies.GetComponent<ZombieSpawner>()).Work());
        }

        // Also when play mode ended in the middle of a test.
        [InitializeOnEnterPlayMode]
        private static void Reset() => isRunning = false;

        private IEnumerator Work()
        {
            isRunning = true;
            Health health = session.Players[0].Health;
            float current = health.Current, max = health.Max;
            health.SetMax(health.Max + ExtraHealth);
            int vSync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            report.AppendLine($"{SystemInfo.processorType}, {SystemInfo.processorCount} threads");
            report.AppendLine($"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}");
            report.AppendLine($"{SystemInfo.operatingSystem}, Unity {Application.unityVersion}, game view {Screen.width} x {Screen.height}");

            Debug.Log("Speed test: about 35 seconds. Leave the game alone.");
            yield return new WaitForSeconds(SettleSeconds);
            yield return Measure("As it is", QuietSeconds);
            spawner.SpawnCrowd(CrowdSize, session.Players[0].transform.position);
            yield return new WaitForSeconds(SettleSeconds);
            yield return Measure("With a crowd", CrowdSeconds);

            QualitySettings.vSyncCount = vSync;
            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log($"Speed test finished, written to {ReportPath}\n{report}");
            health.Mirror(current, max);
            isRunning = false;
        }

        private IEnumerator Measure(string title, float seconds)
        {
            List<Part> parts = StartRecorders();
            var frames = new List<float>();
            // The first value of a recorder comes one frame later.
            yield return null;
            for (float left = seconds; left > 0f; left -= Time.unscaledDeltaTime)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                foreach (Part part in parts) part.Sum += part.Recorder.LastValue;
            }

            float average = FrameStats.Average(frames);
            int alive = spawner.Spawned.Count(zombie => !zombie.Health.IsDead);
            report.AppendLine().AppendLine($"== {title}: {alive} creatures, {frames.Count} frames");
            report.AppendLine($"average {average:0.00} ms ({1000f / Mathf.Max(0.01f, average):0} fps), " +
                $"slowest 1% above {FrameStats.Percentile(frames, 0.99f):0.0} ms, worst {FrameStats.Percentile(frames, 1f):0.0} ms");
            foreach (Part part in parts.Where(part => Counters.Contains(part.Name)))
            {
                report.AppendLine($"{part.Sum / frames.Count,12:0}  {part.Name}");
            }

            report.AppendLine("ms per frame, a part can contain others:");
            foreach (Part part in parts.Where(part => !Counters.Contains(part.Name) && part.Sum > 0)
                         .OrderByDescending(part => part.Sum).Take(ShownParts))
            {
                report.AppendLine($"{part.Sum / frames.Count / 1e6,12:0.000}  {part.Name}");
            }

            foreach (Part part in parts) part.Recorder.Dispose();
        }

        /// <summary>One for each counter, for each part of the engine above, and for each script of the game.</summary>
        private static List<Part> StartRecorders()
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var parts = new Dictionary<string, Part>();
            foreach (ProfilerRecorderHandle handle in handles)
            {
                ProfilerRecorderDescription description = ProfilerRecorderHandle.GetDescription(handle);
                string name = description.Name;
                bool isScript = name.Contains("Update()") || name.Contains("OnGUI()");
                if (parts.ContainsKey(name) || !(isScript || Engine.Contains(name) || Counters.Contains(name))) continue;
                parts.Add(name, new Part { Name = name, Recorder = ProfilerRecorder.StartNew(description.Category, name) });
            }

            return parts.Values.ToList();
        }
    }
}
