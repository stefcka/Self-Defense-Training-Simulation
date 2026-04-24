using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Manages voice input for verbal commands and playlist phrases.
/// Supports multiple backends (Porcupine, Wit.ai, or Unity's built-in).
///
/// Voice activation requires pointing gesture + sustained hold.
/// </summary>
public class VoiceInputManager : MonoBehaviour
{
    public static VoiceInputManager Instance { get; private set; }

    [Header("Configuration")]
    [SerializeField] private VoiceBackend activeBackend = VoiceBackend.MetaDictation;
    [SerializeField] private float activationPointTime = 0.5f;
    [SerializeField] private bool requirePointingGesture = true;
    [SerializeField] private bool autoStartListening = true;

    [Header("Debug Commands")]
    [SerializeField] private bool enableDebugCommands = true;
    [SerializeField] private string[] debugStartCommands = { "start scenario", "start", "begin" };
    [SerializeField] private string[] debugSkipCommands = { "skip scenario", "skip", "skip to old lady" };

    [Header("Verbal Playlist Phrases")]
    [SerializeField] private VerbalPlaylistConfig playlistConfig;

    [Header("Wake Words")]
    [SerializeField] private string[] wakeWords = { "hey guard", "standguard" };

    [Header("State")]
    [SerializeField] private bool isListening = false;
    [SerializeField] private bool isActivated = false;
    [SerializeField] private string lastRecognizedPhrase = "";
    [SerializeField] private VerbalPhase detectedPhase = VerbalPhase.None;

    // Events
    public event Action<string> OnPhraseRecognized;
    public event Action<VerbalPhase, string> OnVerbalPlaylistPhrase;
    public event Action OnVoiceActivated;
    public event Action OnVoiceDeactivated;

    // Backend implementations
    private IVoiceBackend currentBackend;

    public bool IsListening => isListening;
    public bool IsActivated => isActivated;
    public string LastRecognizedPhrase => lastRecognizedPhrase;
    public VerbalPhase DetectedPhase => detectedPhase;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Create default playlist config if not assigned
        if (playlistConfig == null)
        {
            playlistConfig = ScriptableObject.CreateInstance<VerbalPlaylistConfig>();
            Debug.Log("[VoiceInput] Created default VerbalPlaylistConfig at runtime");
        }

        // Log config status for debugging
        LogPlaylistConfigStatus();

        InitializeBackend();
    }

    private void Start()
    {
        // Subscribe to gesture recognizer
        if (GestureRecognizer.Instance != null)
        {
            GestureRecognizer.Instance.OnVoiceActivationTriggered += OnPointingVoiceActivation;
        }

        // Auto-start listening if enabled (always-on mode for debug commands)
        if (autoStartListening)
        {
            Debug.Log("[VoiceInput] Auto-start enabled - will start listening in 2 seconds...");
            Invoke(nameof(AutoStartVoice), 2f); // Delay to let DictationService initialize
        }
    }

    private void AutoStartVoice()
    {
        if (isActivated)
        {
            Debug.Log("[VoiceInput] Voice already activated, skipping auto-start");
            return;
        }

        // Check if backend is ready
        if (currentBackend == null)
        {
            Debug.LogWarning("[VoiceInput] Backend not ready, retrying auto-start in 1 second...");
            Invoke(nameof(AutoStartVoice), 1f);
            return;
        }

        // Temporarily disable pointing requirement for auto-start
        bool wasRequirePointing = requirePointingGesture;
        requirePointingGesture = false;
        ActivateVoice();
        requirePointingGesture = wasRequirePointing;
        Debug.Log("[VoiceInput] Voice auto-started - listening for commands. Say 'start scenario' or 'skip scenario'");
    }

    private void OnDestroy()
    {
        // Cancel any pending Invoke calls to prevent memory leaks
        CancelInvoke();

        if (GestureRecognizer.Instance != null)
        {
            GestureRecognizer.Instance.OnVoiceActivationTriggered -= OnPointingVoiceActivation;
        }

        currentBackend?.Shutdown();
    }

    private void Update()
    {
        if (!isActivated) return;

        // Don't deactivate if auto-start is enabled (always-on mode)
        if (autoStartListening) return;

        // Check if still pointing (if required)
        if (requirePointingGesture && GestureRecognizer.Instance != null)
        {
            if (!GestureRecognizer.Instance.IsPointing)
            {
                DeactivateVoice();
            }
        }
    }

    private void LogPlaylistConfigStatus()
    {
        if (playlistConfig == null)
        {
            Debug.LogWarning("[VoiceInput] PlaylistConfig is NULL - no verbal phrases configured!");
            return;
        }

        int totalPhrases =
            (playlistConfig.askPhrases?.Length ?? 0) +
            (playlistConfig.tellPhrases?.Length ?? 0) +
            (playlistConfig.qualifiedPhrases?.Length ?? 0) +
            (playlistConfig.escalatedPhrases?.Length ?? 0) +
            (playlistConfig.crisisDeEscalationPhrases?.Length ?? 0) +
            (playlistConfig.interventionPhrases?.Length ?? 0);

        Debug.Log($"[VoiceInput] PlaylistConfig loaded with {totalPhrases} total phrases:");
        Debug.Log($"  - Ask: {playlistConfig.askPhrases?.Length ?? 0} phrases");
        Debug.Log($"  - Tell: {playlistConfig.tellPhrases?.Length ?? 0} phrases");
        Debug.Log($"  - Qualified: {playlistConfig.qualifiedPhrases?.Length ?? 0} phrases");
        Debug.Log($"  - Escalated: {playlistConfig.escalatedPhrases?.Length ?? 0} phrases");
        Debug.Log($"  - Crisis De-Escalation: {playlistConfig.crisisDeEscalationPhrases?.Length ?? 0} phrases");
        Debug.Log($"  - Intervention: {playlistConfig.interventionPhrases?.Length ?? 0} phrases");
    }

    #region Backend Management

    private void InitializeBackend()
    {
        VoiceBackend backendToUse = activeBackend;

        // In Editor with Quest Link, Meta's Voice SDK Mic.cs doesn't detect Quest microphone
        // Fall back to UnityKeyword which uses Unity's Microphone API (works with Quest Link)
#if UNITY_EDITOR
        if (activeBackend == VoiceBackend.MetaDictation)
        {
            // Log available microphones for debugging
            string[] mics = Microphone.devices;
            Debug.Log($"[VoiceInput] Available microphones ({mics.Length}):");
            foreach (var mic in mics)
            {
                Debug.Log($"  - {mic}");
            }

            if (mics.Length > 0)
            {
                Debug.LogWarning("[VoiceInput] MetaDictation doesn't work with Quest Link - switching to UnityKeyword backend");
                backendToUse = VoiceBackend.UnityKeyword;
            }
            else
            {
                Debug.LogError("[VoiceInput] No microphones found! Check Quest Link audio settings.");
            }
        }
#endif

        switch (backendToUse)
        {
            case VoiceBackend.Porcupine:
                currentBackend = gameObject.AddComponent<PorcupineVoiceBackend>();
                break;

            case VoiceBackend.WitAI:
                currentBackend = gameObject.AddComponent<WitAIVoiceBackend>();
                break;

            case VoiceBackend.MetaDictation:
                currentBackend = gameObject.AddComponent<MetaDictationBackend>();
                Debug.Log("[VoiceInput] Using Meta Dictation backend - ensure [BuildingBlock] Dictation is in scene");
                break;

            case VoiceBackend.UnityKeyword:
            default:
                currentBackend = gameObject.AddComponent<UnityKeywordBackend>();
                Debug.Log("[VoiceInput] Using Unity Keyword backend");
                break;
        }

        if (currentBackend != null)
        {
            currentBackend.OnPhraseDetected += HandlePhraseDetected;
            currentBackend.Initialize(GetAllKeywords());
        }
    }

    private string[] GetAllKeywords()
    {
        var keywords = new List<string>();

        // Add wake words
        keywords.AddRange(wakeWords);

        // Add debug commands (start scenario, skip scenario, etc.)
        if (enableDebugCommands)
        {
            keywords.AddRange(debugStartCommands);
            keywords.AddRange(debugSkipCommands);
        }

        // Add verbal playlist phrases
        if (playlistConfig != null)
        {
            keywords.AddRange(playlistConfig.askPhrases);
            keywords.AddRange(playlistConfig.tellPhrases);
            keywords.AddRange(playlistConfig.qualifiedPhrases);
            keywords.AddRange(playlistConfig.escalatedPhrases);
            keywords.AddRange(playlistConfig.crisisDeEscalationPhrases);
            keywords.AddRange(playlistConfig.interventionPhrases);
        }

        return keywords.ToArray();
    }

    #endregion

    #region Activation

    private void OnPointingVoiceActivation()
    {
        if (!requirePointingGesture || isActivated) return;

        ActivateVoice();
    }

    public void ActivateVoice()
    {
        if (isActivated) return;

        isActivated = true;
        isListening = true;
        currentBackend?.StartListening();

        OnVoiceActivated?.Invoke();

        EventBus.Publish(new VoiceActivatedEvent
        {
            Timestamp = Time.time
        });

        Debug.Log("[VoiceInput] Voice activated");
    }

    public void DeactivateVoice()
    {
        if (!isActivated) return;

        isActivated = false;
        isListening = false;
        currentBackend?.StopListening();

        OnVoiceDeactivated?.Invoke();

        EventBus.Publish(new VoiceDeactivatedEvent
        {
            Timestamp = Time.time
        });

        Debug.Log("[VoiceInput] Voice deactivated");
    }

    #endregion

    #region Phrase Recognition

    private void HandlePhraseDetected(string phrase)
    {
        lastRecognizedPhrase = phrase;
        OnPhraseRecognized?.Invoke(phrase);

        // Publish to EventBus for cross-scene listeners (like StatusBar)
        EventBus.Publish(new VoicePhraseRecognizedEvent
        {
            Phrase = phrase,
            Timestamp = Time.time
        });

        // Check for debug commands first
        if (enableDebugCommands && TryHandleDebugCommand(phrase))
        {
            return; // Debug command handled, don't process as verbal phrase
        }

        // Classify the phrase
        VerbalPhase phase = ClassifyPhrase(phrase);
        detectedPhase = phase;

        if (phase != VerbalPhase.None)
        {
            OnVerbalPlaylistPhrase?.Invoke(phase, phrase);

            EventBus.Publish(new VerbalCommandEvent
            {
                Phrase = phrase,
                Phase = phase,
                Timestamp = Time.time
            });

            Debug.Log($"[VoiceInput] Verbal command detected: {phase} - \"{phrase}\"");
        }
    }

    private bool TryHandleDebugCommand(string phrase)
    {
        if (!enableDebugCommands)
        {
            Debug.Log("[VoiceInput] Debug commands disabled");
            return false;
        }

        string lower = phrase.ToLower().Trim();
        Debug.Log($"[VoiceInput] Checking debug command: \"{lower}\"");

        // Check for skip commands
        foreach (var cmd in debugSkipCommands)
        {
            if (lower.Contains(cmd.ToLower()))
            {
                Debug.Log($"[VoiceInput] DEBUG: Skip command matched - \"{phrase}\" contains \"{cmd}\"");
                HandleSkipScenarioCommand();
                return true;
            }
        }

        // Check for start commands
        foreach (var cmd in debugStartCommands)
        {
            if (lower.Contains(cmd.ToLower()))
            {
                Debug.Log($"[VoiceInput] DEBUG: Start command matched - \"{phrase}\" contains \"{cmd}\"");
                HandleStartScenarioCommand();
                return true;
            }
        }

        Debug.Log($"[VoiceInput] No debug command matched for: \"{phrase}\"");
        return false;
    }

    private void HandleStartScenarioCommand()
    {
        // If instructional pause is active, resume it instead of starting scenario
        var pauseManager = InstructionalPauseManager.Instance;
        if (pauseManager != null && pauseManager.IsPaused)
        {
            Debug.Log("[VoiceInput] Resuming instructional pause via voice command");
            pauseManager.ResumePause();
            return;
        }

        var stateMachine = FindAnyObjectByType<ScenarioStateMachine>();
        if (stateMachine != null)
        {
            Debug.Log("[VoiceInput] Starting scenario via voice command");
            stateMachine.StartScenario();
        }
        else
        {
            Debug.LogWarning("[VoiceInput] No ScenarioStateMachine found to start");
        }
    }

    private void HandleSkipScenarioCommand()
    {
        var stateMachine = FindAnyObjectByType<ScenarioStateMachine>();
        if (stateMachine != null)
        {
            Debug.Log("[VoiceInput] Skipping to OldLadyArrival via voice command");
            stateMachine.TransitionTo(ScenarioState.OldLadyArrival);
        }
        else
        {
            Debug.LogWarning("[VoiceInput] No ScenarioStateMachine found to skip");
        }
    }

    private VerbalPhase ClassifyPhrase(string phrase)
    {
        if (playlistConfig == null) return VerbalPhase.None;

        string lower = phrase.ToLower();

        // Check each phase
        foreach (var p in playlistConfig.askPhrases)
        {
            if (lower.Contains(p.ToLower())) return VerbalPhase.Ask;
        }

        foreach (var p in playlistConfig.tellPhrases)
        {
            if (lower.Contains(p.ToLower())) return VerbalPhase.Tell;
        }

        foreach (var p in playlistConfig.qualifiedPhrases)
        {
            if (lower.Contains(p.ToLower())) return VerbalPhase.QualifiedCooperation;
        }

        foreach (var p in playlistConfig.escalatedPhrases)
        {
            if (lower.Contains(p.ToLower())) return VerbalPhase.Escalated;
        }

        foreach (var p in playlistConfig.crisisDeEscalationPhrases)
        {
            if (lower.Contains(p.ToLower())) return VerbalPhase.CrisisDeEscalation;
        }

        foreach (var p in playlistConfig.interventionPhrases)
        {
            if (lower.Contains(p.ToLower())) return VerbalPhase.Intervention;
        }

        return VerbalPhase.None;
    }

    #endregion
}

/// <summary>
/// Voice recognition backend types.
/// </summary>
public enum VoiceBackend
{
    UnityKeyword,   // Built-in Unity keyword recognizer
    Porcupine,      // Picovoice Porcupine wake word
    WitAI,          // Meta Wit.ai NLU (requires server token)
    MetaDictation   // Meta Quest on-device dictation (recommended for Quest)
}

// Note: VerbalPlaylistConfig is now in its own file (VerbalPlaylistConfig.cs)

/// <summary>
/// Interface for voice recognition backends.
/// </summary>
public interface IVoiceBackend
{
    event Action<string> OnPhraseDetected;
    void Initialize(string[] keywords);
    void StartListening();
    void StopListening();
    void Shutdown();
}

// Events
public struct VoiceActivatedEvent
{
    public float Timestamp;
}

public struct VoiceDeactivatedEvent
{
    public float Timestamp;
}

public struct VerbalCommandEvent
{
    public string Phrase;
    public VerbalPhase Phase;
    public float Timestamp;
}
