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
        if (!isActivated) return;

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

        // Publish to EventBus for cross-scene listeners (like CooperIndicator)
        EventBus.Publish(new VoicePhraseRecognizedEvent
        {
            Phrase = phrase,
            Timestamp = Time.time
        });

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
/// Configuration for verbal playlist phrases.
/// </summary>
[CreateAssetMenu(fileName = "VerbalPlaylistConfig", menuName = "StandGuard/Verbal Playlist Config")]
public class VerbalPlaylistConfig : ScriptableObject
{
    [Header("Ask Phase")]
    public string[] askPhrases = {
        "excuse me",
        "please step back",
        "can you give me some space",
        "i need some personal space"
    };

    [Header("Tell Phase")]
    public string[] tellPhrases = {
        "step back",
        "stop",
        "back off",
        "you need to leave"
    };

    [Header("Qualified Cooperation")]
    public string[] qualifiedPhrases = {
        "if you stay back we can talk",
        "i don't want any trouble",
        "let's keep this civil",
        "i don't have any money"
    };

    [Header("Escalated Phase")]
    public string[] escalatedPhrases = {
        "stay back",
        "final warning",
        "i will defend myself",
        "don't come any closer"
    };

    [Header("Crisis De-Escalation")]
    public string[] crisisDeEscalationPhrases = {
        "let's all calm down",
        "hey what time is it",
        "excuse me do you have the time",
        "is that your bus"
    };

    [Header("Intervention Phrases")]
    public string[] interventionPhrases = {
        "leave her alone",
        "that's enough",
        "i'm calling the police",
        "security",
        "help"
    };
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
