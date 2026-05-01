using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages instructional pauses that freeze the scenario at key teaching moments.
/// Displays tips via HeadsUpDisplay and resumes on player confirmation.
/// </summary>
public class InstructionalPauseManager : MonoBehaviour
{
    private static InstructionalPauseManager _instance;
    public static InstructionalPauseManager Instance
    {
        get
        {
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

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    [Header("State")]
    [SerializeField] private bool isPaused = false;
    [SerializeField] private string currentPauseId = "";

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
        public string TriggerEvent;
        public bool CanSkip;
        public bool FreezeTime; // If true, freeze time until resumed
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
        pausesEnabled = PlayerPrefs.GetInt("InstructionalPausesEnabled", 1) == 1;

        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<NPCStateChangedEvent>(OnNPCStateChanged);
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);

        // Setup audio source if not assigned
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 2f; // 2x louder for narrator
        }
        else
        {
            // Ensure existing audio source is loud enough
            audioSource.volume = Mathf.Max(audioSource.volume, 2f);
        }

        Debug.Log("[InstructionalPause] Started and subscribed to events");
    }

    private void Update()
    {
        // Allow resuming pause with VR controller buttons (OVRInput works even when time is frozen)
        if (isPaused)
        {
            // Check any main controller button (A, B, X, Y, or triggers)
            if (OVRInput.GetDown(OVRInput.Button.One) ||      // A or X
                OVRInput.GetDown(OVRInput.Button.Two) ||      // B or Y
                OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger) ||
                OVRInput.GetDown(OVRInput.Button.SecondaryIndexTrigger))
            {
                Debug.Log("[InstructionalPause] Resumed via VR controller button");
                ResumePause();
            }
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<NPCStateChangedEvent>(OnNPCStateChanged);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
    }

    private void OnVoicePhraseRecognized(VoicePhraseRecognizedEvent e)
    {
        Debug.Log($"[InstructionalPause] Voice phrase received: '{e.Phrase}', isPaused: {isPaused}");

        if (!isPaused) return;

        string phrase = e.Phrase.ToLower().Trim();
        if (phrase.Contains("start scenario"))
        {
            Debug.Log("[InstructionalPause] Resumed via voice command 'start scenario'");
            ResumePause();
        }
    }

    #region Pause Definitions

    private void InitializePauseDefinitions()
    {
        // Note: Arrival, PedestrianInstructions, and Phase1Instructions are handled by InstructionPanel

        AddPauseDefinition(new InstructionalPause
        {
            Id = "scanning_intro",
            Title = "Situational Awareness",
            Content = "Before any encounter, scan your environment for exits, obstacles, and potential witnesses.",
            Tip = "Look around now to identify key features of this bus stop.",
            TriggerState = ScenarioState.Scanning,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "criminal_interview",
            Title = "The Interview Phase",
            Content = "The criminal is assessing you as a potential target.",
            Tip = "Project confidence without aggression. Maintain your fence position.",
            TriggerState = ScenarioState.Phase2_Interview,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "boundary_test",
            Title = "Boundary Testing",
            Content = "They're testing your boundaries - moving closer, making demands.",
            Tip = "Use clear verbal boundaries. Don't yield space unnecessarily.",
            TriggerEvent = "BoundaryTestStart",
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "de_escalation",
            Title = "De-Escalation",
            Content = "Remember the verbal playlist: Ask, Tell, qualified cooperation.",
            Tip = "Speak calmly but firmly. Give them a way to save face.",
            TriggerEvent = "DeEscalationOpportunity",
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "post_incident",
            Title = "After the Incident",
            Content = "Check yourself, check your surroundings, consider next steps.",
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
        Debug.Log($"[InstructionalPause] ScenarioStateChanged: {e.PreviousState} -> {e.NewState}, pausesEnabled: {pausesEnabled}");

        if (!pausesEnabled) return;

        foreach (var pause in pauseDefinitions.Values)
        {
            if (pause.TriggerState == e.NewState && !triggeredPauses.Contains(pause.Id))
            {
                Debug.Log($"[InstructionalPause] Found matching pause '{pause.Id}' for state {e.NewState}");
                TriggerPause(pause.Id);
                break;
            }
        }
    }

    private void OnNPCStateChanged(NPCStateChangedEvent e)
    {
        if (!pausesEnabled) return;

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

    public void TriggerPause(string pauseId)
    {
        Debug.Log($"[InstructionalPause] TriggerPause('{pauseId}') - pausesEnabled: {pausesEnabled}, isPaused: {isPaused}, alreadyTriggered: {triggeredPauses.Contains(pauseId)}");

        if (!pausesEnabled || isPaused) return;
        if (triggeredPauses.Contains(pauseId)) return;
        if (!pauseDefinitions.TryGetValue(pauseId, out InstructionalPause pause)) return;

        Debug.Log($"[InstructionalPause] Starting pause '{pauseId}'");
        StartCoroutine(ExecutePause(pause));
    }

    private IEnumerator ExecutePause(InstructionalPause pause)
    {
        isPaused = true;
        currentPauseId = pause.Id;
        triggeredPauses.Add(pause.Id);

        Debug.Log($"[InstructionalPause] ExecutePause '{pause.Id}' - FreezeTime: {pause.FreezeTime}");

        // Show tip via HeadsUpDisplay
        if (HeadsUpDisplay.Instance != null)
        {
            string tipText = !string.IsNullOrEmpty(pause.Tip) ? pause.Tip : pause.Content;
            HeadsUpDisplay.Instance.ShowTip($"{pause.Title}: {tipText}");
        }

        // Freeze time if specified
        if (pause.FreezeTime)
        {
            Time.timeScale = 0f;
            AudioListener.pause = true;

            Debug.Log($"[InstructionalPause] === TIME FROZEN === Say 'start scenario' or press A/B/X/Y/trigger to continue");

            // Activate voice input so user can say "start scenario"
            if (VoiceInputManager.Instance != null && !VoiceInputManager.Instance.IsActivated)
            {
                VoiceInputManager.Instance.ActivateVoice();
                Debug.Log("[InstructionalPause] Voice input activated");
            }
        }

        // Play narration if available
        if (pause.NarrationClip != null && audioSource != null)
        {
            audioSource.clip = pause.NarrationClip;
            audioSource.Play();
        }

        OnPauseTriggered?.Invoke(pause.Id);
        LogPauseEvent("PauseTriggered", pause.Id);

        // If not freezing time, auto-resume after a short delay
        if (!pause.FreezeTime)
        {
            yield return new WaitForSeconds(3f);
            isPaused = false;
            currentPauseId = "";
            OnPauseResumed?.Invoke(pause.Id);
            EventBus.Publish(new InstructionalPauseEndedEvent());
        }
    }

    public void ResumePause()
    {
        if (!isPaused) return;

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        // Unfreeze time
        Time.timeScale = 1f;
        AudioListener.pause = false;

        OnPauseResumed?.Invoke(currentPauseId);
        LogPauseEvent("PauseResumed", currentPauseId);

        isPaused = false;
        currentPauseId = "";

        Debug.Log("[InstructionalPause] Publishing InstructionalPauseEndedEvent");
        EventBus.Publish(new InstructionalPauseEndedEvent());
    }

    #endregion

    #region Helpers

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

    public bool PausesEnabled
    {
        get => pausesEnabled;
        set
        {
            pausesEnabled = value;
            PlayerPrefs.SetInt("InstructionalPausesEnabled", value ? 1 : 0);
        }
    }

    public bool IsPaused => isPaused;

    public void ResetTriggeredPauses()
    {
        triggeredPauses.Clear();
    }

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
