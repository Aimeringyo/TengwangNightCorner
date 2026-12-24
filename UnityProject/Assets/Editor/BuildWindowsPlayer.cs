using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tengwang.Editor
{
    public static class BuildWindowsPlayer
    {
        private const string ScenePath = "Assets/Scenes/TengwangNightCorner.unity";

        [Serializable]
        private class BuildInfo
        {
            public string result;
            public string executable;
            public string target;
            public ulong totalSizeBytes;
            public string totalTime;
            public int totalErrors;
            public int totalWarnings;
        }

        [MenuItem("Tengwang/Build Windows 64-bit Demo")]
        public static void Build()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputFolder = Path.Combine(projectRoot, "Builds", "Windows");
            Directory.CreateDirectory(outputFolder);
            string executablePath = Path.Combine(outputFolder, "TengwangNightCorner.exe");

            if (!File.Exists(Path.Combine(projectRoot, ScenePath)))
            {
                throw new FileNotFoundException("Scene not found before Windows build.", ScenePath);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = executablePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            string reportPath = Path.Combine(outputFolder, "build_report.json");
            BuildInfo info = new BuildInfo
            {
                result = summary.result.ToString(),
                executable = executablePath,
                target = "StandaloneWindows64",
                totalSizeBytes = summary.totalSize,
                totalTime = summary.totalTime.ToString(),
                totalErrors = summary.totalErrors,
                totalWarnings = summary.totalWarnings
            };
            File.WriteAllText(reportPath, JsonUtility.ToJson(info, true), System.Text.Encoding.UTF8);
            Debug.Log("TENGWANG_WINDOWS_BUILD_SUMMARY result=" + summary.result +
                      " sizeBytes=" + summary.totalSize +
                      " time=" + summary.totalTime +
                      " errors=" + summary.totalErrors +
                      " warnings=" + summary.totalWarnings +
                      " output=" + executablePath);
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Windows build failed: " + summary.result);
            }
            Debug.Log("TENGWANG_WINDOWS_BUILD_OK " + executablePath);
        }
    }
}
