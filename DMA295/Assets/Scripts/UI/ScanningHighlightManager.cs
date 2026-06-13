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

        
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        ClearAllHighlights();
    }

    private void Update()
    {
        if (!isActive) return;

        UpdateGazeDetection();
        UpdateHighlights();

        
    }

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

    private void ActivateHighlight(GameObject obj, ScanHighlightData data, bool showText = true)
    {
        // Clear any existing highlights so only one object is highlighted at a time
        if (highlightedObjects.Count > 0)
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

        // Also brighten the base color for additional visibility
        if (highlight.HighlightMaterial.HasProperty("_BaseColor"))
        {
            Color baseColor = highlight.HighlightMaterial.GetColor("_BaseColor");
            highlight.HighlightMaterial.SetColor("_BaseColor", Color.Lerp(baseColor, highlightColor, 0.5f));
        }
        else if (highlight.HighlightMaterial.HasProperty("_Color"))
        {
            Color baseColor = highlight.HighlightMaterial.GetColor("_Color");
            highlight.HighlightMaterial.SetColor("_Color", Color.Lerp(baseColor, highlightColor, 0.5f));
        }

        renderer.material = highlight.HighlightMaterial;

        Debug.Log($"[ScanningHighlight] Applied highlight to {obj.name}, emission intensity: {maxEmissionIntensity}");

        highlightedObjects[obj] = highlight;
        highlightedCount = highlightedObjects.Count;
        totalScannedCount++;

        // Mark as scanned so it can't be scanned again
        alreadyScannedObjects.Add(obj.GetHashCode());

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

    public void HighlightObject(GameObject obj, bool showText = true)
    {
        var data = obj.GetComponent<ScanHighlightData>();
        if (data != null && !highlightedObjects.ContainsKey(obj))
        {
            ActivateHighlight(obj, data, showText);
        }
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
