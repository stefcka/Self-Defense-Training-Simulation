using UnityEngine;

public class GuardianBoundaryVisualizer : MonoBehaviour
{
    [Header("Visualization Settings")]
    public float lineWidth = 0.05f;
    public float heightOffset = 0.01f;
    public Color boundaryColor = new Color(0f, 1f, 1f, 0.8f);
    public Material lineMaterial;

    [Header("Pulse Animation")]
    public bool enablePulse = true;
    public float pulseSpeed = 2f;
    public float minAlpha = 0.3f;
    public float maxAlpha = 1f;
    public float minWidth = 0.03f;
    public float maxWidth = 0.08f;
    public bool pulseWidth = true;

    private LineRenderer lineRenderer;
    private Vector3[] boundaryPoints;
    private float pulseTimer;

    void Start()
    {
        SetupLineRenderer();
        UpdateBoundary();
    }

    void SetupLineRenderer()
    {
        lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.loop = true;
        lineRenderer.useWorldSpace = true;

        if (lineMaterial != null)
        {
            lineRenderer.material = lineMaterial;
        }
        else
        {
            // Create a simple unlit material - try multiple shaders as fallback
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            if (shader != null)
            {
                lineRenderer.material = new Material(shader);
            }
            else
            {
                Debug.LogWarning("[GuardianBoundaryVisualizer] No suitable shader found, using default material");
                lineRenderer.material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            }
        }

        lineRenderer.startColor = boundaryColor;
        lineRenderer.endColor = boundaryColor;
        lineRenderer.material.color = boundaryColor;
    }

    public void UpdateBoundary()
    {
        if (OVRManager.boundary == null ||
        !OVRManager.boundary.GetConfigured())
        {
            Debug.LogWarning("Guardian boundary is not configured");
            lineRenderer.positionCount = 0;
            return;
        }

        // Get boundary points from PlayArea (OuterBoundary is deprecated in OpenXR)
        boundaryPoints = OVRManager.boundary.GetGeometry(OVRBoundary.BoundaryType.PlayArea);

        if (boundaryPoints == null || boundaryPoints.Length == 0)
        {
            Debug.LogWarning("No boundary points found");
            lineRenderer.positionCount = 0;
            return;
        }

        // Apply height offset to place line on ground
        Vector3[] adjustedPoints = new Vector3[boundaryPoints.Length];
        for (int i = 0; i < boundaryPoints.Length; i++)
        {
            adjustedPoints[i] = new Vector3(
                boundaryPoints[i].x,
                boundaryPoints[i].y + heightOffset,
                boundaryPoints[i].z
            );
        }

        lineRenderer.positionCount = adjustedPoints.Length;
        lineRenderer.SetPositions(adjustedPoints);
    }

    void Update()
    {
        // Pulse animation only - removed keyboard input (incompatible with new Input System)
        if (enablePulse && lineRenderer != null)
        {
            UpdatePulse();
        }
    }

    void UpdatePulse()
    {
        pulseTimer += Time.deltaTime * pulseSpeed;

        // Smooth sine wave oscillation between 0 and 1
        float pulse = (Mathf.Sin(pulseTimer) + 1f) / 2f;

        // Pulse alpha
        float alpha = Mathf.Lerp(minAlpha, maxAlpha, pulse);
        Color pulsedColor = new Color(boundaryColor.r, boundaryColor.g, boundaryColor.b, alpha);

        lineRenderer.startColor = pulsedColor;
        lineRenderer.endColor = pulsedColor;

        if (lineRenderer.material != null)
        {
            lineRenderer.material.color = pulsedColor;
        }

        // Pulse width
        if (pulseWidth)
        {
            float width = Mathf.Lerp(minWidth, maxWidth, pulse);
            lineRenderer.startWidth = width;
            lineRenderer.endWidth = width;
        }
    }
}
