using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using Unity.AI.Navigation;

/// <summary>
/// Editor tool to set up NavMesh on the sidewalk.
/// Menu: Tools > StandGuard > Setup NavMesh
/// </summary>
public class NavMeshSetupEditor : Editor
{
    [MenuItem("Tools/StandGuard/Setup NavMesh on Sidewalk")]
    public static void SetupNavMeshOnSidewalk()
    {
        // Find the Sidewalk object
        GameObject sidewalk = GameObject.Find("Sidewalk");
        if (sidewalk == null)
        {
            // Try Ground as fallback
            sidewalk = GameObject.Find("Ground");
        }

        if (sidewalk == null)
        {
            EditorUtility.DisplayDialog("Error",
                "Could not find 'Sidewalk' or 'Ground' object in scene.\n\nPlease select the ground object and use 'Setup NavMesh on Selected'.",
                "OK");
            return;
        }

        SetupNavMeshOnObject(sidewalk);
    }

    [MenuItem("Tools/StandGuard/Setup NavMesh on Selected")]
    public static void SetupNavMeshOnSelected()
    {
        if (Selection.activeGameObject == null)
        {
            EditorUtility.DisplayDialog("Error", "Please select a GameObject first.", "OK");
            return;
        }

        SetupNavMeshOnObject(Selection.activeGameObject);
    }

    private static void SetupNavMeshOnObject(GameObject obj)
    {
        // Check if NavMeshSurface already exists
        var existingSurface = obj.GetComponent<NavMeshSurface>();
        if (existingSurface != null)
        {
            if (!EditorUtility.DisplayDialog("NavMesh Exists",
                $"'{obj.name}' already has a NavMeshSurface.\n\nRebake the NavMesh?",
                "Rebake", "Cancel"))
            {
                return;
            }

            existingSurface.BuildNavMesh();
            Debug.Log($"[NavMeshSetup] Rebaked NavMesh on {obj.name}");
            EditorUtility.DisplayDialog("Success", "NavMesh rebaked!", "OK");
            return;
        }

        // Add NavMeshSurface component
        var surface = obj.AddComponent<NavMeshSurface>();

        // Configure for the sidewalk area
        surface.collectObjects = CollectObjects.Volume;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;

        // Set a reasonable size for the bus stop area
        surface.size = new Vector3(30f, 5f, 30f); // 30x30 meters, 5m height
        surface.center = Vector3.zero;

        // Also add NavMeshSetup component for runtime rebaking if needed
        if (obj.GetComponent<NavMeshSetup>() == null)
        {
            var setup = obj.AddComponent<NavMeshSetup>();
            // Disable bake on start since we're baking in editor
            var so = new SerializedObject(setup);
            so.FindProperty("bakeOnStart").boolValue = false;
            so.ApplyModifiedProperties();
        }

        // Bake the NavMesh
        surface.BuildNavMesh();

        // Mark scene dirty
        EditorUtility.SetDirty(obj);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(obj.scene);

        Debug.Log($"[NavMeshSetup] Created NavMeshSurface on {obj.name} and baked NavMesh");

        EditorUtility.DisplayDialog("Success",
            $"NavMesh created on '{obj.name}'!\n\n" +
            "The NavMesh has been baked. NPCs should now be able to navigate.\n\n" +
            "Save the scene to preserve the NavMesh data.",
            "OK");
    }

    [MenuItem("Tools/StandGuard/Show NavMesh")]
    public static void ShowNavMesh()
    {
        // NavMeshVisualizationSettings.showNavigation is obsolete in Unity 6
        // Direct users to the built-in Scene view controls instead
        EditorUtility.DisplayDialog("NavMesh Visualization",
            "To view the NavMesh in Unity 6:\n\n" +
            "1. Open the Scene view\n" +
            "2. Click the Gizmos dropdown (top-right of Scene view)\n" +
            "3. Enable 'Navigation' under 'Built-in Components'\n\n" +
            "Or use Window > AI > Navigation to open the Navigation window.",
            "OK");
    }
}
