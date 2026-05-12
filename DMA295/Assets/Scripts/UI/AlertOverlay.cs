using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Heads-Up Display for VR. Attach to a prefab with pre-configured UI elements.
/// Displays Cooper Color indicator, mic status, and info messages.
///
/// PREFAB HIERARCHY:
/// HeadsUpDisplay (this script + Canvas component)
/// ├── Background (RawImage)
/// ├── TopBorder (Image)
/// ├── CooperGlow (RawImage)
/// ├── CooperCircle (RawImage)
/// ├── MicStatus (TextMeshProUGUI)
/// ├── MessageText (TextMeshProUGUI)
/// └── InfoPanel (Image)
///     ├── Line0 (TextMeshProUGUI) - newest message (top)
///     ├── Line1 (TextMeshProUGUI)
///     ├── Line2 (TextMeshProUGUI)
///     ├── Line3 (TextMeshProUGUI)
///     └── Line4 (TextMeshProUGUI) - oldest message (bottom)
/// </summary>
public class AlertOverlay : MonoBehaviour
{
    private static AlertOverlay _instance;
    public static AlertOverlay Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<AlertOverlay>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("UI References")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private RawImage cooperCircle;
    [SerializeField] private RawImage cooperGlow;
    [SerializeField] private TextMeshProUGUI micStatusText;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private Image infoPanelBackground;
    [SerializeField] private TextMeshProUGUI[] infoLineTexts = new TextMeshProUGUI[5];

    [Header("Colors")]
    [SerializeField] private Color whiteColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Color yellowColor = new Color(1f, 1f, 0f, 0.9f);
    [SerializeField] private Color orangeColor = new Color(1f, 0.5f, 0f, 1f);
    [SerializeField] private Color redColor = new Color(1f, 0f, 0f, 1f);
    [SerializeField] private Color blackFlashColor = new Color(0.15f, 0f, 0f, 1f);

    [Header("Pulse Settings")]
    [SerializeField] private float yellowPulseRate = 1f;
    [SerializeField] private float orangePulseRate = 2f;
    [SerializeField] private float redPulseRate = 3f;
    [SerializeField] private float blackFlashRate = 5f;

    [Header("Position Settings")]
    [SerializeField] private float distanceFromCamera = 0.5f;
    [SerializeField] private float verticalOffset = -0.3f;

    [Header("Transition")]
    [SerializeField] private float transitionSpeed = 5f;
    [SerializeField] private float smoothTime = 0.2f; // lower = faster
    private Vector3 velocity = Vector3.zero; // required for SmoothDamp

    [Header("Audio")]
    [SerializeField] private AudioClip notificationSound;
    [SerializeField] private AudioSource audioSource;

    [Header("Current State (Debug)")]
    [SerializeField] private CooperState currentState = CooperState.White;
    [SerializeField] private float currentIntensity = 0f;

    // Internal state
    private Transform cameraTransform;
    private float targetIntensity = 0f;
    private bool isMicOn = false;

    // Info panel state
    private const int MAX_INFO_LINES = 5;
    private const float INFO_DISPLAY_DURATION = 20f;
    private float infoDisplayTimer = 0f;

    private struct InfoLine
    {
        public string Text;
        public Color TextColor;
        public float AddedTime;
    }
    private InfoLine[] infoLines = new InfoLine[MAX_INFO_LINES];

    // Message area
    private float messageTimer = 0f;
    private const float MESSAGE_DISPLAY_DURATION = 5f;

    // Demo mode
    private bool isDemoMode = false;
    private CooperState demoState;
    private Coroutine flashCoroutine;

    #region Unity Lifecycle

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        // Initialize info lines
        for (int i = 0; i < MAX_INFO_LINES; i++)
        {
            infoLines[i] = new InfoLine { Text = "", TextColor = Color.white, AddedTime = 0f };
        }
    }

    private void Start()
    {
        FindCamera();
        SetupAudio();
        SubscribeToEvents();

        // Start with info panel hidden
        if (infoPanel != null)
        {
            infoPanel.SetActive(false);
        }

        // Check initial mic state
        var voiceManager = FindAnyObjectByType<VoiceInputManager>();
        if (voiceManager != null && voiceManager.IsListening)
        {
            isMicOn = true;
            UpdateMicStatus();
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }

    private void Update()
    {
        if (cameraTransform == null)
        {
            FindCamera();
            if (cameraTransform == null) return;
        }

        
        UpdateCooperIndicator();
        UpdateInfoPanel();
        UpdateMessageTimer();
    }

    private void LateUpdate()
    {
        if (cameraTransform == null) return;
        PositionCanvas();
    }


    #endregion

    #region Setup

    private void FindCamera()
    {
        // Try OVRCameraRig first
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            cameraTransform = cameraRig.centerEyeAnchor;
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
                return;
            }
        }

        // Try by name
        var centerEyeByName = GameObject.Find("CenterEyeAnchor");
        if (centerEyeByName != null)
        {
            cameraTransform = centerEyeByName.transform;
            return;
        }

        // Fallback to main camera
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void SetupAudio()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.3f;

        // Generate notification beep if none assigned
        if (notificationSound == null)
        {
            notificationSound = GenerateNotificationBeep();
        }
    }

    private void SubscribeToEvents()
    {
        if (CooperStateTracker.Instance != null)
        {
            CooperStateTracker.Instance.OnStateChanged += OnCooperStateChanged;
        }

        EventBus.Subscribe<CooperStateChangedEvent>(OnCooperStateChangedEvent);
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
        EventBus.Subscribe<VoiceActivatedEvent>(OnVoiceActivated);
        EventBus.Subscribe<VoiceDeactivatedEvent>(OnVoiceDeactivated);
    }

    private void UnsubscribeFromEvents()
    {
        if (CooperStateTracker.Instance != null)
        {
            CooperStateTracker.Instance.OnStateChanged -= OnCooperStateChanged;
        }

        EventBus.Unsubscribe<CooperStateChangedEvent>(OnCooperStateChangedEvent);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
        EventBus.Unsubscribe<VoiceActivatedEvent>(OnVoiceActivated);
        EventBus.Unsubscribe<VoiceDeactivatedEvent>(OnVoiceDeactivated);
    }

    #endregion

    #region Canvas Positioning

    private void PositionCanvas()
    {
        if (canvas == null || cameraTransform == null) return;

        // Target position in front of camera (world space)
        Vector3 targetPosition = cameraTransform.position
                                 + cameraTransform.forward * distanceFromCamera
                                 + cameraTransform.up * verticalOffset;

        // Smoothly move canvas to target position
        float lerpFactor = Time.deltaTime * transitionSpeed; // higher = faster
        canvas.transform.position = Vector3.Lerp(canvas.transform.position, targetPosition, lerpFactor);

        // Smoothly rotate to face camera
        Quaternion targetRotation = Quaternion.LookRotation(canvas.transform.position - cameraTransform.position);
        canvas.transform.rotation = Quaternion.Slerp(canvas.transform.rotation, targetRotation, lerpFactor);
    }
    #endregion

    #region Cooper State Indicator

    private void UpdateCooperIndicator()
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

        // Update circle
        if (cooperCircle != null)
        {
            Color displayColor = targetColor;
            displayColor.a = currentIntensity;
            cooperCircle.color = displayColor;
        }

        // Update glow
        if (cooperGlow != null)
        {
            Color glowColor = targetColor;
            float glowPulse = (Mathf.Sin(Time.time * 2f) + 1f) / 2f;
            glowColor.a = 0.3f + glowPulse * 0.2f;
            cooperGlow.color = glowColor;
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

    #endregion

    #region Mic Status

    private void OnVoiceActivated(VoiceActivatedEvent e)
    {
        isMicOn = true;
        UpdateMicStatus();
    }

    private void OnVoiceDeactivated(VoiceDeactivatedEvent e)
    {
        isMicOn = false;
        UpdateMicStatus();
    }

    private void UpdateMicStatus()
    {
        if (micStatusText == null) return;

        if (isMicOn)
        {
            micStatusText.text = "MIC ON";
            micStatusText.color = new Color(1f, 0.1f, 0.1f);
        }
        else
        {
            micStatusText.text = "MIC OFF";
            micStatusText.color = new Color(0.1f, 1f, 0.1f);
        }
    }

    #endregion

    #region Info Panel

    private void OnVoicePhraseRecognized(VoicePhraseRecognizedEvent e)
    {
        ShowVoiceDictation(e.Phrase);
    }

    public void AddInfoLine(string text, Color color, bool playSound = true)
    {
        // Shift lines down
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

        RefreshInfoDisplay();

        // Show panel
        if (infoPanelBackground != null)
        {
            infoPanelBackground.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        }
        if (infoPanel != null)
        {
            infoPanel.SetActive(true);
        }
        infoDisplayTimer = INFO_DISPLAY_DURATION;

        // Play sound
        if (playSound && audioSource != null && notificationSound != null)
        {
            audioSource.PlayOneShot(notificationSound);
        }

        // Publish event
        EventBus.Publish(new InfoPanelMessageEvent
        {
            Message = text,
            Timestamp = Time.time
        });
    }

    private void RefreshInfoDisplay()
    {
        for (int i = 0; i < MAX_INFO_LINES && i < infoLineTexts.Length; i++)
        {
            if (infoLineTexts[i] != null)
            {
                infoLineTexts[i].text = infoLines[i].Text;
                infoLineTexts[i].color = infoLines[i].TextColor;

                // Fade older lines
                float age = Time.time - infoLines[i].AddedTime;
                float ageFade = Mathf.Clamp01(1f - (age / 10f) * 0.3f);
                var c = infoLineTexts[i].color;
                c.a = string.IsNullOrEmpty(infoLines[i].Text) ? 0f : ageFade;
                infoLineTexts[i].color = c;
            }
        }
    }

    private void UpdateInfoPanel()
    {
        if (infoDisplayTimer > 0f)
        {
            infoDisplayTimer -= Time.deltaTime;
            RefreshInfoDisplay();

            // Fade out during last second
            if (infoDisplayTimer <= 1f && infoDisplayTimer > 0f)
            {
                float alpha = infoDisplayTimer;
                if (infoPanelBackground != null)
                {
                    var c = infoPanelBackground.color;
                    c.a = 0.9f * alpha;
                    infoPanelBackground.color = c;
                }

                for (int i = 0; i < infoLineTexts.Length; i++)
                {
                    if (infoLineTexts[i] != null)
                    {
                        var c = infoLineTexts[i].color;
                        c.a *= alpha;
                        infoLineTexts[i].color = c;
                    }
                }
            }
            else if (infoDisplayTimer <= 0f)
            {
                HideInfoPanel();
            }
        }
    }

    public void ShowVoiceDictation(string phrase)
    {
        if (string.IsNullOrEmpty(phrase)) return;
        AddInfoLine($"Player: \"{phrase}\"", new Color(0.9f, 0.9f, 0.9f));
    }

    public void ShowTip(string tip)
    {
        if (string.IsNullOrEmpty(tip)) return;
        AddInfoLine(tip, new Color(0.7f, 0.9f, 0.7f));
    }

    public void ShowScanHighlight(string label, string tacticalRelevance)
    {
        string text = string.IsNullOrEmpty(tacticalRelevance)
            ? $"[SCAN] {label}"
            : $"[SCAN] {label} - {tacticalRelevance}";
        AddInfoLine(text, new Color(0.5f, 0.8f, 1f));
    }

    public void HideInfoPanel()
    {
        if (infoPanel != null)
        {
            infoPanel.SetActive(false);
        }
        infoDisplayTimer = 0f;

        for (int i = 0; i < MAX_INFO_LINES; i++)
        {
            infoLines[i] = new InfoLine { Text = "", TextColor = Color.white, AddedTime = 0f };
        }
    }

    #endregion

    #region Message Area

    public void ShowMessage(string text, float duration = 5f)
    {
        if (messageText != null)
        {
            messageText.text = text;
            messageTimer = duration;
        }
    }

    public void ClearMessage()
    {
        if (messageText != null)
        {
            messageText.text = "";
        }
        messageTimer = 0f;
    }

    private void UpdateMessageTimer()
    {
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f)
            {
                ClearMessage();
            }
        }
    }

    #endregion

    #region Demo/Tutorial

    public void SetDemoState(CooperState state)
    {
        isDemoMode = true;
        demoState = state;
        currentState = state;
    }

    public void ClearDemoState()
    {
        isDemoMode = false;
        currentState = CooperStateTracker.Instance?.CurrentState ?? CooperState.White;
    }

    public void ForceState(CooperState state)
    {
        currentState = state;
    }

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
        CooperState prev = currentState;
        bool wasDemo = isDemoMode;

        for (int i = 0; i < times; i++)
        {
            currentState = state;
            yield return new WaitForSeconds(0.2f);
            currentState = CooperState.White;
            yield return new WaitForSeconds(0.15f);
        }

        currentState = wasDemo ? demoState : (CooperStateTracker.Instance?.CurrentState ?? prev);
        flashCoroutine = null;
    }

    public bool IsDemoMode => isDemoMode;
    public CooperState CurrentDisplayState => currentState;

    #endregion

    #region Enable/Disable

    public void Disable()
    {
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    public void Enable()
    {
        if (canvas != null)
            canvas.gameObject.SetActive(true);
    }

    public bool IsEnabled => canvas != null && canvas.gameObject.activeSelf;

    #endregion

    #region Audio

    private AudioClip GenerateNotificationBeep()
    {
        int sampleRate = 44100;
        float duration = 0.15f;
        int sampleCount = (int)(sampleRate * duration);

        AudioClip clip = AudioClip.Create("NotificationBeep", sampleCount, 1, sampleRate, false);
        float[] samples = new float[sampleCount];

        float frequency = 880f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Sin(Mathf.PI * i / sampleCount);
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.5f;
        }

        clip.SetData(samples, 0);
        return clip;
    }

    #endregion
}
