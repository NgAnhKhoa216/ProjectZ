using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectZ.Editor
{
    /// <summary>Desktop builds, from the menu or with -executeMethod.</summary>
    public static class BuildScript
    {
        [MenuItem("Project Z/Build Windows")]
        public static void BuildWindows() => Finish(BuildFor(BuildTarget.StandaloneWindows64));

        [MenuItem("Project Z/Build Linux")]
        public static void BuildLinux() => Finish(BuildFor(BuildTarget.StandaloneLinux64));

        /// <summary>For a release. tools/release/package.py packs the result.</summary>
        [MenuItem("Project Z/Build Both")]
        public static void BuildBoth()
        {
            // Both, also when the first one fails, so that one run shows all errors.
            bool hasWindows = BuildFor(BuildTarget.StandaloneWindows64);
            bool hasLinux = BuildFor(BuildTarget.StandaloneLinux64);
            Finish(hasWindows && hasLinux);
        }

        private static bool BuildFor(BuildTarget target)
        {
            string path = target == BuildTarget.StandaloneWindows64
                ? "Builds/Windows/ProjectZ.exe"
                : "Builds/Linux/ProjectZ.x86_64";
            BuildReport report = BuildPipeline.BuildPlayer(
                new[] { MenuBuilder.ScenePath, TownBuilder.ScenePath }, path, target, BuildOptions.None);
            bool succeeded = report.summary.result == BuildResult.Succeeded;

            if (succeeded) Debug.Log($"Project Z: built {path}");
            else Debug.LogError($"Project Z: {target} build failed: {report.summary.result}");
            return succeeded;
        }

        /// <summary>From a shell the editor closes, and its exit code tells the result.</summary>
        private static void Finish(bool succeeded)
        {
            if (Application.isBatchMode) EditorApplication.Exit(succeeded ? 0 : 1);
        }
    }
}
