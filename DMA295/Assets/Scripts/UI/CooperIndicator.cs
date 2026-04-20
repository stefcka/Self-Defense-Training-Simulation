using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Displays the Cooper Color Code as a circle indicator in the lower left corner.
/// The indicator changes color based on the player's Cooper state.
/// </summary>
public class CooperIndicator : MonoBehaviour
{
    private static CooperIndicator _instance;
    public static CooperIndicator Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<CooperIndicator>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Colors")]
    [SerializeField] private Color whiteColor = new Color(0.9f, 0.9f, 0.9f, 1f);
    [SerializeField] private Color yellowColor = new Color(1f, 0.9f, 0.2f, 0.8f);
    [SerializeField] private Color orangeColor = new Color(1f, 0.5f, 0.1f, 0.9f);
    [SerializeField] private Color redColor = new Color(1f, 0.1f, 0.1f, 1f);
    [SerializeField] private Color blackFlashColor = new Color(0.1f, 0f, 0f, 1f);

    [Header("Pulse Settings")]
    [SerializeField] private float yellowPulseRate = 1f;
    [SerializeField] private float orangePulseRate = 2f;
    [SerializeField] private float redPulseRate = 3f;
    [SerializeField] private float blackFlashRate = 5f;

    [Header("Current State")]
    [SerializeField] private CooperState currentState = CooperState.White;
    [SerializeField] private float currentIntensity = 0f;

    [Header("Transition")]
    [SerializeField] private float transitionSpeed = 5f;

    [Header("Position Settings")]
    [SerializeField] private float distanceFromCamera = 0.6f;
    [SerializeField] private Vector2 offsetFromCenter = new Vector2(-0.25f, 0.15f); // Upper left
    [SerializeField] private float positionSmoothSpeed = 8f; // Smoothing to reduce wobble
    [SerializeField] private float rotationSmoothSpeed = 6f;

    // Canvas components
    private Canvas overlayCanvas;
    private Transform cameraTransform;
    private float targetIntensity = 0f;

    // Circle indicator
    private RawImage circleIndicator;
    private Texture2D circleTexture;
    private TextMeshProUGUI captionText;

    // Scan highlight HUD display
    private GameObject scanHighlightPanel;
    private TextMeshProUGUI scanLabelText;
    private TextMeshProUGUI scanTacticalText;
    private Image scanBackgroundImage;
    private float scanDisplayTimer = 0f;
    private const float SCAN_DISPLAY_DURATION = 3f;

    // Voice dictation display
    private GameObject voiceDictationPanel;
    private TextMeshProUGUI voiceDictationText;
    private Image voiceDictationBackground;
    private float voiceDictationTimer = 0f;
    private const float VOICE_DICTATION_DURATION = 3f;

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
        // Create canvas in Start so VR camera is ready
        CreateIndicatorCanvas();

        // Subscribe to Cooper state changes
        if (CooperStateTracker.Instance != null)
        {
            CooperStateTracker.Instance.OnStateChanged += OnCooperStateChanged;
        }

        EventBus.Subscribe<CooperStateChangedEvent>(OnCooperStateChangedEvent);

        // Subscribe to voice dictation events via EventBus (works across all scenes)
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognizedEvent);
    }

    private void OnDestroy()
    {
        if (CooperStateTracker.Instance != null)
        {
            CooperStateTracker.Instance.OnStateChanged -= OnCooperStateChanged;
        }

        EventBus.Unsubscribe<CooperStateChangedEvent>(OnCooperStateChangedEvent);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognizedEvent);

        // Clean up procedural texture
        if (circleTexture != null)
        {
            Destroy(circleTexture);
        }
    }

    private void CreateIndicatorCanvas()
    {
        FindCamera();

        if (cameraTransform == null)
        {
            Debug.LogWarning("[CooperIndicator] No camera found! Canvas will not be visible.");
            return;
        }

        // Create canvas as child of THIS object (not the camera) - positioning happens in Update
        GameObject canvasObj = new GameObject("CooperIndicatorCanvas");
        canvasObj.transform.SetParent(transform, false);
        canvasObj.layer = LayerMask.NameToLayer("UI");

        overlayCanvas = canvasObj.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.WorldSpace;
        overlayCanvas.sortingOrder = 1000;

        // Add CanvasScaler for proper VR rendering
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        // Add graphic raycaster for interaction support
        canvasObj.AddComponent<GraphicRaycaster>();

        // Set canvas size - will be positioned in Update (half size for less intrusion)
        RectTransform canvasRect = overlayCanvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(100, 100);  // Half size
        canvasRect.localScale = Vector3.one * 0.001f; // Scale down to meters

        Debug.Log($"[CooperIndicator] Canvas created - will be positioned relative to camera: {cameraTransform.name}");

        // Create circle indicator
        CreateCircleIndicator(canvasObj.transform);

        // Position immediately
        PositionCanvas();
    }

    private void FindCamera()
    {
        // Try OVRCameraRig first (Meta XR SDK)
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            cameraTransform = cameraRig.centerEyeAnchor;
            Debug.Log($"[CooperIndicator] Found OVRCameraRig, using centerEyeAnchor: {cameraTransform?.name}");
            return;
        }

        // Try Building Blocks Camera Rig
        var bbRig = GameObject.Find("[BuildingBlock] Camera Rig");
        if (bbRig != null)
        {
            var centerEye = bbRig.transform.Find("TrackingSpace/CenterEyeAnchor");
            if (centerEye != null)
            {
                cameraTransform = centerEye;
                Debug.Log("[CooperIndicator] Found Building Blocks CenterEyeAnchor");
                return;
            }
        }

        // Try by name
        var centerEyeByName = GameObject.Find("CenterEyeAnchor");
        if (centerEyeByName != null)
        {
            cameraTransform = centerEyeByName.transform;
            Debug.Log("[CooperIndicator] Found CenterEyeAnchor by name");
            return;
        }

        // Fallback to main camera
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            Debug.Log($"[CooperIndicator] Using Camera.main: {cameraTransform.name}");
        }
    }

    private void PositionCanvas()
    {
        if (overlayCanvas == null || cameraTransform == null) return;

        // Get camera forward direction (flattened to horizon)
        Vector3 forward = cameraTransform.forward;
        forward.y = 0;
        forward.Normalize();

        // If forward is zero (looking straight up/down), use camera's forward
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = cameraTransform.forward;
        }

        // Calculate target position: in front of camera with offset for upper-left
        Vector3 targetPosition = cameraTransform.position + cameraTransform.forward * distanceFromCamera;
        targetPosition += cameraTransform.right * offsetFromCenter.x;
        targetPosition += cameraTransform.up * offsetFromCenter.y;

        // Calculate target rotation: face the camera
        Quaternion targetRotation = Quaternion.LookRotation(targetPosition - cameraTransform.position);

        // Smooth position and rotation to reduce wobble
        overlayCanvas.transform.position = Vector3.Lerp(
            overlayCanvas.transform.position,
            targetPosition,
            Time.deltaTime * positionSmoothSpeed
        );

        overlayCanvas.transform.rotation = Quaternion.Slerp(
            overlayCanvas.transform.rotation,
            targetRotation,
            Time.deltaTime * rotationSmoothSpeed
        );
    }

    private void CreateCircleIndicator(Transform parent)
    {
        // Create a circle texture procedurally
        int textureSize = 128;
        circleTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);

        int centerX = textureSize / 2;
        int centerY = textureSize / 2;
        float radius = textureSize / 2f - 2f;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float dist = Mathf.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));
                if (dist <= radius)
                {
                    circleTexture.SetPixel(x, y, Color.white);
                }
                else if (dist <= radius + 2f)
                {
                    float alpha = 1f - (dist - radius) / 2f;
                    circleTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                else
                {
                    circleTexture.SetPixel(x, y, Color.clear);
                }
            }
        }
        circleTexture.Apply();

        // Create semi-transparent dark background for contrast
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(parent, false);
        var bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.7f);
        bgImage.raycastTarget = false;

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Create circle indicator image
        GameObject circleObj = new GameObject("CooperCircle");
        circleObj.transform.SetParent(parent, false);

        circleIndicator = circleObj.AddComponent<RawImage>();
        circleIndicator.texture = circleTexture;
        circleIndicator.color = whiteColor;
        circleIndicator.raycastTarget = false;

        // Center the circle in the canvas (scaled for half-size canvas)
        float circleSize = 60f;

        RectTransform rect = circleIndicator.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.55f);
        rect.anchorMax = new Vector2(0.5f, 0.55f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(circleSize, circleSize);
        rect.anchoredPosition = Vector2.zero;

        // Create caption text below the circle
        GameObject textObj = new GameObject("CooperCaption");
        textObj.transform.SetParent(parent, false);

        captionText = textObj.AddComponent<TextMeshProUGUI>();
        captionText.text = "Cooper Code";
        captionText.fontSize = 14;  // Scaled for half-size canvas
        captionText.color = Color.white;
        captionText.alignment = TextAlignmentOptions.Center;
        captionText.raycastTarget = false;

        RectTransform textRect = captionText.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 0.15f);
        textRect.anchorMax = new Vector2(0.5f, 0.15f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(90f, 20f);  // Scaled for half-size canvas
        textRect.anchoredPosition = Vector2.zero;

        Debug.Log("[CooperIndicator] Created indicator with circle and caption");

        // Create scan highlight HUD panel below the caption
        CreateScanHighlightPanel(parent);

        // Create voice dictation display panel below Cooper Code caption
        CreateVoiceDictationPanel(parent);
    }

    private void CreateVoiceDictationPanel(Transform parent)
    {
        // Create container panel for voice dictation display - positioned just below "Cooper Code"
        voiceDictationPanel = new GameObject("VoiceDictationPanel");
        voiceDictationPanel.transform.SetParent(parent, false);

        // Background for voice dictation text
        voiceDictationBackground = voiceDictationPanel.AddComponent<Image>();
        voiceDictationBackground.color = new Color(0.1f, 0.2f, 0.1f, 0.85f); // Dark green tint
        voiceDictationBackground.raycastTarget = false;

        RectTransform panelRect = voiceDictationPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.sizeDelta = new Vector2(150f, 25f); // Wide enough for phrases
        panelRect.anchoredPosition = new Vector2(0f, 5f); // Just below "Cooper Code" caption

        // Voice dictation text - same font size as "Cooper Code" (14)
        GameObject textObj = new GameObject("VoiceText");
        textObj.transform.SetParent(voiceDictationPanel.transform, false);

        voiceDictationText = textObj.AddComponent<TextMeshProUGUI>();
        voiceDictationText.text = "";
        voiceDictationText.fontSize = 14; // Same as Cooper Code caption
        voiceDictationText.fontStyle = FontStyles.Normal;
        voiceDictationText.color = new Color(0.5f, 1f, 0.5f); // Light green
        voiceDictationText.alignment = TextAlignmentOptions.Center;
        voiceDictationText.raycastTarget = false;
        voiceDictationText.textWrappingMode = TextWrappingModes.NoWrap;
        voiceDictationText.overflowMode = TextOverflowModes.Ellipsis;

        RectTransform textRect = voiceDictationText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(3f, 2f);
        textRect.offsetMax = new Vector2(-3f, -2f);

        // Start hidden
        voiceDictationPanel.SetActive(false);

        Debug.Log("[CooperIndicator] Created voice dictation display panel");
    }

    private void CreateScanHighlightPanel(Transform parent)
    {
        // Create container panel for scan highlight info
        scanHighlightPanel = new GameObject("ScanHighlightPanel");
        scanHighlightPanel.transform.SetParent(parent, false);

        // Background for scan highlight info
        scanBackgroundImage = scanHighlightPanel.AddComponent<Image>();
        scanBackgroundImage.color = new Color(0.05f, 0.15f, 0.25f, 0.85f); // Dark blue tint
        scanBackgroundImage.raycastTarget = false;

        RectTransform panelRect = scanHighlightPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.sizeDelta = new Vector2(95f, 45f);
        panelRect.anchoredPosition = new Vector2(0f, -5f); // Below the main panel

        // Scan label text
        GameObject labelObj = new GameObject("ScanLabel");
        labelObj.transform.SetParent(scanHighlightPanel.transform, false);

        scanLabelText = labelObj.AddComponent<TextMeshProUGUI>();
        scanLabelText.text = "";
        scanLabelText.fontSize = 12;
        scanLabelText.fontStyle = FontStyles.Bold;
        scanLabelText.color = new Color(0.5f, 0.8f, 1f); // Light blue to match highlight color
        scanLabelText.alignment = TextAlignmentOptions.Center;
        scanLabelText.raycastTarget = false;
        scanLabelText.textWrappingMode = TextWrappingModes.Normal;

        RectTransform labelRect = scanLabelText.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0.5f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(3f, 0f);
        labelRect.offsetMax = new Vector2(-3f, -2f);

        // Tactical relevance text
        GameObject tacticalObj = new GameObject("ScanTactical");
        tacticalObj.transform.SetParent(scanHighlightPanel.transform, false);

        scanTacticalText = tacticalObj.AddComponent<TextMeshProUGUI>();
        scanTacticalText.text = "";
        scanTacticalText.fontSize = 9;
        scanTacticalText.fontStyle = FontStyles.Italic;
        scanTacticalText.color = new Color(0.7f, 0.7f, 0.7f); // Light gray
        scanTacticalText.alignment = TextAlignmentOptions.Center;
        scanTacticalText.raycastTarget = false;
        scanTacticalText.textWrappingMode = TextWrappingModes.Normal;

        RectTransform tacticalRect = scanTacticalText.rectTransform;
        tacticalRect.anchorMin = new Vector2(0f, 0f);
        tacticalRect.anchorMax = new Vector2(1f, 0.5f);
        tacticalRect.offsetMin = new Vector2(3f, 2f);
        tacticalRect.offsetMax = new Vector2(-3f, 0f);

        // Start hidden
        scanHighlightPanel.SetActive(false);
    }

    private void Update()
    {
        // Keep finding camera if not found yet
        if (cameraTransform == null)
        {
            FindCamera();
            if (cameraTransform == null) return;
        }

        // Position canvas relative to camera
        PositionCanvas();

        // Update colors
        UpdateIndicator();

        // Update scan highlight display timer
        UpdateScanHighlightDisplay();

        // Update voice dictation display timer
        UpdateVoiceDictationDisplay();
    }

    /// <summary>
    /// Called when a voice phrase is recognized via EventBus.
    /// </summary>
    private void OnVoicePhraseRecognizedEvent(VoicePhraseRecognizedEvent e)
    {
        ShowVoiceDictation(e.Phrase);
    }

    /// <summary>
    /// Displays a voice dictation phrase below Cooper Code for 3 seconds.
    /// </summary>
    public void ShowVoiceDictation(string phrase)
    {
        if (voiceDictationPanel == null || string.IsNullOrEmpty(phrase)) return;

        voiceDictationText.text = $"\"{phrase}\"";

        // Adjust panel width based on text length
        var panelRect = voiceDictationPanel.GetComponent<RectTransform>();
        float minWidth = 100f;
        float charWidth = 7f;
        float estimatedWidth = Mathf.Max(minWidth, phrase.Length * charWidth + 20f);
        panelRect.sizeDelta = new Vector2(Mathf.Min(estimatedWidth, 200f), 25f);

        // Reset colors
        voiceDictationBackground.color = new Color(0.1f, 0.2f, 0.1f, 0.85f);
        voiceDictationText.color = new Color(0.5f, 1f, 0.5f);

        voiceDictationPanel.SetActive(true);
        voiceDictationTimer = VOICE_DICTATION_DURATION;

        Debug.Log($"[CooperIndicator] Showing voice dictation: \"{phrase}\"");
    }

    /// <summary>
    /// Hides the voice dictation display.
    /// </summary>
    public void HideVoiceDictation()
    {
        if (voiceDictationPanel != null)
        {
            voiceDictationPanel.SetActive(false);
        }
        voiceDictationTimer = 0f;
    }

    /// <summary>
    /// Updates the voice dictation display timer with fade out.
    /// </summary>
    private void UpdateVoiceDictationDisplay()
    {
        if (voiceDictationTimer > 0f)
        {
            voiceDictationTimer -= Time.deltaTime;

            // Fade out during last 0.5 seconds
            if (voiceDictationTimer <= 0.5f && voiceDictationTimer > 0f)
            {
                float alpha = voiceDictationTimer / 0.5f;
                if (voiceDictationBackground != null)
                {
                    var bgColor = voiceDictationBackground.color;
                    bgColor.a = 0.85f * alpha;
                    voiceDictationBackground.color = bgColor;
                }
                if (voiceDictationText != null)
                {
                    var textColor = voiceDictationText.color;
                    textColor.a = alpha;
                    voiceDictationText.color = textColor;
                }
            }
            else if (voiceDictationTimer <= 0f)
            {
                HideVoiceDictation();

                // Reset colors for next display
                if (voiceDictationBackground != null)
                    voiceDictationBackground.color = new Color(0.1f, 0.2f, 0.1f, 0.85f);
                if (voiceDictationText != null)
                    voiceDictationText.color = new Color(0.5f, 1f, 0.5f);
            }
        }
    }

    private void UpdateIndicator()
    {
        Color targetColor = whiteColor;
        float pulseRate = 0f;

        switch (currentState)
        {
            case CooperState.White:
                targetColor = whiteColor;
                targetIntensity = whiteColor.a;
                break;

            case CooperState.Yellow:
                targetColor = yellowColor;
                pulseRate = yellowPulseRate;
                targetIntensity = yellowColor.a;
                break;

            case CooperState.Orange:
                targetColor = orangeColor;
                pulseRate = orangePulseRate;
                targetIntensity = orangeColor.a;
                break;

            case CooperState.Red:
                targetColor = redColor;
                pulseRate = redPulseRate;
                targetIntensity = redColor.a;
                break;

            case CooperState.Black:
                float flash = Mathf.Sin(Time.time * blackFlashRate * Mathf.PI);
                targetColor = flash > 0 ? redColor : blackFlashColor;
                targetIntensity = targetColor.a;
                pulseRate = 0;
                break;
        }

        // Apply pulse
        if (pulseRate > 0)
        {
            float pulse = (Mathf.Sin(Time.time * pulseRate * Mathf.PI * 2f) + 1f) / 2f;
            targetIntensity *= 0.7f + pulse * 0.3f;
        }

        // Smooth transition
        currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, Time.deltaTime * transitionSpeed);

        // Update circle indicator
        if (circleIndicator != null)
        {
            Color displayColor = targetColor;
            displayColor.a = currentIntensity;
            circleIndicator.color = displayColor;
            circleIndicator.enabled = true;
        }
    }

    private void OnCooperStateChanged(CooperState previous, CooperState current)
    {
        if (!isDemoMode)
        {
            currentState = current;
        }
    }

    private void OnCooperStateChangedEvent(CooperStateChangedEvent e)
    {
        if (!isDemoMode)
        {
            currentState = e.NewState;
        }
    }

    /// <summary>
    /// Temporarily forces a state (for tutorials/demos).
    /// </summary>
    public void ForceState(CooperState state)
    {
        currentState = state;
    }

    /// <summary>
    /// Disables the indicator.
    /// </summary>
    public void Disable()
    {
        if (circleIndicator != null)
            circleIndicator.enabled = false;
        if (captionText != null)
            captionText.enabled = false;
    }

    /// <summary>
    /// Enables the indicator.
    /// </summary>
    public void Enable()
    {
        if (circleIndicator != null)
            circleIndicator.enabled = true;
        if (captionText != null)
            captionText.enabled = true;
    }

    /// <summary>
    /// Gets whether the indicator is currently enabled.
    /// </summary>
    public bool IsEnabled => circleIndicator != null && circleIndicator.enabled;

    /// <summary>
    /// Gets the current Cooper state being displayed.
    /// </summary>
    public CooperState CurrentDisplayState => currentState;

    #region Scan Highlight HUD

    /// <summary>
    /// Displays scan highlight info in the HUD below the Cooper indicator.
    /// </summary>
    /// <param name="label">The label text (e.g., "Building", "Exit Route")</param>
    /// <param name="tacticalRelevance">The tactical relevance description</param>
    public void ShowScanHighlight(string label, string tacticalRelevance)
    {
        if (scanHighlightPanel == null) return;

        scanLabelText.text = label;
        scanTacticalText.text = tacticalRelevance;

        // Adjust panel height based on content
        bool hasTactical = !string.IsNullOrEmpty(tacticalRelevance);
        var panelRect = scanHighlightPanel.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(95f, hasTactical ? 45f : 25f);
        scanTacticalText.gameObject.SetActive(hasTactical);

        scanHighlightPanel.SetActive(true);
        scanDisplayTimer = SCAN_DISPLAY_DURATION;

        Debug.Log($"[CooperIndicator] Showing scan highlight: {label}");
    }

    /// <summary>
    /// Hides the scan highlight HUD display.
    /// </summary>
    public void HideScanHighlight()
    {
        if (scanHighlightPanel != null)
        {
            scanHighlightPanel.SetActive(false);
        }
        scanDisplayTimer = 0f;
    }

    /// <summary>
    /// Updates the scan highlight display timer.
    /// </summary>
    private void UpdateScanHighlightDisplay()
    {
        if (scanDisplayTimer > 0f)
        {
            scanDisplayTimer -= Time.deltaTime;

            // Fade out during last 0.5 seconds
            if (scanDisplayTimer <= 0.5f && scanDisplayTimer > 0f)
            {
                float alpha = scanDisplayTimer / 0.5f;
                if (scanBackgroundImage != null)
                {
                    var bgColor = scanBackgroundImage.color;
                    bgColor.a = 0.85f * alpha;
                    scanBackgroundImage.color = bgColor;
                }
                if (scanLabelText != null)
                {
                    var labelColor = scanLabelText.color;
                    labelColor.a = alpha;
                    scanLabelText.color = labelColor;
                }
                if (scanTacticalText != null)
                {
                    var tacticalColor = scanTacticalText.color;
                    tacticalColor.a = alpha;
                    scanTacticalText.color = tacticalColor;
                }
            }
            else if (scanDisplayTimer <= 0f)
            {
                HideScanHighlight();

                // Reset colors for next display
                if (scanBackgroundImage != null)
                    scanBackgroundImage.color = new Color(0.05f, 0.15f, 0.25f, 0.85f);
                if (scanLabelText != null)
                    scanLabelText.color = new Color(0.5f, 0.8f, 1f);
                if (scanTacticalText != null)
                    scanTacticalText.color = new Color(0.7f, 0.7f, 0.7f);
            }
        }
    }

    #endregion

    #region Demo/Tutorial Methods

    private bool isDemoMode = false;
    private CooperState demoState;
    private Coroutine flashCoroutine;

    /// <summary>
    /// Sets the indicator to a specific state for demonstration purposes.
    /// </summary>
    public void SetDemoState(CooperState state)
    {
        isDemoMode = true;
        demoState = state;
        currentState = state;
    }

    /// <summary>
    /// Clears demo mode and returns to normal Cooper state tracking.
    /// </summary>
    public void ClearDemoState()
    {
        isDemoMode = false;

        if (CooperStateTracker.Instance != null)
        {
            currentState = CooperStateTracker.Instance.CurrentState;
        }
        else
        {
            currentState = CooperState.White;
        }
    }

    /// <summary>
    /// Gets whether the indicator is currently in demo mode.
    /// </summary>
    public bool IsDemoMode => isDemoMode;

    /// <summary>
    /// Flashes the indicator to a specific state a number of times.
    /// </summary>
    public void FlashState(CooperState state, int times)
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(FlashStateCoroutine(state, times));
    }

    private System.Collections.IEnumerator FlashStateCoroutine(CooperState state, int times)
    {
        CooperState previousState = currentState;
        bool wasDemoMode = isDemoMode;

        for (int i = 0; i < times; i++)
        {
            currentState = state;
            yield return new WaitForSeconds(0.2f);

            currentState = CooperState.White;
            yield return new WaitForSeconds(0.15f);
        }

        if (wasDemoMode)
        {
            currentState = demoState;
        }
        else if (CooperStateTracker.Instance != null)
        {
            currentState = CooperStateTracker.Instance.CurrentState;
        }
        else
        {
            currentState = previousState;
        }

        flashCoroutine = null;
    }

    #endregion
}
