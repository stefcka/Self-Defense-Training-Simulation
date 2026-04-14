using UnityEngine;
using System;

/// <summary>
/// Voice commands specific to the Tueller Drill.
/// Per issue #74: Implement "Stop" and "Move" commands using Porcupine-only detection.
///
/// Features:
/// - Low-latency keyword detection (<300ms)
/// - Context-aware activation (only during Tueller Drill)
/// - >90% accuracy requirement
///
/// Keywords:
/// - "Stop" - Command to halt/confront the charging dummy
/// - "Move" - Command to begin lateral movement
/// </summary>
public class TuellerVoiceCommands : MonoBehaviour
{
    private static TuellerVoiceCommands _instance;
    public static TuellerVoiceCommands Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<TuellerVoiceCommands>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Porcupine Settings")]
    [SerializeField] private string accessKey = ""; // Porcupine access key
    [SerializeField] private float sensitivity = 0.7f; // Detection sensitivity (0-1)
    [SerializeField] private float maxLatency = 0.3f; // 300ms max latency requirement

    [Header("Keywords")]
    [SerializeField] private string stopKeyword = "stop";
    [SerializeField] private string moveKeyword = "move";

    [Header("Context")]
    [SerializeField] private bool isContextActive = false;
    [SerializeField] private TuellerDrillExercise activeDrill;

    [Header("Audio")]
    [SerializeField] private AudioClip commandRecognizedSound;
    [SerializeField] private AudioClip commandFailedSound;
    private AudioSource audioSource;

    [Header("Debug")]
    [SerializeField] private bool debugMode = false;
    [SerializeField] private float lastDetectionLatency = 0f;
    [SerializeField] private int successfulDetections = 0;
    [SerializeField] private int totalAttempts = 0;

    // Events
    public event Action<string, float> OnKeywordDetected;
    public event Action<string> OnCommandIssued;

    // Porcupine handle (would be actual Porcupine instance)
    private bool isPorcupineInitialized = false;
    private float detectionStartTime;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
    }

    private void Start()
    {
        InitializePorcupine();

        // Subscribe to drill events
        EventBus.Subscribe<TuellerDrillStartedEvent>(OnDrillStarted);
        EventBus.Subscribe<TuellerDrillEndedEvent>(OnDrillEnded);
    }

    private void OnDestroy()
    {
        ShutdownPorcupine();
        EventBus.Unsubscribe<TuellerDrillStartedEvent>(OnDrillStarted);
        EventBus.Unsubscribe<TuellerDrillEndedEvent>(OnDrillEnded);
    }

    #region Porcupine Integration

    private void InitializePorcupine()
    {
        // Note: Actual Porcupine initialization requires:
        // 1. Porcupine access key
        // 2. Keyword files (.ppn) for "stop" and "move"
        // 3. Android microphone permissions

        #if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            // This is where actual Porcupine initialization would go
            // using Pv.Porcupine.FromKeywordPaths(...)

            // For now, we'll use Unity's microphone as a placeholder
            // and simulate keyword detection for testing

            isPorcupineInitialized = true;
            Debug.Log("[TuellerVoiceCommands] Porcupine initialized (placeholder mode)");
        }
        catch (Exception e)
        {
            Debug.LogError($"[TuellerVoiceCommands] Porcupine initialization failed: {e.Message}");
            isPorcupineInitialized = false;
        }
        #else
        // Editor simulation mode
        isPorcupineInitialized = true;
        Debug.Log("[TuellerVoiceCommands] Running in simulation mode (Editor)");
        #endif
    }

    private void ShutdownPorcupine()
    {
        // Cleanup Porcupine resources
        isPorcupineInitialized = false;
    }

    private void Update()
    {
        if (!isPorcupineInitialized || !isContextActive)
            return;

        // In actual implementation, this would process audio frames
        // and check Porcupine for keyword detections
        ProcessAudioFrame();

        // Debug keyboard simulation
        if (debugMode)
        {
            if (Input.GetKeyDown(KeyCode.S))
            {
                SimulateKeywordDetection(stopKeyword);
            }
            if (Input.GetKeyDown(KeyCode.M))
            {
                SimulateKeywordDetection(moveKeyword);
            }
        }
    }

    private void ProcessAudioFrame()
    {
        // Placeholder for actual Porcupine processing
        // In real implementation:
        // 1. Read audio from microphone
        // 2. Pass to Porcupine.Process()
        // 3. Check for keyword index
        // 4. If detected, call OnKeywordDetected with latency

        // This would be replaced with actual Porcupine code like:
        // int keywordIndex = porcupine.Process(audioFrame);
        // if (keywordIndex >= 0) { ... }
    }

    private void SimulateKeywordDetection(string keyword)
    {
        // Simulate detection with small random latency
        float latency = UnityEngine.Random.Range(0.1f, 0.25f);
        HandleKeywordDetection(keyword, latency);
    }

    private void HandleKeywordDetection(string keyword, float latency)
    {
        totalAttempts++;
        lastDetectionLatency = latency;

        // Check latency requirement
        if (latency > maxLatency)
        {
            Debug.LogWarning($"[TuellerVoiceCommands] Latency too high: {latency:F3}s > {maxLatency:F3}s");
            return;
        }

        successfulDetections++;

        OnKeywordDetected?.Invoke(keyword, latency);

        // Play feedback sound
        if (commandRecognizedSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(commandRecognizedSound);
        }

        // Issue command based on keyword
        if (keyword == stopKeyword)
        {
            IssueStopCommand();
        }
        else if (keyword == moveKeyword)
        {
            IssueMoveCommand();
        }

        Debug.Log($"[TuellerVoiceCommands] Keyword detected: '{keyword}' (latency: {latency:F3}s)");
    }

    #endregion

    #region Commands

    private void IssueStopCommand()
    {
        OnCommandIssued?.Invoke("stop");

        // Publish verbal command event for drill
        EventBus.Publish(new VerbalCommandIssuedEvent
        {
            PhraseId = "tueller_stop",
            Phase = VerbalPhase.Escalated,
            Source = InputSource.Voice,
            Timestamp = Time.time
        });

        EventBus.Publish(new TuellerVoiceCommandEvent
        {
            Command = TuellerCommand.Stop,
            Latency = lastDetectionLatency
        });
    }

    private void IssueMoveCommand()
    {
        OnCommandIssued?.Invoke("move");

        // Publish event for drill
        EventBus.Publish(new TuellerVoiceCommandEvent
        {
            Command = TuellerCommand.Move,
            Latency = lastDetectionLatency
        });

        // Trigger lateral movement indicator
        if (activeDrill != null)
        {
            activeDrill.TriggerReaction();
        }
    }

    #endregion

    #region Context Management

    private void OnDrillStarted(TuellerDrillStartedEvent e)
    {
        ActivateContext(e.Exercise);
    }

    private void OnDrillEnded(TuellerDrillEndedEvent e)
    {
        DeactivateContext();
    }

    /// <summary>
    /// Activates the Tueller Drill voice command context.
    /// </summary>
    public void ActivateContext(TuellerDrillExercise drill = null)
    {
        isContextActive = true;
        activeDrill = drill;
        detectionStartTime = Time.time;

        Debug.Log("[TuellerVoiceCommands] Context activated - listening for 'Stop' and 'Move'");
    }

    /// <summary>
    /// Deactivates the voice command context.
    /// </summary>
    public void DeactivateContext()
    {
        isContextActive = false;
        activeDrill = null;

        Debug.Log("[TuellerVoiceCommands] Context deactivated");
    }

    #endregion

    #region Public API

    /// <summary>
    /// Gets the detection accuracy percentage.
    /// </summary>
    public float GetAccuracy()
    {
        if (totalAttempts == 0) return 0f;
        return (float)successfulDetections / totalAttempts * 100f;
    }

    /// <summary>
    /// Gets the average detection latency.
    /// </summary>
    public float GetAverageLatency()
    {
        return lastDetectionLatency; // Would track running average
    }

    /// <summary>
    /// Resets detection statistics.
    /// </summary>
    public void ResetStatistics()
    {
        successfulDetections = 0;
        totalAttempts = 0;
        lastDetectionLatency = 0f;
    }

    /// <summary>
    /// Manually triggers a keyword detection (for testing).
    /// </summary>
    public void SimulateDetection(string keyword)
    {
        if (isContextActive)
        {
            SimulateKeywordDetection(keyword);
        }
    }

    public bool IsContextActive => isContextActive;
    public bool IsPorcupineInitialized => isPorcupineInitialized;
    public float Sensitivity
    {
        get => sensitivity;
        set => sensitivity = Mathf.Clamp01(value);
    }

    #endregion
}

#region Events

public enum TuellerCommand
{
    Stop,
    Move
}

public struct TuellerVoiceCommandEvent
{
    public TuellerCommand Command;
    public float Latency;
}

public struct TuellerDrillStartedEvent
{
    public TuellerDrillExercise Exercise;
}

public struct TuellerDrillEndedEvent
{
    public bool Success;
    public float ReactionTime;
}

#endregion
