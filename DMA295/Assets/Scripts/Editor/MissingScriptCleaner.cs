using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor utility to remove missing script components from scene objects.
/// Run via menu: Tools > StandGuard > Remove Missing Scripts
/// </summary>
public static class MissingScriptCleaner
{
    [MenuItem("Tools/StandGuard/Remove Missing Scripts")]
    public static void RemoveMissingScripts()
    {
        var scene = EditorSceneManager.GetActiveScene();
        int removedCount = 0;
        int objectCount = 0;

        // Get all GameObjects in scene including inactive
        var allObjects = GameObject.FindObjectsByType<GameObject>(FindObjectsInactive.Include);

        foreach (var obj in allObjects)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(obj);
            if (count > 0)
            {
                Undo.RegisterCompleteObjectUndo(obj, "Remove Missing Scripts");
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(obj);
                removedCount += count;
                objectCount++;
                Debug.Log($"[MissingScriptCleaner] Removed {count} missing script(s) from: {GetFullPath(obj)}");
            }
        }

        if (removedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[MissingScriptCleaner] Complete! Removed {removedCount} missing scripts from {objectCount} objects.");
            EditorUtility.DisplayDialog("Cleanup Complete",
                $"Removed {removedCount} missing script components from {objectCount} objects.\n\nRemember to save the scene (Ctrl+S).", "OK");
        }
        else
        {
            Debug.Log("[MissingScriptCleaner] No missing scripts found.");
            EditorUtility.DisplayDialog("Cleanup Complete", "No missing scripts found in scene.", "OK");
        }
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
