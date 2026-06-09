#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Build script for automated Quest 3 builds.
/// Called from build_and_deploy.bat via -executeMethod
/// </summary>
public class BuildScript
{
    private static readonly string[] Scenes = new[]
    {
        "Assets/Scenes/BusStopScenario.unity",
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Debrief.unity"
    };

    /// <summary>
    /// Auto-increments the build version before building.
    /// Increments bundleVersionCode and updates bundleVersion patch number.
    /// </summary>
    private static void AutoIncrementVersion()
    {
        // Increment Android bundle version code
        int currentVersionCode = PlayerSettings.Android.bundleVersionCode;
        int newVersionCode = currentVersionCode + 1;
        PlayerSettings.Android.bundleVersionCode = newVersionCode;

        // Parse and increment the version string (e.g., "1.0.5" -> "1.0.6")
        string currentVersion = PlayerSettings.bundleVersion;
        string newVersion = IncrementVersionString(currentVersion);
        PlayerSettings.bundleVersion = newVersion;

        Debug.Log($"[BuildScript] Version incremented: {currentVersion} -> {newVersion} (code: {currentVersionCode} -> {newVersionCode})");
    }

    private static string IncrementVersionString(string version)
    {
        if (string.IsNullOrEmpty(version))
        {
            return "1.0.1";
        }

        string[] parts = version.Split('.');

        if (parts.Length >= 3)
        {
            // Increment patch version (last part)
            if (int.TryParse(parts[parts.Length - 1], out int patch))
            {
                parts[parts.Length - 1] = (patch + 1).ToString();
                return string.Join(".", parts);
            }
        }
        else if (parts.Length == 2)
        {
            // Add patch version
            if (int.TryParse(parts[1], out int minor))
            {
                return $"{parts[0]}.{parts[1]}.1";
            }
        }
        else if (parts.Length == 1)
        {
            // Add minor and patch
            return $"{parts[0]}.0.1";
        }

        // Fallback: append .1
        return version + ".1";
    }

    [MenuItem("Build/Build Android Quest")]
    public static void BuildAndroidQuest()
    {
        Debug.Log("[BuildScript] Starting Quest 3 build...");

        // Auto-increment version
        AutoIncrementVersion();

        // Get valid scenes
        List<string> validScenes = new List<string>();
        foreach (string scene in Scenes)
        {
            if (File.Exists(scene))
            {
                validScenes.Add(scene);
                Debug.Log($"[BuildScript] Including scene: {scene}");
            }
            else
            {
                Debug.LogWarning($"[BuildScript] Scene not found, skipping: {scene}");
            }
        }

        if (validScenes.Count == 0)
        {
            Debug.LogError("[BuildScript] No valid scenes found! Aborting build.");
            EditorApplication.Exit(1);
            return;
        }

        // Delete existing APK to avoid collision error
        string apkPath = "DMA295.apk";
        if (File.Exists(apkPath))
        {
            File.Delete(apkPath);
            Debug.Log($"[BuildScript] Deleted existing APK: {apkPath}");
        }

        // Configure build settings
        BuildPlayerOptions buildOptions = new BuildPlayerOptions();
        buildOptions.scenes = validScenes.ToArray();
        buildOptions.locationPathName = apkPath;
        buildOptions.target = BuildTarget.Android;
        // Enable Development build for logging to logcat
        buildOptions.options = BuildOptions.Development | BuildOptions.AllowDebugging;

        // Set Android settings for Quest
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

        // Use debug signing (no custom keystore)
        PlayerSettings.Android.useCustomKeystore = false;

        // Build
        Debug.Log("[BuildScript] Building APK...");
        BuildReport report = UnityEditor.BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildScript] Build succeeded: {summary.totalSize / 1024 / 1024} MB");
            Debug.Log($"[BuildScript] APK location: {summary.outputPath}");
        }
        else
        {
            Debug.LogError($"[BuildScript] Build failed with {summary.totalErrors} errors");
            foreach (BuildStep step in report.steps)
            {
                foreach (BuildStepMessage message in step.messages)
                {
                    if (message.type == LogType.Error)
                    {
                        Debug.LogError($"[BuildScript] {message.content}");
                    }
                }
            }
            EditorApplication.Exit(1);
        }
    }

    [MenuItem("Build/Build Development")]
    public static void BuildDevelopment()
    {
        Debug.Log("[BuildScript] Starting development build...");

        List<string> validScenes = new List<string>();
        foreach (string scene in Scenes)
        {
            if (File.Exists(scene))
            {
                validScenes.Add(scene);
            }
        }

        BuildPlayerOptions buildOptions = new BuildPlayerOptions();
        buildOptions.scenes = validScenes.ToArray();
        buildOptions.locationPathName = "DMA295_Dev.apk";
        buildOptions.target = BuildTarget.Android;
        buildOptions.options = BuildOptions.Development | BuildOptions.AllowDebugging;

        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        // Use debug signing (no custom keystore)
        PlayerSettings.Android.useCustomKeystore = false;

        BuildReport report = UnityEditor.BuildPipeline.BuildPlayer(buildOptions);

        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[BuildScript] Development build succeeded!");
        }
        else
        {
            Debug.LogError("[BuildScript] Development build failed!");
        }
    }
}
#endif
