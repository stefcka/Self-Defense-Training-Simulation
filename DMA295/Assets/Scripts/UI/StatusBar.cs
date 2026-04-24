using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Displays the Cooper Color Code as a circle indicator in the lower left corner.
/// The indicator changes color based on the player's Cooper state.
/// </summary>
public class StatusBar : MonoBehaviour
{
    private static StatusBar _instance;
    public static StatusBar Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<StatusBar>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Colors (boosted to compensate for post-processing desaturation)")]
    [SerializeField] private Color whiteColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Color yellowColor = new Color(1f, 1f, 0f, 0.9f);  // Pure yellow, more saturated
    [SerializeField] private Color orangeColor = new Color(1f, 0.5f, 0f, 1f);  // Pure orange, more saturated
    [SerializeField] private Color redColor = new Color(1f, 0f, 0f, 1f);       // Pure red, more saturated
    [SerializeField] private Color blackFlashColor = new Color(0.15f, 0f, 0f, 1f);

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
    [SerializeField] private float distanceFromCamera = 0.5f;
    [SerializeField] private float widthPercent = 0.8f;  // 80% of screen width
    [SerializeField] private float heightPercent = 0.2f; // 20% of screen height

    // Canvas components
    private Canvas overlayCanvas;
    private Transform cameraTransform;
    private float targetIntensity = 0f;

    // Circle indicator
    private RawImage circleIndicator;
    private Texture2D circleTexture;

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

    // Mic status indicator
    private TextMeshProUGUI micStatusText;
    private bool isMicOn = false;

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

        // Subscribe to voice activation events for mic indicator
        EventBus.Subscribe<VoiceActivatedEvent>(OnVoiceActivatedEvent);
        EventBus.Subscribe<VoiceDeactivatedEvent>(OnVoiceDeactivatedEvent);
    }

    private void OnDestroy()
    {
        if (CooperStateTracker.Instance != null)
        {
            CooperStateTracker.Instance.OnStateChanged -= OnCooperStateChanged;
        }

        EventBus.Unsubscribe<CooperStateChangedEvent>(OnCooperStateChangedEvent);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognizedEvent);
        EventBus.Unsubscribe<VoiceActivatedEvent>(OnVoiceActivatedEvent);
        EventBus.Unsubscribe<VoiceDeactivatedEvent>(OnVoiceDeactivatedEvent);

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
            Debug.LogWarning("[StatusBar] No camera found! Canvas will not be visible.");
            return;
        }

        // Calculate canvas size based on FOV and distance
        // At 0.5m with ~90 degree FOV, visible width is roughly 1m
        float visibleWidth = distanceFromCamera * 2f * Mathf.Tan(45f * Mathf.Deg2Rad);
        float visibleHeight = visibleWidth * 0.6f; // Approximate aspect ratio

        float canvasWidth = visibleWidth * widthPercent;   // 80% of visible width
        float canvasHeight = visibleHeight * heightPercent; // 20% of visible height

        // Create canvas as child of CAMERA for screen-space-like behavior
        GameObject canvasObj = new GameObject("StatusBarCanvas");
        canvasObj.transform.SetParent(cameraTransform, false);
        canvasObj.layer = LayerMask.NameToLayer("UI");

        overlayCanvas = canvasObj.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.WorldSpace;
        overlayCanvas.sortingOrder = 1000;

        // Add CanvasScaler for proper VR rendering
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        // Add graphic raycaster for interaction support
        canvasObj.AddComponent<GraphicRaycaster>();

        // Set canvas size in pixels (will be scaled down)
        RectTransform canvasRect = overlayCanvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800f, 200f);  // Horizontal bar proportions (2x height)
        canvasRect.localScale = new Vector3(canvasWidth / 800f, canvasHeight / 100f, 1f);

        // Position at bottom of view, centered horizontally
        float bottomOffset = -visibleHeight * 0.4f; // Position at bottom 20% of view
        canvasRect.localPosition = new Vector3(0f, bottomOffset, distanceFromCamera);
        canvasRect.localRotation = Quaternion.identity;

        Debug.Log($"[StatusBar] Canvas created as child of camera: {cameraTransform.name}, size: {canvasWidth}x{canvasHeight}m");

        // Create horizontal bar layout
        CreateHorizontalBarLayout(canvasObj.transform);
    }

    private void FindCamera()
    {
        // Try OVRCameraRig first (Meta XR SDK)
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            cameraTransform = cameraRig.centerEyeAnchor;
            Debug.Log($"[StatusBar] Found OVRCameraRig, using centerEyeAnchor: {cameraTransform?.name}");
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
                Debug.Log("[StatusBar] Found Building Blocks CenterEyeAnchor");
                return;
            }
        }

        // Try by name
        var centerEyeByName = GameObject.Find("CenterEyeAnchor");
        if (centerEyeByName != null)
        {
            cameraTransform = centerEyeByName.transform;
            Debug.Log("[StatusBar] Found CenterEyeAnchor by name");
            return;
        }

        // Fallback to main camera
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            Debug.Log($"[StatusBar] Using Camera.main: {cameraTransform.name}");
        }
    }

    private void PositionCanvas()
    {
        // Canvas is now parented to camera, no need to update position every frame
        // Re-parent if camera changed
        if (overlayCanvas != null && cameraTransform != null && overlayCanvas.transform.parent != cameraTransform)
        {
            overlayCanvas.transform.SetParent(cameraTransform, false);

            float visibleWidth = distanceFromCamera * 2f * Mathf.Tan(45f * Mathf.Deg2Rad);
            float visibleHeight = visibleWidth * 0.6f;
            float bottomOffset = -visibleHeight * 0.4f;

            var canvasRect = overlayCanvas.GetComponent<RectTransform>();
            canvasRect.localPosition = new Vector3(0f, bottomOffset, distanceFromCamera);
            canvasRect.localRotation = Quaternion.identity;
        }
    }

    private void CreateHorizontalBarLayout(Transform parent)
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

        // Create semi-transparent dark background for the horizontal bar
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(parent, false);
        var bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.05f, 0.05f, 0.08f, 0.85f);
        bgImage.raycastTarget = false;

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // === LEFT SECTION: Cooper Circle ===
        float circleSize = 140f;  // 2x for doubled height
        float leftMargin = 20f;

        GameObject circleObj = new GameObject("CooperCircle");
        circleObj.transform.SetParent(parent, false);

        circleIndicator = circleObj.AddComponent<RawImage>();
        circleIndicator.texture = circleTexture;
        circleIndicator.color = whiteColor;
        circleIndicator.raycastTarget = false;

        RectTransform circleRect = circleIndicator.rectTransform;
        circleRect.anchorMin = new Vector2(0f, 0.5f);
        circleRect.anchorMax = new Vector2(0f, 0.5f);
        circleRect.pivot = new Vector2(0f, 0.5f);
        circleRect.sizeDelta = new Vector2(circleSize, circleSize);
        circleRect.anchoredPosition = new Vector2(leftMargin, 0f);

        // === MIC STATUS: Next to circle ===
        float micStatusX = leftMargin + circleSize + 15f;

        GameObject micStatusObj = new GameObject("MicStatus");
        micStatusObj.transform.SetParent(parent, false);

        micStatusText = micStatusObj.AddComponent<TextMeshProUGUI>();
        micStatusText.text = "MIC OFF";
        micStatusText.fontSize = 36;  // Larger for doubled height
        micStatusText.color = new Color(0.1f, 1f, 0.1f); // Bright green for OFF (boosted to compensate for post-processing)

        // Check if voice is already active
        var voiceManager = FindAnyObjectByType<VoiceInputManager>();
        if (voiceManager != null && voiceManager.IsListening)
        {
            isMicOn = true;
            micStatusText.text = "MIC ON";
            micStatusText.color = new Color(1f, 0.1f, 0.1f); // Bright red for ON (boosted)
        }
        micStatusText.alignment = TextAlignmentOptions.Left;
        micStatusText.verticalAlignment = VerticalAlignmentOptions.Middle;
        micStatusText.raycastTarget = false;
        micStatusText.fontStyle = FontStyles.Bold;

        RectTransform micRect = micStatusText.rectTransform;
        micRect.anchorMin = new Vector2(0f, 0.5f);
        micRect.anchorMax = new Vector2(0f, 0.5f);
        micRect.pivot = new Vector2(0f, 0.5f);
        micRect.sizeDelta = new Vector2(150f, 60f);  // Larger for doubled height
        micRect.anchoredPosition = new Vector2(micStatusX, 0f);

        // === CENTER/RIGHT SECTION: Message Text Area ===
        float messageLeftEdge = micStatusX + 160f;  // Adjusted for larger mic status

        GameObject messageObj = new GameObject("MessageText");
        messageObj.transform.SetParent(parent, false);

        messageText = messageObj.AddComponent<TextMeshProUGUI>();
        messageText.text = "";
        messageText.fontSize = 32;  // Larger for doubled height
        messageText.color = Color.white;
        messageText.alignment = TextAlignmentOptions.Left;
        messageText.verticalAlignment = VerticalAlignmentOptions.Middle;
        messageText.raycastTarget = false;
        messageText.textWrappingMode = TextWrappingModes.Normal;
        messageText.overflowMode = TextOverflowModes.Ellipsis;

        RectTransform messageRect = messageText.rectTransform;
        messageRect.anchorMin = new Vector2(0f, 0f);
        messageRect.anchorMax = new Vector2(1f, 1f);
        messageRect.pivot = new Vector2(0f, 0.5f);
        messageRect.offsetMin = new Vector2(messageLeftEdge, 20f);
        messageRect.offsetMax = new Vector2(-20f, -20f);

        Debug.Log("[StatusBar] Created horizontal bar with circle, mic status, and message area");

        // Create voice dictation panel (overlays message area when active)
        CreateVoiceDictationPanel(parent, messageLeftEdge);

        // Create scan highlight panel (overlays message area when active)
        CreateScanHighlightPanel(parent, messageLeftEdge);
    }

    // Main message text area
    private TextMeshProUGUI messageText;
    private float messageTimer = 0f;
    private const float MESSAGE_DISPLAY_DURATION = 5f;

    private void CreateVoiceDictationPanel(Transform parent, float leftEdge)
    {
        // Create container panel for voice dictation display - in message area
        voiceDictationPanel = new GameObject("VoiceDictationPanel");
        voiceDictationPanel.transform.SetParent(parent, false);

        // Background for voice dictation text
        voiceDictationBackground = voiceDictationPanel.AddComponent<Image>();
        voiceDictationBackground.color = new Color(0.1f, 0.1f, 0.1f, 0.9f); // Dark neutral
        voiceDictationBackground.raycastTarget = false;

        RectTransform panelRect = voiceDictationPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(0f, 0.5f);
        panelRect.offsetMin = new Vector2(leftEdge, 15f);
        panelRect.offsetMax = new Vector2(-20f, -15f);

        // Voice dictation text
        GameObject textObj = new GameObject("VoiceText");
        textObj.transform.SetParent(voiceDictationPanel.transform, false);

        voiceDictationText = textObj.AddComponent<TextMeshProUGUI>();
        voiceDictationText.text = "";
        voiceDictationText.fontSize = 32;  // Larger for doubled height
        voiceDictationText.fontStyle = FontStyles.Normal;
        voiceDictationText.color = new Color(0.9f, 0.9f, 0.9f); // White
        voiceDictationText.alignment = TextAlignmentOptions.Left;
        voiceDictationText.verticalAlignment = VerticalAlignmentOptions.Middle;
        voiceDictationText.raycastTarget = false;
        voiceDictationText.textWrappingMode = TextWrappingModes.NoWrap;
        voiceDictationText.overflowMode = TextOverflowModes.Ellipsis;

        RectTransform textRect = voiceDictationText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 5f);
        textRect.offsetMax = new Vector2(-10f, -5f);

        // Start hidden
        voiceDictationPanel.SetActive(false);

        Debug.Log("[StatusBar] Created voice dictation display panel");
    }

    private void CreateScanHighlightPanel(Transform parent, float leftEdge)
    {
        // Create container panel for scan highlight info - in message area
        scanHighlightPanel = new GameObject("ScanHighlightPanel");
        scanHighlightPanel.transform.SetParent(parent, false);

        // Background for scan highlight info
        scanBackgroundImage = scanHighlightPanel.AddComponent<Image>();
        scanBackgroundImage.color = new Color(0.05f, 0.15f, 0.25f, 0.9f); // Dark blue tint
        scanBackgroundImage.raycastTarget = false;

        RectTransform panelRect = scanHighlightPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(0f, 0.5f);
        panelRect.offsetMin = new Vector2(leftEdge, 15f);
        panelRect.offsetMax = new Vector2(-20f, -15f);

        // Scan label text
        GameObject labelObj = new GameObject("ScanLabel");
        labelObj.transform.SetParent(scanHighlightPanel.transform, false);

        scanLabelText = labelObj.AddComponent<TextMeshProUGUI>();
        scanLabelText.text = "";
        scanLabelText.fontSize = 28;  // Larger for doubled height
        scanLabelText.fontStyle = FontStyles.Bold;
        scanLabelText.color = new Color(0.5f, 0.8f, 1f); // Light blue
        scanLabelText.alignment = TextAlignmentOptions.Left;
        scanLabelText.verticalAlignment = VerticalAlignmentOptions.Middle;
        scanLabelText.raycastTarget = false;
        scanLabelText.textWrappingMode = TextWrappingModes.Normal;

        RectTransform labelRect = scanLabelText.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(0.4f, 1f);
        labelRect.offsetMin = new Vector2(10f, 5f);
        labelRect.offsetMax = new Vector2(-5f, -5f);

        // Tactical relevance text
        GameObject tacticalObj = new GameObject("ScanTactical");
        tacticalObj.transform.SetParent(scanHighlightPanel.transform, false);

        scanTacticalText = tacticalObj.AddComponent<TextMeshProUGUI>();
        scanTacticalText.text = "";
        scanTacticalText.fontSize = 24;  // Larger for doubled height
        scanTacticalText.fontStyle = FontStyles.Italic;
        scanTacticalText.color = new Color(0.7f, 0.7f, 0.7f); // Light gray
        scanTacticalText.alignment = TextAlignmentOptions.Left;
        scanTacticalText.verticalAlignment = VerticalAlignmentOptions.Middle;
        scanTacticalText.raycastTarget = false;
        scanTacticalText.textWrappingMode = TextWrappingModes.Normal;

        RectTransform tacticalRect = scanTacticalText.rectTransform;
        tacticalRect.anchorMin = new Vector2(0.4f, 0f);
        tacticalRect.anchorMax = new Vector2(1f, 1f);
        tacticalRect.offsetMin = new Vector2(5f, 5f);
        tacticalRect.offsetMax = new Vector2(-10f, -5f);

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

        // Position canvas relative to camera (re-parent if needed)
        PositionCanvas();

        // Update Cooper state colors
        UpdateIndicator();

        // Update scan highlight display timer
        UpdateScanHighlightDisplay();

        // Update voice dictation display timer
        UpdateVoiceDictationDisplay();

        // Update message display timer
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f)
            {
                ClearMessage();
            }
        }
    }

    /// <summary>
    /// Called when a voice phrase is recognized via EventBus.
    /// </summary>
    private void OnVoicePhraseRecognizedEvent(VoicePhraseRecognizedEvent e)
    {
        ShowVoiceDictation(e.Phrase);
    }

    /// <summary>
    /// Called when voice input is activated (mic on).
    /// </summary>
    private void OnVoiceActivatedEvent(VoiceActivatedEvent e)
    {
        isMicOn = true;
        UpdateMicStatus();
        Debug.Log("[StatusBar] Mic status: ON");
    }

    /// <summary>
    /// Called when voice input is deactivated (mic off).
    /// </summary>
    private void OnVoiceDeactivatedEvent(VoiceDeactivatedEvent e)
    {
        isMicOn = false;
        UpdateMicStatus();
        Debug.Log("[StatusBar] Mic status: OFF");
    }

    /// <summary>
    /// Updates the mic status text display.
    /// </summary>
    private void UpdateMicStatus()
    {
        if (micStatusText == null) return;

        if (isMicOn)
        {
            micStatusText.text = "MIC ON";
            micStatusText.color = new Color(1f, 0.1f, 0.1f); // Bright red for ON (boosted for post-processing)
        }
        else
        {
            micStatusText.text = "MIC OFF";
            micStatusText.color = new Color(0.1f, 1f, 0.1f); // Bright green for OFF (boosted for post-processing)
        }
    }

    /// <summary>
    /// Displays a voice dictation phrase in the status bar for 3 seconds.
    /// </summary>
    public void ShowVoiceDictation(string phrase)
    {
        if (voiceDictationPanel == null || string.IsNullOrEmpty(phrase)) return;

        voiceDictationText.text = $"Player: \"{phrase}\"";

        // Reset colors
        voiceDictationBackground.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        voiceDictationText.color = new Color(0.9f, 0.9f, 0.9f);

        voiceDictationPanel.SetActive(true);
        voiceDictationTimer = VOICE_DICTATION_DURATION;

        Debug.Log($"[StatusBar] Showing voice dictation: \"{phrase}\"");
    }

    /// <summary>
    /// Displays a message in the status bar message area.
    /// </summary>
    public void ShowMessage(string text, float duration = 5f)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageTimer = duration;
    }

    /// <summary>
    /// Clears the message area.
    /// </summary>
    public void ClearMessage()
    {
        if (messageText != null)
        {
            messageText.text = "";
        }
        messageTimer = 0f;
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
                    voiceDictationBackground.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
                if (voiceDictationText != null)
                    voiceDictationText.color = new Color(0.9f, 0.9f, 0.9f);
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
    /// Disables the status bar.
    /// </summary>
    public void Disable()
    {
        if (overlayCanvas != null)
            overlayCanvas.gameObject.SetActive(false);
    }

    /// <summary>
    /// Enables the status bar.
    /// </summary>
    public void Enable()
    {
        if (overlayCanvas != null)
            overlayCanvas.gameObject.SetActive(true);
    }

    /// <summary>
    /// Gets whether the status bar is currently enabled.
    /// </summary>
    public bool IsEnabled => overlayCanvas != null && overlayCanvas.gameObject.activeSelf;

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

        Debug.Log($"[StatusBar] Showing scan highlight: {label}");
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
