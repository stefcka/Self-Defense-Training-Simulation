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
    [SerializeField] private bool waitingForInstruction = false; // Wait for player to dismiss instruction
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
        public Renderer[] Renderers;
        public Material[] OriginalMaterials;
        public Material[] HighlightMaterials;
        public float Timer;
        public HighlightPhase Phase;
        public Color[] OriginalEmissions;
        public Color[] OriginalBaseColors;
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

    // Track current pause to block highlights during certain pauses
    private string currentPauseId = null;

    private void Start()
    {
        FindPlayerHead();

        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<InstructionalPauseStartedEvent>(OnInstructionalPauseStarted);
        EventBus.Subscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);

        Debug.Log($"[ScanningHighlight] Started - playerHead: {(playerHead != null ? playerHead.name : "NULL")}");

        SetupDebugVisualization();
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<InstructionalPauseStartedEvent>(OnInstructionalPauseStarted);
        EventBus.Unsubscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);
        ClearAllHighlights();
        CleanupDebugVisualization();
    }

    private void OnInstructionalPauseStarted(InstructionalPauseStartedEvent e)
    {
        currentPauseId = e.PauseId;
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
                        renderer.material.color = Color.teal; // Scannable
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
            Debug.Log($"[ScanningHighlight] Raycast HIT collider: {hitObject.name} at {hit.point}");

            var highlightData = hitObject.GetComponent<ScanHighlightData>();
            if (highlightData == null)
            {
                highlightData = hitObject.GetComponentInParent<ScanHighlightData>();
                if (highlightData != null)
                {
                    hitObject = highlightData.gameObject;
                }
            }

            // Check if object is currently highlighted (allow re-scanning previously scanned objects)
            if (highlightData == null)
            {
                // No ScanHighlightData found - not scannable
                ClearGazeProgressIndicator();
                currentGazeTarget = null;
                currentGazeTime = 0f;
            }
            else if (highlightedObjects.ContainsKey(hitObject))
            {
                // Already highlighted - skip
                ClearGazeProgressIndicator();
                currentGazeTarget = null;
                currentGazeTime = 0f;
            }
            else
            {
                // Valid scannable object - accumulate gaze time
                if (currentGazeTarget == hitObject)
                {
                    currentGazeTime += Time.unscaledDeltaTime;

                    // Show gaze progress indicator
                    UpdateGazeProgressIndicator(hitObject, currentGazeTime / gazeActivationTime);

                    if (currentGazeTime >= gazeActivationTime)
                    {
                        Debug.Log($"[ScanningHighlight] Gaze complete on {hitObject.name} - activating highlight");
                        ClearGazeProgressIndicator();
                        ActivateHighlight(hitObject, highlightData);
                        currentGazeTarget = null;
                        currentGazeTime = 0f;
                        scanCooldownTimer = scanCooldownTime;
                    }
                }
                else
                {
                    Debug.Log($"[ScanningHighlight] New gaze target: {hitObject.name} (Label: {highlightData.Label})");
                    ClearGazeProgressIndicator();
                    currentGazeTarget = hitObject;
                    currentGazeTime = 0f;
                    SetupGazeProgressIndicator(hitObject);
                }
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
        // Block highlights entirely during arrival_intro pause
        if (currentPauseId == "arrival_intro")
        {
            Debug.Log($"[ScanningHighlight] Blocking highlight during arrival_intro pause: {obj.name}");
            return;
        }

        // During Arrival phase, don't show text (orb scan preview only)
        if (ScenarioStateMachine.Instance != null && ScenarioStateMachine.Instance.CurrentState == ScenarioState.Arrival)
        {
            showText = false;
        }

        Debug.Log($"[ScanningHighlight] HIGHLIGHT ACTIVATED: {obj.name} (Label: {data.Label})");

        // Clear any existing highlights so only one object is highlighted at a time (unless allowing multiple)
        if (clearExisting && highlightedObjects.Count > 0)
        {
            ClearAllHighlights();
        }

        // Find all renderers on the object and its children
        var renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Debug.LogWarning($"[ScanningHighlight] No renderer found on {obj.name}");
            return;
        }

        Debug.Log($"[ScanningHighlight] Found {renderers.Length} renderer(s) on {obj.name}");

        // Create highlight data with arrays for all renderers
        var highlight = new HighlightData
        {
            Renderers = renderers,
            OriginalMaterials = new Material[renderers.Length],
            HighlightMaterials = new Material[renderers.Length],
            OriginalEmissions = new Color[renderers.Length],
            OriginalBaseColors = new Color[renderers.Length],
            Timer = 0f,
            Phase = HighlightPhase.PulseUp
        };

        Color initialEmission = highlightColor * maxEmissionIntensity;
        Color brightHighlight = new Color(0f, 1f, 1f, 1f); // Bright cyan, fully saturated

        // Process each renderer
        for (int i = 0; i < renderers.Length; i++)
        {
            var renderer = renderers[i];
            Debug.Log($"[ScanningHighlight]   Renderer[{i}]: {renderer.name}, material: {renderer.material.name}, shader: {renderer.material.shader.name}");

            // Store original material
            highlight.OriginalMaterials[i] = renderer.material;

            // Get original emission
            if (renderer.material.HasProperty("_EmissionColor"))
            {
                highlight.OriginalEmissions[i] = renderer.material.GetColor("_EmissionColor");
            }
            else
            {
                highlight.OriginalEmissions[i] = Color.black;
            }

            // Create highlight material copy
            var highlightMat = new Material(renderer.material);
            highlight.HighlightMaterials[i] = highlightMat;

            // Enable emission
            highlightMat.EnableKeyword("_EMISSION");
            highlightMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            highlightMat.SetColor("_EmissionColor", initialEmission);

            // URP properties
            if (highlightMat.HasProperty("_EmissiveColor"))
                highlightMat.SetColor("_EmissiveColor", initialEmission);
            if (highlightMat.HasProperty("_EmissionEnabled"))
                highlightMat.SetFloat("_EmissionEnabled", 1f);
            if (highlightMat.HasProperty("_UseEmission"))
                highlightMat.SetFloat("_UseEmission", 1f);

            // Set bright base color for visibility
            if (highlightMat.HasProperty("_BaseColor"))
            {
                highlight.OriginalBaseColors[i] = highlightMat.GetColor("_BaseColor");
                highlightMat.SetColor("_BaseColor", brightHighlight);
                Debug.Log($"[ScanningHighlight]   [{i}] Set _BaseColor from {highlight.OriginalBaseColors[i]} to {brightHighlight}");
            }
            else if (highlightMat.HasProperty("_Color"))
            {
                highlight.OriginalBaseColors[i] = highlightMat.GetColor("_Color");
                highlightMat.SetColor("_Color", brightHighlight);
                Debug.Log($"[ScanningHighlight]   [{i}] Set _Color from {highlight.OriginalBaseColors[i]} to {brightHighlight}");
            }

            // Apply highlight material
            renderer.material = highlightMat;
        }

        Debug.Log($"[ScanningHighlight] Applied highlight to {obj.name} - {renderers.Length} renderer(s) modified");

        highlightedObjects[obj] = highlight;
        highlightedCount = highlightedObjects.Count;

        // Only increment count for unique objects (allow re-highlighting but don't re-count)
        if (markAsScanned && !alreadyScannedObjects.Contains(obj.GetHashCode()))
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
                        Debug.Log($"[ScanningHighlight] {kvp.Key.name} phase: PulseUp -> PulseDown");
                    }
                    break;

                case HighlightPhase.PulseDown:
                    emission = Mathf.Lerp(maxEmissionIntensity, maxEmissionIntensity * 0.3f, highlight.Timer / (pulseDuration * 0.5f));
                    if (highlight.Timer >= pulseDuration * 0.5f)
                    {
                        highlight.Timer = 0f;
                        highlight.Phase = HighlightPhase.Fading;
                        Debug.Log($"[ScanningHighlight] {kvp.Key.name} phase: PulseDown -> Fading");
                    }
                    break;

                case HighlightPhase.Fading:
                    emission = Mathf.Lerp(maxEmissionIntensity * 0.3f, 0f, highlight.Timer / fadeDuration);

                    if (highlight.Timer >= fadeDuration)
                    {
                        highlight.Phase = HighlightPhase.Complete;
                        Debug.Log($"[ScanningHighlight] {kvp.Key.name} phase: Fading -> Complete");
                        objectsToRemove.Add(kvp.Key);
                        scanCooldownTimer = 0f;
                    }
                    break;
            }

            // Update all renderers
            if (highlight.HighlightMaterials != null)
            {
                Color emissionColor = highlightColor * emission;
                float colorIntensity = Mathf.Clamp01(emission / maxEmissionIntensity);
                Color brightCyan = new Color(0f, 1f, 1f, 1f);

                for (int i = 0; i < highlight.HighlightMaterials.Length; i++)
                {
                    var mat = highlight.HighlightMaterials[i];
                    if (mat == null) continue;

                    mat.SetColor("_EmissionColor", emissionColor);

                    // URP uses _EmissiveColor in some shaders
                    if (mat.HasProperty("_EmissiveColor"))
                    {
                        mat.SetColor("_EmissiveColor", emissionColor);
                    }

                    // Also pulse base color for VR visibility (emission may not work on Quest)
                    Color pulsedColor = brightCyan;
                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", pulsedColor);
                    }
                    else if (mat.HasProperty("_Color"))
                    {
                        mat.SetColor("_Color", pulsedColor);
                    }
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

        Debug.Log($"[ScanningHighlight] HIGHLIGHT REMOVED: {obj.name}");

        // Restore original materials for all renderers
        if (highlight.Renderers != null && highlight.OriginalMaterials != null)
        {
            for (int i = 0; i < highlight.Renderers.Length; i++)
            {
                if (highlight.Renderers[i] != null && highlight.OriginalMaterials[i] != null)
                {
                    highlight.Renderers[i].material = highlight.OriginalMaterials[i];
                }
            }
        }

        // Destroy highlight materials
        if (highlight.HighlightMaterials != null)
        {
            for (int i = 0; i < highlight.HighlightMaterials.Length; i++)
            {
                if (highlight.HighlightMaterials[i] != null)
                {
                    Destroy(highlight.HighlightMaterials[i]);
                }
            }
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
            // Don't activate immediately - wait for player to dismiss instruction
            waitingForInstruction = true;
            Debug.Log("[ScanningHighlight] Waiting for player to dismiss instruction...");
        }
        else if (e.PreviousState == ScenarioState.Scanning)
        {
            Deactivate();
        }
    }

    private void OnInstructionalPauseEnded(InstructionalPauseEndedEvent e)
    {
        currentPauseId = null;

        // If we're waiting for instruction in Scanning state, now activate
        if (waitingForInstruction && ScenarioStateMachine.Instance != null &&
            ScenarioStateMachine.Instance.CurrentState == ScenarioState.Scanning)
        {
            Debug.Log("[ScanningHighlight] Instruction dismissed - activating scanning");
            waitingForInstruction = false;
            Activate();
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
