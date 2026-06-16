using UnityEngine;
using System.Collections.Generic;
using System.Data.Common;

/// <summary>
/// Manages scanning highlights during the Scanning phase.
/// Applies emissive glow to objects when player gazes at them.
/// Scan info is displayed via HeadsUpDisplay.ShowScanHighlight().
/// </summary>
public class ScanningHighlightManager : MonoBehaviour
{
    private static ScanningHighlightManager _instance;
    public static ScanningHighlightManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<ScanningHighlightManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    /// <summary>
    /// Number of objects required to scan before advancing from Scanning state.
    /// </summary>
    public const int RequiredScansToAdvance = 4;

    /// <summary>
    /// Total number of unique objects scanned this session (does not decrement).
    /// </summary>
    public int TotalScannedCount => totalScannedCount;

    /// <summary>
    /// Returns true if player has scanned enough objects to advance.
    /// </summary>
    public bool HasScannedEnoughObjects()
    {
        return totalScannedCount >= RequiredScansToAdvance;
    }

    [Header("Gaze Settings")]
    [SerializeField] private float gazeDistance = 20f;
    [SerializeField] private float gazeActivationTime = 0.15f;
    [SerializeField] private float scanCooldownTime = 3f; // Initial cooldown; resets to 0 when highlight fades
    [SerializeField] private LayerMask scanLayerMask = -1;
    [SerializeField] private float gazeRadius = 0.5f; // SphereCast radius for easier targeting

    [Header("Highlight Settings")]
    [SerializeField] private float pulseDuration = 1.4f; // 0.7s up + 0.7s down
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private Color highlightColor = new Color(0.5f, 0.8f, 1f);
    [SerializeField] private float maxEmissionIntensity = 50f; // HDR requires high values for visibility

    [Header("State")]
    [SerializeField] private bool isActive = false;
    [SerializeField] private int highlightedCount = 0;
    [SerializeField] private int totalScannedCount = 0;

    [Header("Debug Visualization")]
    [SerializeField] private bool showDebugVisualization = true;
    [SerializeField] private Color debugRayColor = Color.green;
    [SerializeField] private Color debugColliderColor = Color.cyan;
    [SerializeField] private Color debugScannableColor = Color.yellow;
    [SerializeField] private Color debugHitColor = Color.red;
    private LineRenderer debugLineRenderer;
    private GameObject debugHitSphere;
    private List<LineRenderer> debugColliderWireframes = new List<LineRenderer>();
    private GameObject debugWireframeParent;

    [Header("Text")]
    [SerializeField] private TMPro.TextMeshProUGUI scanCounterText;

    // Currently gazed object
    private GameObject currentGazeTarget = null;
    private float currentGazeTime = 0f;
    private float scanCooldownTimer = 0f; // Countdown until next scan allowed

    // Gaze progress indicator
    private Material gazeProgressMaterial = null;
    private Renderer currentGazeRenderer = null;
    private Color originalEmissionColor;

    // Highlighted objects
    private Dictionary<GameObject, HighlightData> highlightedObjects = new Dictionary<GameObject, HighlightData>();
    private List<GameObject> objectsToRemove = new List<GameObject>();

    // Track objects that have already been scanned (prevents re-scanning)
    private HashSet<int> alreadyScannedObjects = new HashSet<int>();

    // Player reference
    private Transform playerHead;

    private class HighlightData
    {
        public Renderer Renderer;
        public Material OriginalMaterial;
        public Material HighlightMaterial;
        public float Timer;
        public HighlightPhase Phase;
        public Color OriginalEmission;
        public Color OriginalBaseColor;
    }

    private enum HighlightPhase
    {
        PulseUp,
        PulseDown,
        Fading,
        Complete
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning("[ScanningHighlightManager] Duplicate found, destroying this component only");
            Destroy(this);
            return;
        }
        _instance = this;
    }

    private void Start()
    {
        FindPlayerHead();

        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);

        Debug.Log($"[ScanningHighlight] Started - playerHead: {(playerHead != null ? playerHead.name : "NULL")}");

        SetupDebugVisualization();
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        ClearAllHighlights();
        CleanupDebugVisualization();
    }

    private void Update()
    {
        // Always update highlights if any exist (orb scan highlights before Scanning state)
        if (highlightedObjects.Count > 0)
        {
            UpdateHighlights();
        }

        if (!isActive) return;

        UpdateGazeDetection();
        UpdateDebugVisualization();
    }

    #region Debug Visualization

    private void SetupDebugVisualization()
    {
        if (!showDebugVisualization) return;

        // Create LineRenderer for gaze ray
        var lineObj = new GameObject("DebugGazeRay");
        lineObj.transform.SetParent(transform);
        debugLineRenderer = lineObj.AddComponent<LineRenderer>();
        debugLineRenderer.positionCount = 2;
        debugLineRenderer.startWidth = 0.02f;
        debugLineRenderer.endWidth = 0.02f;
        debugLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        debugLineRenderer.startColor = debugRayColor;
        debugLineRenderer.endColor = debugRayColor;
        debugLineRenderer.enabled = false;

        // Create hit point indicator sphere
        debugHitSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        debugHitSphere.name = "DebugHitPoint";
        debugHitSphere.transform.SetParent(transform);
        debugHitSphere.transform.localScale = Vector3.one * 0.1f;
        Destroy(debugHitSphere.GetComponent<Collider>()); // Remove collider so it doesn't interfere
        var sphereRenderer = debugHitSphere.GetComponent<Renderer>();
        sphereRenderer.material = new Material(Shader.Find("Sprites/Default"));
        sphereRenderer.material.color = debugHitColor;
        debugHitSphere.SetActive(false);

        // Create parent for wireframe objects
        debugWireframeParent = new GameObject("DebugColliderWireframes");
        debugWireframeParent.transform.SetParent(transform);

        // Create wireframes for all colliders on the scan layer
        CreateColliderWireframes();

        Debug.Log("[ScanningHighlight] Debug visualization enabled");
    }

    private void CreateColliderWireframes()
    {
        // Clear existing wireframes
        foreach (var lr in debugColliderWireframes)
        {
            if (lr != null) Destroy(lr.gameObject);
        }
        debugColliderWireframes.Clear();

        // Find all colliders in the scene
        var allColliders = FindObjectsByType<Collider>(FindObjectsInactive.Exclude);

        foreach (var collider in allColliders)
        {
            // Skip triggers and colliders not on our scan layer
            if (collider.isTrigger) continue;
            if (scanLayerMask != -1 && ((1 << collider.gameObject.layer) & scanLayerMask) == 0) continue;

            // Determine color based on whether it's scannable
            bool isScannable = collider.GetComponent<ScanHighlightData>() != null ||
                               collider.GetComponentInParent<ScanHighlightData>() != null;
            Color wireColor = isScannable ? debugScannableColor : debugColliderColor;

            // Create wireframe LineRenderer
            var wireframe = CreateWireframeForCollider(collider, wireColor);
            if (wireframe != null)
            {
                debugColliderWireframes.Add(wireframe);
            }
        }

        Debug.Log($"[ScanningHighlight] Created {debugColliderWireframes.Count} collider wireframes");
    }

    private LineRenderer CreateWireframeForCollider(Collider collider, Color color)
    {
        var wireObj = new GameObject($"Wireframe_{collider.gameObject.name}");
        wireObj.transform.SetParent(debugWireframeParent.transform);

        var lr = wireObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.startWidth = 0.01f;
        lr.endWidth = 0.01f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = color;
        lr.endColor = color;
        lr.loop = false;

        // Get wireframe points based on collider type
        Vector3[] points = GetWireframePoints(collider);
        if (points == null || points.Length == 0) return null;

        lr.positionCount = points.Length;
        lr.SetPositions(points);

        return lr;
    }

    private Vector3[] GetWireframePoints(Collider collider)
    {
        Bounds bounds = collider.bounds;
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        // Create wireframe box with 16 points (drawing all 12 edges)
        // We trace a path that covers all edges
        return new Vector3[]
        {
            // Bottom face
            new Vector3(min.x, min.y, min.z),
            new Vector3(max.x, min.y, min.z),
            new Vector3(max.x, min.y, max.z),
            new Vector3(min.x, min.y, max.z),
            new Vector3(min.x, min.y, min.z),
            // Up to top
            new Vector3(min.x, max.y, min.z),
            // Top face
            new Vector3(max.x, max.y, min.z),
            new Vector3(max.x, max.y, max.z),
            new Vector3(min.x, max.y, max.z),
            new Vector3(min.x, max.y, min.z),
            // Remaining vertical edges
            new Vector3(max.x, max.y, min.z),
            new Vector3(max.x, min.y, min.z),
            new Vector3(max.x, min.y, max.z),
            new Vector3(max.x, max.y, max.z),
            new Vector3(min.x, max.y, max.z),
            new Vector3(min.x, min.y, max.z),
        };
    }

    private void CleanupDebugVisualization()
    {
        if (debugLineRenderer != null)
            Destroy(debugLineRenderer.gameObject);
        if (debugHitSphere != null)
            Destroy(debugHitSphere);
        foreach (var lr in debugColliderWireframes)
        {
            if (lr != null) Destroy(lr.gameObject);
        }
        debugColliderWireframes.Clear();
        if (debugWireframeParent != null)
            Destroy(debugWireframeParent);
    }

    private void UpdateDebugVisualization()
    {
        if (!showDebugVisualization || playerHead == null) return;

        // Update gaze ray line
        if (debugLineRenderer != null)
        {
            debugLineRenderer.enabled = true;
            Vector3 start = playerHead.position;
            Vector3 end = playerHead.position + playerHead.forward * gazeDistance;

            // Do a raycast to find actual hit point
            if (Physics.SphereCast(new Ray(start, playerHead.forward), gazeRadius, out RaycastHit hit, gazeDistance, scanLayerMask))
            {
                end = hit.point;

                // Update hit sphere
                if (debugHitSphere != null)
                {
                    debugHitSphere.SetActive(true);
                    debugHitSphere.transform.position = hit.point;

                    // Color based on whether it's a scannable object
                    var scanData = hit.collider.GetComponent<ScanHighlightData>() ??
                                   hit.collider.GetComponentInParent<ScanHighlightData>();
                    var renderer = debugHitSphere.GetComponent<Renderer>();
                    if (scanData != null)
                        renderer.material.color = Color.yellow; // Scannable
                    else
                        renderer.material.color = debugHitColor; // Not scannable
                }
            }
            else
            {
                if (debugHitSphere != null)
                    debugHitSphere.SetActive(false);
            }

            debugLineRenderer.SetPosition(0, start);
            debugLineRenderer.SetPosition(1, end);
        }
    }

    private void OnDrawGizmos()
    {
        if (!showDebugVisualization || !Application.isPlaying) return;

        // Draw collider bounds for all scannable objects
        var scannableObjects = FindObjectsByType<ScanHighlightData>(FindObjectsInactive.Exclude);
        Gizmos.color = debugColliderColor;

        foreach (var scanData in scannableObjects)
        {
            var collider = scanData.GetComponent<Collider>() ?? scanData.GetComponentInChildren<Collider>();
            if (collider != null)
            {
                Gizmos.DrawWireCube(collider.bounds.center, collider.bounds.size);
            }
        }
    }

    #endregion

    private void FindPlayerHead()
    {
        if (playerHead != null) return;

        playerHead = HandTrackingState.Instance?.HeadTransform;

        if (playerHead == null)
        {
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null)
            {
                playerHead = cameraRig.centerEyeAnchor;
            }
        }

        if (playerHead == null)
        {
            var centerEye = GameObject.Find("CenterEyeAnchor");
            if (centerEye != null)
            {
                playerHead = centerEye.transform;
            }
        }

        if (playerHead == null)
        {
            playerHead = Camera.main?.transform;
        }
    }

    #region Gaze Detection

    private void UpdateGazeDetection()
    {
        if (playerHead == null)
        {
            FindPlayerHead();
            if (playerHead == null) return;
        }

        // Update cooldown timer (use unscaledDeltaTime so scanning works when paused)
        if (scanCooldownTimer > 0f)
        {
            scanCooldownTimer -= Time.unscaledDeltaTime;
        }

        Ray gazeRay = new Ray(playerHead.position, playerHead.forward);

        // Draw debug ray in scene view (green = active scanning)
        Debug.DrawRay(playerHead.position, playerHead.forward * gazeDistance, Color.green);

        // Use SphereCast for wider detection area - much easier to target in VR
        if (Physics.SphereCast(gazeRay, gazeRadius, out RaycastHit hit, gazeDistance, scanLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;

            var highlightData = hitObject.GetComponent<ScanHighlightData>();
            if (highlightData == null)
            {
                highlightData = hitObject.GetComponentInParent<ScanHighlightData>();
                if (highlightData != null)
                {
                    hitObject = highlightData.gameObject;
                }
            }

            // Check if object has already been scanned or is currently highlighted
            if (highlightData != null && !highlightedObjects.ContainsKey(hitObject) && !alreadyScannedObjects.Contains(hitObject.GetHashCode()))
            {
                if (currentGazeTarget == hitObject)
                {
                    currentGazeTime += Time.unscaledDeltaTime;

                    // Show gaze progress indicator
                    UpdateGazeProgressIndicator(hitObject, currentGazeTime / gazeActivationTime);

                    if (currentGazeTime >= gazeActivationTime)
                    {
                        ClearGazeProgressIndicator();
                        ActivateHighlight(hitObject, highlightData);
                        currentGazeTarget = null;
                        currentGazeTime = 0f;
                        scanCooldownTimer = scanCooldownTime;
                    }
                }
                else
                {
                    ClearGazeProgressIndicator();
                    currentGazeTarget = hitObject;
                    currentGazeTime = 0f;
                    SetupGazeProgressIndicator(hitObject);
                }
            }
            else
            {
                // Looking at already-scanned object or non-scannable - reset gaze state
                ClearGazeProgressIndicator();
                currentGazeTarget = null;
                currentGazeTime = 0f;
            }
        }
        else
        {
            if (currentGazeTarget != null)
            {
                ClearGazeProgressIndicator();
            }
            currentGazeTarget = null;
            currentGazeTime = 0f;
        }
    }

    private void SetupGazeProgressIndicator(GameObject obj)
    {
        currentGazeRenderer = obj.GetComponent<Renderer>() ?? obj.GetComponentInChildren<Renderer>();
        if (currentGazeRenderer == null) return;

        // Store original emission
        if (currentGazeRenderer.material.HasProperty("_EmissionColor"))
        {
            originalEmissionColor = currentGazeRenderer.material.GetColor("_EmissionColor");
        }
        else
        {
            originalEmissionColor = Color.black;
        }

        // Create a copy of the material for the gaze indicator
        gazeProgressMaterial = new Material(currentGazeRenderer.material);
        gazeProgressMaterial.EnableKeyword("_EMISSION");
        currentGazeRenderer.material = gazeProgressMaterial;
    }

    private void UpdateGazeProgressIndicator(GameObject obj, float progress)
    {
        if (gazeProgressMaterial == null || currentGazeRenderer == null) return;

        // Pulse intensity based on progress (0 to 1)
        float intensity = Mathf.Lerp(0.5f, 2f, progress);
        Color progressColor = Color.Lerp(Color.yellow, highlightColor, progress) * intensity;

        gazeProgressMaterial.SetColor("_EmissionColor", progressColor);
        if (gazeProgressMaterial.HasProperty("_EmissiveColor"))
        {
            gazeProgressMaterial.SetColor("_EmissiveColor", progressColor);
        }
    }

    private void ClearGazeProgressIndicator()
    {
        if (currentGazeRenderer != null && gazeProgressMaterial != null)
        {
            // Restore original material emission
            currentGazeRenderer.material.SetColor("_EmissionColor", originalEmissionColor);
            if (currentGazeRenderer.material.HasProperty("_EmissiveColor"))
            {
                currentGazeRenderer.material.SetColor("_EmissiveColor", originalEmissionColor);
            }
        }

        if (gazeProgressMaterial != null)
        {
            Destroy(gazeProgressMaterial);
            gazeProgressMaterial = null;
        }
        currentGazeRenderer = null;
    }

    #endregion

    #region Highlight Management

    private void ActivateHighlight(GameObject obj, ScanHighlightData data, bool showText = true, bool clearExisting = true, bool markAsScanned = true)
    {
        // Clear any existing highlights so only one object is highlighted at a time (unless allowing multiple)
        if (clearExisting && highlightedObjects.Count > 0)
        {
            ClearAllHighlights();
        }

        var renderer = obj.GetComponent<Renderer>();
        if (renderer == null)
        {
            renderer = obj.GetComponentInChildren<Renderer>();
        }

        if (renderer == null)
        {
            Debug.LogWarning($"[ScanningHighlight] No renderer found on {obj.name}");
            return;
        }

        Debug.Log($"[ScanningHighlight] Found renderer on {obj.name}, shader: {renderer.material.shader.name}");

        var highlight = new HighlightData
        {
            Renderer = renderer,
            OriginalMaterial = renderer.material,
            Timer = 0f,
            Phase = HighlightPhase.PulseUp
        };

        // Check for emission property (works for both Built-in and URP)
        if (highlight.OriginalMaterial.HasProperty("_EmissionColor"))
        {
            highlight.OriginalEmission = highlight.OriginalMaterial.GetColor("_EmissionColor");
        }
        else
        {
            highlight.OriginalEmission = Color.black;
        }

        // Create highlight material
        highlight.HighlightMaterial = new Material(highlight.OriginalMaterial);

        // Enable emission for both Built-in and URP
        highlight.HighlightMaterial.EnableKeyword("_EMISSION");
        highlight.HighlightMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        // Set initial emission color (bright for visibility in HDR)
        Color initialEmission = highlightColor * maxEmissionIntensity;

        // Standard/Built-in emission
        highlight.HighlightMaterial.SetColor("_EmissionColor", initialEmission);

        // URP Lit shader properties
        if (highlight.HighlightMaterial.HasProperty("_EmissiveColor"))
        {
            highlight.HighlightMaterial.SetColor("_EmissiveColor", initialEmission);
        }

        // Some URP shaders need emission enabled via float property
        if (highlight.HighlightMaterial.HasProperty("_EmissionEnabled"))
        {
            highlight.HighlightMaterial.SetFloat("_EmissionEnabled", 1f);
        }

        // URP Lit shader requires _EMISSION keyword to be enabled
        highlight.HighlightMaterial.EnableKeyword("_EMISSION");

        // Also enable global illumination flags for emission
        highlight.HighlightMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        // Dramatically change base color for visibility (emission may not work in VR)
        Color brightHighlight = highlightColor * 2f; // Bright cyan
        if (highlight.HighlightMaterial.HasProperty("_BaseColor"))
        {
            highlight.OriginalBaseColor = highlight.HighlightMaterial.GetColor("_BaseColor");
            highlight.HighlightMaterial.SetColor("_BaseColor", brightHighlight);
        }
        else if (highlight.HighlightMaterial.HasProperty("_Color"))
        {
            highlight.OriginalBaseColor = highlight.HighlightMaterial.GetColor("_Color");
            highlight.HighlightMaterial.SetColor("_Color", brightHighlight);
        }

        renderer.material = highlight.HighlightMaterial;

        // Log material properties for debugging
        bool hasEmission = highlight.HighlightMaterial.HasProperty("_EmissionColor");
        bool hasEmissive = highlight.HighlightMaterial.HasProperty("_EmissiveColor");
        bool hasEmissionEnabled = highlight.HighlightMaterial.HasProperty("_EmissionEnabled");
        Debug.Log($"[ScanningHighlight] Applied highlight to {obj.name}, shader: {highlight.HighlightMaterial.shader.name}, " +
                  $"emission: {maxEmissionIntensity}, hasEmission: {hasEmission}, hasEmissive: {hasEmissive}, hasEnabled: {hasEmissionEnabled}");

        highlightedObjects[obj] = highlight;
        highlightedCount = highlightedObjects.Count;

        // Only increment count and mark as scanned for player gaze scans (not orb scans)
        if (markAsScanned)
        {
            totalScannedCount++;
            alreadyScannedObjects.Add(obj.GetHashCode());
        }

        EventBus.Publish(new ScanningHighlightEvent
        {
            ObjectName = obj.name,
            Label = data.Label,
            TacticalRelevance = data.TacticalRelevance
        });

        // Only show text if requested (player gaze scan shows text, orb scan does not)
        if (showText)
        {
            // Update the progression text
            if (scanCounterText != null)
            {
                string displayText = $"Scanned: {totalScannedCount}/{RequiredScansToAdvance}\nObject: {data.Label}";
                if (!string.IsNullOrEmpty(data.TacticalRelevance))
                {
                    displayText += $"\n{data.TacticalRelevance}";
                }
                scanCounterText.text = displayText;
            }

            // Update HeadsUpDisplay with scan highlight info
            if (HeadsUpDisplay.Instance != null)
            {
                HeadsUpDisplay.Instance.ShowScanHighlight(data.Label, data.TacticalRelevance);
            }
        }

        // Register scan with ScanningPhaseController for progress tracking
        if (ScanningPhaseController.Instance != null)
        {
            ScanningPhaseController.Instance.RegisterScannedObject(data);
        }

        Debug.Log($"[ScanningHighlight] Scanned: {data.Label} ({totalScannedCount}/{RequiredScansToAdvance})");
    }

    private void UpdateHighlights()
    {
        objectsToRemove.Clear();

        foreach (var kvp in highlightedObjects)
        {
            var highlight = kvp.Value;
            highlight.Timer += Time.unscaledDeltaTime;

            float emission = 0f;

            switch (highlight.Phase)
            {
                case HighlightPhase.PulseUp:
                    emission = Mathf.Lerp(0, maxEmissionIntensity, highlight.Timer / (pulseDuration * 0.5f));
                    if (highlight.Timer >= pulseDuration * 0.5f)
                    {
                        highlight.Timer = 0f;
                        highlight.Phase = HighlightPhase.PulseDown;
                    }
                    break;

                case HighlightPhase.PulseDown:
                    emission = Mathf.Lerp(maxEmissionIntensity, maxEmissionIntensity * 0.3f, highlight.Timer / (pulseDuration * 0.5f));
                    if (highlight.Timer >= pulseDuration * 0.5f)
                    {
                        highlight.Timer = 0f;
                        highlight.Phase = HighlightPhase.Fading;
                    }
                    break;

                case HighlightPhase.Fading:
                    emission = Mathf.Lerp(maxEmissionIntensity * 0.3f, 0f, highlight.Timer / fadeDuration);

                    if (highlight.Timer >= fadeDuration)
                    {
                        highlight.Phase = HighlightPhase.Complete;
                        objectsToRemove.Add(kvp.Key);
                        scanCooldownTimer = 0f;
                    }
                    break;
            }

            if (highlight.HighlightMaterial != null)
            {
                Color emissionColor = highlightColor * emission;
                highlight.HighlightMaterial.SetColor("_EmissionColor", emissionColor);

                // URP uses _EmissiveColor in some shaders
                if (highlight.HighlightMaterial.HasProperty("_EmissiveColor"))
                {
                    highlight.HighlightMaterial.SetColor("_EmissiveColor", emissionColor);
                }

                // Also pulse base color for VR visibility (emission may not work)
                float colorIntensity = Mathf.Clamp01(emission / maxEmissionIntensity);
                Color pulsedColor = Color.Lerp(highlight.OriginalBaseColor, highlightColor * 2f, colorIntensity);
                if (highlight.HighlightMaterial.HasProperty("_BaseColor"))
                {
                    highlight.HighlightMaterial.SetColor("_BaseColor", pulsedColor);
                }
                else if (highlight.HighlightMaterial.HasProperty("_Color"))
                {
                    highlight.HighlightMaterial.SetColor("_Color", pulsedColor);
                }
            }
        }

        foreach (var obj in objectsToRemove)
        {
            RemoveHighlight(obj);
        }

        highlightedCount = highlightedObjects.Count;
    }

    private void RemoveHighlight(GameObject obj)
    {
        if (!highlightedObjects.TryGetValue(obj, out var highlight))
            return;

        if (highlight.Renderer != null && highlight.OriginalMaterial != null)
        {
            highlight.Renderer.material = highlight.OriginalMaterial;
        }

        if (highlight.HighlightMaterial != null)
        {
            Destroy(highlight.HighlightMaterial);
        }

        highlightedObjects.Remove(obj);
    }

    #endregion

    #region Public Methods

    public void Activate()
    {
        isActive = true;
        totalScannedCount = 0;
        alreadyScannedObjects.Clear();
        scanCooldownTimer = 0f;

        // Find player head if not set
        FindPlayerHead();
        scanCounterText.text = "Scan Objects";

        // Count scannable objects with colliders and log which are missing
        var scannableObjects = FindObjectsByType<ScanHighlightData>(FindObjectsInactive.Exclude);
        int withColliders = 0;
        var missingColliders = new System.Collections.Generic.List<string>();
        foreach (var obj in scannableObjects)
        {
            if (obj.GetComponent<Collider>() != null || obj.GetComponentInChildren<Collider>() != null)
                withColliders++;
            else
                missingColliders.Add($"{obj.name} ({obj.Label})");
        }

        Debug.Log($"[ScanningHighlight] Activated. PlayerHead: {(playerHead != null ? playerHead.name : "NULL")}, HUD: {(HeadsUpDisplay.Instance != null ? "OK" : "NULL")}");
        Debug.Log($"[ScanningHighlight] Found {scannableObjects.Length} scannable objects, {withColliders} have colliders.");
        if (missingColliders.Count > 0)
        {
            Debug.LogWarning($"[ScanningHighlight] Objects MISSING colliders ({missingColliders.Count}): {string.Join(", ", missingColliders)}");
        }
    }

    public void Deactivate()
    {
        isActive = false;
        ClearGazeProgressIndicator();
        ClearAllHighlights();
        Debug.Log("[ScanningHighlight] Deactivated.");
    }

    public void ClearAllHighlights()
    {
        var objects = new List<GameObject>(highlightedObjects.Keys);
        foreach (var obj in objects)
        {
            RemoveHighlight(obj);
        }
        highlightedObjects.Clear();
        highlightedCount = 0;
    }

    public void HighlightObject(GameObject obj, bool showText = true, bool allowMultiple = false)
    {
        if (obj == null)
        {
            Debug.LogWarning("[ScanningHighlight] HighlightObject called with null object");
            return;
        }

        var data = obj.GetComponent<ScanHighlightData>();
        if (data == null)
        {
            Debug.LogWarning($"[ScanningHighlight] No ScanHighlightData on {obj.name} (instance ID: {obj.GetHashCode()})");
            return;
        }

        // If already highlighted and allowMultiple, keep existing highlight (don't reset animation)
        if (highlightedObjects.ContainsKey(obj))
        {
            if (allowMultiple)
            {
                // Already highlighted, just keep it going
                return;
            }
            RemoveHighlight(obj);
        }
        ActivateHighlight(obj, data, showText, clearExisting: !allowMultiple, markAsScanned: !allowMultiple);
    }

    public void MarkAsScanned(GameObject obj)
    {
        if (obj != null && highlightedObjects.ContainsKey(obj))
        {
            RemoveHighlight(obj);
        }
    }

    public void MarkAsScanned(ScanHighlightData data)
    {
        if (data != null)
        {
            MarkAsScanned(data.gameObject);
        }
    }

    #endregion

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        Debug.Log($"[ScanningHighlight] ScenarioStateChanged: {e.PreviousState} -> {e.NewState}");

        if (e.NewState == ScenarioState.Scanning)
        {
            Activate();
        }
        else if (e.PreviousState == ScenarioState.Scanning)
        {
            Deactivate();
        }
    }

    #endregion
}

public struct ScanningHighlightEvent
{
    public string ObjectName;
    public string Label;
    public string TacticalRelevance;
}
