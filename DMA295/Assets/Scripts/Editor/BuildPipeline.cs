#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System;
using System.IO;

/// <summary>
/// Build pipeline for Quest 3.
/// Configures IL2CPP scripting backend, ARM64 target, Vulkan graphics API,
/// ASTC texture compression, and APK signing.
///
/// Per Issue #8:
/// "Configure the build pipeline for Quest 3: IL2CPP scripting backend, ARM64 target,
/// Vulkan graphics API, ASTC texture compression, minification enabled.
/// Create build scripts for development and release builds."
/// </summary>
public static class BuildPipeline
{
    private const string BUILD_OUTPUT_PATH = "Builds";
    private const string APK_NAME = "StandGuard";
    private const string KEYSTORE_NAME = "standguard.keystore";
    private const string KEYSTORE_ALIAS = "standguard";

    // Scenes to include in build
    private static readonly string[] SCENES = new string[]
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/TutorialHub.unity",
        "Assets/Scenes/BusStopScenario.unity",
        "Assets/Scenes/Debrief.unity"
    };

    [MenuItem("StandGuard/Build/Development Build", false, 100)]
    public static void BuildDevelopment()
    {
        Build(isDevelopment: true);
    }

    [MenuItem("StandGuard/Build/Release Build", false, 101)]
    public static void BuildRelease()
    {
        Build(isDevelopment: false);
    }

    [MenuItem("StandGuard/Build/Configure Build Settings", false, 200)]
    public static void ConfigureBuildSettings()
    {
        ApplyBuildSettings(isDevelopment: false);
        Debug.Log("[BuildPipeline] Build settings configured for Quest 3");
    }

    public static void Build(bool isDevelopment)
    {
        DateTime startTime = DateTime.Now;
        string buildType = isDevelopment ? "Development" : "Release";
        Debug.Log($"[BuildPipeline] Starting {buildType} build...");

        // Apply build settings
        ApplyBuildSettings(isDevelopment);

        // Create output directory
        string outputPath = GetOutputPath(isDevelopment);
        string directory = Path.GetDirectoryName(outputPath);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Build options
        BuildOptions options = BuildOptions.None;
        if (isDevelopment)
        {
            options |= BuildOptions.Development;
            options |= BuildOptions.AllowDebugging;
            options |= BuildOptions.ConnectWithProfiler;
        }
        else
        {
            options |= BuildOptions.CompressWithLz4HC;
        }

        // Execute build
        BuildReport report = UnityEditor.BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = GetBuildScenes(),
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = options
        });

        // Report results
        TimeSpan duration = DateTime.Now - startTime;
        ReportBuildResult(report, buildType, duration);
    }

    private static void ApplyBuildSettings(bool isDevelopment)
    {
        // Target platform
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        // Scripting backend - IL2CPP for best performance
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

        // Target architecture - ARM64 only for Quest 3
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        // Graphics API - Vulkan for Quest 3
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
        {
            UnityEngine.Rendering.GraphicsDeviceType.Vulkan
        });

        // Texture compression - ASTC for best quality/compression
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

        // Minification - enabled for release builds
        PlayerSettings.Android.minifyRelease = !isDevelopment;
        PlayerSettings.Android.minifyDebug = false;

        // Development build settings
        EditorUserBuildSettings.development = isDevelopment;
        EditorUserBuildSettings.connectProfiler = isDevelopment;
        EditorUserBuildSettings.allowDebugging = isDevelopment;

        // Android specific settings for VR
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29; // Quest 3 minimum
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        // Package name
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.dma295.standguard");

        // Version
        PlayerSettings.bundleVersion = GetVersionString();
        PlayerSettings.Android.bundleVersionCode = GetVersionCode();

        // VR settings - configured via XR Plugin Management instead of deprecated virtualRealitySupported

        // Optimization settings
        PlayerSettings.stripEngineCode = !isDevelopment;
        PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android,
            isDevelopment ? ManagedStrippingLevel.Disabled : ManagedStrippingLevel.Medium);

        // Internet access (for debugging)
        PlayerSettings.Android.forceInternetPermission = isDevelopment;

        Debug.Log($"[BuildPipeline] Applied {(isDevelopment ? "development" : "release")} build settings");
    }

    private static void ConfigureKeystore()
    {
        // Note: Keystore configuration should be done via Unity's Player Settings
        // or environment variables for security. This method provides guidance.

        string keystorePath = Path.Combine(Application.dataPath, "..", "Keystore", KEYSTORE_NAME);

        if (File.Exists(keystorePath))
        {
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keyaliasName = KEYSTORE_ALIAS;

            // Passwords should be provided via environment variables or secure input
            string keystorePass = Environment.GetEnvironmentVariable("STANDGUARD_KEYSTORE_PASS");
            string keyaliasPass = Environment.GetEnvironmentVariable("STANDGUARD_KEYALIAS_PASS");

            if (!string.IsNullOrEmpty(keystorePass))
                PlayerSettings.Android.keystorePass = keystorePass;
            if (!string.IsNullOrEmpty(keyaliasPass))
                PlayerSettings.Android.keyaliasPass = keyaliasPass;

            Debug.Log("[BuildPipeline] Keystore configured");
        }
        else
        {
            Debug.LogWarning($"[BuildPipeline] Keystore not found at {keystorePath}. Using debug signing.");
        }
    }

    private static string[] GetBuildScenes()
    {
        // Get all enabled scenes from build settings
        var buildScenes = new System.Collections.Generic.List<string>();

        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
            {
                buildScenes.Add(scene.path);
            }
        }

        if (buildScenes.Count == 0)
        {
            Debug.LogWarning("[BuildPipeline] No scenes in build settings, using defaults");
            return SCENES;
        }

        return buildScenes.ToArray();
    }

    private static string GetOutputPath(bool isDevelopment)
    {
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string suffix = isDevelopment ? "_dev" : "_release";
        string filename = $"{APK_NAME}_{GetVersionString()}{suffix}_{timestamp}.apk";
        return Path.Combine(BUILD_OUTPUT_PATH, filename);
    }

    private static string GetVersionString()
    {
        return PlayerSettings.bundleVersion ?? "1.0.0";
    }

    private static int GetVersionCode()
    {
        // Version code: major*10000 + minor*100 + patch
        string version = GetVersionString();
        var parts = version.Split('.');

        int major = parts.Length > 0 ? int.Parse(parts[0]) : 1;
        int minor = parts.Length > 1 ? int.Parse(parts[1]) : 0;
        int patch = parts.Length > 2 ? int.Parse(parts[2]) : 0;

        return major * 10000 + minor * 100 + patch;
    }

    private static void ReportBuildResult(BuildReport report, string buildType, TimeSpan duration)
    {
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildPipeline] {buildType} build succeeded!");
            Debug.Log($"[BuildPipeline] Duration: {duration.TotalMinutes:F1} minutes");
            Debug.Log($"[BuildPipeline] Size: {report.summary.totalSize / (1024f * 1024f):F1} MB");
            Debug.Log($"[BuildPipeline] Output: {report.summary.outputPath}");

            // Open output folder
            EditorUtility.RevealInFinder(report.summary.outputPath);
        }
        else
        {
            Debug.LogError($"[BuildPipeline] {buildType} build failed!");
            Debug.LogError($"[BuildPipeline] Result: {report.summary.result}");
            Debug.LogError($"[BuildPipeline] Errors: {report.summary.totalErrors}");

            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    if (message.type == LogType.Error)
                    {
                        Debug.LogError($"[BuildPipeline] {message.content}");
                    }
                }
            }
        }
    }

    #region Command Line Build Support

    /// <summary>
    /// Entry point for command-line builds.
    /// Usage: Unity.exe -quit -batchmode -executeMethod BuildPipeline.CommandLineBuild -buildType release
    /// </summary>
    public static void CommandLineBuild()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool isDevelopment = true;

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-buildType" && i + 1 < args.Length)
            {
                isDevelopment = args[i + 1].ToLower() != "release";
            }
        }

        Build(isDevelopment);

        // Exit with appropriate code
        EditorApplication.Exit(0);
    }

    #endregion

    #region ADB Installation

    [MenuItem("StandGuard/Build/Install Latest Build via ADB", false, 300)]
    public static void InstallLatestBuildViaADB()
    {
        string buildsPath = Path.Combine(Application.dataPath, "..", BUILD_OUTPUT_PATH);

        if (!Directory.Exists(buildsPath))
        {
            Debug.LogError("[BuildPipeline] No builds directory found");
            return;
        }

        // Find most recent APK
        string[] apkFiles = Directory.GetFiles(buildsPath, "*.apk");
        if (apkFiles.Length == 0)
        {
            Debug.LogError("[BuildPipeline] No APK files found in builds directory");
            return;
        }

        string latestApk = apkFiles[0];
        DateTime latestTime = File.GetCreationTime(latestApk);

        foreach (var apk in apkFiles)
        {
            DateTime time = File.GetCreationTime(apk);
            if (time > latestTime)
            {
                latestTime = time;
                latestApk = apk;
            }
        }

        InstallAPK(latestApk);
    }

    public static void InstallAPK(string apkPath)
    {
        if (!File.Exists(apkPath))
        {
            Debug.LogError($"[BuildPipeline] APK not found: {apkPath}");
            return;
        }

        Debug.Log($"[BuildPipeline] Installing {Path.GetFileName(apkPath)}...");

        var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "adb",
                Arguments = $"install -r \"{apkPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        try
        {
            process.Start();
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode == 0)
            {
                Debug.Log($"[BuildPipeline] Installation successful!\n{output}");
            }
            else
            {
                Debug.LogError($"[BuildPipeline] Installation failed!\n{error}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[BuildPipeline] ADB error: {e.Message}");
            Debug.LogError("[BuildPipeline] Make sure ADB is in your PATH");
        }
    }

    [MenuItem("StandGuard/Build/Launch on Device", false, 301)]
    public static void LaunchOnDevice()
    {
        string packageName = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android);

        var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "adb",
                Arguments = $"shell am start -n {packageName}/com.unity3d.player.UnityPlayerActivity",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        try
        {
            process.Start();
            process.WaitForExit();

            if (process.ExitCode == 0)
            {
                Debug.Log("[BuildPipeline] App launched on device");
            }
            else
            {
                Debug.LogError("[BuildPipeline] Failed to launch app");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[BuildPipeline] ADB error: {e.Message}");
        }
    }

    #endregion
}
#endif
