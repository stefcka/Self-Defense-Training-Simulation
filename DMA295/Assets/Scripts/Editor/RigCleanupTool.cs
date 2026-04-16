using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Removes all VR rigs from scenes to prepare for Building Blocks setup.
/// </summary>
public class RigCleanupTool : EditorWindow
{
    [MenuItem("StandGuard/Cleanup VR Rigs (All Scenes)")]
    public static void CleanupAllScenes()
    {
        if (!EditorUtility.DisplayDialog("Cleanup All Scenes",
            "This will REMOVE all VR rigs from:\n" +
            "• MainMenu\n" +
            "• BusStopScenario\n" +
            "• TutorialHub\n" +
            "• Debrief\n\n" +
            "After cleanup, use Building Blocks to add VR support.\n\n" +
            "Continue?", "Yes, Remove Rigs", "Cancel"))
        {
            return;
        }

        string[] scenes = new string[]
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/BusStopScenario.unity",
            "Assets/Scenes/TutorialHub.unity",
            "Assets/Scenes/Debrief.unity"
        };

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        int cleaned = 0;
        foreach (var scenePath in scenes)
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
            if (sceneAsset != null)
            {
                Debug.Log($"[RigCleanup] Opening {scenePath}...");
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int removed = CleanupCurrentScene();
                if (removed > 0)
                {
                    cleaned++;
                }
            }
            else
            {
                Debug.LogWarning($"[RigCleanup] Scene not found: {scenePath}");
            }
        }

        // Re-open MainMenu as the starting point for Building Blocks setup
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);

        EditorUtility.DisplayDialog("Cleanup Complete",
            $"Cleaned {cleaned} scenes.\n\n" +
            "MainMenu is now open.\n\n" +
            "Next: Window > Meta > Building Blocks",
            "OK");
    }

    private static int CleanupCurrentScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        int removedCount = 0;

        string[] rigNames = new string[]
        {
            "OVRInteractionComprehensive",
            "OVRCameraRig",
            "[BuildingBlock] Camera Rig",
            "XROrigin",
            "XR Rig",
            "VRRig",
            "PlayerController",
            "DevLocomotion",
            "LeftControllerHelper",
            "RightControllerHelper"
        };

        foreach (var rigName in rigNames)
        {
            var obj = GameObject.Find(rigName);
            while (obj != null)
            {
                Debug.Log($"[RigCleanup] Removing: {obj.name}");
                DestroyImmediate(obj);
                removedCount++;
                obj = GameObject.Find(rigName);
            }
        }

        // Also find by component type
        var ovrCameraRigs = Object.FindObjectsByType<OVRCameraRig>(FindObjectsInactive.Include);
        foreach (var rig in ovrCameraRigs)
        {
            if (rig != null && rig.gameObject != null)
            {
                Debug.Log($"[RigCleanup] Removing OVRCameraRig: {rig.gameObject.name}");
                DestroyImmediate(rig.gameObject);
                removedCount++;
            }
        }

        var ovrManagers = Object.FindObjectsByType<OVRManager>(FindObjectsInactive.Include);
        foreach (var mgr in ovrManagers)
        {
            if (mgr != null && mgr.gameObject != null)
            {
                Debug.Log($"[RigCleanup] Removing OVRManager object: {mgr.gameObject.name}");
                DestroyImmediate(mgr.gameObject);
                removedCount++;
            }
        }

        if (removedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[RigCleanup] Removed {removedCount} objects from {scene.name}");
        }
        else
        {
            Debug.Log($"[RigCleanup] No VR rigs found in {scene.name}");
        }

        return removedCount;
    }
}
