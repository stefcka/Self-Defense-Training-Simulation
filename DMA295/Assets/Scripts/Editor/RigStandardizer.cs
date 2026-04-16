using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Editor tool to standardize VR rigs across all scenes.
/// Uses OVRInteractionComprehensive rig as the standard.
/// </summary>
public class RigStandardizer : EditorWindow
{
    private static readonly string[] ScenesToUpdate = new string[]
    {
        "Assets/Scenes/BusStopScenario.unity",
        "Assets/Scenes/TutorialHub.unity",
        "Assets/Scenes/Debrief.unity"
    };

    // GUID for OVR Interaction Comprehensive Rig prefab from Meta XR SDK
    private const string ComprehensiveRigPrefabPath = "Packages/com.meta.xr.sdk.interaction.ovr/Runtime/Prefabs/OVRInteractionComprehensive.prefab";

    private Vector2 scrollPos;
    private List<string> logMessages = new List<string>();

    [MenuItem("StandGuard/Standardize VR Rigs")]
    public static void ShowWindow()
    {
        GetWindow<RigStandardizer>("Rig Standardizer");
    }

    private void OnGUI()
    {
        GUILayout.Label("VR Rig Standardizer", EditorStyles.boldLabel);
        GUILayout.Space(10);

        EditorGUILayout.HelpBox(
            "This tool will update the following scenes to use OVRInteractionComprehensive rig:\n" +
            "• BusStopScenario\n" +
            "• TutorialHub\n" +
            "• Debrief\n\n" +
            "MainMenu already uses the correct rig and will be skipped.",
            MessageType.Info);

        GUILayout.Space(10);

        if (GUILayout.Button("Check Current Rig Status", GUILayout.Height(30)))
        {
            CheckRigStatus();
        }

        GUILayout.Space(5);

        GUI.backgroundColor = new Color(0.5f, 1f, 0.5f);
        if (GUILayout.Button("Standardize All Scenes", GUILayout.Height(40)))
        {
            if (EditorUtility.DisplayDialog("Confirm Rig Standardization",
                "This will:\n" +
                "1. Remove old OVRCameraRig from each scene\n" +
                "2. Add OVRInteractionComprehensive rig\n" +
                "3. Save each scene\n\n" +
                "Make sure to backup your project first!\n\n" +
                "Continue?", "Yes, Standardize", "Cancel"))
            {
                StandardizeAllScenes();
            }
        }
        GUI.backgroundColor = Color.white;

        GUILayout.Space(10);
        GUILayout.Label("Log:", EditorStyles.boldLabel);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(200));
        foreach (var msg in logMessages)
        {
            EditorGUILayout.LabelField(msg, EditorStyles.wordWrappedLabel);
        }
        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("Clear Log"))
        {
            logMessages.Clear();
        }
    }

    private void Log(string message)
    {
        logMessages.Add($"[{System.DateTime.Now:HH:mm:ss}] {message}");
        Debug.Log($"[RigStandardizer] {message}");
        Repaint();
    }

    private void CheckRigStatus()
    {
        logMessages.Clear();
        Log("Checking rig status in all scenes...");

        // Check MainMenu
        CheckSceneRig("Assets/Scenes/MainMenu.unity");

        // Check other scenes
        foreach (var scenePath in ScenesToUpdate)
        {
            CheckSceneRig(scenePath);
        }

        Log("Status check complete.");
    }

    private void CheckSceneRig(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        var comprehensiveRig = GameObject.Find("OVRInteractionComprehensive");
        var cameraRig = GameObject.Find("OVRCameraRig");
        var buildingBlockRig = GameObject.Find("[BuildingBlock] Camera Rig");

        string status = $"{scene.name}: ";

        if (comprehensiveRig != null)
            status += "OVRInteractionComprehensive ✓ ";
        if (cameraRig != null && comprehensiveRig == null)
            status += "OVRCameraRig (legacy) ";
        if (buildingBlockRig != null)
            status += "BuildingBlock Camera Rig ";
        if (comprehensiveRig == null && cameraRig == null && buildingBlockRig == null)
            status += "NO VR RIG FOUND! ";

        Log(status);
    }

    private void StandardizeAllScenes()
    {
        logMessages.Clear();

        // Load the comprehensive rig prefab
        var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ComprehensiveRigPrefabPath);

        if (rigPrefab == null)
        {
            // Try alternative paths
            string[] searchPaths = new string[]
            {
                "Packages/com.meta.xr.sdk.interaction.ovr/Runtime/Prefabs/OVRInteractionComprehensive.prefab",
                "Packages/com.meta.xr.sdk.interaction/Runtime/Prefabs/OVRInteractionComprehensive.prefab"
            };

            foreach (var path in searchPaths)
            {
                rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (rigPrefab != null)
                {
                    Log($"Found rig prefab at: {path}");
                    break;
                }
            }

            if (rigPrefab == null)
            {
                // Search for it
                var guids = AssetDatabase.FindAssets("OVRInteractionComprehensive t:Prefab");
                if (guids.Length > 0)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                    rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Log($"Found rig prefab via search: {path}");
                }
            }
        }

        if (rigPrefab == null)
        {
            Log("ERROR: Could not find OVRInteractionComprehensive prefab!");
            Log("Please ensure Meta XR Interaction SDK is installed.");
            return;
        }

        Log($"Using prefab: {AssetDatabase.GetAssetPath(rigPrefab)}");

        // Save current scene first
        EditorSceneManager.SaveOpenScenes();

        int successCount = 0;
        foreach (var scenePath in ScenesToUpdate)
        {
            if (UpdateSceneRig(scenePath, rigPrefab))
            {
                successCount++;
            }
        }

        Log($"\nCompleted! {successCount}/{ScenesToUpdate.Length} scenes updated.");
        Log("Please verify each scene in Play mode with Quest Link.");
    }

    private bool UpdateSceneRig(string scenePath, GameObject rigPrefab)
    {
        Log($"\nProcessing: {scenePath}");

        // Check if scene exists
        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        if (sceneAsset == null)
        {
            Log($"  WARNING: Scene not found at {scenePath}");
            return false;
        }

        // Open the scene
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // Check if already has comprehensive rig
        var existingComprehensive = GameObject.Find("OVRInteractionComprehensive");
        if (existingComprehensive != null)
        {
            Log($"  Already has OVRInteractionComprehensive - skipping");
            return true;
        }

        // Find and store references from old rig
        Vector3 rigPosition = Vector3.zero;
        Quaternion rigRotation = Quaternion.identity;

        // Remove old rigs
        var oldCameraRig = GameObject.Find("OVRCameraRig");
        if (oldCameraRig != null)
        {
            rigPosition = oldCameraRig.transform.position;
            rigRotation = oldCameraRig.transform.rotation;
            Log($"  Removing old OVRCameraRig at {rigPosition}");
            DestroyImmediate(oldCameraRig);
        }

        var oldBuildingBlockRig = GameObject.Find("[BuildingBlock] Camera Rig");
        if (oldBuildingBlockRig != null)
        {
            if (oldCameraRig == null)
            {
                rigPosition = oldBuildingBlockRig.transform.position;
                rigRotation = oldBuildingBlockRig.transform.rotation;
            }
            Log($"  Removing old BuildingBlock Camera Rig");
            DestroyImmediate(oldBuildingBlockRig);
        }

        // Instantiate new rig
        var newRig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
        newRig.name = "OVRInteractionComprehensive";
        newRig.transform.position = rigPosition;
        newRig.transform.rotation = rigRotation;
        Log($"  Added OVRInteractionComprehensive at {rigPosition}");

        // Ensure OVRManager settings are correct
        var ovrManager = newRig.GetComponentInChildren<OVRManager>();
        if (ovrManager != null)
        {
            ovrManager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
            Log($"  Set tracking origin to FloorLevel");
        }

        // Mark scene dirty and save
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log($"  Scene saved successfully");

        return true;
    }
}
