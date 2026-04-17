using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor utility to create NPC prefabs from scene placeholders.
/// Run via menu: Tools > StandGuard > Create NPC Prefabs
/// </summary>
public class CreateNPCPrefabs : Editor
{
    private const string OutputPath = "Assets/Resources/Prefabs/NPC";

    [MenuItem("Tools/StandGuard/Create NPC Prefabs from Scene")]
    public static void CreatePrefabsFromScene()
    {
        // Ensure output directory exists
        if (!AssetDatabase.IsValidFolder(OutputPath))
        {
            Directory.CreateDirectory(OutputPath);
            AssetDatabase.Refresh();
        }

        int created = 0;
        int skipped = 0;

        // Find and create prefabs for each NPC type
        created += CreatePrefabFromPlaceholder("Pedestrian_Placeholder", "Pedestrian", ref skipped);
        created += CreatePrefabFromPlaceholder("OldLady_Placeholder", "OldLady", ref skipped);
        created += CreatePrefabFromPlaceholder("Homeless_Placeholder", "Homeless", ref skipped);
        created += CreatePrefabFromPlaceholder("Criminal_Placeholder", "Criminal", ref skipped);
        created += CreatePrefabFromPlaceholder("BusDriver_Placeholder", "BusDriver", ref skipped);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "Create NPC Prefabs",
            $"Created {created} prefabs, skipped {skipped} (already exist or not found).\n\nPrefabs saved to:\n{OutputPath}",
            "OK"
        );

        Debug.Log($"[CreateNPCPrefabs] Created {created} prefabs, skipped {skipped}");
    }

    private static int CreatePrefabFromPlaceholder(string placeholderName, string prefabName, ref int skipped)
    {
        string prefabPath = $"{OutputPath}/{prefabName}.prefab";

        // Check if prefab already exists
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
        {
            Debug.Log($"[CreateNPCPrefabs] Skipping {prefabName} - prefab already exists");
            skipped++;
            return 0;
        }

        // Find placeholder in scene
        GameObject placeholder = GameObject.Find(placeholderName);

        // Also search inactive objects
        if (placeholder == null)
        {
            var allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (var t in allTransforms)
            {
                if (!t.gameObject.scene.IsValid()) continue;
                if (t.gameObject.name == placeholderName)
                {
                    placeholder = t.gameObject;
                    break;
                }
            }
        }

        if (placeholder == null)
        {
            Debug.LogWarning($"[CreateNPCPrefabs] Could not find {placeholderName} in scene");
            skipped++;
            return 0;
        }

        // Store original state
        bool wasActive = placeholder.activeSelf;
        Vector3 originalPosition = placeholder.transform.position;

        // Temporarily activate and reset position for clean prefab
        placeholder.SetActive(true);
        placeholder.transform.position = Vector3.zero;

        // Create the prefab
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(placeholder, prefabPath);

        // Restore original state
        placeholder.transform.position = originalPosition;
        placeholder.SetActive(wasActive);

        if (prefab != null)
        {
            Debug.Log($"[CreateNPCPrefabs] Created prefab: {prefabPath}");
            return 1;
        }
        else
        {
            Debug.LogError($"[CreateNPCPrefabs] Failed to create prefab for {placeholderName}");
            skipped++;
            return 0;
        }
    }

    [MenuItem("Tools/StandGuard/Clear NPC Prefab References")]
    public static void ClearNPCManagerReferences()
    {
        var npcManager = FindAnyObjectByType<NPCManager>();
        if (npcManager == null)
        {
            EditorUtility.DisplayDialog("Error", "NPCManager not found in scene", "OK");
            return;
        }

        // The NPCManager will auto-load from Resources, so we can clear inspector refs
        SerializedObject so = new SerializedObject(npcManager);
        so.FindProperty("pedestrianPrefab").objectReferenceValue = null;
        so.FindProperty("oldLadyPrefab").objectReferenceValue = null;
        so.FindProperty("homelessPrefab").objectReferenceValue = null;
        so.FindProperty("criminalPrefab").objectReferenceValue = null;
        so.FindProperty("busDriverPrefab").objectReferenceValue = null;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(npcManager);

        EditorUtility.DisplayDialog(
            "Clear References",
            "NPCManager prefab references cleared.\n\nPrefabs will now load from Resources/Prefabs/NPC/ at runtime.",
            "OK"
        );
    }
}
