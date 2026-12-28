using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectZ.Editor
{
    /// <summary>Desktop builds, from the menu or with -executeMethod.</summary>
    public static class BuildScript
    {
        [MenuItem("Project Z/Build Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/ProjectZ.exe");

        [MenuItem("Project Z/Build Linux")]
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux/ProjectZ.x86_64");

        /// <summary>For a release. tools/release/package.py packs the result.</summary>
        [MenuItem("Project Z/Build Both")]
        public static void BuildBoth()
        {
            BuildWindows();
            BuildLinux();
        }

        private static void Build(BuildTarget target, string path)
        {
            BuildReport report = BuildPipeline.BuildPlayer(
                new[] { MenuBuilder.ScenePath, TownBuilder.ScenePath }, path, target, BuildOptions.None);
            bool succeeded = report.summary.result == BuildResult.Succeeded;

            if (succeeded) Debug.Log($"Project Z: built {path}");
            else Debug.LogError($"Project Z: {target} build failed: {report.summary.result}");
            if (Application.isBatchMode) EditorApplication.Exit(succeeded ? 0 : 1);
        }
    }
}
