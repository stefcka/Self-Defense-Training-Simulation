using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

/// <summary>
/// Editor utility to set OVRManager.trackingOriginType to FloorLevel in all project scenes.
/// </summary>
public class FixTrackingOriginInScenes : EditorWindow
{
    [MenuItem("StandGuard/Fix Tracking Origin In All Scenes")]
    public static void FixAllScenes()
    {
        string scenesPath = "Assets/Scenes";
        string[] sceneFiles = Directory.GetFiles(scenesPath, "*.unity");

        int fixedCount = 0;
        int skippedCount = 0;

        // Save current scene
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;

        foreach (string scenePath in sceneFiles)
        {
            string normalizedPath = scenePath.Replace("\\", "/");
            Debug.Log($"[FixTrackingOrigin] Processing: {normalizedPath}");

            // Open the scene
            var scene = EditorSceneManager.OpenScene(normalizedPath, OpenSceneMode.Single);

            // Find OVRCameraRig
            var cameraRig = GameObject.FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig == null)
            {
                Debug.LogWarning($"[FixTrackingOrigin] No OVRCameraRig found in {normalizedPath}");
                skippedCount++;
                continue;
            }

            // Get or add OVRManager
            var ovrManager = cameraRig.GetComponent<OVRManager>();
            if (ovrManager == null)
            {
                ovrManager = cameraRig.gameObject.AddComponent<OVRManager>();
                Debug.Log($"[FixTrackingOrigin] Added OVRManager to {normalizedPath}");
            }

            // Set tracking origin to FloorLevel
            if (ovrManager.trackingOriginType != OVRManager.TrackingOrigin.FloorLevel)
            {
                ovrManager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
                EditorUtility.SetDirty(ovrManager);
                Debug.Log($"[FixTrackingOrigin] Set FloorLevel in {normalizedPath}");
            }
            else
            {
                Debug.Log($"[FixTrackingOrigin] Already FloorLevel in {normalizedPath}");
            }

            // Save the scene
            EditorSceneManager.SaveScene(scene);
            fixedCount++;
        }

        // Reopen original scene
        if (!string.IsNullOrEmpty(currentScene))
        {
            EditorSceneManager.OpenScene(currentScene, OpenSceneMode.Single);
        }

        Debug.Log($"[FixTrackingOrigin] Complete! Fixed: {fixedCount}, Skipped: {skippedCount}");
        EditorUtility.DisplayDialog("Fix Tracking Origin",
            $"Complete!\n\nFixed: {fixedCount} scenes\nSkipped: {skippedCount} scenes (no OVRCameraRig)",
            "OK");
    }
}
