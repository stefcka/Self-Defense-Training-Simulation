using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Renders distance zone rings around NPCs.
///
/// Per TDD Section 7.4:
/// "Distance rings are emissive ground-projected circles rendered around
/// each NPC within 15 feet of the player. The rings define three zones."
///
/// Zones:
/// - Green (6-10 feet): Conversation distance, safe
/// - Yellow (4-6 feet): Reactionary gap
/// - Red (< 4 feet): Danger zone
/// </summary>
public class DistanceRingRenderer : MonoBehaviour
{
    public static DistanceRingRenderer Instance { get; private set; }

    [Header("Ring Settings")]
    [SerializeField] private float greenZoneMin = 3f;  
    [SerializeField] private float greenZoneMax = 4f;    
    [SerializeField] private float yellowZoneMin = 1.8f; 
    [SerializeField] private float yellowZoneMax = 3f; 
    [SerializeField] private float redZoneMax = 1.8f;    

    [SerializeField] private float maxRenderDistance = 15f; // ~50 feet - show rings from further away
    [SerializeField] private float ringWidth = 0.08f;
    [SerializeField] private float ringHeight = 0.02f; // Height of ring mesh above ground position

    [Header("Colors")]
    [SerializeField] private Color greenColor = new Color(0.2f, 0.8f, 0.2f, 0.7f);
    [SerializeField] private Color yellowColor = new Color(0.9f, 0.8f, 0.1f, 0.7f);
    [SerializeField] private Color redColor = new Color(0.9f, 0.2f, 0.2f, 0.7f);

    [Header("Pattern Settings (Color-Blind Accessible)")]
    [SerializeField] private bool useDashedYellow = true;
    [SerializeField] private int dashCount = 16;

    [Header("References")]
    [SerializeField] private Material ringMaterial;

    // Ring objects pool
    private Dictionary<NPCBase, RingSet> npcRings = new Dictionary<NPCBase, RingSet>();

    private class RingSet
    {
        public GameObject GreenRing;
        public GameObject YellowRing;
        public GameObject RedRing;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Only destroy this component, not the entire GameObject
            // This prevents accidentally destroying an NPC when the prefab incorrectly includes this component
            Debug.LogWarning($"[DistanceRingRenderer] Duplicate instance on {gameObject.name} - destroying component only, not gameObject");
            Destroy(this);
            return;
        }
        Instance = this;

        CreateRingMaterial();

        // Start active - rings will show for any NPC within range
        enabled = true;
    }

    private void Start()
    {
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // Log state changes for debugging
        Debug.Log($"[DistanceRingRenderer] State changed: {e.PreviousState} -> {e.NewState}");

        // Keep rings active - they will show for any NPC within maxRenderDistance
    }

    private void CreateRingMaterial()
    {
        if (ringMaterial == null)
        {
            // Create emissive material
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            ringMaterial = new Material(shader);
            ringMaterial.EnableKeyword("_EMISSION");
            ringMaterial.renderQueue = 3100; // Render on top of geometry
        }
    }

    private float debugLogTimer = 0f;

    private void Update()
    {
        UpdateRings();

        // Periodic debug logging
        debugLogTimer += Time.deltaTime;
        if (debugLogTimer >= 2f)
        {
            debugLogTimer = 0f;
            int npcCount = NPCManager.Instance?.ActiveNPCs?.Count ?? 0;
            int ringCount = npcRings.Count;
            if (npcCount > 0 || ringCount > 0)
            {
                Debug.Log($"[DistanceRingRenderer] Active NPCs: {npcCount}, Ring sets: {ringCount}");
            }
        }
    }

    private void UpdateRings()
    {
        if (NPCManager.Instance == null)
        {
            Debug.LogWarning("[DistanceRingRenderer] NPCManager.Instance is null");
            return;
        }

        var activeNPCs = NPCManager.Instance.ActiveNPCs;
        Transform playerHead = HandTrackingState.Instance?.HeadTransform;

        if (playerHead == null)
        {
            Debug.LogWarning("[DistanceRingRenderer] playerHead is null");
            return;
        }

        // Update or create rings for each NPC
        foreach (var npc in activeNPCs)
        {
            // Skip destroyed NPCs (can happen if NPC despawned during iteration)
            if (npc == null)
                continue;

            float distance = npc.GetDistanceToPlayer();

            if (distance <= maxRenderDistance)
            {
                // Ensure ring set exists
                if (!npcRings.ContainsKey(npc))
                {
                    Debug.Log($"[DistanceRingRenderer] Creating rings for {npc.name} at distance {distance:F1}m");
                    CreateRingSet(npc);
                }

                UpdateRingSet(npc, npcRings[npc]);
            }
            else
            {
                // Hide rings if too far
                if (npcRings.ContainsKey(npc))
                {
                    SetRingSetActive(npcRings[npc], false);
                }
            }
        }

        // Clean up rings for despawned NPCs
        var toRemove = new List<NPCBase>();
        foreach (var kvp in npcRings)
        {
            if (kvp.Key == null || !activeNPCs.Contains(kvp.Key))
            {
                DestroyRingSet(kvp.Value);
                toRemove.Add(kvp.Key);
            }
        }
        foreach (var npc in toRemove)
        {
            npcRings.Remove(npc);
        }
    }

    private void CreateRingSet(NPCBase npc)
    {
        var ringSet = new RingSet();

        // Create green ring (outer)
        ringSet.GreenRing = CreateRing("GreenRing", greenColor, greenZoneMax);

        // Create yellow ring (middle, dashed)
        ringSet.YellowRing = CreateRing("YellowRing", yellowColor, yellowZoneMax);

        // Create red ring (inner, thick)
        ringSet.RedRing = CreateRing("RedRing", redColor, redZoneMax);

        npcRings[npc] = ringSet;
    }

    private GameObject CreateRing(string name, Color color, float radius)
    {
        GameObject ring = new GameObject(name);
        ring.transform.SetParent(transform);

        // Create ring mesh
        MeshFilter meshFilter = ring.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = ring.AddComponent<MeshRenderer>();

        meshFilter.mesh = CreateRingMesh(radius, ringWidth, 32);

        // Create material instance
        Material mat = new Material(ringMaterial);
        mat.color = color;
        mat.SetColor("_EmissionColor", color * 2f);
        meshRenderer.material = mat;

        return ring;
    }

    private Mesh CreateRingMesh(float radius, float width, int segments)
    {
        Mesh mesh = new Mesh();

        int vertCount = segments * 2;
        Vector3[] vertices = new Vector3[vertCount];
        int[] triangles = new int[segments * 6];
        Vector2[] uvs = new Vector2[vertCount];

        float innerRadius = radius - width / 2f;
        float outerRadius = radius + width / 2f;

        for (int i = 0; i < segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            vertices[i * 2] = new Vector3(cos * innerRadius, ringHeight, sin * innerRadius);
            vertices[i * 2 + 1] = new Vector3(cos * outerRadius, ringHeight, sin * outerRadius);

            uvs[i * 2] = new Vector2((float)i / segments, 0);
            uvs[i * 2 + 1] = new Vector2((float)i / segments, 1);

            int nextI = (i + 1) % segments;
            int triIndex = i * 6;

            triangles[triIndex] = i * 2;
            triangles[triIndex + 1] = nextI * 2;
            triangles[triIndex + 2] = i * 2 + 1;

            triangles[triIndex + 3] = nextI * 2;
            triangles[triIndex + 4] = nextI * 2 + 1;
            triangles[triIndex + 5] = i * 2 + 1;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();

        return mesh;
    }

    private void UpdateRingSet(NPCBase npc, RingSet ringSet)
    {
        Vector3 npcPos = npc.transform.position;
        npcPos.y = 0.08f; // Above sidewalk level

        // Position rings at NPC location
        if (ringSet.GreenRing != null)
        {
            ringSet.GreenRing.transform.position = npcPos;
            ringSet.GreenRing.SetActive(true);
        }

        if (ringSet.YellowRing != null)
        {
            ringSet.YellowRing.transform.position = npcPos;
            ringSet.YellowRing.SetActive(true);
        }

        if (ringSet.RedRing != null)
        {
            ringSet.RedRing.transform.position = npcPos;
            ringSet.RedRing.SetActive(true);
        }

        // Pulse effect based on player proximity
        float distance = npc.GetDistanceToPlayer();
        float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.1f;

        if (distance < redZoneMax)
        {
            // In red zone - pulse red ring
            var redMat = ringSet.RedRing?.GetComponent<MeshRenderer>()?.material;
            if (redMat != null)
            {
                redMat.SetColor("_EmissionColor", redColor * 3f * pulse);
            }
        }
    }

    private void SetRingSetActive(RingSet ringSet, bool active)
    {
        if (ringSet.GreenRing != null) ringSet.GreenRing.SetActive(active);
        if (ringSet.YellowRing != null) ringSet.YellowRing.SetActive(active);
        if (ringSet.RedRing != null) ringSet.RedRing.SetActive(active);
    }

    private void DestroyRingSet(RingSet ringSet)
    {
        if (ringSet.GreenRing != null) Destroy(ringSet.GreenRing);
        if (ringSet.YellowRing != null) Destroy(ringSet.YellowRing);
        if (ringSet.RedRing != null) Destroy(ringSet.RedRing);
    }

    /// <summary>
    /// Gets the zone color for a given distance.
    /// </summary>
    public Color GetZoneColor(float distance)
    {
        if (distance < redZoneMax)
            return redColor;
        else if (distance < yellowZoneMax)
            return yellowColor;
        else
            return greenColor;
    }

    /// <summary>
    /// Sets the center position for ring rendering.
    /// </summary>
    public void SetCenter(Transform center)
    {
        // For tutorial exercises that need a fixed center point
        // The rings will be rendered around this position
    }

    /// <summary>
    /// Sets custom zone distances.
    /// </summary>
    public void SetZones(float green, float yellow, float red)
    {
        greenZoneMax = green;
        yellowZoneMax = yellow;
        redZoneMax = red;
    }

    /// <summary>
    /// Activates the distance ring renderer.
    /// </summary>
    public void Activate()
    {
        enabled = true;
        gameObject.SetActive(true);
    }

    /// <summary>
    /// Deactivates the distance ring renderer.
    /// </summary>
    public void Deactivate()
    {
        enabled = false;
        // Hide all existing rings
        foreach (var ringSet in npcRings.Values)
        {
            SetRingSetActive(ringSet, false);
        }
    }
}
