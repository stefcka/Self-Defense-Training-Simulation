using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor utility to rebuild car prefabs from imported FBX files.
/// </summary>
public class RebuildCarPrefabs : EditorWindow
{
    [MenuItem("StandGuard/Rebuild Car Prefabs From FBX")]
    public static void RebuildPrefabs()
    {
        string fbxFolder = "Assets/Art/Models/Vehicles/Cars/Models";
        string prefabFolder = "Assets/Art/Models/Vehicles/Cars";

        // Find all FBX files
        string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { fbxFolder });

        if (fbxGuids.Length == 0)
        {
            Debug.LogError($"[RebuildCarPrefabs] No FBX models found in {fbxFolder}");
            EditorUtility.DisplayDialog("Rebuild Car Prefabs", $"No FBX models found in:\n{fbxFolder}", "OK");
            return;
        }

        int createdCount = 0;

        foreach (string guid in fbxGuids)
        {
            string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
            string fbxName = Path.GetFileNameWithoutExtension(fbxPath);

            // Skip if not a car model
            if (!fbxName.StartsWith("Car_"))
                continue;

            // Load the FBX as a GameObject
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                Debug.LogWarning($"[RebuildCarPrefabs] Could not load FBX: {fbxPath}");
                continue;
            }

            // Instantiate the FBX
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            instance.name = fbxName;

            // Ensure it has proper materials - try to assign URP Lit if missing
            var renderers = instance.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                bool needsFix = false;

                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || materials[i].shader == null ||
                        materials[i].shader.name == "Hidden/InternalErrorShader")
                    {
                        // Create a simple colored material
                        var newMat = CreateCarMaterial(fbxName, i);
                        materials[i] = newMat;
                        needsFix = true;
                    }
                }

                if (needsFix)
                {
                    renderer.sharedMaterials = materials;
                }
            }

            // Create prefab path
            string prefabPath = $"{prefabFolder}/{fbxName}.prefab";

            // Delete old prefab if exists
            if (File.Exists(prefabPath))
            {
                AssetDatabase.DeleteAsset(prefabPath);
            }

            // Save as new prefab
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);

            // Clean up instance
            DestroyImmediate(instance);

            if (prefab != null)
            {
                createdCount++;
                Debug.Log($"[RebuildCarPrefabs] Created prefab: {prefabPath}");
            }
        }

        AssetDatabase.Refresh();

        Debug.Log($"[RebuildCarPrefabs] Complete! Created {createdCount} car prefabs.");
        EditorUtility.DisplayDialog("Rebuild Car Prefabs",
            $"Created {createdCount} car prefabs from FBX files.\n\nYou can now use 'Replace Car Placeholders' to add them to the scene.",
            "OK");
    }

    private static Material CreateCarMaterial(string carName, int materialIndex)
    {
        // Try to find URP Lit shader
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        }
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material mat = new Material(shader);
        mat.name = $"{carName}_Mat_{materialIndex}";

        // Assign different colors based on car name
        Color baseColor = GetCarColor(carName);
        mat.SetColor("_BaseColor", baseColor);

        // Save the material
        string matFolder = "Assets/Art/Models/Vehicles/Cars/Materials";
        if (!AssetDatabase.IsValidFolder(matFolder))
        {
            AssetDatabase.CreateFolder("Assets/Art/Models/Vehicles/Cars", "Materials");
        }

        string matPath = $"{matFolder}/{mat.name}.mat";
        AssetDatabase.CreateAsset(mat, matPath);

        return AssetDatabase.LoadAssetAtPath<Material>(matPath);
    }

    private static Color GetCarColor(string carName)
    {
        // Assign colors based on car variant
        if (carName.Contains("1_1")) return new Color(0.8f, 0.2f, 0.2f); // Red
        if (carName.Contains("1_2")) return new Color(0.2f, 0.4f, 0.8f); // Blue
        if (carName.Contains("1_3")) return new Color(0.2f, 0.7f, 0.3f); // Green
        if (carName.Contains("2_1")) return new Color(0.9f, 0.9f, 0.9f); // White
        if (carName.Contains("2_2")) return new Color(0.3f, 0.3f, 0.3f); // Dark Gray
        if (carName.Contains("2_3")) return new Color(0.8f, 0.6f, 0.2f); // Orange
        if (carName.Contains("3_1")) return new Color(0.1f, 0.1f, 0.1f); // Black
        if (carName.Contains("3_2")) return new Color(0.6f, 0.6f, 0.8f); // Silver
        if (carName.Contains("3_3")) return new Color(0.5f, 0.2f, 0.5f); // Purple

        return new Color(0.5f, 0.5f, 0.5f); // Default gray
    }
}
