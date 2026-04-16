using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Repairs VR rigs in scenes using simple OVRCameraRig + DevLocomotion setup.
/// Avoids complex OVRInteractionComprehensive wiring issues.
/// </summary>
public class RigRepairTool : EditorWindow
{
    [MenuItem("StandGuard/Repair VR Rig (Current Scene)")]
    public static void RepairCurrentScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log("Repair cancelled - scene not saved.");
            return;
        }

        RepairRigInCurrentScene();
    }

    [MenuItem("StandGuard/Repair VR Rig (All Scenes)")]
    public static void RepairAllScenes()
    {
        if (!EditorUtility.DisplayDialog("Repair All Scenes",
            "This will set up VR rigs in all game scenes:\n" +
            "• MainMenu\n" +
            "• BusStopScenario\n" +
            "• TutorialHub\n" +
            "• Debrief\n\n" +
            "Uses simple OVRCameraRig + DevLocomotion.\n\n" +
            "Continue?", "Yes", "Cancel"))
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

        int repaired = 0;
        foreach (var scenePath in scenes)
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
            if (sceneAsset != null)
            {
                Debug.Log($"[RigRepair] Opening {scenePath}...");
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (RepairRigInCurrentScene())
                {
                    repaired++;
                }
            }
            else
            {
                Debug.LogWarning($"[RigRepair] Scene not found: {scenePath}");
            }
        }

        EditorUtility.DisplayDialog("Repair Complete",
            $"Repaired {repaired} scenes.\n\nPlease test each scene with Quest Link.",
            "OK");
    }

    private static bool RepairRigInCurrentScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        Debug.Log($"[RigRepair] Repairing rig in: {scene.name}");

        // Find OVRCameraRig prefab
        GameObject cameraRigPrefab = FindPrefab("OVRCameraRig");
        if (cameraRigPrefab == null)
        {
            Debug.LogError("[RigRepair] Could not find OVRCameraRig prefab!");
            return false;
        }

        // Store position of existing rig
        Vector3 position = Vector3.zero;
        Quaternion rotation = Quaternion.identity;

        // Find and remove ALL existing VR rigs
        RemoveAllVRRigs(ref position, ref rotation);

        // Instantiate OVRCameraRig
        Debug.Log("[RigRepair] Adding OVRCameraRig...");
        var cameraRig = (GameObject)PrefabUtility.InstantiatePrefab(cameraRigPrefab);
        cameraRig.name = "OVRCameraRig";
        cameraRig.transform.position = position;
        cameraRig.transform.rotation = rotation;

        // Configure OVRManager
        var ovrManager = cameraRig.GetComponent<OVRManager>();
        if (ovrManager == null)
        {
            ovrManager = cameraRig.AddComponent<OVRManager>();
        }
        ovrManager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
        Debug.Log("[RigRepair] Set tracking origin to FloorLevel");

        // Note: OVRCameraRig prefab already includes properly configured
        // controller visuals - no need to add OVRControllerHelper manually

        // Add DevLocomotion for slide movement
        var existingLocomotion = Object.FindAnyObjectByType<DevLocomotion>();
        if (existingLocomotion == null)
        {
            var locomotionObj = new GameObject("DevLocomotion");
            locomotionObj.AddComponent<DevLocomotion>();
            Debug.Log("[RigRepair] Added DevLocomotion for slide movement");
        }
        else
        {
            Debug.Log("[RigRepair] DevLocomotion already exists");
        }

        // Save the scene
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[RigRepair] Scene saved: {scene.name}");

        return true;
    }

    private static void RemoveAllVRRigs(ref Vector3 position, ref Quaternion rotation)
    {
        string[] rigNames = new string[]
        {
            "OVRInteractionComprehensive",
            "OVRCameraRig",
            "[BuildingBlock] Camera Rig",
            "XROrigin",
            "XR Rig",
            "VRRig",
            "PlayerController"
        };

        foreach (var rigName in rigNames)
        {
            var existingRig = GameObject.Find(rigName);
            while (existingRig != null)
            {
                if (position == Vector3.zero)
                {
                    position = existingRig.transform.position;
                    rotation = existingRig.transform.rotation;
                }
                Debug.Log($"[RigRepair] Removing: {existingRig.name}");
                DestroyImmediate(existingRig);
                existingRig = GameObject.Find(rigName);
            }
        }

        // Remove any remaining OVRCameraRig or OVRManager components
        var allOvrRigs = Object.FindObjectsByType<OVRCameraRig>(FindObjectsInactive.Exclude);
        foreach (var rig in allOvrRigs)
        {
            if (rig != null && rig.gameObject != null)
            {
                Debug.Log($"[RigRepair] Removing OVRCameraRig: {rig.gameObject.name}");
                DestroyImmediate(rig.gameObject);
            }
        }
    }

    private static GameObject FindPrefab(string prefabName)
    {
        // Search by asset name
        var guids = AssetDatabase.FindAssets($"{prefabName} t:Prefab");
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null && prefab.name == prefabName)
            {
                Debug.Log($"[RigRepair] Found {prefabName} at: {path}");
                return prefab;
            }
        }

        // Try known package paths
        string[] packagePaths = new string[]
        {
            $"Packages/com.meta.xr.sdk.core/Prefabs/{prefabName}.prefab",
            $"Assets/Prefabs/{prefabName}.prefab"
        };

        foreach (var path in packagePaths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                Debug.Log($"[RigRepair] Found {prefabName} at: {path}");
                return prefab;
            }
        }

        return null;
    }
}
