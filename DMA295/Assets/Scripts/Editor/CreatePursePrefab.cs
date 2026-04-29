using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor utility to create a Purse prefab from the code in OldLadyNPC.
/// </summary>
public class CreatePursePrefab
{
    [MenuItem("StandGuard/Create Purse Prefab")]
    public static void CreatePrefab()
    {
        // Create parent object
        GameObject purse = new GameObject("Purse");
        purse.transform.position = Vector3.zero;
        purse.transform.rotation = Quaternion.identity;

        // Main body - a flattened cube (handbag shape)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "PurseBody";
        body.transform.SetParent(purse.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.25f, 0.18f, 0.08f); // Width, height, depth

        // Create cherry red leather material
        Renderer bodyRenderer = body.GetComponent<Renderer>();
        Material purseMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Color cherryRed = new Color(0.78f, 0.1f, 0.18f);
        purseMaterial.SetColor("_BaseColor", cherryRed); // URP uses _BaseColor
        purseMaterial.color = cherryRed; // Fallback for Standard shader
        bodyRenderer.material = purseMaterial;

        // Save material as asset
        string materialPath = "Assets/Resources/Prefabs/NPC/PurseMaterial.mat";
        EnsureDirectoryExists("Assets/Resources/Prefabs/NPC");
        AssetDatabase.CreateAsset(purseMaterial, materialPath);

        // Handle/strap - a thin cylinder bent over top
        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "PurseHandle";
        handle.transform.SetParent(purse.transform);
        handle.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        handle.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        handle.transform.localScale = new Vector3(0.02f, 0.1f, 0.02f);

        Renderer handleRenderer = handle.GetComponent<Renderer>();
        handleRenderer.material = purseMaterial;

        // Clasp - small gold-ish cube
        GameObject clasp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        clasp.name = "PurseClasp";
        clasp.transform.SetParent(purse.transform);
        clasp.transform.localPosition = new Vector3(0f, 0.09f, 0.045f);
        clasp.transform.localScale = new Vector3(0.04f, 0.02f, 0.01f);

        Renderer claspRenderer = clasp.GetComponent<Renderer>();
        Material claspMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Color gold = new Color(0.83f, 0.69f, 0.22f);
        claspMaterial.SetColor("_BaseColor", gold); // URP uses _BaseColor
        claspMaterial.color = gold; // Fallback for Standard shader
        claspRenderer.material = claspMaterial;

        // Save clasp material as asset
        string claspMaterialPath = "Assets/Resources/Prefabs/NPC/PurseClaspMaterial.mat";
        AssetDatabase.CreateAsset(claspMaterial, claspMaterialPath);

        // Remove colliders from decorative parts (keep only body collider for interaction)
        Object.DestroyImmediate(handle.GetComponent<Collider>());
        Object.DestroyImmediate(clasp.GetComponent<Collider>());

        // Add PurseMarker component
        purse.AddComponent<PurseMarker>();

        // Save as prefab
        string prefabPath = "Assets/Resources/Prefabs/NPC/Purse.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(purse, prefabPath);

        // Clean up scene object
        Object.DestroyImmediate(purse);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[CreatePursePrefab] Purse prefab created at: {prefabPath}");

        // Select the created prefab
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
    }

    private static void EnsureDirectoryExists(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string[] folders = path.Split('/');
            string currentPath = folders[0];

            for (int i = 1; i < folders.Length; i++)
            {
                string newPath = currentPath + "/" + folders[i];
                if (!AssetDatabase.IsValidFolder(newPath))
                {
                    AssetDatabase.CreateFolder(currentPath, folders[i]);
                }
                currentPath = newPath;
            }
        }
    }
}
