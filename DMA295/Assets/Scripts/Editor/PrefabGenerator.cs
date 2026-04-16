using UnityEngine;
using UnityEditor;
using TMPro;

/// <summary>
/// Generates missing prefabs for the project.
/// </summary>
public class PrefabGenerator : EditorWindow
{
    [MenuItem("StandGuard/Generate Missing Prefabs")]
    public static void GenerateMissingPrefabs()
    {
        GenerateVerbalPanelPrefab();

        EditorUtility.DisplayDialog("Prefab Generation Complete",
            "Generated missing prefabs in Assets/Prefabs/UI/",
            "OK");
    }

    [MenuItem("StandGuard/Generate Verbal Panel Prefab")]
    public static void GenerateVerbalPanelPrefab()
    {
        string prefabPath = "Assets/Prefabs/UI/VerbalPanelPrefab.prefab";

        // Check if it already exists
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null)
        {
            Debug.Log("[PrefabGenerator] VerbalPanelPrefab already exists");
            return;
        }

        // Ensure directory exists
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        }

        // Create the panel prefab
        GameObject panelObj = new GameObject("VerbalPanelPrefab");

        // Add TextMesh for the phrase text
        TextMesh textMesh = panelObj.AddComponent<TextMesh>();
        textMesh.text = "Sample Phrase";
        textMesh.fontSize = 32;
        textMesh.characterSize = 0.02f;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = new Color(0.9f, 0.9f, 0.9f);

        // Add MeshRenderer settings
        MeshRenderer renderer = panelObj.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // Add a simple collider for interaction
        BoxCollider collider = panelObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.3f, 0.05f, 0.01f);
        collider.isTrigger = true;

        // Save as prefab
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(panelObj, prefabPath);

        // Cleanup scene object
        DestroyImmediate(panelObj);

        Debug.Log($"[PrefabGenerator] Created {prefabPath}");

        // Try to auto-assign to VerbalPlaylistPanelManager in current scene
        var manager = Object.FindAnyObjectByType<VerbalPlaylistPanelManager>();
        if (manager != null)
        {
            SerializedObject so = new SerializedObject(manager);
            SerializedProperty prefabProp = so.FindProperty("panelPrefab");
            if (prefabProp != null && prefabProp.objectReferenceValue == null)
            {
                prefabProp.objectReferenceValue = prefab;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(manager);
                Debug.Log("[PrefabGenerator] Auto-assigned panelPrefab to VerbalPlaylistPanelManager");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
