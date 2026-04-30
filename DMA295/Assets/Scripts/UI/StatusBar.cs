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
    private RawImage circleGlow;
    private Texture2D circleTexture;

    // Unified info panel (for voice dictation and scan highlights)
    private GameObject infoPanel;
    private TextMeshProUGUI[] infoLineTexts;
    private Image infoBackground;
    private float infoDisplayTimer = 0f;
    private const float INFO_DISPLAY_DURATION = 20f;
    private const int MAX_INFO_LINES = 5;

    // Line history - index 0 is newest (top), index 2 is oldest (bottom)
    private struct InfoLine
    {
        public string Text;
        public Color TextColor;
        public float AddedTime;
    }
    private InfoLine[] infoLines = new InfoLine[MAX_INFO_LINES];

    [Header("Audio Cues")]
    [SerializeField] private AudioClip newMessageSound;
    private AudioSource audioSource;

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

        // Clean up procedural textures
        if (circleTexture != null) Destroy(circleTexture);
        if (glowCircleTexture != null) Destroy(glowCircleTexture);
        if (roundedRectTexture != null) Destroy(roundedRectTexture);
    }

    /// <summary>
    /// Creates a rounded rectangle texture for stylish UI backgrounds.
    /// </summary>
    private Texture2D CreateRoundedRectTexture(int width, int height, int cornerRadius)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float alpha = 1f;

                // Check corners
                if (x < cornerRadius && y < cornerRadius)
                {
                    // Bottom-left corner
                    float dist = Mathf.Sqrt((cornerRadius - x) * (cornerRadius - x) + (cornerRadius - y) * (cornerRadius - y));
                    alpha = Mathf.Clamp01(cornerRadius - dist + 1f);
                }
                else if (x >= width - cornerRadius && y < cornerRadius)
                {
                    // Bottom-right corner
                    float dist = Mathf.Sqrt((x - (width - cornerRadius - 1)) * (x - (width - cornerRadius - 1)) + (cornerRadius - y) * (cornerRadius - y));
                    alpha = Mathf.Clamp01(cornerRadius - dist + 1f);
                }
                else if (x < cornerRadius && y >= height - cornerRadius)
                {
                    // Top-left corner
                    float dist = Mathf.Sqrt((cornerRadius - x) * (cornerRadius - x) + (y - (height - cornerRadius - 1)) * (y - (height - cornerRadius - 1)));
                    alpha = Mathf.Clamp01(cornerRadius - dist + 1f);
                }
                else if (x >= width - cornerRadius && y >= height - cornerRadius)
                {
                    // Top-right corner
                    float dist = Mathf.Sqrt((x - (width - cornerRadius - 1)) * (x - (width - cornerRadius - 1)) + (y - (height - cornerRadius - 1)) * (y - (height - cornerRadius - 1)));
                    alpha = Mathf.Clamp01(cornerRadius - dist + 1f);
                }

                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        texture.wrapMode = TextureWrapMode.Clamp;
        return texture;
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

    private Texture2D roundedRectTexture;
    private Texture2D glowCircleTexture;

    private void CreateHorizontalBarLayout(Transform parent)
    {
        // Create a circle texture with glow effect
        int textureSize = 128;
        circleTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        glowCircleTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);

        int centerX = textureSize / 2;
        int centerY = textureSize / 2;
        float radius = textureSize / 2f - 8f;
        float glowRadius = textureSize / 2f - 2f;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float dist = Mathf.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));

                // Main circle with soft edge
                if (dist <= radius - 2f)
                {
                    circleTexture.SetPixel(x, y, Color.white);
                }
                else if (dist <= radius + 2f)
                {
                    float alpha = 1f - (dist - (radius - 2f)) / 4f;
                    circleTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                else
                {
                    circleTexture.SetPixel(x, y, Color.clear);
                }

                // Glow circle (larger, softer)
                if (dist <= glowRadius)
                {
                    float glowAlpha = 1f - (dist / glowRadius);
                    glowAlpha = glowAlpha * glowAlpha * 0.6f; // Quadratic falloff
                    glowCircleTexture.SetPixel(x, y, new Color(1f, 1f, 1f, glowAlpha));
                }
                else
                {
                    glowCircleTexture.SetPixel(x, y, Color.clear);
                }
            }
        }
        circleTexture.Apply();
        glowCircleTexture.Apply();

        // Create rounded rectangle texture for backgrounds
        roundedRectTexture = CreateRoundedRectTexture(256, 64, 16);

        // Create stylish gradient background for the horizontal bar
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(parent, false);
        var bgImage = bgObj.AddComponent<RawImage>();
        bgImage.texture = roundedRectTexture;
        bgImage.color = new Color(0.08f, 0.08f, 0.12f, 0.92f);
        bgImage.raycastTarget = false;

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(5f, 5f);
        bgRect.offsetMax = new Vector2(-5f, -5f);

        // Add subtle border/highlight on top edge
        GameObject borderObj = new GameObject("TopBorder");
        borderObj.transform.SetParent(parent, false);
        var borderImage = borderObj.AddComponent<Image>();
        borderImage.color = new Color(0.3f, 0.4f, 0.5f, 0.3f);
        borderImage.raycastTarget = false;

        RectTransform borderRect = borderObj.GetComponent<RectTransform>();
        borderRect.anchorMin = new Vector2(0f, 1f);
        borderRect.anchorMax = new Vector2(1f, 1f);
        borderRect.pivot = new Vector2(0.5f, 1f);
        borderRect.sizeDelta = new Vector2(-20f, 2f);
        borderRect.anchoredPosition = new Vector2(0f, -8f);

        // === LEFT SECTION: Cooper Circle with Glow ===
        float circleSize = 120f;
        float glowSize = 160f;
        float leftMargin = 25f;

        // Glow behind circle
        GameObject glowObj = new GameObject("CooperGlow");
        glowObj.transform.SetParent(parent, false);

        circleGlow = glowObj.AddComponent<RawImage>();
        circleGlow.texture = glowCircleTexture;
        circleGlow.color = new Color(1f, 1f, 1f, 0.4f);
        circleGlow.raycastTarget = false;

        RectTransform glowRect = circleGlow.rectTransform;
        glowRect.anchorMin = new Vector2(0f, 0.5f);
        glowRect.anchorMax = new Vector2(0f, 0.5f);
        glowRect.pivot = new Vector2(0f, 0.5f);
        glowRect.sizeDelta = new Vector2(glowSize, glowSize);
        glowRect.anchoredPosition = new Vector2(leftMargin - (glowSize - circleSize) / 2f, 0f);

        // Main circle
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

        // Create unified info panel (for voice dictation and scan highlights)
        CreateInfoPanel(parent, messageLeftEdge);
    }

    // Main message text area
    private TextMeshProUGUI messageText;
    private float messageTimer = 0f;
    private const float MESSAGE_DISPLAY_DURATION = 5f;

    private void CreateInfoPanel(Transform parent, float leftEdge)
    {
        // Create unified info panel for voice dictation and scan highlights
        infoPanel = new GameObject("InfoPanel");
        infoPanel.transform.SetParent(parent, false);

        // Background
        infoBackground = infoPanel.AddComponent<Image>();
        infoBackground.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        infoBackground.raycastTarget = false;

        RectTransform panelRect = infoPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(0f, 0.5f);
        panelRect.offsetMin = new Vector2(leftEdge, 5f);
        panelRect.offsetMax = new Vector2(-20f, -5f);

        // Create MAX_INFO_LINES text lines (top to bottom: newest to oldest)
        infoLineTexts = new TextMeshProUGUI[MAX_INFO_LINES];
        float lineHeight = 1f / MAX_INFO_LINES;
        for (int i = 0; i < MAX_INFO_LINES; i++)
        {
            GameObject lineObj = new GameObject($"Line{i}");
            lineObj.transform.SetParent(infoPanel.transform, false);

            var lineText = lineObj.AddComponent<TextMeshProUGUI>();
            lineText.text = "";
            lineText.fontSize = 13;
            lineText.fontStyle = FontStyles.Normal;
            lineText.color = new Color(0.9f, 0.9f, 0.9f);
            lineText.alignment = TextAlignmentOptions.Left;
            lineText.verticalAlignment = VerticalAlignmentOptions.Middle;
            lineText.raycastTarget = false;
            lineText.textWrappingMode = TextWrappingModes.Normal;
            lineText.overflowMode = TextOverflowModes.Overflow;

            RectTransform lineRect = lineText.rectTransform;
            // Position from top to bottom (i=0 at top, i=2 at bottom)
            float topAnchor = 1f - (i * lineHeight);
            float bottomAnchor = 1f - ((i + 1) * lineHeight);
            lineRect.anchorMin = new Vector2(0f, bottomAnchor);
            lineRect.anchorMax = new Vector2(1f, topAnchor);
            lineRect.offsetMin = new Vector2(10f, 2f);
            lineRect.offsetMax = new Vector2(-10f, -2f);

            infoLineTexts[i] = lineText;
        }

        // Initialize line history
        for (int i = 0; i < MAX_INFO_LINES; i++)
        {
            infoLines[i] = new InfoLine { Text = "", TextColor = Color.white, AddedTime = 0f };
        }

        // Create audio source for message sounds
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D audio
        audioSource.volume = 0.3f;

        // Load default message sound from Resources, or generate a simple beep
        if (newMessageSound == null)
        {
            newMessageSound = Resources.Load<AudioClip>("Audio/UI/MessageNotification");
        }
        if (newMessageSound == null)
        {
            newMessageSound = GenerateNotificationBeep();
        }

        // Start hidden
        infoPanel.SetActive(false);

        Debug.Log($"[StatusBar] Created unified info panel with {MAX_INFO_LINES} lines");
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

        // Update unified info panel display timer
        UpdateInfoPanel();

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
    /// Adds a new line to the info panel, pushing older lines down.
    /// </summary>
    public void AddInfoLine(string text, Color color, bool playSound = true)
    {
        // Shift lines down (oldest falls off)
        for (int i = MAX_INFO_LINES - 1; i > 0; i--)
        {
            infoLines[i] = infoLines[i - 1];
        }

        // Add new line at top
        infoLines[0] = new InfoLine
        {
            Text = text,
            TextColor = color,
            AddedTime = Time.time
        };

        // Update display
        RefreshInfoDisplay();

        // Show panel and reset timer
        infoBackground.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        infoPanel.SetActive(true);
        infoDisplayTimer = INFO_DISPLAY_DURATION;

        // Play notification beep
        if (playSound && audioSource != null && newMessageSound != null)
        {
            audioSource.PlayOneShot(newMessageSound);
        }

        // Publish event for logging (Discord webhook, etc.)
        EventBus.Publish(new InfoPanelMessageEvent
        {
            Message = text,
            Timestamp = Time.time
        });
    }

    /// <summary>
    /// Generates a simple notification beep procedurally.
    /// </summary>
    private AudioClip GenerateNotificationBeep()
    {
        int sampleRate = 44100;
        float duration = 0.15f; // Short beep
        int sampleCount = (int)(sampleRate * duration);

        AudioClip clip = AudioClip.Create("NotificationBeep", sampleCount, 1, sampleRate, false);
        float[] samples = new float[sampleCount];

        float frequency = 880f; // A5 note - pleasant notification tone

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            // Sine wave with envelope (fade in/out)
            float envelope = Mathf.Sin(Mathf.PI * i / sampleCount); // Smooth envelope
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.5f;
        }

        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Refreshes the info panel text display from the line history.
    /// </summary>
    private void RefreshInfoDisplay()
    {
        for (int i = 0; i < MAX_INFO_LINES; i++)
        {
            if (infoLineTexts[i] != null)
            {
                infoLineTexts[i].text = infoLines[i].Text;
                infoLineTexts[i].color = infoLines[i].TextColor;

                // Fade older lines slightly
                float age = Time.time - infoLines[i].AddedTime;
                float ageFade = Mathf.Clamp01(1f - (age / 10f) * 0.3f); // Fade to 70% over 10 seconds
                var color = infoLineTexts[i].color;
                color.a = string.IsNullOrEmpty(infoLines[i].Text) ? 0f : ageFade;
                infoLineTexts[i].color = color;
            }
        }
    }

    /// <summary>
    /// Displays a voice dictation phrase in the info panel.
    /// </summary>
    public void ShowVoiceDictation(string phrase)
    {
        if (infoPanel == null || string.IsNullOrEmpty(phrase)) return;

        // Voice dictation style - light gray text
        Color voiceColor = new Color(0.9f, 0.9f, 0.9f);
        AddInfoLine($"Player: \"{phrase}\"", voiceColor);

        Debug.Log($"[StatusBar] Showing voice dictation: \"{phrase}\"");
    }

    /// <summary>
    /// Displays a tip/instructional message in the info panel.
    /// </summary>
    public void ShowTip(string tip)
    {
        if (infoPanel == null || string.IsNullOrEmpty(tip)) return;

        // Tip style - green text (matches original instructional pause tip color)
        Color tipColor = new Color(0.7f, 0.9f, 0.7f);
        AddInfoLine($"{tip}", tipColor);

        Debug.Log($"[StatusBar] Showing tip: \"{tip}\"");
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
    /// Hides the info panel and clears all lines.
    /// </summary>
    public void HideInfoPanel()
    {
        if (infoPanel != null)
        {
            infoPanel.SetActive(false);
        }
        infoDisplayTimer = 0f;

        // Clear all lines
        for (int i = 0; i < MAX_INFO_LINES; i++)
        {
            infoLines[i] = new InfoLine { Text = "", TextColor = Color.white, AddedTime = 0f };
        }
    }

    /// <summary>
    /// Legacy method - provided for API compatibility.
    /// </summary>
    public void HideVoiceDictation()
    {
        // No-op - lines auto-fade now
    }

    /// <summary>
    /// Updates the unified info panel display timer with fade out.
    /// </summary>
    private void UpdateInfoPanel()
    {
        if (infoDisplayTimer > 0f)
        {
            infoDisplayTimer -= Time.deltaTime;

            // Refresh display to update age-based fading
            RefreshInfoDisplay();

            // Fade out entire panel during last 1 second
            if (infoDisplayTimer <= 1f && infoDisplayTimer > 0f)
            {
                float alpha = infoDisplayTimer / 1f;
                if (infoBackground != null)
                {
                    var bgColor = infoBackground.color;
                    bgColor.a = 0.9f * alpha;
                    infoBackground.color = bgColor;
                }

                // Also fade all text lines
                for (int i = 0; i < MAX_INFO_LINES; i++)
                {
                    if (infoLineTexts[i] != null)
                    {
                        var color = infoLineTexts[i].color;
                        color.a *= alpha;
                        infoLineTexts[i].color = color;
                    }
                }
            }
            else if (infoDisplayTimer <= 0f)
            {
                HideInfoPanel();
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

        // Update glow to match (with pulsing intensity)
        if (circleGlow != null)
        {
            Color glowColor = targetColor;
            float glowPulse = (Mathf.Sin(Time.time * 2f) + 1f) / 2f;
            glowColor.a = 0.3f + glowPulse * 0.2f;
            circleGlow.color = glowColor;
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
    /// Displays scan highlight info in the unified info panel.
    /// </summary>
    /// <param name="label">The label text (e.g., "Building", "Exit Route")</param>
    /// <param name="tacticalRelevance">The tactical relevance description</param>
    public void ShowScanHighlight(string label, string tacticalRelevance)
    {
        if (infoPanel == null)
        {
            Debug.LogWarning($"[StatusBar] ShowScanHighlight called but infoPanel is NULL! Label: {label}");
            return;
        }

        // Scan highlight style - cyan/blue text
        Color scanColor = new Color(0.5f, 0.8f, 1f);

        // Combine label and tactical relevance if provided
        string displayText = string.IsNullOrEmpty(tacticalRelevance)
            ? $"[SCAN] {label}"
            : $"[SCAN] {label} - {tacticalRelevance}";

        AddInfoLine(displayText, scanColor);

        Debug.Log($"[StatusBar] === SCAN HIGHLIGHT === {displayText}");
    }

    /// <summary>
    /// Legacy method - provided for API compatibility.
    /// </summary>
    public void HideScanHighlight()
    {
        // No-op - lines auto-fade now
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

/// <summary>
/// Event published when a message is added to the info panel.
/// </summary>
public struct InfoPanelMessageEvent
{
    public string Message;
    public float Timestamp;
}
