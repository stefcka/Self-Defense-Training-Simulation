using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Auto-increments build version before each build.
/// Version format: major.minor.build (e.g., 1.0.42)
/// </summary>
public class BuildVersionIncrementer : IPreprocessBuildWithReport
{
    // Lower numbers run first
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        IncrementVersion();
    }

    [MenuItem("Build/Increment Build Number")]
    public static void IncrementVersion()
    {
        string currentVersion = PlayerSettings.bundleVersion;
        string newVersion = IncrementBuildNumber(currentVersion);

        PlayerSettings.bundleVersion = newVersion;

        // Also update Android bundle version code
        PlayerSettings.Android.bundleVersionCode++;

        Debug.Log($"[BuildVersion] {currentVersion} -> {newVersion} (Android code: {PlayerSettings.Android.bundleVersionCode})");
    }

    private static string IncrementBuildNumber(string version)
    {
        // Parse version: major.minor.build
        string[] parts = version.Split('.');

        int major = 1;
        int minor = 0;
        int build = 0;

        if (parts.Length >= 1 && int.TryParse(parts[0], out int m)) major = m;
        if (parts.Length >= 2 && int.TryParse(parts[1], out int n)) minor = n;
        if (parts.Length >= 3 && int.TryParse(parts[2], out int b)) build = b;

        // Increment build number
        build++;

        return $"{major}.{minor}.{build}";
    }

    [MenuItem("Build/Reset Build Number")]
    public static void ResetVersion()
    {
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        Debug.Log("[BuildVersion] Reset to 1.0.0");
    }

    [MenuItem("Build/Show Current Version")]
    public static void ShowVersion()
    {
        Debug.Log($"[BuildVersion] Current: {PlayerSettings.bundleVersion} (Android code: {PlayerSettings.Android.bundleVersionCode})");
    }
}
