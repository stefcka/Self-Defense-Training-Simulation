using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages voice input for verbal commands and playlist phrases.
/// Supports multiple backends (Porcupine, Wit.ai, or Unity's built-in).
///
/// Hybrid Mode Support:
/// - Keyword Mode: For instruction panels, aggressive restart, simple matching
/// - Dictation Mode: For gameplay, open transcription for verbal playlist
/// </summary>
public class VoiceInputManager : MonoBehaviour
{
    public static VoiceInputManager Instance { get; private set; }

    [Header("Configuration")]
    [SerializeField] private VoiceBackend activeBackend = VoiceBackend.MetaDictation;
    [SerializeField] private float activationPointTime = 0.5f;

    [Header("Verbal Playlist Phrases")]
    [SerializeField] private VerbalPlaylistConfig playlistConfig;

    [Header("Wake Words")]
    [SerializeField] private string[] wakeWords = { "hey guard", "standguard" };

    [Header("Keyword Mode Settings")]
    [SerializeField] private float keywordRestartInterval = 3f;
    [SerializeField] private string[] instructionKeywords = { "start", "scenario", "continue", "begin", "go", "ready", "skip", "phase", "three", "restart" };

    [Header("State")]
    [SerializeField] private bool isListening = false;
    [SerializeField] private bool isActivated = false;
    [SerializeField] private string lastRecognizedPhrase = "";
    [SerializeField] private VerbalPhase detectedPhase = VerbalPhase.None;
    [SerializeField] private VoiceMode currentMode = VoiceMode.Dictation;

    // Events
    public event Action<string> OnPhraseRecognized;
    public event Action<VerbalPhase, string> OnVerbalPlaylistPhrase;
    public event Action OnVoiceActivated;
    public event Action OnVoiceDeactivated;
    public event Action<string> OnKeywordDetected; // Fires in Keyword mode when any keyword matches

    // Backend implementations
    private IVoiceBackend currentBackend;
    private Coroutine keywordModeCoroutine;

    public bool IsListening => isListening;
    public bool IsActivated => isActivated;
    public string LastRecognizedPhrase => lastRecognizedPhrase;
    public VerbalPhase DetectedPhase => detectedPhase;
    public VoiceMode CurrentMode => currentMode;

    /// <summary>
    /// Returns diagnostic status of the voice system.
    /// </summary>
    public string GetDiagnosticStatus()
    {
        if (currentBackend == null)
            return "MIC OFF (no backend)";

        if (currentBackend is MetaDictationBackend metaBackend)
            return metaBackend.GetDiagnosticStatus();

        return isActivated ? "MIC ON" : "MIC OFF";
    }

    private void Awake()
    {
        Debug.Log($"[VoiceInput] Awake called. Instance={Instance != null}, this={this.name}");

        if (Instance != null && Instance != this)
        {
            Debug.Log("[VoiceInput] Destroying duplicate VoiceInputManager");
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Create default playlist config if not assigned
        if (playlistConfig == null)
        {
            playlistConfig = ScriptableObject.CreateInstance<VerbalPlaylistConfig>();
            Debug.Log("[VoiceInput] Created default VerbalPlaylistConfig");
        }

        InitializeBackend();
    }

    private void Start()
    {
        // Subscribe to gesture recognizer
        if (GestureRecognizer.Instance != null)
        {
            GestureRecognizer.Instance.OnVoiceActivationTriggered += OnPointingVoiceActivation;
        }

        // Start continuous dictation monitoring during gameplay
        StartCoroutine(ContinuousDictationCoroutine());
    }

    /// <summary>
    /// Coroutine that ensures dictation stays active during gameplay.
    /// Periodically restarts if no phrase detected for a while.
    /// </summary>
    private IEnumerator ContinuousDictationCoroutine()
    {
        Debug.Log("[VoiceInput] Continuous dictation monitoring started");
        float lastPhraseTime = Time.time;
        const float restartInterval = 8f; // Restart every 8 seconds if no input

        while (true)
        {
            yield return new WaitForSecondsRealtime(restartInterval);

            // Only restart in Dictation mode (Keyword mode has its own restart)
            if (currentMode == VoiceMode.Dictation && isActivated)
            {
                Debug.Log("[VoiceInput] Continuous dictation: periodic restart to ensure listening");
                ForceRestartVoice();
            }
        }
    }

    private void OnDestroy()
    {
        if (GestureRecognizer.Instance != null)
        {
            GestureRecognizer.Instance.OnVoiceActivationTriggered -= OnPointingVoiceActivation;
        }

        currentBackend?.Shutdown();
    }

    private void Update()
    {
        // Voice stays active once activated - no automatic deactivation
    }

    #region Backend Management

    private void InitializeBackend()
    {
        Debug.Log($"[VoiceInput] InitializeBackend called, activeBackend={activeBackend}");

        switch (activeBackend)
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
                break;
        }

        Debug.Log($"[VoiceInput] currentBackend created: {currentBackend != null}, type: {currentBackend?.GetType().Name}");

        if (currentBackend != null)
        {
            currentBackend.OnPhraseDetected += HandlePhraseDetected;
            currentBackend.Initialize(GetAllKeywords());
            Debug.Log("[VoiceInput] Backend initialized and subscribed");
        }
        else
        {
            Debug.LogError("[VoiceInput] Failed to create backend!");
        }
    }

    private string[] GetAllKeywords()
    {
        var keywords = new List<string>();

        // Add wake words
        keywords.AddRange(wakeWords);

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
        // Pointing gesture can optionally trigger voice activation
        if (!isActivated)
        {
            ActivateVoice();
        }
    }

    public void ActivateVoice()
    {
        Debug.Log($"[VoiceInput] ActivateVoice called. isActivated={isActivated}, currentBackend={currentBackend != null}");

        if (isActivated) return;

        isActivated = true;
        isListening = true;

        if (currentBackend != null)
        {
            Debug.Log($"[VoiceInput] Calling StartListening on {currentBackend.GetType().Name}");
            currentBackend.StartListening();
        }
        else
        {
            Debug.LogError("[VoiceInput] Cannot start listening - currentBackend is NULL!");
        }

        OnVoiceActivated?.Invoke();

        EventBus.Publish(new VoiceActivatedEvent
        {
            Timestamp = Time.time
        });

        Debug.Log("[VoiceInput] Voice activated");
    }

    /// <summary>
    /// Force restart the voice backend. Call this if voice stops working (e.g., after time freeze).
    /// </summary>
    public void ForceRestartVoice()
    {
        Debug.Log("[VoiceInput] ForceRestartVoice called");

        if (currentBackend is MetaDictationBackend metaBackend)
        {
            metaBackend.ForceRestart();
        }
        else if (currentBackend != null)
        {
            // Generic restart for other backends
            currentBackend.StopListening();
            currentBackend.StartListening();
        }
    }

    #endregion

    #region Keyword Mode (Hybrid Approach)

    /// <summary>
    /// Switches to Keyword mode for instruction panels.
    /// In this mode, dictation restarts aggressively and any matching keyword triggers callback.
    /// </summary>
    public void EnterKeywordMode(string[] customKeywords = null)
    {
        if (currentMode == VoiceMode.Keyword)
        {
            Debug.Log("[VoiceInput] Already in Keyword mode");
            return;
        }

        currentMode = VoiceMode.Keyword;
        Debug.Log("[VoiceInput] Entering Keyword mode - aggressive restart enabled");

        // Use custom keywords if provided, otherwise use defaults
        if (customKeywords != null && customKeywords.Length > 0)
        {
            instructionKeywords = customKeywords;
            Debug.Log($"[VoiceInput] Keywords set to: [{string.Join(", ", customKeywords)}]");
        }

        // Ensure voice is activated
        if (!isActivated)
        {
            ActivateVoice();
        }
        else
        {
            // Force restart to ensure fresh session
            ForceRestartVoice();
        }

        // Start aggressive restart coroutine
        if (keywordModeCoroutine != null)
        {
            StopCoroutine(keywordModeCoroutine);
        }
        keywordModeCoroutine = StartCoroutine(KeywordModeCoroutine());
    }

    /// <summary>
    /// Exits Keyword mode and returns to normal Dictation mode.
    /// </summary>
    public void ExitKeywordMode()
    {
        if (currentMode != VoiceMode.Keyword)
        {
            return;
        }

        currentMode = VoiceMode.Dictation;
        Debug.Log("[VoiceInput] Exiting Keyword mode - returning to Dictation mode");

        if (keywordModeCoroutine != null)
        {
            StopCoroutine(keywordModeCoroutine);
            keywordModeCoroutine = null;
        }
    }

    /// <summary>
    /// Coroutine that aggressively restarts dictation in Keyword mode.
    /// </summary>
    private IEnumerator KeywordModeCoroutine()
    {
        Debug.Log("[VoiceInput] Keyword mode coroutine started");

        while (currentMode == VoiceMode.Keyword)
        {
            yield return new WaitForSecondsRealtime(keywordRestartInterval);

            if (currentMode == VoiceMode.Keyword && isActivated)
            {
                Debug.Log("[VoiceInput] Keyword mode: periodic dictation restart");
                ForceRestartVoice();
            }
        }

        Debug.Log("[VoiceInput] Keyword mode coroutine ended");
    }

    /// <summary>
    /// Checks if a phrase contains any of the instruction keywords.
    /// </summary>
    private bool ContainsKeyword(string phrase, out string matchedKeyword)
    {
        matchedKeyword = null;
        if (string.IsNullOrEmpty(phrase)) return false;

        string lower = phrase.ToLower();

        foreach (var keyword in instructionKeywords)
        {
            if (lower.Contains(keyword.ToLower()))
            {
                matchedKeyword = keyword;
                return true;
            }
        }

        return false;
    }

    #endregion

    #region Deactivation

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
        Debug.Log($"[VoiceInput] HandlePhraseDetected called: \"{phrase}\" (mode: {currentMode})");

        lastRecognizedPhrase = phrase;
        OnPhraseRecognized?.Invoke(phrase);

        // Publish event for any phrase recognition (used by HeadsUpDisplay)
        Debug.Log($"[VoiceInput] Publishing VoicePhraseRecognizedEvent for: \"{phrase}\"");
        EventBus.Publish(new VoicePhraseRecognizedEvent
        {
            Phrase = phrase,
            Timestamp = Time.time
        });

        // In Keyword mode, check for keyword matches and fire dedicated event
        if (currentMode == VoiceMode.Keyword)
        {
            Debug.Log($"[TRACE1][VoiceInput] Checking phrase \"{phrase}\" against keywords: [{string.Join(", ", instructionKeywords)}]");
            if (ContainsKeyword(phrase, out string matchedKeyword))
            {
                Debug.Log($"[TRACE1][VoiceInput] KEYWORD DETECTED: \"{matchedKeyword}\" in phrase \"{phrase}\"");
                OnKeywordDetected?.Invoke(matchedKeyword);

                // Also publish as event for systems that don't subscribe directly
                EventBus.Publish(new KeywordDetectedEvent
                {
                    Keyword = matchedKeyword,
                    FullPhrase = phrase,
                    Timestamp = Time.time
                });
            }
        }

        // Classify the phrase for verbal playlist (works in both modes)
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

/// <summary>
/// Event published when any voice phrase is recognized (before classification).
/// </summary>
public struct VoicePhraseRecognizedEvent
{
    public string Phrase;
    public float Timestamp;
}

/// <summary>
/// Event published when a keyword is detected in Keyword mode.
/// </summary>
public struct KeywordDetectedEvent
{
    public string Keyword;
    public string FullPhrase;
    public float Timestamp;
}

/// <summary>
/// Voice input modes for hybrid approach.
/// </summary>
public enum VoiceMode
{
    /// <summary>
    /// Normal dictation mode - open transcription for verbal playlist phrases.
    /// </summary>
    Dictation,

    /// <summary>
    /// Keyword mode - aggressive restart, simple keyword matching for instruction panels.
    /// </summary>
    Keyword
}
