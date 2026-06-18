using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor script to make objects scannable.
/// Run via menu: StandGuard > Add Scannable Objects
/// Or: StandGuard > Fix Missing Colliders (to add colliders to all ScanHighlightData objects)
/// </summary>
public class AddScannableToTree : Editor
{
    [MenuItem("StandGuard/Add Scannable Objects")]
    public static void AddScannableObjects()
    {
        // Trees (actual names in scene)
        AddScannableToObject("Tree0", "Tree", "potential cover", ColliderType.Capsule, 0.5f, 4f);
        AddScannableToObject("Tree1", "Tree", "potential cover", ColliderType.Capsule, 0.5f, 4f);
        AddScannableToObject("Tree2", "Tree", "potential cover", ColliderType.Capsule, 0.5f, 4f);
        AddScannableToObject("Tree3", "Tree", "potential cover", ColliderType.Capsule, 0.5f, 4f);
        AddScannableToObject("Tree4", "Tree", "potential cover", ColliderType.Capsule, 0.5f, 4f);

        // Other objects
        AddScannableToObject("SignPole", "Sign Pole", "potential cover", ColliderType.Capsule, 0.15f, 3f);

        Debug.Log("[AddScannable] Done! Save the scene to persist changes.");
    }

    [MenuItem("StandGuard/Fix Missing Colliders on Scannable Objects")]
    public static void FixMissingColliders()
    {
        var scannables = FindObjectsByType<ScanHighlightData>(FindObjectsInactive.Include);
        int fixed_count = 0;
        int already_ok = 0;

        foreach (var scanData in scannables)
        {
            var obj = scanData.gameObject;

            // Check if object or children have a collider
            bool hasCollider = obj.GetComponent<Collider>() != null ||
                               obj.GetComponentInChildren<Collider>() != null;

            if (!hasCollider)
            {
                // Add a box collider based on renderer bounds
                var renderer = obj.GetComponent<Renderer>();
                if (renderer == null)
                    renderer = obj.GetComponentInChildren<Renderer>();

                if (renderer != null)
                {
                    var box = obj.AddComponent<BoxCollider>();
                    // Use renderer bounds for sizing
                    box.center = renderer.bounds.center - obj.transform.position;
                    box.size = renderer.bounds.size;

                    // Ensure minimum size for raycast detection
                    box.size = new Vector3(
                        Mathf.Max(box.size.x, 0.5f),
                        Mathf.Max(box.size.y, 0.5f),
                        Mathf.Max(box.size.z, 0.5f)
                    );

                    Debug.Log($"[FixColliders] Added BoxCollider to {obj.name} (Label: {scanData.Label}), size: {box.size}");
                    fixed_count++;
                }
                else
                {
                    // No renderer, add a default collider
                    var box = obj.AddComponent<BoxCollider>();
                    box.size = new Vector3(1f, 2f, 1f);
                    box.center = new Vector3(0f, 1f, 0f);
                    Debug.LogWarning($"[FixColliders] Added default BoxCollider to {obj.name} (no renderer found)");
                    fixed_count++;
                }

                EditorUtility.SetDirty(obj);
            }
            else
            {
                already_ok++;
            }
        }

        if (scannables.Length > 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scannables[0].gameObject.scene);
        }

        Debug.Log($"[FixColliders] Done! Fixed {fixed_count} objects, {already_ok} already had colliders. Total scannable: {scannables.Length}");
        Debug.Log("[FixColliders] Remember to SAVE THE SCENE to persist changes!");
    }

    [MenuItem("StandGuard/List Scannable Objects")]
    public static void ListScannableObjects()
    {
        var scannables = FindObjectsByType<ScanHighlightData>(FindObjectsInactive.Include);

        Debug.Log($"[ListScannable] Found {scannables.Length} scannable objects:");

        foreach (var scanData in scannables)
        {
            var obj = scanData.gameObject;
            bool hasCollider = obj.GetComponent<Collider>() != null ||
                               obj.GetComponentInChildren<Collider>() != null;

            string status = hasCollider ? "OK" : "MISSING COLLIDER";
            Debug.Log($"  - {obj.name}: Label=\"{scanData.Label}\", Tactical=\"{scanData.TacticalRelevance}\" [{status}]");
        }
    }

    private enum ColliderType { Box, Capsule }

    private static void AddScannableToObject(string objectName, string label, string tacticalRelevance, ColliderType colliderType, float size, float height)
    {
        var obj = GameObject.Find(objectName);
        if (obj == null)
        {
            Debug.LogWarning($"[AddScannable] {objectName} not found in scene - skipping");
            return;
        }

        // Add collider if not present
        if (obj.GetComponent<Collider>() == null && obj.GetComponentInChildren<Collider>() == null)
        {
            if (colliderType == ColliderType.Capsule)
            {
                var capsule = obj.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, height / 2f, 0f);
                capsule.radius = size;
                capsule.height = height;
            }
            else
            {
                var box = obj.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, height / 2f, 0f);
                box.size = new Vector3(size, height, size);
            }
            Debug.Log($"[AddScannable] Added collider to {objectName}");
        }

        // Add ScanHighlightData if not present
        var scanData = obj.GetComponent<ScanHighlightData>();
        if (scanData == null)
        {
            scanData = obj.AddComponent<ScanHighlightData>();
            scanData.Label = label;
            scanData.TacticalRelevance = tacticalRelevance;
            Debug.Log($"[AddScannable] Added ScanHighlightData to {objectName}: {label}");
        }

        EditorUtility.SetDirty(obj);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(obj.scene);
    }
}
