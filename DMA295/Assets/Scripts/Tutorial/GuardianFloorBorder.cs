using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Renders the Guardian boundary as a floor border in the tutorial hub.
/// Helps players understand their available play space for physical tutorials.
///
/// Per issue #97:
/// "Implement a floor border visualization in the tutorial hub that matches
/// or approximates the player's Guardian boundary. The border helps players
/// understand their available play space for the physical tutorials.
/// Use the Guardian API to read boundary data and project it onto the floor."
/// </summary>
public class GuardianFloorBorder : MonoBehaviour
{
    private static GuardianFloorBorder _instance;
    public static GuardianFloorBorder Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<GuardianFloorBorder>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Visual Settings")]
    [SerializeField] private float lineWidth = 0.05f;
    [SerializeField] private float floorHeight = 0.01f; // Slightly above floor
    [SerializeField] private Color borderColor = new Color(0.3f, 0.8f, 1f, 0.8f);
    [SerializeField] private float glowIntensity = 0.5f;
    [SerializeField] private float pulseSpeed = 1f;
    [SerializeField] private float pulseAmount = 0.2f;

    [Header("Border Components")]
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private Material borderMaterial;

    [Header("Fallback Settings")]
    [SerializeField] private float fallbackWidth = 3f; // 3m fallback if no Guardian
    [SerializeField] private float fallbackDepth = 3f;

    [Header("State")]
    [SerializeField] private bool isActive = false;
    [SerializeField] private bool hasGuardianData = false;
    [SerializeField] private int boundaryPointCount = 0;

    // Cached boundary points
    private Vector3[] boundaryPoints;
    private Vector3[] floorProjectedPoints;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        // Initialize fallback boundary immediately for tests
        EnsureInitialized();
    }

    private void Start()
    {
        CreateBorderRenderer();
        RefreshBoundary();
    }

    /// <summary>
    /// Ensures boundary data is initialized. Safe to call multiple times.
    /// </summary>
    public void EnsureInitialized()
    {
        if (floorProjectedPoints == null)
        {
            floorProjectedPoints = CreateFallbackBoundary();
        }
    }

    private void Update()
    {
        if (!isActive) return;

        UpdatePulse();
        CheckForBoundaryChanges();
    }

    private void CreateBorderRenderer()
    {
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        // Configure line renderer
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = true;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 4;

        // Create or assign material
        if (borderMaterial == null)
        {
            borderMaterial = CreateBorderMaterial();
        }
        lineRenderer.material = borderMaterial;

        // Set initial color
        lineRenderer.startColor = borderColor;
        lineRenderer.endColor = borderColor;
    }

    private Material CreateBorderMaterial()
    {
        // Create unlit material with emission for glow effect
        Material mat = new Material(Shader.Find("Unlit/Color"));

        // Try to use a shader with emission if available
        Shader emissiveShader = Shader.Find("Standard");
        if (emissiveShader != null)
        {
            mat = new Material(emissiveShader);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", borderColor * glowIntensity);
        }

        mat.color = borderColor;
        return mat;
    }

    #region Boundary Detection

    /// <summary>
    /// Refreshes the boundary data from the Guardian system.
    /// </summary>
    public void RefreshBoundary()
    {
        // Ensure renderer exists
        if (lineRenderer == null)
        {
            CreateBorderRenderer();
        }

        boundaryPoints = GetGuardianBoundary();

        if (boundaryPoints != null && boundaryPoints.Length >= 3)
        {
            hasGuardianData = true;
            boundaryPointCount = boundaryPoints.Length;

            // Project points onto floor
            floorProjectedPoints = ProjectToFloor(boundaryPoints);
            ApplyBoundaryToRenderer(floorProjectedPoints);

            Debug.Log($"[GuardianFloorBorder] Guardian boundary loaded: {boundaryPointCount} points.");
        }
        else
        {
            hasGuardianData = false;

            // Use fallback rectangle
            floorProjectedPoints = CreateFallbackBoundary();
            ApplyBoundaryToRenderer(floorProjectedPoints);

            Debug.Log("[GuardianFloorBorder] Using fallback boundary (no Guardian data).");
        }

        isActive = true;
        if (lineRenderer != null)
        {
            lineRenderer.enabled = true;
        }
    }

    private Vector3[] GetGuardianBoundary()
    {
        #if UNITY_ANDROID && !UNITY_EDITOR
        // Check if OVRManager boundary is available
        if (OVRManager.boundary != null && OVRManager.boundary.GetConfigured())
        {
            // Get play area geometry
            Vector3[] points = OVRManager.boundary.GetGeometry(OVRBoundary.BoundaryType.PlayArea);

            if (points != null && points.Length >= 3)
            {
                return points;
            }

            // Try outer boundary if play area not available
            points = OVRManager.boundary.GetGeometry(OVRBoundary.BoundaryType.OuterBoundary);
            if (points != null && points.Length >= 3)
            {
                return points;
            }
        }
        #endif

        return null;
    }

    private Vector3[] ProjectToFloor(Vector3[] points)
    {
        Vector3[] projected = new Vector3[points.Length];

        for (int i = 0; i < points.Length; i++)
        {
            projected[i] = new Vector3(points[i].x, floorHeight, points[i].z);
        }

        return projected;
    }

    private Vector3[] CreateFallbackBoundary()
    {
        // Create rectangular boundary centered on origin
        float halfWidth = fallbackWidth / 2f;
        float halfDepth = fallbackDepth / 2f;

        return new Vector3[]
        {
            new Vector3(-halfWidth, floorHeight, -halfDepth),
            new Vector3(halfWidth, floorHeight, -halfDepth),
            new Vector3(halfWidth, floorHeight, halfDepth),
            new Vector3(-halfWidth, floorHeight, halfDepth)
        };
    }

    private void ApplyBoundaryToRenderer(Vector3[] points)
    {
        if (lineRenderer == null || points == null || points.Length < 3)
            return;

        lineRenderer.positionCount = points.Length;
        lineRenderer.SetPositions(points);
    }

    private void CheckForBoundaryChanges()
    {
        // Periodically check if Guardian boundary has changed
        // This is called less frequently to avoid performance issues

        #if UNITY_ANDROID && !UNITY_EDITOR
        if (Time.frameCount % 60 == 0) // Check every 60 frames
        {
            Vector3[] newPoints = GetGuardianBoundary();
            if (newPoints != null && HasBoundaryChanged(newPoints))
            {
                RefreshBoundary();
            }
        }
        #endif
    }

    private bool HasBoundaryChanged(Vector3[] newPoints)
    {
        if (boundaryPoints == null || newPoints == null)
            return true;

        if (boundaryPoints.Length != newPoints.Length)
            return true;

        // Check if any point has moved significantly
        for (int i = 0; i < boundaryPoints.Length; i++)
        {
            if (Vector3.Distance(boundaryPoints[i], newPoints[i]) > 0.1f)
                return true;
        }

        return false;
    }

    #endregion

    #region Visual Effects

    private void UpdatePulse()
    {
        if (borderMaterial == null) return;

        // Subtle pulse effect
        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;

        Color pulsedColor = borderColor * pulse;
        lineRenderer.startColor = pulsedColor;
        lineRenderer.endColor = pulsedColor;

        if (borderMaterial.HasProperty("_EmissionColor"))
        {
            borderMaterial.SetColor("_EmissionColor", borderColor * (glowIntensity * pulse));
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Shows the floor border.
    /// </summary>
    public void Show()
    {
        // Ensure renderer is created
        if (lineRenderer == null)
        {
            CreateBorderRenderer();
        }

        if (!isActive)
        {
            RefreshBoundary();
        }
        else if (lineRenderer != null)
        {
            lineRenderer.enabled = true;
        }
    }

    /// <summary>
    /// Hides the floor border.
    /// </summary>
    public void Hide()
    {
        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }

    /// <summary>
    /// Sets the border color.
    /// </summary>
    public void SetColor(Color color)
    {
        borderColor = color;

        if (lineRenderer != null)
        {
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }

        if (borderMaterial != null)
        {
            borderMaterial.color = color;
            if (borderMaterial.HasProperty("_EmissionColor"))
            {
                borderMaterial.SetColor("_EmissionColor", color * glowIntensity);
            }
        }
    }

    /// <summary>
    /// Gets the boundary dimensions.
    /// Returns Vector2(width, depth) in meters.
    /// </summary>
    public Vector2 GetBoundaryDimensions()
    {
        if (floorProjectedPoints == null || floorProjectedPoints.Length < 3)
        {
            return new Vector2(fallbackWidth, fallbackDepth);
        }

        // Calculate bounding box
        float minX = float.MaxValue, maxX = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;

        foreach (var point in floorProjectedPoints)
        {
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minZ = Mathf.Min(minZ, point.z);
            maxZ = Mathf.Max(maxZ, point.z);
        }

        return new Vector2(maxX - minX, maxZ - minZ);
    }

    /// <summary>
    /// Checks if a world position is within the boundary.
    /// </summary>
    public bool IsPointInBoundary(Vector3 worldPosition)
    {
        EnsureInitialized();

        if (floorProjectedPoints == null || floorProjectedPoints.Length < 3)
            return true; // No boundary = everything is valid

        // Project point to floor
        Vector2 point = new Vector2(worldPosition.x, worldPosition.z);

        // Point-in-polygon test
        return IsPointInPolygon(point, floorProjectedPoints);
    }

    private bool IsPointInPolygon(Vector2 point, Vector3[] polygon)
    {
        int n = polygon.Length;
        bool inside = false;

        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            Vector2 pi = new Vector2(polygon[i].x, polygon[i].z);
            Vector2 pj = new Vector2(polygon[j].x, polygon[j].z);

            if ((pi.y > point.y) != (pj.y > point.y) &&
                point.x < (pj.x - pi.x) * (point.y - pi.y) / (pj.y - pi.y) + pi.x)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>
    /// Gets the boundary points (read-only).
    /// </summary>
    public Vector3[] GetBoundaryPoints()
    {
        return floorProjectedPoints?.Clone() as Vector3[];
    }

    /// <summary>
    /// Whether real Guardian data is available.
    /// </summary>
    public bool HasRealGuardianData => hasGuardianData;

    #endregion
}
