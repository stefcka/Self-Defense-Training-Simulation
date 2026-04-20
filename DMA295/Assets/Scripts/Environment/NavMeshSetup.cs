using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

/// <summary>
/// Sets up NavMesh for NPC navigation on the sidewalk.
/// Attach this to the Sidewalk object or a dedicated NavMesh manager object.
/// </summary>
public class NavMeshSetup : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool bakeOnStart = true;
    [SerializeField] private float agentRadius = 0.5f;
    [SerializeField] private float agentHeight = 2f;

    [Header("References")]
    [SerializeField] private NavMeshSurface navMeshSurface;

    private void Awake()
    {
        // Try to find or create NavMeshSurface
        if (navMeshSurface == null)
        {
            navMeshSurface = GetComponent<NavMeshSurface>();
        }

        if (navMeshSurface == null)
        {
            navMeshSurface = gameObject.AddComponent<NavMeshSurface>();
            ConfigureNavMeshSurface();
        }
    }

    private void Start()
    {
        if (bakeOnStart)
        {
            BakeNavMesh();
        }
    }

    private void ConfigureNavMeshSurface()
    {
        if (navMeshSurface == null) return;

        // Configure for sidewalk navigation
        navMeshSurface.collectObjects = CollectObjects.Children;
        navMeshSurface.useGeometry = NavMeshCollectGeometry.RenderMeshes;

        // Agent settings
        navMeshSurface.agentTypeID = 0; // Default humanoid agent

        Debug.Log("[NavMeshSetup] Configured NavMeshSurface");
    }

    [ContextMenu("Bake NavMesh")]
    public void BakeNavMesh()
    {
        if (navMeshSurface == null)
        {
            Debug.LogError("[NavMeshSetup] No NavMeshSurface found!");
            return;
        }

        navMeshSurface.BuildNavMesh();
        Debug.Log("[NavMeshSetup] NavMesh baked successfully");
    }

    [ContextMenu("Clear NavMesh")]
    public void ClearNavMesh()
    {
        if (navMeshSurface != null)
        {
            navMeshSurface.RemoveData();
            Debug.Log("[NavMeshSetup] NavMesh cleared");
        }
    }
}
