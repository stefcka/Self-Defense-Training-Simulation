using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;
using System.Linq;

/// <summary>
/// Build script for command-line builds to Quest.
/// Used by build_and_deploy.bat
/// </summary>
public static class BuildScript
{
    private const string APK_PATH = "DMA295.apk";

    [MenuItem("StandGuard/Build/Build Android Quest")]
    public static void BuildAndroidQuest()
    {
        Debug.Log("[BuildScript] Starting Quest build...");

        // Get scenes to build
        string[] scenes = GetBuildScenes();
        Debug.Log($"[BuildScript] Building {scenes.Length} scenes");

        // Build options
        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = APK_PATH,
            target = BuildTarget.Android,
            options = BuildOptions.Development | BuildOptions.AllowDebugging
        };

        // Run build
        BuildReport report = UnityEditor.BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildScript] Build succeeded: {summary.totalSize / (1024 * 1024):F1} MB");
            Debug.Log($"[BuildScript] Output: {APK_PATH}");
        }
        else
        {
            Debug.LogError($"[BuildScript] Build failed with {summary.totalErrors} errors");

            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    if (message.type == LogType.Error)
                    {
                        Debug.LogError($"[BuildScript] {message.content}");
                    }
                }
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }

    private static string[] GetBuildScenes()
    {
        var scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogWarning("[BuildScript] No scenes in build settings. Using defaults.");
            scenes = new string[]
            {
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/TutorialHub.unity",
                "Assets/Scenes/Tutorial_Module1_Awareness.unity",
                "Assets/Scenes/Tutorial_Module2_Psychology.unity",
                "Assets/Scenes/Tutorial_Module3_Verbal.unity",
                "Assets/Scenes/Tutorial_Module4_Physical.unity",
                "Assets/Scenes/Tutorial_Module5_Mental.unity",
                "Assets/Scenes/BusStopScenario.unity",
                "Assets/Scenes/Debrief.unity"
            };
        }

        return scenes;
    }
}
