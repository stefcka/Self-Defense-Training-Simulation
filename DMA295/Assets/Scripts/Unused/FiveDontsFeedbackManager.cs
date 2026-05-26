using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Provides real-time subtle feedback when the player violates one of the Five Don'ts:
/// 1. Don't be predictable
/// 2. Don't be distracted
/// 3. Don't be an easy target
/// 4. Don't freeze
/// 5. Don't escalate unnecessarily
///
/// Per issue #92:
/// "Implement real-time subtle feedback when the player violates one of the Five Don'ts.
/// Feedback is a brief audio cue and/or haptic pulse (not intrusive enough to break immersion).
/// Violations are logged for debrief."
/// </summary>
public class FiveDontsFeedbackManager : MonoBehaviour
{
    private static FiveDontsFeedbackManager _instance;
    public static FiveDontsFeedbackManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<FiveDontsFeedbackManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Settings")]
    [SerializeField] private bool feedbackEnabled = true;
    [SerializeField] private float feedbackCooldown = 3f; // Minimum time between same type feedback

    [Header("Audio Feedback")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip predictableCue;
    [SerializeField] private AudioClip distractedCue;
    [SerializeField] private AudioClip easyTargetCue;
    [SerializeField] private AudioClip freezeCue;
    [SerializeField] private AudioClip escalateCue;
    [SerializeField] private float feedbackVolume = 0.3f;

    [Header("Detection Thresholds")]
    [Tooltip("Time in same position to trigger predictable warning")]
    [SerializeField] private float predictableThreshold = 30f;

    [Tooltip("Time looking away from threat to trigger distracted warning")]
    [SerializeField] private float distractedThreshold = 5f;

    [Tooltip("Time in White state during threat to trigger easy target warning")]
    [SerializeField] private float easyTargetThreshold = 10f;

    [Tooltip("Time with no movement during threat to trigger freeze warning")]
    [SerializeField] private float freezeThreshold = 3f;

    [Tooltip("Number of aggressive escalations without justification")]
    [SerializeField] private int unnecessaryEscalationThreshold = 2;

    [Header("State Tracking")]
    [SerializeField] private Vector3 lastPosition;
    [SerializeField] private float positionStationaryTime = 0f;
    [SerializeField] private float lookingAwayTime = 0f;
    [SerializeField] private float whiteStateTime = 0f;
    [SerializeField] private float noMovementTime = 0f;
    [SerializeField] private int escalationCount = 0;

    // Violation tracking
    private Dictionary<DontType, float> lastFeedbackTime = new Dictionary<DontType, float>();
    private Dictionary<DontType, int> violationCounts = new Dictionary<DontType, int>();
    private List<ViolationRecord> violationLog = new List<ViolationRecord>();

    public enum DontType
    {
        DontBePredictable,
        DontBeDistracted,
        DontBeAnEasyTarget,
        DontFreeze,
        DontEscalateUnnecessarily
    }

    [System.Serializable]
    public class ViolationRecord
    {
        public DontType Type;
        public float Timestamp;
        public string Context;
        public ScenarioState ScenarioState;
    }

    // Events
    public event System.Action<DontType, string> OnViolationDetected;

    private bool isMonitoring = false;
    private NPCBase currentThreat = null;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        InitializeTracking();
    }

    private void OnEnable()
    {
        // Ensure tracking is initialized (for EditMode tests)
        if (violationCounts.Count == 0)
        {
            InitializeTracking();
        }
    }

    private void Start()
    {
        // Load settings
        feedbackEnabled = PlayerPrefs.GetInt("FiveDontsFeedbackEnabled", 1) == 1;

        // Subscribe to events
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<CooperStateChangedEvent>(OnCooperStateChanged);
        EventBus.Subscribe<VerbalCommandIssuedEvent>(OnVerbalCommandIssued);
        EventBus.Subscribe<PlayerPositionSnapshotEvent>(OnPlayerPositionSnapshot);

        // Create audio source if needed
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D sound
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<CooperStateChangedEvent>(OnCooperStateChanged);
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommandIssued);
        EventBus.Unsubscribe<PlayerPositionSnapshotEvent>(OnPlayerPositionSnapshot);
    }

    private void Update()
    {
        if (!isMonitoring || !feedbackEnabled) return;

        UpdatePredictableDetection();
        UpdateDistractedDetection();
        UpdateFreezeDetection();
    }

    private void InitializeTracking()
    {
        foreach (DontType type in System.Enum.GetValues(typeof(DontType)))
        {
            lastFeedbackTime[type] = -feedbackCooldown;
            violationCounts[type] = 0;
        }
    }

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // Start monitoring during threat phases
        bool inThreatPhase = e.NewState == ScenarioState.Phase1_SocialViolence ||
                            e.NewState == ScenarioState.Phase2_Interview ||
                            e.NewState == ScenarioState.Phase2_Approach;

        if (inThreatPhase && !isMonitoring)
        {
            StartMonitoring();
        }
        else if (!inThreatPhase && isMonitoring)
        {
            StopMonitoring();
        }

        // Find current threat NPC
        if (inThreatPhase && NPCManager.Instance != null)
        {
            if (e.NewState == ScenarioState.Phase1_SocialViolence)
            {
                currentThreat = NPCManager.Instance.GetNPCOfType(NPCType.Homeless);
            }
            else
            {
                currentThreat = NPCManager.Instance.GetNPCOfType(NPCType.Criminal);
            }
        }
    }

    private void OnCooperStateChanged(CooperStateChangedEvent e)
    {
        if (!isMonitoring) return;

        // Track White state time (Easy Target)
        if (e.NewState == CooperState.White)
        {
            whiteStateTime = 0f;
        }
        else
        {
            // Check if was in White too long
            if (whiteStateTime >= easyTargetThreshold)
            {
                TriggerViolation(DontType.DontBeAnEasyTarget,
                    $"Remained unaware (White) for {whiteStateTime:F1}s during threat");
            }
            whiteStateTime = 0f;
        }
    }

    private void OnVerbalCommandIssued(VerbalCommandIssuedEvent e)
    {
        if (!isMonitoring) return;

        // Check for unnecessary escalation
        if (e.Phase == VerbalPhase.Escalated)
        {
            escalationCount++;

            // Check if escalation was justified
            bool justified = IsEscalationJustified();

            if (!justified && escalationCount >= unnecessaryEscalationThreshold)
            {
                TriggerViolation(DontType.DontEscalateUnnecessarily,
                    $"Escalated verbally without clear justification ({escalationCount} times)");
                escalationCount = 0; // Reset after feedback
            }
        }
    }

    private void OnPlayerPositionSnapshot(PlayerPositionSnapshotEvent e)
    {
        if (!isMonitoring) return;

        // Update position tracking
        float distance = Vector3.Distance(e.HeadPosition, lastPosition);

        if (distance < 0.1f)
        {
            noMovementTime += Time.deltaTime;
        }
        else
        {
            noMovementTime = 0f;
        }

        lastPosition = e.HeadPosition;
    }

    #endregion

    #region Detection Logic

    private void StartMonitoring()
    {
        isMonitoring = true;
        lastPosition = GetPlayerPosition();
        positionStationaryTime = 0f;
        lookingAwayTime = 0f;
        whiteStateTime = 0f;
        noMovementTime = 0f;
        escalationCount = 0;

        Debug.Log("[FiveDontsFeedback] Started monitoring");
    }

    private void StopMonitoring()
    {
        isMonitoring = false;
        currentThreat = null;

        Debug.Log("[FiveDontsFeedback] Stopped monitoring");
    }

    private void UpdatePredictableDetection()
    {
        Vector3 currentPos = GetPlayerPosition();
        float distance = Vector3.Distance(currentPos, lastPosition);

        if (distance < 0.3f) // Within 30cm
        {
            positionStationaryTime += Time.deltaTime;

            if (positionStationaryTime >= predictableThreshold)
            {
                TriggerViolation(DontType.DontBePredictable,
                    $"Remained in same position for {positionStationaryTime:F0}s");
                positionStationaryTime = 0f; // Reset after feedback
            }
        }
        else
        {
            positionStationaryTime = 0f;
            lastPosition = currentPos;
        }
    }

    private void UpdateDistractedDetection()
    {
        if (currentThreat == null) return;

        Transform playerHead = GetPlayerHeadTransform();
        if (playerHead == null) return;

        // Check if player is looking at threat
        Vector3 toThreat = (currentThreat.GetHeadPosition() - playerHead.position).normalized;
        float angle = Vector3.Angle(playerHead.forward, toThreat);

        if (angle > 60f) // Looking more than 60 degrees away
        {
            lookingAwayTime += Time.deltaTime;

            if (lookingAwayTime >= distractedThreshold)
            {
                TriggerViolation(DontType.DontBeDistracted,
                    $"Looked away from threat for {lookingAwayTime:F1}s");
                lookingAwayTime = 0f;
            }
        }
        else
        {
            lookingAwayTime = 0f;
        }
    }

    private void UpdateFreezeDetection()
    {
        // Also update White state time if in White
        if (CooperStateTracker.Instance != null &&
            CooperStateTracker.Instance.CurrentState == CooperState.White)
        {
            whiteStateTime += Time.deltaTime;
        }

        // Check for freeze (no movement during threat)
        if (noMovementTime >= freezeThreshold)
        {
            // Check if this is actually a freeze (no head movement either)
            Transform head = GetPlayerHeadTransform();
            if (head != null)
            {
                // Simple check - if truly frozen, trigger feedback
                TriggerViolation(DontType.DontFreeze,
                    $"No movement detected for {noMovementTime:F1}s during threat");
                noMovementTime = 0f;
            }
        }
    }

    private bool IsEscalationJustified()
    {
        // Escalation is justified if:
        // 1. Threat is in aggressive state
        // 2. Player has already tried Ask and Tell
        // 3. Threat is within danger zone

        if (currentThreat == null) return false;

        // Check threat proximity
        float distance = currentThreat.GetDistanceToPlayer();
        if (distance < 1.5f) return true; // Close enough to justify

        // Check if threat is aggressive
        if (currentThreat.CurrentState.Contains("Aggressive")) return true;

        return false;
    }

    #endregion

    #region Feedback

    private void TriggerViolation(DontType type, string context)
    {
        if (!feedbackEnabled) return;

        // Check cooldown
        if (Time.time - lastFeedbackTime[type] < feedbackCooldown)
        {
            return;
        }

        lastFeedbackTime[type] = Time.time;
        violationCounts[type]++;

        // Record violation
        var record = new ViolationRecord
        {
            Type = type,
            Timestamp = Time.time,
            Context = context,
            ScenarioState = ScenarioStateMachine.Instance?.CurrentState ?? ScenarioState.None
        };
        violationLog.Add(record);

        // Play audio feedback
        PlayFeedbackSound(type);

        // Trigger haptic feedback
        TriggerHapticFeedback();

        // Fire event
        OnViolationDetected?.Invoke(type, context);

        // Log for debrief
        LogViolation(type, context);

        Debug.Log($"[FiveDontsFeedback] Violation: {type} - {context}");
    }

    private void PlayFeedbackSound(DontType type)
    {
        AudioClip clip = type switch
        {
            DontType.DontBePredictable => predictableCue,
            DontType.DontBeDistracted => distractedCue,
            DontType.DontBeAnEasyTarget => easyTargetCue,
            DontType.DontFreeze => freezeCue,
            DontType.DontEscalateUnnecessarily => escalateCue,
            _ => null
        };

        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, feedbackVolume);
        }
    }

    private void TriggerHapticFeedback()
    {
        // Trigger subtle haptic on both controllers
        try
        {
            OVRInput.SetControllerVibration(0.1f, 0.2f, OVRInput.Controller.LTouch);
            OVRInput.SetControllerVibration(0.1f, 0.2f, OVRInput.Controller.RTouch);
        }
        catch
        {
            // Haptics not available
        }
    }

    private void LogViolation(DontType type, string context)
    {
        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.LogEvent(PlayerEventType.Custom, $"FiveDonts: {type}",
                new Dictionary<string, string>
                {
                    { "ViolationType", type.ToString() },
                    { "Context", context },
                    { "ViolationCount", violationCounts[type].ToString() }
                });
        }
    }

    #endregion

    #region Helpers

    private Vector3 GetPlayerPosition()
    {
        if (PlayerController.Instance != null)
        {
            return PlayerController.Instance.WorldPosition;
        }
        return Camera.main?.transform.position ?? Vector3.zero;
    }

    private Transform GetPlayerHeadTransform()
    {
        if (PlayerController.Instance != null)
        {
            return PlayerController.Instance.transform;
        }
        return Camera.main?.transform;
    }

    #endregion

    #region Public API

    /// <summary>
    /// Gets whether feedback is enabled.
    /// </summary>
    public bool FeedbackEnabled
    {
        get => feedbackEnabled;
        set
        {
            feedbackEnabled = value;
            PlayerPrefs.SetInt("FiveDontsFeedbackEnabled", value ? 1 : 0);
        }
    }

    /// <summary>
    /// Gets the violation count for a specific Don't.
    /// </summary>
    public int GetViolationCount(DontType type)
    {
        return violationCounts.TryGetValue(type, out int count) ? count : 0;
    }

    /// <summary>
    /// Gets the total violation count.
    /// </summary>
    public int TotalViolations
    {
        get
        {
            int total = 0;
            foreach (var count in violationCounts.Values)
            {
                total += count;
            }
            return total;
        }
    }

    /// <summary>
    /// Gets the violation log for debrief.
    /// </summary>
    public IReadOnlyList<ViolationRecord> GetViolationLog()
    {
        return violationLog.AsReadOnly();
    }

    /// <summary>
    /// Gets a summary of violations for debrief display.
    /// </summary>
    public Dictionary<DontType, (int count, string description)> GetViolationSummary()
    {
        // Ensure tracking is initialized (for EditMode tests)
        if (violationCounts.Count == 0)
        {
            InitializeTracking();
        }

        var summary = new Dictionary<DontType, (int count, string description)>();

        summary[DontType.DontBePredictable] = (
            violationCounts[DontType.DontBePredictable],
            "Staying in one place too long makes you predictable");

        summary[DontType.DontBeDistracted] = (
            violationCounts[DontType.DontBeDistracted],
            "Looking away from a threat reduces your reaction time");

        summary[DontType.DontBeAnEasyTarget] = (
            violationCounts[DontType.DontBeAnEasyTarget],
            "Remaining unaware (White state) signals vulnerability");

        summary[DontType.DontFreeze] = (
            violationCounts[DontType.DontFreeze],
            "Freezing prevents you from taking protective action");

        summary[DontType.DontEscalateUnnecessarily] = (
            violationCounts[DontType.DontEscalateUnnecessarily],
            "Unnecessary escalation can turn a tense situation violent");

        return summary;
    }

    /// <summary>
    /// Resets all violation tracking (for new scenario).
    /// </summary>
    public void ResetViolations()
    {
        foreach (DontType type in System.Enum.GetValues(typeof(DontType)))
        {
            violationCounts[type] = 0;
            lastFeedbackTime[type] = -feedbackCooldown;
        }
        violationLog.Clear();
    }

    #endregion
}
