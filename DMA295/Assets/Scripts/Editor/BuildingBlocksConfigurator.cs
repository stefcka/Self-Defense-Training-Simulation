using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Configures Building Blocks camera rig and adds DevLocomotion.
/// Run after adding Camera Rig and Controller Tracking via Building Blocks.
/// </summary>
public class BuildingBlocksConfigurator : EditorWindow
{
    [MenuItem("StandGuard/Configure Building Blocks (Current Scene)")]
    public static void ConfigureCurrentScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        Debug.Log($"[BBConfig] Configuring {scene.name}...");

        bool madeChanges = false;

        // Find and configure ALL OVRManagers (there might be multiple)
        var allOvrManagers = Object.FindObjectsByType<OVRManager>(FindObjectsInactive.Include);
        if (allOvrManagers.Length > 0)
        {
            foreach (var ovrManager in allOvrManagers)
            {
                Debug.Log($"[BBConfig] Found OVRManager on: {ovrManager.gameObject.name}, current origin: {ovrManager.trackingOriginType}");

                Undo.RecordObject(ovrManager, "Set Tracking Origin");
                ovrManager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
                EditorUtility.SetDirty(ovrManager);
                PrefabUtility.RecordPrefabInstancePropertyModifications(ovrManager);

                Debug.Log($"[BBConfig] Set {ovrManager.gameObject.name} tracking origin to Floor Level");
                madeChanges = true;
            }
        }
        else
        {
            Debug.LogWarning("[BBConfig] No OVRManager found - did you add Camera Rig Building Block?");
        }

        // Add DevLocomotion if not present
        var existingLocomotion = Object.FindAnyObjectByType<DevLocomotion>();
        if (existingLocomotion == null)
        {
            var locomotionObj = new GameObject("DevLocomotion");
            Undo.RegisterCreatedObjectUndo(locomotionObj, "Add DevLocomotion");
            locomotionObj.AddComponent<DevLocomotion>();
            Debug.Log("[BBConfig] Added DevLocomotion for slide movement");
            madeChanges = true;
        }
        else
        {
            Debug.Log("[BBConfig] DevLocomotion already exists");
        }

        // Save scene
        if (madeChanges)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BBConfig] Scene saved: {scene.name}");

            EditorUtility.DisplayDialog("Configuration Complete",
                $"Configured {scene.name}:\n\n" +
                "• Tracking Origin: Floor Level\n" +
                "• DevLocomotion: Added\n\n" +
                "Scene saved.",
                "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Already Configured",
                $"{scene.name} is already configured.",
                "OK");
        }
    }
}
