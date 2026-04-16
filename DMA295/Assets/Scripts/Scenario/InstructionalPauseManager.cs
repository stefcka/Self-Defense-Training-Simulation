using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages instructional pauses that freeze the scenario at key teaching moments.
/// Displays educational content and resumes on player confirmation.
///
/// Per issue #91:
/// "Implement the instructional pause system that freezes the scenario at key
/// teaching moments to display educational content. Pauses trigger at predefined
/// scenario events."
/// </summary>
public class InstructionalPauseManager : MonoBehaviour
{
    private static InstructionalPauseManager _instance;
    public static InstructionalPauseManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<InstructionalPauseManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Settings")]
    [SerializeField] private bool pausesEnabled = true;
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float fadeOutDuration = 0.2f;

    [Header("UI References")]
    [SerializeField] private Canvas pauseCanvas;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI contentText;
    [SerializeField] private TextMeshProUGUI tipText;
    [SerializeField] private Button continueButton;
    [SerializeField] private Image backgroundPanel;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pauseSound;
    [SerializeField] private AudioClip resumeSound;

    [Header("Position Settings")]
    [SerializeField] private float distanceFromCamera = 1.5f;
    [SerializeField] private float heightOffset = 0f;

    [Header("State")]
    [SerializeField] private bool isPaused = false;
    [SerializeField] private string currentPauseId = "";

    // Camera tracking
    private Transform cameraTransform;

    // Pause definitions
    private Dictionary<string, InstructionalPause> pauseDefinitions = new Dictionary<string, InstructionalPause>();
    private HashSet<string> triggeredPauses = new HashSet<string>();

    // Events
    public event System.Action<string> OnPauseTriggered;
    public event System.Action<string> OnPauseResumed;

    [System.Serializable]
    public class InstructionalPause
    {
        public string Id;
        public string Title;
        [TextArea(3, 10)]
        public string Content;
        public string Tip;
        public AudioClip NarrationClip;
        public ScenarioState TriggerState;
        public string TriggerEvent; // Additional event trigger
        public bool CanSkip;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        InitializePauseDefinitions();
    }

    private void Start()
    {
        // Load settings
        pausesEnabled = PlayerPrefs.GetInt("InstructionalPausesEnabled", 1) == 1;

        // Subscribe to events
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<NPCStateChangedEvent>(OnNPCStateChanged);

        // Setup UI
        CreatePauseUI();

        // Initially hide
        if (pauseCanvas != null)
        {
            pauseCanvas.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<NPCStateChangedEvent>(OnNPCStateChanged);
    }

    private void Update()
    {
        // Position canvas when visible
        if (isPaused && pauseCanvas != null && pauseCanvas.gameObject.activeInHierarchy)
        {
            if (cameraTransform == null)
            {
                FindCamera();
            }
            PositionCanvas();
        }
    }

    private void FindCamera()
    {
        // Try OVRCameraRig first (Meta XR SDK)
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            cameraTransform = cameraRig.centerEyeAnchor;
            Debug.Log($"[InstructionalPause] Found OVRCameraRig, using centerEyeAnchor: {cameraTransform?.name}");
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
                Debug.Log("[InstructionalPause] Found Building Blocks CenterEyeAnchor");
                return;
            }
        }

        // Try by name
        var centerEyeByName = GameObject.Find("CenterEyeAnchor");
        if (centerEyeByName != null)
        {
            cameraTransform = centerEyeByName.transform;
            Debug.Log("[InstructionalPause] Found CenterEyeAnchor by name");
            return;
        }

        // Fallback to main camera
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            Debug.Log($"[InstructionalPause] Using Camera.main: {cameraTransform.name}");
        }
    }

    private void PositionCanvas()
    {
        if (pauseCanvas == null || cameraTransform == null) return;

        // Get camera forward direction (flattened to horizon for stability)
        Vector3 forward = cameraTransform.forward;
        forward.y = 0;
        forward.Normalize();

        // If forward is zero (looking straight up/down), use camera's forward
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = cameraTransform.forward;
        }

        // Position in front of camera at eye level
        Vector3 position = cameraTransform.position + forward * distanceFromCamera;
        position.y = cameraTransform.position.y + heightOffset;

        pauseCanvas.transform.position = position;
        pauseCanvas.transform.rotation = Quaternion.LookRotation(forward);
    }

    #region Pause Definitions

    private void InitializePauseDefinitions()
    {
        // Define all instructional pauses
        AddPauseDefinition(new InstructionalPause
        {
            Id = "arrival_intro",
            Title = "Welcome to StandGuard VR",
            Content = "You've just arrived at a bus stop to wait for your ride. " +
                     "This training scenario will present you with situations that test your " +
                     "awareness, verbal skills, and decision-making under pressure. " +
                     "Remember: your safety is the priority.",
            Tip = "Stay relaxed but alert. The bus will arrive in about 5 minutes.",
            TriggerState = ScenarioState.Arrival,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "scanning_intro",
            Title = "Situational Awareness",
            Content = "Before any encounter, it's crucial to scan your environment. " +
                     "Look for exits, obstacles, potential witnesses, and anything that " +
                     "could help or hinder you in an emergency.",
            Tip = "Look around now to identify key features of this bus stop.",
            TriggerState = ScenarioState.Scanning,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "homeless_approach",
            Title = "Pre-Incident Indicators",
            Content = "Notice how this person is approaching you. They're using what's called " +
                     "'forced teaming' - trying to create a false sense of partnership. " +
                     "This is one of the pre-incident indicators Gavin de Becker identifies.",
            Tip = "Watch for signs of manipulation: unsolicited promises, loan-sharking, too many details.",
            TriggerState = ScenarioState.Phase1_SocialViolence,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "criminal_interview",
            Title = "The Interview Phase",
            Content = "You're now in what's called the 'interview phase'. The criminal is " +
                     "assessing you as a potential target. Your body language, awareness level, " +
                     "and verbal responses all factor into their decision.",
            Tip = "Project confidence without aggression. Maintain your fence position.",
            TriggerState = ScenarioState.Phase2_Interview,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "boundary_test",
            Title = "Boundary Testing",
            Content = "Notice how they're testing your boundaries - moving closer, making demands, " +
                     "gauging your reaction. This is the moment where your response matters most.",
            Tip = "Use clear verbal boundaries. Don't yield space unnecessarily.",
            TriggerEvent = "BoundaryTestStart",
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "de_escalation",
            Title = "De-Escalation",
            Content = "You have an opportunity to de-escalate. Remember the verbal playlist: " +
                     "Ask, Tell, and if needed, use qualified cooperation. " +
                     "Your goal is to create space and time.",
            Tip = "Speak calmly but firmly. Give them a way to save face while you create distance.",
            TriggerEvent = "DeEscalationOpportunity",
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "post_incident",
            Title = "After the Incident",
            Content = "The immediate threat has passed, but this phase is important too. " +
                     "Check yourself, check your surroundings, and consider next steps. " +
                     "Should you call for help? Move to a safer location?",
            Tip = "Take a breath. The adrenaline dump may affect your judgment.",
            TriggerState = ScenarioState.PostIncident,
            CanSkip = true
        });
    }

    private void AddPauseDefinition(InstructionalPause pause)
    {
        pauseDefinitions[pause.Id] = pause;
    }

    #endregion

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        if (!pausesEnabled) return;

        // Check for state-triggered pauses
        foreach (var pause in pauseDefinitions.Values)
        {
            if (pause.TriggerState == e.NewState && !triggeredPauses.Contains(pause.Id))
            {
                TriggerPause(pause.Id);
                break; // Only one pause per state change
            }
        }
    }

    private void OnNPCStateChanged(NPCStateChangedEvent e)
    {
        if (!pausesEnabled) return;

        // Check for event-triggered pauses
        foreach (var pause in pauseDefinitions.Values)
        {
            if (!string.IsNullOrEmpty(pause.TriggerEvent) &&
                e.NewState.Contains(pause.TriggerEvent) &&
                !triggeredPauses.Contains(pause.Id))
            {
                TriggerPause(pause.Id);
                break;
            }
        }
    }

    #endregion

    #region Pause Control

    /// <summary>
    /// Triggers an instructional pause by ID.
    /// </summary>
    public void TriggerPause(string pauseId)
    {
        if (!pausesEnabled || isPaused) return;
        if (triggeredPauses.Contains(pauseId)) return;
        if (!pauseDefinitions.TryGetValue(pauseId, out InstructionalPause pause)) return;

        StartCoroutine(ExecutePause(pause));
    }

    private IEnumerator ExecutePause(InstructionalPause pause)
    {
        isPaused = true;
        currentPauseId = pause.Id;
        triggeredPauses.Add(pause.Id);

        // Freeze game
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Play pause sound (unaffected by time scale)
        PlaySound(pauseSound);

        // Show UI
        ShowPauseUI(pause);

        // Fade in
        yield return FadeIn();

        // Play narration if available
        if (pause.NarrationClip != null && audioSource != null)
        {
            audioSource.clip = pause.NarrationClip;
            audioSource.Play();
        }

        // Fire event
        OnPauseTriggered?.Invoke(pause.Id);

        // Log pause
        LogPauseEvent("PauseTriggered", pause.Id);

        Debug.Log($"[InstructionalPause] Triggered: {pause.Id}");
    }

    /// <summary>
    /// Resumes from the current pause.
    /// </summary>
    public void ResumePause()
    {
        if (!isPaused) return;

        StartCoroutine(ExecuteResume());
    }

    private IEnumerator ExecuteResume()
    {
        // Stop narration
        if (audioSource != null)
        {
            audioSource.Stop();
        }

        // Fade out
        yield return FadeOut();

        // Hide UI
        if (pauseCanvas != null)
        {
            pauseCanvas.gameObject.SetActive(false);
        }

        // Resume game
        Time.timeScale = 1f;
        AudioListener.pause = false;

        // Play resume sound
        PlaySound(resumeSound);

        // Fire event
        OnPauseResumed?.Invoke(currentPauseId);

        // Log resume
        LogPauseEvent("PauseResumed", currentPauseId);

        isPaused = false;
        currentPauseId = "";

        // Publish event bus event
        EventBus.Publish(new InstructionalPauseEndedEvent());

        Debug.Log("[InstructionalPause] Resumed");
    }

    #endregion

    #region UI

    private void CreatePauseUI()
    {
        if (pauseCanvas != null) return;

        // Find camera for positioning
        FindCamera();

        // Create canvas as child of THIS object (not the camera) - positioning happens in Update
        GameObject canvasObj = new GameObject("InstructionalPauseCanvas");
        canvasObj.transform.SetParent(transform);
        canvasObj.layer = LayerMask.NameToLayer("UI");

        pauseCanvas = canvasObj.AddComponent<Canvas>();
        pauseCanvas.renderMode = RenderMode.WorldSpace;
        pauseCanvas.sortingOrder = 100;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        canvasObj.AddComponent<GraphicRaycaster>();

        canvasGroup = canvasObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        // Set canvas size - positioning happens in Update/PositionCanvas
        var canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800, 500); // Larger for VR readability
        canvasRect.localScale = Vector3.one * 0.001f; // Scale down to meters

        Debug.Log($"[InstructionalPause] Canvas created - will position relative to camera: {cameraTransform?.name}");

        // Background panel - fill the canvas
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform);

        backgroundPanel = bgObj.AddComponent<Image>();
        backgroundPanel.color = new Color(0.15f, 0.15f, 0.2f, 0.95f); // Dark semi-transparent

        var bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(bgObj.transform);

        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 36;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;

        var titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 0.8f);
        titleRect.anchorMax = new Vector2(1, 0.95f);
        titleRect.offsetMin = new Vector2(20, 0);
        titleRect.offsetMax = new Vector2(-20, 0);

        // Content
        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(bgObj.transform);

        contentText = contentObj.AddComponent<TextMeshProUGUI>();
        contentText.fontSize = 22;
        contentText.alignment = TextAlignmentOptions.TopLeft;
        contentText.color = new Color(0.9f, 0.9f, 0.9f);
        contentText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 0.3f);
        contentRect.anchorMax = new Vector2(1, 0.75f);
        contentRect.offsetMin = new Vector2(30, 0);
        contentRect.offsetMax = new Vector2(-30, 0);

        // Tip
        GameObject tipObj = new GameObject("Tip");
        tipObj.transform.SetParent(bgObj.transform);

        tipText = tipObj.AddComponent<TextMeshProUGUI>();
        tipText.fontSize = 20;
        tipText.fontStyle = FontStyles.Italic;
        tipText.alignment = TextAlignmentOptions.Center;
        tipText.color = new Color(0.7f, 0.9f, 0.7f);
        tipText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var tipRect = tipObj.GetComponent<RectTransform>();
        tipRect.anchorMin = new Vector2(0, 0.15f);
        tipRect.anchorMax = new Vector2(1, 0.28f);
        tipRect.offsetMin = new Vector2(30, 0);
        tipRect.offsetMax = new Vector2(-30, 0);

        // Continue button
        GameObject buttonObj = new GameObject("ContinueButton");
        buttonObj.transform.SetParent(bgObj.transform);

        continueButton = buttonObj.AddComponent<Button>();
        var buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = new Color(0.2f, 0.5f, 0.2f);

        continueButton.onClick.AddListener(ResumePause);

        var buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.3f, 0.02f);
        buttonRect.anchorMax = new Vector2(0.7f, 0.12f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        // Button text
        GameObject buttonTextObj = new GameObject("Text");
        buttonTextObj.transform.SetParent(buttonObj.transform);

        var buttonText = buttonTextObj.AddComponent<TextMeshProUGUI>();
        buttonText.text = "Continue";
        buttonText.fontSize = 24;
        buttonText.alignment = TextAlignmentOptions.Center;
        buttonText.color = Color.white;

        var buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;

        // Add colliders for hand/controller raycast interaction
        UIColliderSetup.SetupCollidersInCanvas(pauseCanvas);

        pauseCanvas.gameObject.SetActive(false);
    }

    private void ShowPauseUI(InstructionalPause pause)
    {
        if (pauseCanvas == null)
        {
            Debug.LogError("[InstructionalPause] pauseCanvas is null!");
            return;
        }

        pauseCanvas.gameObject.SetActive(true);

        // Position canvas in front of player
        if (cameraTransform == null)
        {
            FindCamera();
        }
        PositionCanvas();

        Debug.Log($"[InstructionalPause] Canvas shown - world pos: {pauseCanvas.transform.position}, scale: {pauseCanvas.transform.localScale}, active: {pauseCanvas.gameObject.activeInHierarchy}");

        if (titleText != null)
            titleText.text = pause.Title;

        if (contentText != null)
            contentText.text = pause.Content;

        if (tipText != null)
            tipText.text = pause.Tip;
    }

    private IEnumerator FadeIn()
    {
        if (canvasGroup == null)
        {
            Debug.LogError("[InstructionalPause] FadeIn: canvasGroup is null!");
            yield break;
        }

        Debug.Log($"[InstructionalPause] FadeIn starting, duration={fadeInDuration}s");

        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;

        Debug.Log($"[InstructionalPause] FadeIn complete, alpha={canvasGroup.alpha}");
    }

    private IEnumerator FadeOut()
    {
        if (canvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
            yield return null;
        }
        canvasGroup.alpha = 0f;
    }

    #endregion

    #region Helpers

    private Transform GetPlayerHeadTransform()
    {
        // Try HandTrackingState first (preferred for VR)
        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            return HandTrackingState.Instance.HeadTransform;
        }

        // Try to find CenterEyeAnchor (OVR)
        var centerEye = GameObject.Find("CenterEyeAnchor");
        if (centerEye != null)
        {
            return centerEye.transform;
        }

        // Fallback to Camera.main
        if (Camera.main != null)
        {
            return Camera.main.transform;
        }

        return null;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private void LogPauseEvent(string eventType, string pauseId)
    {
        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.LogEvent(PlayerEventType.Custom, $"InstructionalPause: {eventType}",
                new Dictionary<string, string>
                {
                    { "EventType", eventType },
                    { "PauseId", pauseId }
                });
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Gets whether pauses are currently enabled.
    /// </summary>
    public bool PausesEnabled
    {
        get => pausesEnabled;
        set
        {
            pausesEnabled = value;
            PlayerPrefs.SetInt("InstructionalPausesEnabled", value ? 1 : 0);
        }
    }

    /// <summary>
    /// Gets whether currently in a pause.
    /// </summary>
    public bool IsPaused => isPaused;

    /// <summary>
    /// Resets triggered pauses (for replay).
    /// </summary>
    public void ResetTriggeredPauses()
    {
        triggeredPauses.Clear();
    }

    /// <summary>
    /// Manually triggers a custom pause with provided content.
    /// </summary>
    public void TriggerCustomPause(string id, string title, string content, string tip = "")
    {
        var pause = new InstructionalPause
        {
            Id = id,
            Title = title,
            Content = content,
            Tip = tip,
            CanSkip = true
        };

        if (!pauseDefinitions.ContainsKey(id))
        {
            pauseDefinitions[id] = pause;
        }

        TriggerPause(id);
    }

    #endregion
}
