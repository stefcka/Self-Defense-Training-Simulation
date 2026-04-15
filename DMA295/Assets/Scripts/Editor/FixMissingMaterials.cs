using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

/// <summary>
/// Editor utility to find and fix objects with missing (pink) materials.
/// </summary>
public class FixMissingMaterials : EditorWindow
{
    private static Material defaultMaterial;

    [MenuItem("StandGuard/Fix Missing Materials In Scene")]
    public static void FixCurrentScene()
    {
        // Get or create default URP Lit material
        defaultMaterial = GetDefaultMaterial();
        if (defaultMaterial == null)
        {
            Debug.LogError("[FixMissingMaterials] Could not find or create default material!");
            return;
        }

        int fixedCount = 0;

        // Find all renderers in scene
        var renderers = GameObject.FindObjectsByType<Renderer>(FindObjectsInactive.Include);

        foreach (var renderer in renderers)
        {
            var materials = renderer.sharedMaterials;
            bool needsFix = false;

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null)
                {
                    Debug.Log($"[FixMissingMaterials] Found missing material on: {GetFullPath(renderer.gameObject)} (slot {i})");
                    materials[i] = defaultMaterial;
                    needsFix = true;
                    fixedCount++;
                }
                else if (materials[i].shader == null || materials[i].shader.name == "Hidden/InternalErrorShader")
                {
                    Debug.Log($"[FixMissingMaterials] Found broken shader on: {GetFullPath(renderer.gameObject)} - {materials[i].name}");
                    // Try to fix by reassigning shader
                    var urpLit = Shader.Find("Universal Render Pipeline/Lit");
                    if (urpLit != null)
                    {
                        materials[i].shader = urpLit;
                        fixedCount++;
                    }
                }
            }

            if (needsFix)
            {
                renderer.sharedMaterials = materials;
                EditorUtility.SetDirty(renderer);
            }
        }

        if (fixedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[FixMissingMaterials] Fixed {fixedCount} material issues. Save the scene to keep changes.");
        }
        else
        {
            Debug.Log("[FixMissingMaterials] No missing materials found in current scene.");
        }

        EditorUtility.DisplayDialog("Fix Missing Materials",
            fixedCount > 0
                ? $"Fixed {fixedCount} material issues.\nSave the scene to keep changes."
                : "No missing materials found.",
            "OK");
    }

    [MenuItem("StandGuard/Fix Missing Materials In All Scenes")]
    public static void FixAllScenes()
    {
        defaultMaterial = GetDefaultMaterial();
        if (defaultMaterial == null)
        {
            Debug.LogError("[FixMissingMaterials] Could not find or create default material!");
            return;
        }

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        int totalFixed = 0;

        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Debug.Log($"[FixMissingMaterials] Processing: {path}");

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            var renderers = GameObject.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            int sceneFixCount = 0;

            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                bool needsFix = false;

                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null)
                    {
                        materials[i] = defaultMaterial;
                        needsFix = true;
                        sceneFixCount++;
                    }
                }

                if (needsFix)
                {
                    renderer.sharedMaterials = materials;
                    EditorUtility.SetDirty(renderer);
                }
            }

            if (sceneFixCount > 0)
            {
                EditorSceneManager.SaveScene(scene);
                totalFixed += sceneFixCount;
                Debug.Log($"[FixMissingMaterials] Fixed {sceneFixCount} in {path}");
            }
        }

        Debug.Log($"[FixMissingMaterials] Complete! Total fixed: {totalFixed}");
        EditorUtility.DisplayDialog("Fix Missing Materials", $"Complete!\nTotal fixed: {totalFixed}", "OK");
    }

    private static Material GetDefaultMaterial()
    {
        // Try to find existing default material
        string[] guids = AssetDatabase.FindAssets("t:Material DefaultURPMaterial");
        if (guids.Length > 0)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        // Create a new default material
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        }
        if (shader == null)
        {
            Debug.LogError("[FixMissingMaterials] Could not find URP Lit shader!");
            return null;
        }

        Material mat = new Material(shader);
        mat.name = "DefaultURPMaterial";
        mat.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.5f, 1f));

        // Save the material
        string matPath = "Assets/Art/Materials/DefaultURPMaterial.mat";
        AssetDatabase.CreateAsset(mat, matPath);
        AssetDatabase.SaveAssets();

        Debug.Log($"[FixMissingMaterials] Created default material at: {matPath}");
        return mat;
    }

    private static string GetFullPath(GameObject obj)
    {
        string path = obj.name;
        Transform parent = obj.transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }
}
