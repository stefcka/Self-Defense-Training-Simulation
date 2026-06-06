using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Records all significant player and NPC actions as timestamped events.
/// The log feeds the Scoring System's retroactive analysis in the Debrief scene.
///
/// Per TDD Section 3.4:
/// "The Event Logger captures all significant player and NPC actions as timestamped
/// events during gameplay. The log serves two purposes: it feeds the Scoring System's
/// retroactive analysis in the Debrief scene, and it provides data for the instructional
/// pause system to describe what the player just did."
/// </summary>
public class EventLogger : MonoBehaviour
{
    public static EventLogger Instance { get; private set; }

    [Header("Debug")]
    [SerializeField] private bool logToConsole = true;
    [SerializeField] private int maxEvents = 10000;

    // The event log - held in memory for the session
    private List<PlayerEvent> eventLog = new List<PlayerEvent>();

    // Scenario start time for relative timestamps
    private float scenarioStartTime = 0f;
    private bool isLogging = false;

    // Public access to the log (read-only)
    public IReadOnlyList<PlayerEvent> EventLog => eventLog.AsReadOnly();
    public int EventCount => eventLog.Count;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        SubscribeToEvents();
    }

    private void OnDisable()
    {
        UnsubscribeFromEvents();
    }

    private void SubscribeToEvents()
    {
        // Voice command to toggle debug logging
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);

        // Core state changes
        EventBus.Subscribe<CooperStateChangedEvent>(OnCooperStateChanged);
        EventBus.Subscribe<FenceStateChangedEvent>(OnFenceStateChanged);
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);

        // Player actions
        EventBus.Subscribe<GestureDetectedEvent>(OnGestureDetected);
        EventBus.Subscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Subscribe<PlayerDodgedEvent>(OnPlayerDodged);
        EventBus.Subscribe<StrikeDetectedEvent>(OnStrikeDetected);

        // NPC interactions
        EventBus.Subscribe<NPCStateChangedEvent>(OnNPCStateChanged);
        EventBus.Subscribe<NPCInteractionEvent>(OnNPCInteraction);
        EventBus.Subscribe<NPCSpawnedEvent>(OnNPCSpawned);
        EventBus.Subscribe<NPCDespawnedEvent>(OnNPCDespawned);
    }

    private void UnsubscribeFromEvents()
    {
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
        EventBus.Unsubscribe<CooperStateChangedEvent>(OnCooperStateChanged);
        EventBus.Unsubscribe<FenceStateChangedEvent>(OnFenceStateChanged);
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<GestureDetectedEvent>(OnGestureDetected);
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Unsubscribe<PlayerDodgedEvent>(OnPlayerDodged);
        EventBus.Unsubscribe<StrikeDetectedEvent>(OnStrikeDetected);
        EventBus.Unsubscribe<NPCStateChangedEvent>(OnNPCStateChanged);
        EventBus.Unsubscribe<NPCInteractionEvent>(OnNPCInteraction);
        EventBus.Unsubscribe<NPCSpawnedEvent>(OnNPCSpawned);
        EventBus.Unsubscribe<NPCDespawnedEvent>(OnNPCDespawned);
    }

    #region Public Methods

    /// <summary>
    /// Starts logging for a new scenario session.
    /// </summary>
    public void StartLogging()
    {
        eventLog.Clear();
        scenarioStartTime = Time.time;
        isLogging = true;

        LogEvent(PlayerEventType.SessionStart, "Session started");
        Debug.Log("[EventLogger] Logging started.");
    }

    /// <summary>
    /// Stops logging.
    /// </summary>
    public void StopLogging()
    {
        if (isLogging)
        {
            LogEvent(PlayerEventType.SessionEnd, "Session ended");
            isLogging = false;
            Debug.Log($"[EventLogger] Logging stopped. Total events: {eventLog.Count}");
        }
    }

    /// <summary>
    /// Clears the event log.
    /// </summary>
    public void ClearLog()
    {
        eventLog.Clear();
        Debug.Log("[EventLogger] Log cleared.");
    }

    /// <summary>
    /// Logs a custom event.
    /// </summary>
    public void LogEvent(PlayerEventType eventType, string description, Dictionary<string, string> metadata = null)
    {
        if (!isLogging && eventType != PlayerEventType.SessionStart)
            return;

        if (eventLog.Count >= maxEvents)
        {
            Debug.LogWarning("[EventLogger] Max events reached, removing oldest.");
            eventLog.RemoveAt(0);
        }

        var playerEvent = new PlayerEvent
        {
            Timestamp = Time.time - scenarioStartTime,
            EventType = eventType,
            Description = description,
            Position = GetPlayerPosition(),
            HeadOrientation = GetPlayerRotation(),
            Metadata = metadata ?? new Dictionary<string, string>()
        };

        eventLog.Add(playerEvent);

        if (logToConsole)
        {
            Debug.Log($"[EventLogger] [{playerEvent.Timestamp:F2}s] {eventType}: {description}");
        }
    }

    /// <summary>
    /// Gets events of a specific type.
    /// </summary>
    public List<PlayerEvent> GetEventsByType(PlayerEventType eventType)
    {
        return eventLog.FindAll(e => e.EventType == eventType);
    }

    /// <summary>
    /// Gets events within a time range.
    /// </summary>
    public List<PlayerEvent> GetEventsInRange(float startTime, float endTime)
    {
        return eventLog.FindAll(e => e.Timestamp >= startTime && e.Timestamp <= endTime);
    }

    /// <summary>
    /// Gets the most recent event of a type.
    /// </summary>
    public PlayerEvent? GetLastEventOfType(PlayerEventType eventType)
    {
        for (int i = eventLog.Count - 1; i >= 0; i--)
        {
            if (eventLog[i].EventType == eventType)
                return eventLog[i];
        }
        return null;
    }

    #endregion

    #region Event Handlers

    private void OnVoicePhraseRecognized(VoicePhraseRecognizedEvent e)
    {
        if (string.IsNullOrEmpty(e.Phrase)) return;

        string lower = e.Phrase.ToLower().Trim();
        if (lower == "debug" || lower == "the bug" || lower == "d bug")
        {
            logToConsole = !logToConsole;
            Debug.Log($"[EventLogger] Debug logging toggled: {(logToConsole ? "ON" : "OFF")}");
        }
    }

    private void OnCooperStateChanged(CooperStateChangedEvent e)
    {
        LogEvent(PlayerEventType.CooperStateChange,
            $"Cooper state: {e.PreviousState} -> {e.NewState}",
            new Dictionary<string, string>
            {
                { "PreviousState", e.PreviousState.ToString() },
                { "NewState", e.NewState.ToString() }
            });
    }

    private void OnFenceStateChanged(FenceStateChangedEvent e)
    {
        LogEvent(PlayerEventType.FenceStateChange,
            $"Fence quality: {e.PreviousQuality} -> {e.NewQuality}",
            new Dictionary<string, string>
            {
                { "PreviousQuality", e.PreviousQuality.ToString() },
                { "NewQuality", e.NewQuality.ToString() }
            });
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        LogEvent(PlayerEventType.ScenarioStateChange,
            $"Scenario state: {e.PreviousState} -> {e.NewState}",
            new Dictionary<string, string>
            {
                { "PreviousState", e.PreviousState.ToString() },
                { "NewState", e.NewState.ToString() }
            });
    }

    private void OnGestureDetected(GestureDetectedEvent e)
    {
        LogEvent(PlayerEventType.GestureDetected,
            $"Gesture: {e.Gesture} ({e.Hand})",
            new Dictionary<string, string>
            {
                { "Gesture", e.Gesture.ToString() },
                { "Hand", e.Hand.ToString() }
            });
    }

    private void OnVerbalCommand(VerbalCommandIssuedEvent e)
    {
        LogEvent(PlayerEventType.VerbalCommand,
            $"Verbal command: {e.PhraseId} ({e.Phase}) via {e.Source}",
            new Dictionary<string, string>
            {
                { "Phrase", e.PhraseId },
                { "Phase", e.Phase.ToString() },
                { "Source", e.Source.ToString() }
            });
    }

    private void OnPlayerDodged(PlayerDodgedEvent e)
    {
        LogEvent(PlayerEventType.DodgeDetected,
            $"Dodge: {e.Distance:F2}m {e.Direction}",
            new Dictionary<string, string>
            {
                { "Direction", e.Direction.ToString() },
                { "Distance", e.Distance.ToString("F2") }
            });
    }

    private void OnStrikeDetected(StrikeDetectedEvent e)
    {
        LogEvent(PlayerEventType.StrikeDetected,
            $"Strike: {e.TargetZone} at {e.Velocity:F1} m/s",
            new Dictionary<string, string>
            {
                { "TargetZone", e.TargetZone },
                { "Velocity", e.Velocity.ToString("F1") },
                { "Hand", e.Hand.ToString() }
            });
    }

    private void OnNPCStateChanged(NPCStateChangedEvent e)
    {
        LogEvent(PlayerEventType.NPCStateChange,
            $"NPC {e.NPCId}: {e.PreviousState} -> {e.NewState}",
            new Dictionary<string, string>
            {
                { "NPCId", e.NPCId },
                { "PreviousState", e.PreviousState },
                { "NewState", e.NewState }
            });
    }

    private void OnNPCInteraction(NPCInteractionEvent e)
    {
        LogEvent(PlayerEventType.NPCInteraction,
            $"NPC interaction: {e.NPCId} - {e.InteractionType}",
            new Dictionary<string, string>
            {
                { "NPCId", e.NPCId },
                { "InteractionType", e.InteractionType }
            });
    }

    private void OnNPCSpawned(NPCSpawnedEvent e)
    {
        LogEvent(PlayerEventType.NPCSpawned,
            $"NPC spawned: {e.NPCId} ({e.Type})",
            new Dictionary<string, string>
            {
                { "NPCId", e.NPCId },
                { "Type", e.Type.ToString() }
            });
    }

    private void OnNPCDespawned(NPCDespawnedEvent e)
    {
        LogEvent(PlayerEventType.NPCDespawned,
            $"NPC despawned: {e.NPCId} ({e.Type})",
            new Dictionary<string, string>
            {
                { "NPCId", e.NPCId },
                { "Type", e.Type.ToString() }
            });
    }

    #endregion

    #region Helpers

    private Vector3 GetPlayerPosition()
    {
        if (HandTrackingState.Instance != null && HandTrackingState.Instance.HeadTransform != null)
        {
            return HandTrackingState.Instance.HeadTransform.position;
        }

        var camera = Camera.main;
        return camera != null ? camera.transform.position : Vector3.zero;
    }

    private Quaternion GetPlayerRotation()
    {
        if (HandTrackingState.Instance != null && HandTrackingState.Instance.HeadTransform != null)
        {
            return HandTrackingState.Instance.HeadTransform.rotation;
        }

        var camera = Camera.main;
        return camera != null ? camera.transform.rotation : Quaternion.identity;
    }

    #endregion
}

/// <summary>
/// A single logged event.
/// Per TDD Section 3.4.1.
/// </summary>
[System.Serializable]
public struct PlayerEvent
{
    public float Timestamp;
    public PlayerEventType EventType;
    public string Description;
    public Vector3 Position;
    public Quaternion HeadOrientation;
    public Dictionary<string, string> Metadata;
}

/// <summary>
/// Types of events that can be logged.
/// </summary>
public enum PlayerEventType
{
    // Session
    SessionStart,
    SessionEnd,

    // State changes
    CooperStateChange,
    FenceStateChange,
    ScenarioStateChange,

    // Player actions
    GestureDetected,
    VerbalCommand,
    DodgeDetected,
    StrikeDetected,
    PositionSnapshot,

    // NPC events
    NPCSpawned,
    NPCDespawned,
    NPCStateChange,
    NPCInteraction,

    // UI events
    InstructionalPause,

    // Custom
    Custom
}
