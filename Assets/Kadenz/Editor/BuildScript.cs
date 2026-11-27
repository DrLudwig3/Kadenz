using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Kadenz.Editor
{
    /// <summary>
    /// Standalone player builds. Command line:
    /// <c>Unity -batchmode -nographics -projectPath . -executeMethod Kadenz.Editor.BuildScript.BuildWindows -quit -logFile -</c>
    /// </summary>
    public static class BuildScript
    {
        public const string ReleasePath = "Builds/Windows/Kadenz.exe";
        public const string DevelopmentPath = "Builds/WindowsDev/Kadenz.exe";

        [MenuItem("Kadenz/Build/Windows Player")]
        public static void BuildWindows() => Build(ReleasePath, BuildOptions.None);

        /// <summary>Development build; includes the Pipeline runtime server used for automated two-player tests.</summary>
        [MenuItem("Kadenz/Build/Windows Player (Development)")]
        public static void BuildWindowsDevelopment() => Build(DevelopmentPath, BuildOptions.Development);

        /// <summary>For the editor bridge: builds and returns a one-line summary instead of exiting.</summary>
        public static string BuildAndReport(bool development)
        {
            var report = Run(development ? DevelopmentPath : ReleasePath, development ? BuildOptions.Development : BuildOptions.None);
            return $"{report.summary.result} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings} " +
                   $"size={report.summary.totalSize / (1024 * 1024)}MB time={report.summary.totalTime.TotalSeconds:0}s path={report.summary.outputPath}";
        }

        private static void Build(string path, BuildOptions options)
        {
            var report = Run(path, options);
            var ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log($"[BuildScript] {report.summary.result}: {report.summary.outputPath}");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static BuildReport Run(string path, BuildOptions options)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            return BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = options,
            });
        }
    }
}
