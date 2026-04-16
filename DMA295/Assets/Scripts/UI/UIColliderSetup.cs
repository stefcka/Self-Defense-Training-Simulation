using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Automatically adds box colliders to UI elements for hand tracking raycast interaction.
/// Attach to a Canvas or run SetupCollidersInCanvas() on any canvas.
/// </summary>
public class UIColliderSetup : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool setupOnStart = true;
    [SerializeField] private bool includeButtons = true;
    [SerializeField] private bool includeToggles = true;
    [SerializeField] private bool includeSliders = true;
    [SerializeField] private bool includeDropdowns = true;

    private void Start()
    {
        if (setupOnStart)
        {
            SetupColliders();
        }
    }

    public void SetupColliders()
    {
        var canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            SetupCollidersInCanvas(canvas);
        }
        else
        {
            // Find all canvases in children
            var canvases = GetComponentsInChildren<Canvas>();
            foreach (var c in canvases)
            {
                SetupCollidersInCanvas(c);
            }
        }
    }

    public static void SetupCollidersInCanvas(Canvas canvas)
    {
        if (canvas == null) return;

        // Only setup for world space canvases
        if (canvas.renderMode != RenderMode.WorldSpace) return;

        // Add colliders to all interactable elements
        var selectables = canvas.GetComponentsInChildren<Selectable>(true);
        foreach (var selectable in selectables)
        {
            AddColliderToSelectable(selectable);
        }

        Debug.Log($"[UIColliderSetup] Setup colliders for {selectables.Length} UI elements in {canvas.name}");
    }

    private static void AddColliderToSelectable(Selectable selectable)
    {
        if (selectable == null) return;

        // Skip if already has collider
        if (selectable.GetComponent<Collider>() != null) return;

        var rectTransform = selectable.GetComponent<RectTransform>();
        if (rectTransform == null) return;

        // Add box collider sized to the rect transform
        var collider = selectable.gameObject.AddComponent<BoxCollider>();

        Vector3 size = rectTransform.rect.size;
        collider.size = new Vector3(size.x, size.y, 0.01f); // Thin depth
        collider.center = Vector3.zero;
    }

    /// <summary>
    /// Static utility to setup all canvases in the scene.
    /// </summary>
    public static void SetupAllCanvases()
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
        foreach (var canvas in canvases)
        {
            if (canvas.renderMode == RenderMode.WorldSpace)
            {
                SetupCollidersInCanvas(canvas);
            }
        }
    }
}
