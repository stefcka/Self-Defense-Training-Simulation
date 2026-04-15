using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

/// <summary>
/// Editor utilities for fixing scene issues.
/// </summary>
public class SceneFixUtilities : EditorWindow
{
    [MenuItem("StandGuard/Replace Car Placeholders")]
    public static void ReplaceCarPlaceholders()
    {
        // Find car prefabs
        string carPrefabPath = "Assets/Art/Models/Vehicles/Cars";
        string[] carGuids = AssetDatabase.FindAssets("t:Prefab", new[] { carPrefabPath });

        if (carGuids.Length == 0)
        {
            Debug.LogError("[SceneFixUtilities] No car prefabs found in " + carPrefabPath);
            EditorUtility.DisplayDialog("Replace Cars", "No car prefabs found!\nExpected path: " + carPrefabPath, "OK");
            return;
        }

        // Load all car prefabs
        GameObject[] carPrefabs = new GameObject[carGuids.Length];
        for (int i = 0; i < carGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(carGuids[i]);
            carPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Debug.Log($"[SceneFixUtilities] Found car prefab: {carPrefabs[i].name}");
        }

        // Find car objects in scene
        GameObject car0 = GameObject.Find("Car0");
        GameObject car1 = GameObject.Find("Car1");

        int replacedCount = 0;

        if (car0 != null && carPrefabs.Length > 0)
        {
            ReplaceCar(car0, carPrefabs[0]);
            replacedCount++;
        }

        if (car1 != null && carPrefabs.Length > 1)
        {
            ReplaceCar(car1, carPrefabs[1 % carPrefabs.Length]);
            replacedCount++;
        }

        if (replacedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[SceneFixUtilities] Replaced {replacedCount} car placeholders. Save the scene!");
            EditorUtility.DisplayDialog("Replace Cars", $"Replaced {replacedCount} car placeholders.\nSave the scene to keep changes.", "OK");
        }
        else
        {
            Debug.Log("[SceneFixUtilities] No car placeholders found to replace (Car0, Car1)");
            EditorUtility.DisplayDialog("Replace Cars", "No car placeholders found (Car0, Car1)", "OK");
        }
    }

    private static void ReplaceCar(GameObject oldCar, GameObject prefab)
    {
        Vector3 position = oldCar.transform.position;
        Quaternion rotation = oldCar.transform.rotation;
        Vector3 scale = oldCar.transform.localScale;
        Transform parent = oldCar.transform.parent;
        string name = oldCar.name;

        // Destroy old car
        DestroyImmediate(oldCar);

        // Instantiate new car
        GameObject newCar = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        newCar.name = name;
        newCar.transform.SetParent(parent);
        newCar.transform.position = position;
        newCar.transform.rotation = rotation;
        newCar.transform.localScale = scale;

        Debug.Log($"[SceneFixUtilities] Replaced {name} with {prefab.name}");
    }

    [MenuItem("StandGuard/Check Controller Visibility")]
    public static void CheckControllerVisibility()
    {
        var report = new System.Text.StringBuilder();
        report.AppendLine("=== Controller Visibility Report ===\n");

        // Check OVRCameraRig
        var cameraRig = GameObject.FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig == null)
        {
            report.AppendLine("ERROR: No OVRCameraRig found in scene!");
        }
        else
        {
            report.AppendLine($"OVRCameraRig: Found at {cameraRig.transform.position}");

            // Check for hand/controller anchors
            var leftHand = cameraRig.leftHandAnchor;
            var rightHand = cameraRig.rightHandAnchor;
            var leftController = cameraRig.leftControllerAnchor;
            var rightController = cameraRig.rightControllerAnchor;

            report.AppendLine($"Left Hand Anchor: {(leftHand != null ? "Found" : "Missing")}");
            report.AppendLine($"Right Hand Anchor: {(rightHand != null ? "Found" : "Missing")}");
            report.AppendLine($"Left Controller Anchor: {(leftController != null ? "Found" : "Missing")}");
            report.AppendLine($"Right Controller Anchor: {(rightController != null ? "Found" : "Missing")}");
        }

        // Check OVRManager
        var ovrManager = GameObject.FindAnyObjectByType<OVRManager>();
        if (ovrManager == null)
        {
            report.AppendLine("\nERROR: No OVRManager found in scene!");
        }
        else
        {
            report.AppendLine($"\nOVRManager Settings:");
            report.AppendLine($"  Tracking Origin: {ovrManager.trackingOriginType}");
        }

        // Check for controller models
        var controllerModels = GameObject.FindObjectsByType<OVRControllerHelper>(FindObjectsInactive.Include);
        report.AppendLine($"\nOVRControllerHelper components: {controllerModels.Length}");
        foreach (var model in controllerModels)
        {
            report.AppendLine($"  - {model.gameObject.name} (active: {model.gameObject.activeInHierarchy})");
        }

        // Check for hand visuals
        var hands = GameObject.FindObjectsByType<OVRHand>(FindObjectsInactive.Include);
        report.AppendLine($"\nOVRHand components: {hands.Length}");
        foreach (var hand in hands)
        {
            report.AppendLine($"  - {hand.gameObject.name} (active: {hand.gameObject.activeInHierarchy})");
        }

        // Check for OVRSkeleton
        var skeletons = GameObject.FindObjectsByType<OVRSkeleton>(FindObjectsInactive.Include);
        report.AppendLine($"\nOVRSkeleton components: {skeletons.Length}");
        foreach (var skeleton in skeletons)
        {
            report.AppendLine($"  - {skeleton.gameObject.name} (active: {skeleton.gameObject.activeInHierarchy})");
        }

        Debug.Log(report.ToString());
        EditorUtility.DisplayDialog("Controller Visibility", report.ToString(), "OK");
    }

    [MenuItem("StandGuard/Fix Streetlight Intensity")]
    public static void FixStreetlightIntensity()
    {
        // Find all lights named Streetlight
        var lights = GameObject.FindObjectsByType<Light>(FindObjectsInactive.Include);
        int fixedCount = 0;

        foreach (var light in lights)
        {
            if (light.gameObject.name.Contains("Streetlight") || light.gameObject.name.Contains("streetlight"))
            {
                // Increase intensity for visibility
                light.intensity = Mathf.Max(light.intensity, 5f);
                light.range = Mathf.Max(light.range, 20f);
                EditorUtility.SetDirty(light);
                fixedCount++;
                Debug.Log($"[SceneFixUtilities] Fixed {light.gameObject.name}: intensity={light.intensity}, range={light.range}");
            }
        }

        if (fixedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Fix Streetlight", $"Fixed {fixedCount} streetlights.\nSave the scene!", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Fix Streetlight", "No streetlights found.", "OK");
        }
    }
}
