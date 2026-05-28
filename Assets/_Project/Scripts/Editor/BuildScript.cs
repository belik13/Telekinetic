#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Telekinetic.EditorTools
{
    /// <summary>
    /// One-click Windows x64 build. Output goes to ../Build/Telekinetic.exe (next to
    /// the Unity project folder, so it stays out of Assets and out of source control
    /// thanks to .gitignore).
    /// </summary>
    public static class BuildScript
    {
        private const string ProductName = "Telekinetic";
        private const string CompanyName = "MK Studios";

        [MenuItem("Telekinetic/Build Windows x64")]
        public static void BuildWindows()
        {
            // Ensure Player Settings.
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;

            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            string buildDir = Path.Combine(projectRoot, "Build");
            if (!Directory.Exists(buildDir)) Directory.CreateDirectory(buildDir);

            string outputPath = Path.Combine(buildDir, ProductName + ".exe");

            var scenes = new[]
            {
                "Assets/_Project/Scenes/MainMenu.unity",
                "Assets/_Project/Scenes/GameScene.unity",
            };

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            Debug.Log($"[Telekinetic] Building Windows x64 → {outputPath}");
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double sizeMb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"[Telekinetic] Build succeeded in {summary.totalTime.TotalSeconds:F1}s. Size {sizeMb:F1} MB. Output: {summary.outputPath}");
                EditorUtility.RevealInFinder(summary.outputPath);
            }
            else
            {
                Debug.LogError($"[Telekinetic] Build {summary.result} — {summary.totalErrors} error(s), {summary.totalWarnings} warning(s).");
            }
        }
    }
}
#endif
