using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using Meta.WitAi.Dictation;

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

    [Header("Voice Commands")]
    [SerializeField] private string[] startScenarioPhrases = { "start scenario", "start", "begin", "let's go", "ready" };
    [SerializeField] private DictationService dictationService;
    [SerializeField] private bool voiceCommandsEnabled = true;

    [Header("State")]
    [SerializeField] private bool isPaused = false;
    [SerializeField] private string currentPauseId = "";
    [SerializeField] private float inputBlockDuration = 0.5f; // Delay before accepting dismiss input

    // Camera tracking
    private Transform cameraTransform;

    // Voice command state
    private bool isListeningForVoice = false;

    // Input blocking to prevent accidental dismissal
    private float pauseStartRealTime;
    private bool canAcceptDismissInput => Time.realtimeSinceStartup - pauseStartRealTime > inputBlockDuration;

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
        public bool ShowTipOnly; // If true, show tip without freezing time
        public float AutoResumeAfter; // If > 0, auto-resume after this many seconds (uses realtime)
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

        // Ensure we have an AudioSource for narration
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D audio for narration
            audioSource.ignoreListenerPause = true; // Play during Time.timeScale = 0
        }

        // Setup voice recognition
        SetupVoiceRecognition();

        // Note: Canvas UI no longer created - tips now display in StatusBar info panel
    }

    /// <summary>
    /// Sets up voice recognition for "start scenario" command.
    /// </summary>
    private void SetupVoiceRecognition()
    {
        if (!voiceCommandsEnabled)
        {
            Debug.Log("[InstructionalPause] Voice commands disabled");
            return;
        }

        // Try to find DictationService
        if (dictationService == null)
        {
            dictationService = FindAnyObjectByType<DictationService>();
        }

        if (dictationService == null)
        {
            Debug.LogWarning("[InstructionalPause] No DictationService found. Voice commands for 'Start Scenario' won't work. " +
                "Add [BuildingBlock] Dictation to scene.");
            return;
        }

        // Subscribe to dictation events
        if (dictationService.DictationEvents != null)
        {
            dictationService.DictationEvents.OnFullTranscription.AddListener(OnVoiceTranscription);
            dictationService.DictationEvents.OnPartialTranscription.AddListener(OnVoiceTranscription);
            Debug.Log("[InstructionalPause] Voice commands enabled. Say 'Start Scenario' to begin.");
        }
        else
        {
            Debug.LogWarning("[InstructionalPause] DictationService.DictationEvents is null");
        }
    }

    /// <summary>
    /// Handles voice transcription for "start scenario" command.
    /// </summary>
    private void OnVoiceTranscription(string transcription)
    {
        if (!isPaused || !voiceCommandsEnabled || string.IsNullOrEmpty(transcription))
            return;

        Debug.Log($"[InstructionalPause] Voice transcription received: \"{transcription}\"");

        string lower = transcription.ToLower().Trim();

        // Check for any of the start phrases
        foreach (var phrase in startScenarioPhrases)
        {
            if (lower.Contains(phrase.ToLower()))
            {
                Debug.Log($"[InstructionalPause] Voice command matched: '{phrase}' in '{transcription}' - Dismissing pause!");

                // If resuming from arrival_start, trigger scanning_intro after a delay
                bool wasArrivalStart = currentPauseId == "arrival_start";

                ResumePause();

                if (wasArrivalStart)
                {
                    StartCoroutine(StartScanningAfterDelay(1f));
                }
                return;
            }
        }
    }

    /// <summary>
    /// Starts voice listening for pause dismissal.
    /// </summary>
    private void StartVoiceListening()
    {
        if (!voiceCommandsEnabled)
        {
            Debug.Log("[InstructionalPause] Voice commands disabled");
            return;
        }

        isListeningForVoice = true;

        // Activate VoiceInputManager which handles MetaDictationBackend
        var voiceInputManager = FindAnyObjectByType<VoiceInputManager>();
        if (voiceInputManager != null)
        {
            voiceInputManager.ActivateVoice();
            Debug.Log("[InstructionalPause] Activated VoiceInputManager for pause");
        }

        // Also activate dictation service directly as backup
        if (dictationService != null)
        {
            dictationService.Activate();
        }

        Debug.Log("[InstructionalPause] Voice listening STARTED - Say 'Start Scenario' to begin");
    }

    /// <summary>
    /// Stops voice listening.
    /// </summary>
    private void StopVoiceListening()
    {
        if (!isListeningForVoice)
            return;

        isListeningForVoice = false;

        // Note: Don't deactivate VoiceInputManager here as it should keep running
        // Only deactivate the direct dictation service if we activated it
        if (dictationService != null)
        {
            dictationService.Deactivate();
        }

        Debug.Log("[InstructionalPause] Voice listening STOPPED");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<NPCStateChangedEvent>(OnNPCStateChanged);
    }

    private void Update()
    {
        // Check for button press to resume when paused
        if (isPaused)
        {
            // Direct controller input - any button dismisses the pause
            // Only accept input after a short delay to prevent accidental dismissal
            if (canAcceptDismissInput &&
                (OVRInput.GetDown(OVRInput.Button.One) ||          // A button
                OVRInput.GetDown(OVRInput.Button.Two) ||          // B button
                OVRInput.GetDown(OVRInput.Button.Three) ||        // X button
                OVRInput.GetDown(OVRInput.Button.Four) ||         // Y button
                OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger) ||   // Either trigger
                OVRInput.GetDown(OVRInput.Button.SecondaryIndexTrigger) ||
                OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger) ||    // Either grip
                OVRInput.GetDown(OVRInput.Button.SecondaryHandTrigger)))
            {
                Debug.Log("[InstructionalPause] Dismissed via controller button press");
                ResumePause();
            }
        }
    }

    private void FindCamera()
    {
        // Try OVRCameraRig first (Meta XR SDK)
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
        // Define all instructional pauses with narration clips loaded from Resources
        AddPauseDefinition(new InstructionalPause
        {
            Id = "arrival_intro",
            Title = "Welcome to StandGuard VR",
            Content = "You've arrived at a bus stop to wait for your ride.",
            Tip = "This scenario tests your awareness and decision-making.",
            TriggerState = ScenarioState.Arrival,
            CanSkip = true,
            ShowTipOnly = true // Don't freeze, auto-advance to arrival_start after delay
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "arrival_start",
            Title = "Say \"START SCENARIO\".",
            Content = " ",
            Tip = " ",
            TriggerState = ScenarioState.None, // Triggered manually after arrival_intro
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "scanning_intro",
            Title = "Situational Awareness",
            Content = "Scan your environment. " +
                     "Look for exits, obstacles, and things that " +
                     "could help or hinder you in an emergency.",
            Tip = "Do a 360 degree 'lifeguard scan' now.",
            NarrationClip = LoadNarrationClip("N_First Cooper Transition_1"),
            TriggerState = ScenarioState.Scanning,
            CanSkip = true,
            ShowTipOnly = true // Don't freeze time, just show the tip
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "pedestrian_intro1",
            Title = "Distance Awareness",
            Content = "The colored rings show safe distances from others.",
            Tip = "Green = safe, Yellow = reactionary gap, Red = danger.",
            //NarrationClip = LoadNarrationClip("N_Boundary Testing_2"),
            TriggerState = ScenarioState.Pedestrian,
            ShowTipOnly = true,
            //AutoResumeAfter = 2f // Auto-continue after 2 seconds
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "pedestrian_intro2",
            Title = "Distance Awareness",
            Content = "Stay outside the green ring.",
            Tip = "Green = safe, Yellow = reactionary gap, Red = danger.",
            NarrationClip = LoadNarrationClip("N_Boundary Testing_2"),
            TriggerState = ScenarioState.None, // Triggered after pedestrian_intro1
            ShowTipOnly = true,
            AutoResumeAfter = 2f // Auto-continue after 2 seconds
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "old_lady_intro",
            Title = "Situational Awareness",
            Content = "Be aware of your environment and other people in it to identify potential threats.",
            Tip = "Look around now...",
            NarrationClip = LoadNarrationClip("N_First Cooper Transition_1"),
            TriggerState = ScenarioState.OldLadyArrival,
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
            NarrationClip = LoadNarrationClip("N_First De Becker Signal_1"),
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
            NarrationClip = LoadNarrationClip("N_Physical Threat_1"),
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
            NarrationClip = LoadNarrationClip("N_Boundary Testing_1"),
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
            NarrationClip = LoadNarrationClip("N_Verbal Playlist Prompt_1"),
            TriggerEvent = "DeEscalationOpportunity",
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "bystander_opportunity",
            Title = "Bystander Intervention",
            Content = "There's an opportunity to help someone else. The elderly woman is being " +
                     "harassed. You can choose to intervene, delegate to others, or document " +
                     "what's happening.",
            Tip = "Consider the 5 D's: Direct, Distract, Delegate, Delay, Document.",
            NarrationClip = LoadNarrationClip("N_Bystander Opportunity_1"),
            TriggerEvent = "BystanderOpportunity",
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

    /// <summary>
    /// Loads a narration clip from Resources/Audio/Narration/InstructionalPauses.
    /// </summary>
    private AudioClip LoadNarrationClip(string clipName)
    {
        string path = $"Audio/Narration/InstructionalPauses/{clipName}";
        var clip = Resources.Load<AudioClip>(path);
        if (clip == null)
        {
            Debug.LogWarning($"[InstructionalPause] Narration clip not found: {path}");
        }
        else
        {
            Debug.Log($"[InstructionalPause] Loaded narration clip: {clipName}");
        }
        return clip;
    }

    private void AddPauseDefinition(InstructionalPause pause)
    {
        pauseDefinitions[pause.Id] = pause;
    }

    #endregion

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        Debug.Log($"[InstructionalPause] State changed: {e.PreviousState} -> {e.NewState}, pausesEnabled={pausesEnabled}, isPaused={isPaused}");

        if (!pausesEnabled)
        {
            Debug.Log("[InstructionalPause] Pauses disabled, skipping");
            return;
        }

        // Check for state-triggered pauses
        foreach (var pause in pauseDefinitions.Values)
        {
            if (pause.TriggerState == e.NewState)
            {
                bool alreadyTriggered = triggeredPauses.Contains(pause.Id);
                Debug.Log($"[InstructionalPause] Found pause '{pause.Id}' for state {e.NewState}, alreadyTriggered={alreadyTriggered}");

                if (!alreadyTriggered)
                {
                    TriggerPause(pause.Id);
                    break; // Only one pause per state change
                }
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
        Debug.Log($"[InstructionalPause] TriggerPause('{pauseId}') called - pausesEnabled={pausesEnabled}, isPaused={isPaused}");

        if (!pausesEnabled || isPaused)
        {
            Debug.Log($"[InstructionalPause] TriggerPause blocked: pausesEnabled={pausesEnabled}, isPaused={isPaused}");
            return;
        }
        if (triggeredPauses.Contains(pauseId))
        {
            Debug.Log($"[InstructionalPause] TriggerPause blocked: already triggered");
            return;
        }
        if (!pauseDefinitions.TryGetValue(pauseId, out InstructionalPause pause))
        {
            Debug.Log($"[InstructionalPause] TriggerPause blocked: pause definition not found");
            return;
        }

        Debug.Log($"[InstructionalPause] Starting pause: {pauseId}");
        StartCoroutine(ExecutePause(pause));
    }

    private IEnumerator DelayedTriggerPause(string pauseId, float delay)
    {
        yield return new WaitForSeconds(delay);
        TriggerPause(pauseId);
    }

    private IEnumerator StartScanningAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        // Advance to Scanning state
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.TransitionTo(ScenarioState.Scanning);
            Debug.Log("[InstructionalPause] Advanced to Scanning state");
        }

        // The scanning_intro tip will be triggered by the state change event
    }

    private IEnumerator ExecutePause(InstructionalPause pause)
    {
        currentPauseId = pause.Id;
        triggeredPauses.Add(pause.Id);

        // ShowTipOnly: just display the tip without freezing
        if (pause.ShowTipOnly)
        {
            // Post tip to StatusBar
            if (!string.IsNullOrEmpty(pause.Tip) && StatusBar.Instance != null)
            {
                StatusBar.Instance.ShowTip($"{pause.Title}: {pause.Content} {pause.Tip}");
            }

            // Play narration if available
            if (pause.NarrationClip != null && audioSource != null)
            {
                audioSource.clip = pause.NarrationClip;
                audioSource.Play();
            }

            // Log and fire event
            LogPauseEvent("TipShown", pause.Id);
            OnPauseTriggered?.Invoke(pause.Id);

            // Chain arrival_intro -> arrival_start with 1 second delay
            if (pause.Id == "arrival_intro")
            {
                StartCoroutine(DelayedTriggerPause("arrival_start", 1f));
            }

            // Chain pedestrian_intro1 -> pedestrian_intro2 with 1 second delay
            if (pause.Id == "pedestrian_intro1")
            {
                StartCoroutine(DelayedTriggerPause("pedestrian_intro2", 1f));
            }

            currentPauseId = "";
            yield break;
        }

        // Full pause behavior
        isPaused = true;
        pauseStartRealTime = Time.realtimeSinceStartup; // Block input for a short delay

        // Wait for camera to be properly initialized (not at origin)
        FindCamera();
        int waitFrames = 0;
        while (cameraTransform != null && cameraTransform.position.magnitude < 0.1f && waitFrames < 60)
        {
            yield return null;
            waitFrames++;
        }

        // Freeze game
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Play pause sound (unaffected by time scale)
        PlaySound(pauseSound);

        // Post tip to StatusBar
        if (!string.IsNullOrEmpty(pause.Tip) && StatusBar.Instance != null)
        {
            StatusBar.Instance.ShowTip($"{pause.Title}: {pause.Content} {pause.Tip}");
        }

        // Play narration if available
        if (pause.NarrationClip != null && audioSource != null)
        {
            audioSource.clip = pause.NarrationClip;
            audioSource.Play();
        }

        // Start voice recognition for "start scenario" command
        StartVoiceListening();

        // Auto-resume after delay if configured
        if (pause.AutoResumeAfter > 0f)
        {
            StartCoroutine(AutoResumeAfterDelay(pause.AutoResumeAfter));
        }

        // Fire event
        OnPauseTriggered?.Invoke(pause.Id);

        // Log pause
        LogPauseEvent("PauseTriggered", pause.Id);
    }

    private IEnumerator AutoResumeAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (isPaused)
        {
            ResumePause();
        }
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
        // Stop voice listening
        StopVoiceListening();

        // Stop narration
        if (audioSource != null)
        {
            audioSource.Stop();
        }

        // Resume game (tip in StatusBar will auto-fade via normal timer)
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

        yield return null;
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
        canvasObj.transform.SetParent(transform, false);
        canvasObj.layer = LayerMask.NameToLayer("UI");

        pauseCanvas = canvasObj.AddComponent<Canvas>();
        pauseCanvas.renderMode = RenderMode.WorldSpace;
        pauseCanvas.sortingOrder = 100;

        // Set worldCamera for proper WorldSpace rendering in VR
        if (cameraTransform != null)
        {
            var cam = cameraTransform.GetComponent<Camera>();
            if (cam != null)
            {
                pauseCanvas.worldCamera = cam;
            }
        }

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        canvasObj.AddComponent<GraphicRaycaster>();

        canvasGroup = canvasObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        // Set canvas size - positioning happens in Update/PositionCanvas
        var canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800, 500); // Larger for VR readability
        canvasRect.localScale = Vector3.one * 0.001f; // Scale down to meters
        canvasRect.localPosition = Vector3.zero; // Ensure at parent origin

        // Add collider to CANVAS object for reliable raycast (not child with stretch anchors)
        canvasObj.layer = LayerMask.NameToLayer("Default"); // Change from UI to Default for Physics.Raycast
        var canvasCollider = canvasObj.AddComponent<BoxCollider>();
        canvasCollider.size = new Vector3(800f, 500f, 50f); // Match canvas sizeDelta, thick Z for reliable detection
        canvasCollider.center = Vector3.zero;

        // Make canvas clickable
        var canvasButton = canvasObj.AddComponent<Button>();
        canvasButton.onClick.AddListener(ResumePause);

        Debug.Log($"[InstructionalPause] Canvas collider - size: {canvasCollider.size}, worldScale: {canvasObj.transform.lossyScale}");

        // Background panel - fill the canvas (visual only)
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);  // worldPositionStays = false

        backgroundPanel = bgObj.AddComponent<Image>();
        backgroundPanel.color = new Color(0.15f, 0.15f, 0.2f, 0.95f); // Dark semi-transparent

        var bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(bgObj.transform, false);

        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 48;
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
        contentObj.transform.SetParent(bgObj.transform, false);

        contentText = contentObj.AddComponent<TextMeshProUGUI>();
        contentText.fontSize = 36;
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
        tipObj.transform.SetParent(bgObj.transform, false);

        tipText = tipObj.AddComponent<TextMeshProUGUI>();
        tipText.fontSize = 30;
        tipText.fontStyle = FontStyles.Italic;
        tipText.alignment = TextAlignmentOptions.Center;
        tipText.color = new Color(0.7f, 0.9f, 0.7f);
        tipText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var tipRect = tipObj.GetComponent<RectTransform>();
        tipRect.anchorMin = new Vector2(0, 0.15f);
        tipRect.anchorMax = new Vector2(1, 0.28f);
        tipRect.offsetMin = new Vector2(30, 0);
        tipRect.offsetMax = new Vector2(-30, 0);

        // Continue button (visual indicator - whole panel is clickable)
        GameObject buttonObj = new GameObject("ContinueButton");
        buttonObj.transform.SetParent(bgObj.transform, false);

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
        buttonTextObj.transform.SetParent(buttonObj.transform, false);

        var buttonText = buttonTextObj.AddComponent<TextMeshProUGUI>();
        buttonText.text = "Press any button to continue";
        buttonText.fontSize = 28;
        buttonText.alignment = TextAlignmentOptions.Center;
        buttonText.color = Color.white;

        var buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;

        pauseCanvas.gameObject.SetActive(false);
    }

    private void ShowPauseUI(InstructionalPause pause)
    {
        if (pauseCanvas == null) return;

        pauseCanvas.gameObject.SetActive(true);

        // Position canvas in front of player
        if (cameraTransform == null)
        {
            FindCamera();
        }
        PositionCanvas();

        // Debug: verify collider setup on CANVAS (not background)
        var canvasCollider = pauseCanvas?.GetComponent<BoxCollider>();
        var canvasButton = pauseCanvas?.GetComponent<Button>();
        if (canvasCollider != null)
        {
            Vector3 worldSize = Vector3.Scale(canvasCollider.size, pauseCanvas.transform.lossyScale);
            Bounds worldBounds = canvasCollider.bounds;
            Debug.Log($"[InstructionalPause] Panel shown - collider size: {canvasCollider.size}, " +
                      $"worldSize: {worldSize:F3}m, hasButton: {canvasButton != null}, " +
                      $"layer: {pauseCanvas.gameObject.layer}, " +
                      $"worldPos: {pauseCanvas.transform.position:F2}, " +
                      $"worldBounds: center={worldBounds.center:F2}, size={worldBounds.size:F3}");
        }
        else
        {
            Debug.LogError("[InstructionalPause] Canvas collider is NULL!");
        }

        if (titleText != null)
            titleText.text = pause.Title;

        if (contentText != null)
            contentText.text = pause.Content;

        if (tipText != null)
            tipText.text = pause.Tip;

        // Hide continue button for arrival pauses (voice/button press only, no visual button)
        if (continueButton != null)
        {
            bool isArrivalPause = pause.Id == "arrival_intro" || pause.Id == "arrival_start";
            continueButton.gameObject.SetActive(!isArrivalPause);
        }
    }

    private IEnumerator FadeIn()
    {
        if (canvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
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
