using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Fixes oversized canvas elements in VR scenes.
/// Child elements with scale 500 should be scale 1.
/// </summary>
public class CanvasScaleFixer : EditorWindow
{
    [MenuItem("StandGuard/Fix Canvas Scales (Current Scene)")]
    public static void FixCurrentScene()
    {
        int fixed_count = FixCanvasScalesInScene();

        if (fixed_count > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            EditorUtility.DisplayDialog("Canvas Fix Complete",
                $"Fixed {fixed_count} oversized canvas elements.\n\nScene saved.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Canvas Fix", "No oversized elements found.", "OK");
        }
    }

    [MenuItem("StandGuard/Fix Canvas Scales (All Scenes)")]
    public static void FixAllScenes()
    {
        string[] scenes = new string[]
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/BusStopScenario.unity",
            "Assets/Scenes/TutorialHub.unity",
            "Assets/Scenes/Debrief.unity"
        };

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        int totalFixed = 0;
        foreach (var scenePath in scenes)
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
            if (sceneAsset != null)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int count = FixCanvasScalesInScene();
                if (count > 0)
                {
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                    Debug.Log($"[CanvasFix] Fixed {count} elements in {scenePath}");
                    totalFixed += count;
                }
            }
        }

        EditorUtility.DisplayDialog("Canvas Fix Complete",
            $"Fixed {totalFixed} oversized canvas elements across all scenes.", "OK");
    }

    private static int FixCanvasScalesInScene()
    {
        int fixedCount = 0;

        // Find all RectTransforms in the scene
        var allRects = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include);

        foreach (var rect in allRects)
        {
            Vector3 scale = rect.localScale;

            // Fix scales that are way too big (> 100)
            if (scale.x > 100 || scale.y > 100 || scale.z > 100)
            {
                // Check if this is a child of a Canvas
                var parentCanvas = rect.GetComponentInParent<Canvas>();
                if (parentCanvas != null && parentCanvas.gameObject != rect.gameObject)
                {
                    // This is a child element with oversized scale
                    Debug.Log($"[CanvasFix] Fixing {rect.gameObject.name}: scale {scale} -> (1,1,1)");

                    Undo.RecordObject(rect, "Fix Canvas Scale");
                    rect.localScale = Vector3.one;
                    EditorUtility.SetDirty(rect);
                    fixedCount++;
                }
            }

            // Also fix very large local positions (likely from screen-space conversion)
            Vector3 pos = rect.localPosition;
            if (Mathf.Abs(pos.z) > 100)
            {
                var parentCanvas = rect.GetComponentInParent<Canvas>();
                if (parentCanvas != null && parentCanvas.gameObject != rect.gameObject)
                {
                    Debug.Log($"[CanvasFix] Fixing {rect.gameObject.name} Z position: {pos.z} -> 0");

                    Undo.RecordObject(rect, "Fix Canvas Position");
                    rect.localPosition = new Vector3(pos.x, pos.y, 0);
                    EditorUtility.SetDirty(rect);
                    fixedCount++;
                }
            }
        }

        // Also ensure world-space canvases have proper render mode
        var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (var canvas in allCanvases)
        {
            // Skip nested canvases (they inherit from parent)
            if (canvas.transform.parent != null &&
                canvas.transform.parent.GetComponentInParent<Canvas>() != null)
            {
                continue;
            }

            // Root canvas should be world space for VR
            if (canvas.renderMode != RenderMode.WorldSpace)
            {
                Debug.Log($"[CanvasFix] Setting {canvas.gameObject.name} to World Space render mode");

                Undo.RecordObject(canvas, "Fix Canvas Render Mode");
                canvas.renderMode = RenderMode.WorldSpace;

                // Set appropriate scale for VR
                var rect = canvas.GetComponent<RectTransform>();
                if (rect != null && rect.localScale.x > 0.1f)
                {
                    rect.localScale = new Vector3(0.002f, 0.002f, 0.002f);
                    Debug.Log($"[CanvasFix] Set {canvas.gameObject.name} scale to 0.002");
                }

                EditorUtility.SetDirty(canvas);
                fixedCount++;
            }
        }

        return fixedCount;
    }
}
