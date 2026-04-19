using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Top-level controller for the bus stop scenario.
///
/// Per TDD Section 5.1:
/// "The Scenario State Machine is the top-level controller for the bus stop scenario.
/// It defines the sequence of scenario phases, manages transitions between them,
/// and publishes state-change events that other systems subscribe to."
/// </summary>
public class ScenarioStateMachine : MonoBehaviour
{
    public static ScenarioStateMachine Instance { get; private set; }

    [Header("Startup")]
    [SerializeField] private bool autoStartOnSceneLoad = true;
    [SerializeField] private float autoStartDelay = 2f;

    [Header("Current State")]
    [SerializeField] private ScenarioState currentState = ScenarioState.None;
    [SerializeField] private float stateStartTime = 0f;
    [SerializeField] private float scenarioStartTime = 0f;

    // Flag to skip transition check for one frame after transitioning
    private bool justTransitioned = false;

    // Time-based protection against immediate transitions (more robust than flag)
    private const float TRANSITION_GRACE_PERIOD = 0.5f;

    [Header("Countdown Timer")]
    [SerializeField] private float countdownDuration = 300f; // 5 minutes
    [SerializeField] private float currentCountdown = 300f;
    [SerializeField] private bool countdownRunning = false;

    [Header("State Minimum Durations (seconds)")]
    [SerializeField] private float arrivalMinDuration = 15f;
    [SerializeField] private float scanningMinDuration = 15f;
    [SerializeField] private float pedestrianMinDuration = 10f;
    [SerializeField] private float oldLadyArrivalMinDuration = 10f;
    [SerializeField] private float phase1MinDuration = 30f;
    [SerializeField] private float phase1ResolutionMinDuration = 10f;
    [SerializeField] private float phase2EntryMinDuration = 10f;
    [SerializeField] private float phase2InterviewMinDuration = 5f;
    [SerializeField] private float phase2ApproachMinDuration = 15f;
    [SerializeField] private float phase2ResolutionMinDuration = 5f;
    [SerializeField] private float postIncidentMinDuration = 30f;
    [SerializeField] private float busArrivalMinDuration = 10f;

    // Public properties
    public ScenarioState CurrentState => currentState;
    public float StateElapsedTime => Time.time - stateStartTime;
    public float ScenarioElapsedTime => Time.time - scenarioStartTime;
    public float CountdownRemaining => currentCountdown;
    public string CountdownFormatted => FormatCountdown(currentCountdown);

    // Events
    public event Action<ScenarioState, ScenarioState> OnStateChanged;
    public event Action<float> OnCountdownTick;
    public event Action OnCountdownComplete;

    // Transition conditions registry
    private Dictionary<ScenarioState, Func<bool>> transitionConditions = new Dictionary<ScenarioState, Func<bool>>();
    private Dictionary<ScenarioState, ScenarioState> nextStates = new Dictionary<ScenarioState, ScenarioState>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeTransitions();
    }

    private void Start()
    {
        // Subscribe to pause end events to advance state immediately after instructional pauses
        EventBus.Subscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);

        if (autoStartOnSceneLoad && currentState == ScenarioState.None)
        {
            StartCoroutine(AutoStartCoroutine());
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);
    }

    private void OnInstructionalPauseEnded(InstructionalPauseEndedEvent e)
    {
        // When the Arrival pause ends, advance to Scanning immediately
        // This creates a seamless flow: Welcome dialog -> Continue -> Situational Awareness dialog
        // Note: Scanning state continues after its pause ends to allow user to scan objects
        if (currentState == ScenarioState.Arrival)
        {
            Debug.Log("[ScenarioStateMachine] Arrival pause ended - advancing to Scanning immediately");
            TransitionTo(ScenarioState.Scanning);
        }
        // Other states continue with normal min duration timing after pause ends
    }

    private System.Collections.IEnumerator AutoStartCoroutine()
    {
        Debug.Log($"[ScenarioStateMachine] Auto-starting scenario in {autoStartDelay} seconds...");
        yield return new WaitForSeconds(autoStartDelay);
        StartScenario();
    }

    private void InitializeTransitions()
    {
        // Define state flow
        nextStates[ScenarioState.Arrival] = ScenarioState.Scanning;
        nextStates[ScenarioState.Scanning] = ScenarioState.Pedestrian;

        // Scanning state requires player to scan at least 3 objects before advancing
        transitionConditions[ScenarioState.Scanning] = () =>
            ScanningHighlightManager.Instance != null &&
            ScanningHighlightManager.Instance.HasScannedEnoughObjects();

        nextStates[ScenarioState.Pedestrian] = ScenarioState.OldLadyArrival;

        // Pedestrian state requires pedestrian to reach exit point before advancing
        transitionConditions[ScenarioState.Pedestrian] = () =>
        {
            var pedestrian = NPCManager.Instance?.GetNPCOfType(NPCType.Pedestrian) as PedestrianNPC;
            return pedestrian != null && pedestrian.HasCompletedInteraction;
        };

        nextStates[ScenarioState.OldLadyArrival] = ScenarioState.Phase1_SocialViolence;

        // OldLadyArrival state requires old lady to reach the bench and sit down before advancing
        transitionConditions[ScenarioState.OldLadyArrival] = () =>
        {
            var oldLady = NPCManager.Instance?.GetNPCOfType(NPCType.OldLady) as OldLadyNPC;
            return oldLady != null && oldLady.HasReachedBench;
        };
        nextStates[ScenarioState.Phase1_SocialViolence] = ScenarioState.Phase1_Resolution;
        nextStates[ScenarioState.Phase1_Resolution] = ScenarioState.Phase2_CriminalEntry;
        nextStates[ScenarioState.Phase2_CriminalEntry] = ScenarioState.Phase2_Interview;
        nextStates[ScenarioState.Phase2_Interview] = ScenarioState.Phase2_Approach;
        nextStates[ScenarioState.Phase2_Approach] = ScenarioState.Phase2_Resolution;
        nextStates[ScenarioState.Phase2_Resolution] = ScenarioState.PostIncident;
        nextStates[ScenarioState.PostIncident] = ScenarioState.BusArrival;
        nextStates[ScenarioState.BusArrival] = ScenarioState.Debrief;
    }

    private void Update()
    {
        if (currentState == ScenarioState.None || currentState == ScenarioState.Debrief)
            return;

        // Update countdown
        if (countdownRunning)
        {
            currentCountdown -= Time.deltaTime;
            OnCountdownTick?.Invoke(currentCountdown);

            if (currentCountdown <= 0)
            {
                currentCountdown = 0;
                countdownRunning = false;
                OnCountdownComplete?.Invoke();
            }
        }

        // Skip transition check for one frame after a transition
        // This ensures stateStartTime is properly used for elapsed time calculation
        if (justTransitioned)
        {
            justTransitioned = false;
            return;
        }

        // Check for state transition
        CheckTransition();
    }

    #region State Management

    /// <summary>
    /// Starts the scenario from the beginning.
    /// </summary>
    public void StartScenario()
    {
        scenarioStartTime = Time.time;
        currentCountdown = countdownDuration;
        countdownRunning = true;

        // Start event logging
        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.StartLogging();
        }

        TransitionTo(ScenarioState.Arrival);

        Debug.Log("[ScenarioStateMachine] Scenario started.");
    }

    /// <summary>
    /// Forces a transition to a specific state.
    /// </summary>
    public void TransitionTo(ScenarioState newState)
    {
        if (currentState == newState) return;

        ScenarioState previousState = currentState;
        currentState = newState;
        stateStartTime = Time.time;
        justTransitioned = true; // Skip next CheckTransition to ensure elapsed time is correct

        Debug.Log($"[ScenarioStateMachine] {previousState} -> {newState} (stateStartTime={stateStartTime:F2}, Time.time={Time.time:F2}, instanceID={GetHashCode()})");

        OnStateChanged?.Invoke(previousState, newState);

        EventBus.Publish(new ScenarioStateChangedEvent
        {
            PreviousState = previousState,
            NewState = newState,
            Timestamp = Time.time
        });

        // Handle state-specific entry logic
        OnEnterState(newState);
    }

    /// <summary>
    /// Advances to the next state in the sequence.
    /// </summary>
    public void AdvanceToNextState()
    {
        if (nextStates.TryGetValue(currentState, out ScenarioState next))
        {
            TransitionTo(next);
        }
        else
        {
            Debug.LogWarning($"[ScenarioStateMachine] No next state defined for {currentState}");
        }
    }

    /// <summary>
    /// Signals that a state's primary objective is complete.
    /// The state machine will transition when minimum duration is met.
    /// </summary>
    public void SignalStateComplete()
    {
        // Mark current state as ready to transition
        // Actual transition happens in CheckTransition when min duration is met
        Debug.Log($"[ScenarioStateMachine] State {currentState} signaled complete.");
    }

    private void CheckTransition()
    {
        float minDuration = GetMinDuration(currentState);
        float elapsed = StateElapsedTime;

        // ROBUST CHECK: If elapsed time is impossibly high (>= minDuration) but we just transitioned,
        // this indicates stateStartTime wasn't set correctly. Use grace period as fallback.
        if (elapsed < TRANSITION_GRACE_PERIOD)
        {
            // We definitely just transitioned, don't check yet
            return;
        }

        // Sanity check: if elapsed time jumps immediately to near minDuration, something is wrong
        if (elapsed >= minDuration && elapsed < minDuration + 1f)
        {
            // Log warning to help diagnose timing issues
            Debug.LogWarning($"[ScenarioStateMachine] CheckTransition: Suspicious elapsed time {elapsed:F2}s for {currentState}. " +
                           $"stateStartTime={stateStartTime:F2}, Time.time={Time.time:F2}, instanceID={GetHashCode()}");
        }

        // Check if minimum duration has passed
        if (elapsed < minDuration)
            return;

        // Check custom transition conditions if any
        if (transitionConditions.TryGetValue(currentState, out Func<bool> condition))
        {
            if (!condition())
                return;
        }

        // Log before advancing
        Debug.Log($"[ScenarioStateMachine] CheckTransition: {currentState} elapsed={elapsed:F2}s >= minDuration={minDuration:F2}s, advancing...");

        // All conditions met - advance to next state
        AdvanceToNextState();
    }

    private void OnEnterState(ScenarioState state)
    {
        switch (state)
        {
            case ScenarioState.Arrival:
                // Narrator introduction begins
                break;

            case ScenarioState.Scanning:
                // Enable scanning highlights
                break;

            case ScenarioState.Pedestrian:
                // NPC Manager will spawn pedestrian via event
                break;

            case ScenarioState.OldLadyArrival:
                // NPC Manager will spawn old lady via event
                break;

            case ScenarioState.Phase1_SocialViolence:
                // NPC Manager will spawn homeless NPC via event
                break;

            case ScenarioState.Phase2_CriminalEntry:
                // NPC Manager will spawn criminal via event
                break;

            case ScenarioState.BusArrival:
                // Bus arrives, countdown should be near 0
                break;

            case ScenarioState.Debrief:
                // Stop logging and transition to debrief scene
                if (EventLogger.Instance != null)
                {
                    EventLogger.Instance.StopLogging();
                }
                // GameManager will handle scene transition
                break;
        }
    }

    #endregion

    #region Helpers

    private float GetMinDuration(ScenarioState state)
    {
        return state switch
        {
            ScenarioState.Arrival => arrivalMinDuration,
            ScenarioState.Scanning => scanningMinDuration,
            ScenarioState.Pedestrian => pedestrianMinDuration,
            ScenarioState.OldLadyArrival => oldLadyArrivalMinDuration,
            ScenarioState.Phase1_SocialViolence => phase1MinDuration,
            ScenarioState.Phase1_Resolution => phase1ResolutionMinDuration,
            ScenarioState.Phase2_CriminalEntry => phase2EntryMinDuration,
            ScenarioState.Phase2_Interview => phase2InterviewMinDuration,
            ScenarioState.Phase2_Approach => phase2ApproachMinDuration,
            ScenarioState.Phase2_Resolution => phase2ResolutionMinDuration,
            ScenarioState.PostIncident => postIncidentMinDuration,
            ScenarioState.BusArrival => busArrivalMinDuration,
            _ => 0f
        };
    }

    private string FormatCountdown(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        return $"{minutes}:{secs:00}";
    }

    /// <summary>
    /// Gets the countdown value at a specific scenario timestamp.
    /// Useful for timeline alignment.
    /// </summary>
    public float GetCountdownAtTime(float scenarioTime)
    {
        return Mathf.Max(0, countdownDuration - scenarioTime);
    }

    /// <summary>
    /// Checks if we're in a specific phase.
    /// </summary>
    public bool IsInPhase1 =>
        currentState == ScenarioState.Phase1_SocialViolence ||
        currentState == ScenarioState.Phase1_Resolution;

    public bool IsInPhase2 =>
        currentState == ScenarioState.Phase2_CriminalEntry ||
        currentState == ScenarioState.Phase2_Interview ||
        currentState == ScenarioState.Phase2_Approach ||
        currentState == ScenarioState.Phase2_Resolution;

    #endregion

    #region Debug

    [ContextMenu("Start Scenario")]
    private void DebugStartScenario()
    {
        StartScenario();
    }

    [ContextMenu("Advance State")]
    private void DebugAdvanceState()
    {
        AdvanceToNextState();
    }

    [ContextMenu("Skip to Phase 1")]
    private void DebugSkipToPhase1()
    {
        TransitionTo(ScenarioState.Phase1_SocialViolence);
    }

    [ContextMenu("Skip to Phase 2")]
    private void DebugSkipToPhase2()
    {
        TransitionTo(ScenarioState.Phase2_CriminalEntry);
    }

    #endregion
}
