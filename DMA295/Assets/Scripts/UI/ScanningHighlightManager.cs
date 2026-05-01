using UnityEngine;
using System.Collections.Generic;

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
    [SerializeField] private float gazeActivationTime = 0.02f;
    [SerializeField] private float scanCooldownTime = 3f; // Initial cooldown; resets to 0 when highlight fades
    [SerializeField] private LayerMask scanLayerMask = -1;

    [Header("Highlight Settings")]
    [SerializeField] private float pulseDuration = 2f;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private Color highlightColor = new Color(0.5f, 0.8f, 1f);
    [SerializeField] private float maxEmissionIntensity = 5f; // Increased for better visibility

    [Header("State")]
    [SerializeField] private bool isActive = false;
    [SerializeField] private int highlightedCount = 0;
    [SerializeField] private int totalScannedCount = 0;

    // Currently gazed object
    private GameObject currentGazeTarget = null;
    private float currentGazeTime = 0f;
    private float scanCooldownTimer = 0f; // Countdown until next scan allowed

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
            Destroy(gameObject);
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

    private float _lastGazeLogTime = 0f;

    private void UpdateGazeDetection()
    {
        if (playerHead == null)
        {
            FindPlayerHead();
            if (playerHead == null) return;
        }

        // Update cooldown timer - prevents rapid scanning
        if (scanCooldownTimer > 0f)
        {
            scanCooldownTimer -= Time.deltaTime;
            // Don't process new scans during cooldown - let highlight complete
            return;
        }

        Ray gazeRay = new Ray(playerHead.position, playerHead.forward);

        // Draw debug ray in scene view (green = active scanning)
        Debug.DrawRay(playerHead.position, playerHead.forward * gazeDistance, Color.green);

        // Periodic diagnostic logging (every 2 seconds)
        if (Time.time - _lastGazeLogTime > 2f)
        {
            _lastGazeLogTime = Time.time;
            if (Physics.Raycast(gazeRay, out RaycastHit debugHit, gazeDistance, scanLayerMask))
            {
                var debugData = debugHit.collider.GetComponent<ScanHighlightData>() ?? debugHit.collider.GetComponentInParent<ScanHighlightData>();
                Debug.Log($"[ScanningHighlight] Gaze hit: {debugHit.collider.gameObject.name}, HasScanData: {debugData != null}, Distance: {debugHit.distance:F1}m");
            }
            else
            {
                Debug.Log($"[ScanningHighlight] Gaze raycast: no hit (origin: {playerHead.position}, dir: {playerHead.forward})");
            }
        }

        if (Physics.Raycast(gazeRay, out RaycastHit hit, gazeDistance, scanLayerMask))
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
                    currentGazeTime += Time.deltaTime;

                    if (currentGazeTime >= gazeActivationTime)
                    {
                        Debug.Log($"[ScanningHighlight] === SCAN TRIGGERED === Object: {hitObject.name}, Label: {highlightData.Label}");
                        ActivateHighlight(hitObject, highlightData);
                        currentGazeTarget = null;
                        currentGazeTime = 0f;
                        scanCooldownTimer = scanCooldownTime; // Start cooldown
                        Debug.Log($"[ScanningHighlight] Cooldown started: {scanCooldownTime}s - no new scans until cooldown expires");
                    }
                }
                else
                {
                    currentGazeTarget = hitObject;
                    currentGazeTime = 0f;
                }
            }
        }
        else
        {
            currentGazeTarget = null;
            currentGazeTime = 0f;
        }
    }

    #endregion

    #region Highlight Management

    private void ActivateHighlight(GameObject obj, ScanHighlightData data)
    {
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

        // Set initial emission color (bright for visibility)
        Color initialEmission = highlightColor * maxEmissionIntensity;
        highlight.HighlightMaterial.SetColor("_EmissionColor", initialEmission);

        // URP uses _EmissiveColor in some shaders
        if (highlight.HighlightMaterial.HasProperty("_EmissiveColor"))
        {
            highlight.HighlightMaterial.SetColor("_EmissiveColor", initialEmission);
        }

        renderer.material = highlight.HighlightMaterial;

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

        // Update HeadsUpDisplay with scan highlight info
        if (HeadsUpDisplay.Instance != null)
        {
            HeadsUpDisplay.Instance.ShowScanHighlight(data.Label, data.TacticalRelevance);
        }

        // Register scan with ScanningPhaseController for progress tracking
        if (ScanningPhaseController.Instance != null)
        {
            ScanningPhaseController.Instance.RegisterScannedObject(data);
        }

        Debug.Log($"[ScanningHighlight] === HIGHLIGHT APPLIED ===");
        Debug.Log($"[ScanningHighlight]   Object: {obj.name}");
        Debug.Log($"[ScanningHighlight]   Label: {data.Label}");
        Debug.Log($"[ScanningHighlight]   Renderer: {renderer.name}");
        Debug.Log($"[ScanningHighlight]   Material: {highlight.HighlightMaterial.name}");
        Debug.Log($"[ScanningHighlight]   Has _EmissionColor: {highlight.HighlightMaterial.HasProperty("_EmissionColor")}");
        Debug.Log($"[ScanningHighlight]   Has _EmissiveColor: {highlight.HighlightMaterial.HasProperty("_EmissiveColor")}");
        Debug.Log($"[ScanningHighlight]   HeadsUpDisplay.Instance: {(HeadsUpDisplay.Instance != null ? "OK" : "NULL")}");
        Debug.Log($"[ScanningHighlight]   Cooldown: {scanCooldownTime}s started");
    }

    private void UpdateHighlights()
    {
        objectsToRemove.Clear();

        foreach (var kvp in highlightedObjects)
        {
            var highlight = kvp.Value;
            highlight.Timer += Time.deltaTime;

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

                        // Allow next scan as soon as highlight fades
                        scanCooldownTimer = 0f;
                        Debug.Log("[ScanningHighlight] Highlight faded - ready for next scan");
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

        Debug.Log($"[ScanningHighlight] Activated. PlayerHead: {(playerHead != null ? playerHead.name : "NULL")}, HUD: {(HeadsUpDisplay.Instance != null ? "OK" : "NULL")}");
    }

    public void Deactivate()
    {
        isActive = false;
        ClearAllHighlights();

        if (HeadsUpDisplay.Instance != null)
        {
            HeadsUpDisplay.Instance.HideScanHighlight();
        }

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

    public void HighlightObject(GameObject obj)
    {
        var data = obj.GetComponent<ScanHighlightData>();
        if (data != null && !highlightedObjects.ContainsKey(obj))
        {
            ActivateHighlight(obj, data);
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
