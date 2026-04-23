using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Manages scanning highlights during the Scanning phase.
/// Applies emissive glow and labels to objects when player gazes at them.
///
/// Per issue #61:
/// "Implement the Scanning Highlight Manager that applies a subtle emissive glow
/// and world-space label to objects/NPCs when the player scans them. Highlights
/// should pulse briefly then fade. Labels identify the object's tactical relevance."
/// </summary>
public class ScanningHighlightManager : MonoBehaviour
{
    private static ScanningHighlightManager _instance;
    public static ScanningHighlightManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<ScanningHighlightManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Gaze Settings")]
    [SerializeField] private float gazeDistance = 20f;
    [SerializeField] private float gazeActivationTime = 0.5f; // Time to gaze before activation
    [SerializeField] private LayerMask scanLayerMask = -1;

    [Header("Highlight Settings")]
    [SerializeField] private float pulseDuration = 2f;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private Color highlightColor = new Color(0.5f, 0.8f, 1f); // Light blue
    [SerializeField] private float maxEmissionIntensity = 2f;

    [Header("Label Settings")]
    [SerializeField] private float labelDistance = 0.5f; // Above object
    [SerializeField] private float labelScale = 0.001f;
    [SerializeField] private GameObject labelPrefab;

    [Header("Scan Mode Indicator")]
    [SerializeField] private bool showScanModeIndicator = true;
    [SerializeField] private float indicatorDisplayDuration = 5f;

    [Header("State")]
    [SerializeField] private bool isActive = false;
    [SerializeField] private int highlightedCount = 0;
    [SerializeField] private int totalScannedCount = 0;
    [SerializeField] private bool waitingForPauseEnd = false;

    /// <summary>
    /// Total number of unique objects scanned this session (does not decrement).
    /// </summary>
    public int TotalScannedCount => totalScannedCount;

    /// <summary>
    /// Minimum scans required to advance from Scanning state.
    /// </summary>
    public const int RequiredScansToAdvance = 3;

    // Currently gazed object
    private GameObject currentGazeTarget = null;
    private float currentGazeTime = 0f;

    // Scan mode indicator UI
    private GameObject scanModeIndicator;
    private CanvasGroup indicatorCanvasGroup;
    private float indicatorTimer = 0f;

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
        public GameObject Label;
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
        EventBus.Subscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);

        CreateScanModeIndicator();

        Debug.Log($"[ScanningHighlight] Started - playerHead: {(playerHead != null ? playerHead.name : "NULL")}");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);
        ClearAllHighlights();

        if (scanModeIndicator != null)
        {
            Destroy(scanModeIndicator);
        }
    }

    private void Update()
    {
        if (!isActive) return;

        UpdateGazeDetection();
        UpdateHighlights();
        UpdateScanModeIndicator();
    }

    #region Scan Mode Indicator

    private void CreateScanModeIndicator()
    {
        // Create world-space canvas for scan mode indicator
        scanModeIndicator = new GameObject("ScanModeIndicator");
        scanModeIndicator.transform.SetParent(transform);

        var canvas = scanModeIndicator.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 500;

        // Set up RectTransform for world-space canvas
        var canvasRect = scanModeIndicator.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(450, 140);

        // Use 0.002 scale for better visibility in VR
        scanModeIndicator.transform.localScale = Vector3.one * 0.002f;

        // Add CanvasScaler for proper rendering
        var scaler = scanModeIndicator.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        // Add GraphicRaycaster for proper UI rendering
        scanModeIndicator.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        indicatorCanvasGroup = scanModeIndicator.AddComponent<CanvasGroup>();
        indicatorCanvasGroup.alpha = 0f;

        // Background panel - fill the canvas
        var bgObj = new GameObject("Background");
        bgObj.transform.SetParent(scanModeIndicator.transform, false);

        var bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.05f, 0.2f, 0.3f, 0.95f);

        // Make background fill the canvas
        var bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Title text
        var titleObj = new GameObject("Title");
        titleObj.transform.SetParent(bgObj.transform, false);

        var titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "SCAN MODE ACTIVE";
        titleText.fontSize = 36;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = highlightColor;

        var titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 0.5f);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.offsetMin = new Vector2(10, 0);
        titleRect.offsetMax = new Vector2(-10, -10);

        // Instruction text
        var instructionObj = new GameObject("Instruction");
        instructionObj.transform.SetParent(bgObj.transform, false);

        var instructionText = instructionObj.AddComponent<TextMeshProUGUI>();
        instructionText.text = "Look around to identify tactical features";
        instructionText.fontSize = 24;
        instructionText.alignment = TextAlignmentOptions.Center;
        instructionText.color = new Color(0.9f, 0.9f, 0.9f);

        var instructionRect = instructionObj.GetComponent<RectTransform>();
        instructionRect.anchorMin = new Vector2(0, 0);
        instructionRect.anchorMax = new Vector2(1, 0.5f);
        instructionRect.offsetMin = new Vector2(10, 10);
        instructionRect.offsetMax = new Vector2(-10, 0);

        scanModeIndicator.SetActive(false);
        Debug.Log("[ScanningHighlight] Scan mode indicator created");
    }

    private void ShowScanModeIndicator()
    {
        if (!showScanModeIndicator || scanModeIndicator == null)
        {
            Debug.LogWarning($"[ScanningHighlight] Cannot show indicator - showScanModeIndicator: {showScanModeIndicator}, scanModeIndicator: {scanModeIndicator}");
            return;
        }

        // Ensure we have a valid camera reference
        FindPlayerHead();

        scanModeIndicator.SetActive(true);
        indicatorTimer = indicatorDisplayDuration;

        if (indicatorCanvasGroup != null)
        {
            indicatorCanvasGroup.alpha = 1f;
        }

        // Position in front of player
        PositionScanModeIndicator();

        Debug.Log($"[ScanningHighlight] Scan mode indicator shown at {scanModeIndicator.transform.position}, playerHead: {(playerHead != null ? playerHead.name : "NULL")}");
    }

    private void FindPlayerHead()
    {
        if (playerHead != null) return;

        // Try HandTrackingState
        playerHead = HandTrackingState.Instance?.HeadTransform;

        // Try OVRCameraRig
        if (playerHead == null)
        {
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null)
            {
                playerHead = cameraRig.centerEyeAnchor;
            }
        }

        // Try CenterEyeAnchor by name
        if (playerHead == null)
        {
            var centerEye = GameObject.Find("CenterEyeAnchor");
            if (centerEye != null)
            {
                playerHead = centerEye.transform;
            }
        }

        // Fallback to main camera
        if (playerHead == null)
        {
            playerHead = Camera.main?.transform;
        }

        if (playerHead != null)
        {
            Debug.Log($"[ScanningHighlight] Found playerHead: {playerHead.name}");
        }
        else
        {
            Debug.LogWarning("[ScanningHighlight] Could not find playerHead!");
        }
    }

    private void PositionScanModeIndicator()
    {
        if (scanModeIndicator == null) return;

        // Ensure we have player head reference
        FindPlayerHead();

        if (playerHead == null)
        {
            Debug.LogWarning("[ScanningHighlight] Cannot position indicator - playerHead is null");
            return;
        }

        // Position in front of player, slightly above eye level
        Vector3 forward = playerHead.forward;
        forward.y = 0;
        forward.Normalize();

        if (forward.sqrMagnitude < 0.01f)
        {
            forward = playerHead.forward;
        }

        Vector3 position = playerHead.position + forward * 2.0f; // 2 meters in front
        position.y = playerHead.position.y + 0.2f; // Slightly above eye level

        scanModeIndicator.transform.position = position;
        scanModeIndicator.transform.rotation = Quaternion.LookRotation(forward);
    }

    private void UpdateScanModeIndicator()
    {
        if (scanModeIndicator == null || !scanModeIndicator.activeInHierarchy) return;

        // Keep positioned in front of player
        PositionScanModeIndicator();

        // Update timer and fade out
        if (indicatorTimer > 0f)
        {
            indicatorTimer -= Time.deltaTime;

            // Fade out during last second
            if (indicatorTimer <= 1f && indicatorCanvasGroup != null)
            {
                indicatorCanvasGroup.alpha = indicatorTimer;
            }

            if (indicatorTimer <= 0f)
            {
                scanModeIndicator.SetActive(false);
            }
        }
    }

    private void HideScanModeIndicator()
    {
        if (scanModeIndicator != null)
        {
            scanModeIndicator.SetActive(false);
        }
        indicatorTimer = 0f;
    }

    #endregion

    #region Gaze Detection

    private void UpdateGazeDetection()
    {
        if (playerHead == null) return;

        Ray gazeRay = new Ray(playerHead.position, playerHead.forward);

        if (Physics.Raycast(gazeRay, out RaycastHit hit, gazeDistance, scanLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;

            // Check if object has scan highlight data
            var highlightData = hitObject.GetComponent<ScanHighlightData>();
            if (highlightData == null)
            {
                // Check parent
                highlightData = hitObject.GetComponentInParent<ScanHighlightData>();
                if (highlightData != null)
                {
                    hitObject = highlightData.gameObject;
                }
            }

            // Only allow scanning if: has highlight data, not currently highlighted, and not already scanned
            int objectId = hitObject.GetHashCode();
            if (highlightData != null && !highlightedObjects.ContainsKey(hitObject) && !alreadyScannedObjects.Contains(objectId))
            {
                if (currentGazeTarget == hitObject)
                {
                    currentGazeTime += Time.deltaTime;

                    if (currentGazeTime >= gazeActivationTime)
                    {
                        ActivateHighlight(hitObject, highlightData);
                        currentGazeTarget = null;
                        currentGazeTime = 0f;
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

        if (renderer == null) return;

        // Create highlight data
        var highlight = new HighlightData
        {
            Renderer = renderer,
            OriginalMaterial = renderer.material,
            Timer = 0f,
            Phase = HighlightPhase.PulseUp
        };

        // Store original emission
        if (highlight.OriginalMaterial.HasProperty("_EmissionColor"))
        {
            highlight.OriginalEmission = highlight.OriginalMaterial.GetColor("_EmissionColor");
        }
        else
        {
            highlight.OriginalEmission = Color.black;
        }

        // Create highlight material (clone to avoid modifying original)
        highlight.HighlightMaterial = new Material(highlight.OriginalMaterial);
        highlight.HighlightMaterial.EnableKeyword("_EMISSION");
        renderer.material = highlight.HighlightMaterial;

        // Create label with tactical relevance
        highlight.Label = CreateLabel(obj, data.Label, data.TacticalRelevance);

        highlightedObjects[obj] = highlight;
        highlightedCount = highlightedObjects.Count;
        totalScannedCount++;

        // Mark as scanned so it can't be scanned again
        alreadyScannedObjects.Add(obj.GetHashCode());

        // Log the scan event
        EventBus.Publish(new ScanningHighlightEvent
        {
            ObjectName = obj.name,
            Label = data.Label,
            TacticalRelevance = data.TacticalRelevance
        });

        // Update Cooper Indicator HUD with scan highlight info
        if (CooperIndicator.Instance != null)
        {
            CooperIndicator.Instance.ShowScanHighlight(data.Label, data.TacticalRelevance);
        }

        Debug.Log($"[ScanningHighlight] Highlighted: {obj.name} - {data.Label}");
    }

    private GameObject CreateLabel(GameObject targetObj, string labelText, string tacticalRelevance = "")
    {
        GameObject labelObj;

        if (labelPrefab != null)
        {
            labelObj = Instantiate(labelPrefab);
        }
        else
        {
            // Create simple label (half size for better VR readability)
            labelObj = new GameObject("ScanLabel");

            var canvas = labelObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            // Use half the normal scale
            labelObj.transform.localScale = Vector3.one * (labelScale * 0.5f);

            // Calculate sizes based on whether we have tactical relevance (halved)
            bool hasTactical = !string.IsNullOrEmpty(tacticalRelevance);
            float totalHeight = hasTactical ? 60f : 30f;

            // Main label text (halved font size)
            var textObj = new GameObject("Text");
            textObj.transform.SetParent(labelObj.transform, false);

            var text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = labelText;
            text.fontSize = 18;
            text.alignment = TextAlignmentOptions.Center;
            text.color = highlightColor;
            text.fontStyle = FontStyles.Bold;

            var rect = textObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(250, 25);
            rect.anchoredPosition = hasTactical ? new Vector2(0, 15) : Vector2.zero;

            // Add tactical relevance text if provided (halved)
            if (hasTactical)
            {
                var tacticalObj = new GameObject("TacticalRelevance");
                tacticalObj.transform.SetParent(labelObj.transform, false);

                var tacticalText = tacticalObj.AddComponent<TextMeshProUGUI>();
                tacticalText.text = tacticalRelevance;
                tacticalText.fontSize = 18;
                tacticalText.alignment = TextAlignmentOptions.Center;
                tacticalText.color = new Color(0.8f, 0.8f, 0.8f); // Light gray
                tacticalText.fontStyle = FontStyles.Italic;

                var tacticalRect = tacticalObj.GetComponent<RectTransform>();
                tacticalRect.sizeDelta = new Vector2(250, 20);
                tacticalRect.anchoredPosition = new Vector2(0, -12);
            }

            // Add background (halved)
            var bgObj = new GameObject("Background");
            bgObj.transform.SetParent(labelObj.transform, false);
            bgObj.transform.SetAsFirstSibling();

            var bgImage = bgObj.AddComponent<Image>();
            bgImage.color = new Color(0, 0, 0, 0.6f);

            var bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.sizeDelta = new Vector2(260, totalHeight + 5);
        }

        // Position label in user's view with top at eye level
        PositionLabelInView(labelObj);

        return labelObj;
    }

    /// <summary>
    /// Positions a label in the user's view, with the top of the label at eye level.
    /// </summary>
    private void PositionLabelInView(GameObject labelObj)
    {
        if (playerHead == null)
        {
            FindPlayerHead();
        }

        if (playerHead == null)
        {
            Debug.LogWarning("[ScanningHighlight] Cannot position label - playerHead is null");
            return;
        }

        // Get forward direction (flattened to horizontal)
        Vector3 forward = playerHead.forward;
        forward.y = 0;
        forward.Normalize();

        if (forward.sqrMagnitude < 0.01f)
        {
            forward = playerHead.forward;
        }

        // Position 1.5 meters in front of player
        Vector3 position = playerHead.position + forward * 1.5f;

        // Calculate label height in world units (label uses 0.001 scale, canvas is ~120 units tall)
        float labelWorldHeight = 120f * labelScale;

        // Position so TOP of label is at eye level
        position.y = playerHead.position.y - (labelWorldHeight * 0.5f);

        labelObj.transform.position = position;
        labelObj.transform.rotation = Quaternion.LookRotation(forward);
    }

    private Bounds GetObjectBounds(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(obj.transform.position, Vector3.one);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    private void UpdateHighlights()
    {
        objectsToRemove.Clear();

        foreach (var kvp in highlightedObjects)
        {
            var highlight = kvp.Value;
            highlight.Timer += Time.deltaTime;

            // Keep label positioned in user's view
            if (highlight.Label != null && playerHead != null)
            {
                PositionLabelInView(highlight.Label);
            }

            // Update emission based on phase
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

                    // Fade label too
                    if (highlight.Label != null)
                    {
                        var texts = highlight.Label.GetComponentsInChildren<TextMeshProUGUI>();
                        var images = highlight.Label.GetComponentsInChildren<Image>();
                        float alpha = 1f - (highlight.Timer / fadeDuration);

                        foreach (var text in texts)
                        {
                            var c = text.color;
                            c.a = alpha;
                            text.color = c;
                        }

                        foreach (var img in images)
                        {
                            var c = img.color;
                            c.a = alpha * 0.6f;
                            img.color = c;
                        }
                    }

                    if (highlight.Timer >= fadeDuration)
                    {
                        highlight.Phase = HighlightPhase.Complete;
                        objectsToRemove.Add(kvp.Key);
                    }
                    break;
            }

            // Apply emission
            if (highlight.HighlightMaterial != null)
            {
                Color emissionColor = highlightColor * emission;
                highlight.HighlightMaterial.SetColor("_EmissionColor", emissionColor);
            }
        }

        // Remove completed highlights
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

        // Restore original material
        if (highlight.Renderer != null && highlight.OriginalMaterial != null)
        {
            highlight.Renderer.material = highlight.OriginalMaterial;
        }

        // Destroy highlight material
        if (highlight.HighlightMaterial != null)
        {
            Destroy(highlight.HighlightMaterial);
        }

        // Destroy label
        if (highlight.Label != null)
        {
            Destroy(highlight.Label);
        }

        highlightedObjects.Remove(obj);
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Activates the scanning highlight system.
    /// </summary>
    public void Activate()
    {
        isActive = true;
        totalScannedCount = 0; // Reset scan count for new scanning phase
        alreadyScannedObjects.Clear(); // Allow objects to be scanned again in new session
        Debug.Log("[ScanningHighlight] Activated.");
    }

    /// <summary>
    /// Returns true if the player has scanned enough objects to advance.
    /// </summary>
    public bool HasScannedEnoughObjects()
    {
        return totalScannedCount >= RequiredScansToAdvance;
    }

    /// <summary>
    /// Deactivates the scanning highlight system and clears all highlights.
    /// </summary>
    public void Deactivate()
    {
        isActive = false;
        ClearAllHighlights();

        // Hide Cooper Indicator scan highlight HUD
        if (CooperIndicator.Instance != null)
        {
            CooperIndicator.Instance.HideScanHighlight();
        }

        Debug.Log("[ScanningHighlight] Deactivated.");
    }

    /// <summary>
    /// Clears all current highlights immediately.
    /// </summary>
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

    /// <summary>
    /// Manually triggers a highlight on a specific object.
    /// </summary>
    public void HighlightObject(GameObject obj)
    {
        var data = obj.GetComponent<ScanHighlightData>();
        if (data != null && !highlightedObjects.ContainsKey(obj))
        {
            ActivateHighlight(obj, data);
        }
    }

    /// <summary>
    /// Marks an object as scanned (removes highlight).
    /// </summary>
    public void MarkAsScanned(GameObject obj)
    {
        if (obj != null && highlightedObjects.ContainsKey(obj))
        {
            RemoveHighlight(obj);
        }
    }

    /// <summary>
    /// Marks an object as scanned by its ScanHighlightData component.
    /// </summary>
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
            // Check if InstructionalPauseManager will show a pause
            // If so, wait for pause to end before showing scan mode indicator
            bool pausesEnabled = InstructionalPauseManager.Instance != null && InstructionalPauseManager.Instance.PausesEnabled;
            Debug.Log($"[ScanningHighlight] Entering Scanning state - pausesEnabled: {pausesEnabled}");

            if (pausesEnabled)
            {
                waitingForPauseEnd = true;
                Activate();
                Debug.Log("[ScanningHighlight] Waiting for pause to end before showing indicator");
            }
            else
            {
                Activate();
                ShowScanModeIndicator();
            }
        }
        else if (e.PreviousState == ScenarioState.Scanning)
        {
            Deactivate();
            HideScanModeIndicator();
            waitingForPauseEnd = false;
        }
    }

    private void OnInstructionalPauseEnded(InstructionalPauseEndedEvent e)
    {
        Debug.Log($"[ScanningHighlight] InstructionalPauseEnded received - waitingForPauseEnd: {waitingForPauseEnd}, isActive: {isActive}");

        // If we were waiting for the pause to end and we're in Scanning state, show the indicator now
        if (waitingForPauseEnd && isActive)
        {
            waitingForPauseEnd = false;
            ShowScanModeIndicator();
            Debug.Log("[ScanningHighlight] Pause ended - showing scan mode indicator");
        }
        else if (isActive && !waitingForPauseEnd)
        {
            // Also show if we're active but weren't waiting (backup case)
            ShowScanModeIndicator();
            Debug.Log("[ScanningHighlight] Pause ended - showing scan mode indicator (backup)");
        }
    }

    #endregion
}

/// <summary>
/// Event published when an object is highlighted during scanning.
/// </summary>
public struct ScanningHighlightEvent
{
    public string ObjectName;
    public string Label;
    public string TacticalRelevance;
}
