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

    [Header("Countdown Timer")]
    [SerializeField] private float countdownDuration = 300f; // 5 minutes
    [SerializeField] private float currentCountdown = 300f;
    [SerializeField] private bool countdownRunning = false;

    [Header("State Minimum Durations (seconds)")]
    [SerializeField] private float arrivalMinDuration = 15f;
    [SerializeField] private float scanningMinDuration = 0f; // No delay - transition immediately when 4 objects scanned
    [SerializeField] private float pedestrianMinDuration = 10f;
    [SerializeField] private float oldLadyArrivalMinDuration = 10f;
    [SerializeField] private float phase1MinDuration = 30f;
    [SerializeField] private float phase1ResolutionMinDuration = 1f; // Reduced from 10f - no need for long delay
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

    // Flag to indicate current state's objective is complete
    private bool stateObjectiveComplete = false;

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
        EventBus.Subscribe<ScanningHighlightEvent>(OnObjectScanned);
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);

        if (autoStartOnSceneLoad && currentState == ScenarioState.None)
        {
            StartCoroutine(AutoStartCoroutine());
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);
        EventBus.Unsubscribe<ScanningHighlightEvent>(OnObjectScanned);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
    }

    private void OnVoicePhraseRecognized(VoicePhraseRecognizedEvent e)
    {
        string phrase = e.Phrase.ToLower();

        Debug.Log($"[ScenarioStateMachine] Voice phrase received: \"{e.Phrase}\"");

        if (phrase.Contains("restart"))
        {
            Debug.Log("[ScenarioStateMachine] Restart command detected - resetting to Arrival");
            RestartScenario();
        }
        else if (phrase.Contains("skip phase three") || phrase.Contains("skip phase 3"))
        {
            Debug.Log("[ScenarioStateMachine] Skip Phase 3 command detected - jumping to Phase3Instructions");
            SkipToPhase3();
        }
        else if (phrase.Contains("skip scenario") || phrase.Contains("skip"))
        {
            Debug.Log("[ScenarioStateMachine] Skip command detected - spawning homeless");
            SkipToPhase1();
        }
    }

    /// <summary>
    /// Skips directly to Phase 1 Social Violence (spawns homeless NPC immediately).
    /// Used for testing or when player says "skip scenario".
    /// </summary>
    public void SkipToPhase1()
    {
        Debug.Log("[TRACE1][ScenarioStateMachine] SkipToPhase1 called");

        bool pauseManagerExists = InstructionalPauseManager.Instance != null;
        bool wasPaused = pauseManagerExists && InstructionalPauseManager.Instance.IsPaused;
        Debug.Log($"[TRACE1][ScenarioStateMachine] SkipToPhase1 - pauseManager={pauseManagerExists}, wasPaused={wasPaused}");

        // Properly dismiss any active instructional pause (clears isPaused flag)
        if (pauseManagerExists && wasPaused)
        {
            Debug.Log("[TRACE1][ScenarioStateMachine] Calling ResumePause");
            InstructionalPauseManager.Instance.ResumePause();
        }
        else if (InstructionPanel.Instance != null)
        {
            Debug.Log("[TRACE1][ScenarioStateMachine] Calling HidePanel (no active pause)");
            InstructionPanel.Instance.HidePanel();
        }

        // Clear triggered pauses for Phase1_SocialViolence so they show again if needed
        if (pauseManagerExists)
        {
            Debug.Log("[TRACE1][ScenarioStateMachine] Clearing pauses for Phase1_SocialViolence");
            InstructionalPauseManager.Instance.ClearPausesForState(ScenarioState.Phase1_SocialViolence);
            Debug.Log($"[TRACE1][ScenarioStateMachine] After clear - isPaused={InstructionalPauseManager.Instance.IsPaused}");
        }

        // Reset countdown
        scenarioStartTime = Time.time;
        currentCountdown = countdownDuration;
        countdownRunning = true;

        Debug.Log("[TRACE1][ScenarioStateMachine] About to TransitionTo Phase1_SocialViolence");
        // Transition directly to Phase 1 Social Violence (spawns homeless immediately)
        TransitionTo(ScenarioState.Phase1_SocialViolence);

        Debug.Log("[ScenarioStateMachine] Skipped to Phase 1 - homeless spawning.");
    }

    /// <summary>
    /// Skips to Phase 2 Instructions.
    /// Used for testing or when player says "skip phase 2".
    /// </summary>
    public void SkipToPhase2()
    {
        Debug.Log("[TRACE1][ScenarioStateMachine] SkipToPhase2 called");

        bool pauseManagerExists = InstructionalPauseManager.Instance != null;
        bool wasPaused = pauseManagerExists && InstructionalPauseManager.Instance.IsPaused;
        Debug.Log($"[TRACE1][ScenarioStateMachine] SkipToPhase2 - pauseManager={pauseManagerExists}, wasPaused={wasPaused}");

        // Properly dismiss any active instructional pause (clears isPaused flag)
        if (pauseManagerExists && wasPaused)
        {
            Debug.Log("[TRACE1][ScenarioStateMachine] Calling ResumePause");
            InstructionalPauseManager.Instance.ResumePause();
        }
        else if (InstructionPanel.Instance != null)
        {
            Debug.Log("[TRACE1][ScenarioStateMachine] Calling HidePanel (no active pause)");
            InstructionPanel.Instance.HidePanel();
        }

        // Clear triggered pauses for Phase2Instructions so they show again
        if (pauseManagerExists)
        {
            Debug.Log("[TRACE1][ScenarioStateMachine] Clearing pauses for Phase2Instructions");
            InstructionalPauseManager.Instance.ClearPausesForState(ScenarioState.Phase2Instructions);
            Debug.Log($"[TRACE1][ScenarioStateMachine] After clear - isPaused={InstructionalPauseManager.Instance.IsPaused}");
        }

        // Reset countdown
        scenarioStartTime = Time.time;
        currentCountdown = countdownDuration;
        countdownRunning = true;

        Debug.Log("[TRACE1][ScenarioStateMachine] About to TransitionTo Phase2Instructions");
        // Transition to Phase 2 Instructions (not directly to CriminalEntry)
        TransitionTo(ScenarioState.Phase2Instructions);

        Debug.Log("[ScenarioStateMachine] Skipped to Phase 2 Instructions.");
    }

    /// <summary>
    /// Skips directly to Phase 3 Instructions.
    /// Used for testing physical defense mechanics.
    /// </summary>
    public void SkipToPhase3()
    {
        Debug.Log("[ScenarioStateMachine] Skipping to Phase 3 Instructions...");

        // Properly dismiss any active instructional pause (clears isPaused flag)
        if (InstructionalPauseManager.Instance != null && InstructionalPauseManager.Instance.IsPaused)
        {
            InstructionalPauseManager.Instance.ResumePause();
        }
        else if (InstructionPanel.Instance != null)
        {
            InstructionPanel.Instance.HidePanel();
        }

        // Clear triggered pauses for Phase3Instructions so they show again
        if (InstructionalPauseManager.Instance != null)
        {
            InstructionalPauseManager.Instance.ClearPausesForState(ScenarioState.Phase3Instructions);
        }

        // Reset countdown
        scenarioStartTime = Time.time;
        currentCountdown = countdownDuration;
        countdownRunning = true;

        // Transition to Phase 3 Instructions
        TransitionTo(ScenarioState.Phase3Instructions);

        Debug.Log("[ScenarioStateMachine] Skipped to Phase 3 Instructions.");
    }

    private void OnInstructionalPauseEnded(InstructionalPauseEndedEvent e)
    {
        Debug.Log($"[ScenarioStateMachine] Received InstructionalPauseEndedEvent. CurrentState: {currentState}");
        // InstructionPanel handles Arrival, PedestrianInstructions, and Phase1Instructions
        // Other pauses (like scanning_intro) auto-resume after their tip is shown
    }

    private void OnObjectScanned(ScanningHighlightEvent e)
    {
        Debug.Log($"[ScenarioStateMachine] Object scanned: {e.ObjectName}, CurrentState: {currentState}");

        // When payphone is scanned during Scanning state, advance to PedestrianInstructions
        // Wait for highlight to fade (2.5s) before transitioning
        if (currentState == ScenarioState.Scanning &&
            e.ObjectName.ToLower().Contains("payphone"))
        {
            Debug.Log("[ScenarioStateMachine] payphone scanned - waiting for highlight to fade before transitioning");
            StartCoroutine(TransitionAfterHighlightFades());
        }
    }

    private System.Collections.IEnumerator TransitionAfterHighlightFades()
    {
        // Highlight duration: 1.4s pulse (0.7s up + 0.7s down) + 0.3s fade + buffer
        const float highlightDuration = 2.0f;
        yield return new WaitForSeconds(highlightDuration);

        Debug.Log("[ScenarioStateMachine] Highlight faded - transitioning to PedestrianInstructions");
        TransitionTo(ScenarioState.PedestrianInstructions);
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
        nextStates[ScenarioState.Scanning] = ScenarioState.PedestrianInstructions;
        nextStates[ScenarioState.PedestrianInstructions] = ScenarioState.Pedestrian;
        nextStates[ScenarioState.Pedestrian] = ScenarioState.OldLadyArrival;
        nextStates[ScenarioState.OldLadyArrival] = ScenarioState.Phase1Instructions;
        nextStates[ScenarioState.Phase1Instructions] = ScenarioState.Phase1_SocialViolence;
        nextStates[ScenarioState.Phase1_SocialViolence] = ScenarioState.Phase1_Resolution;
        nextStates[ScenarioState.Phase1_Resolution] = ScenarioState.Phase2Instructions;
        nextStates[ScenarioState.Phase2Instructions] = ScenarioState.Phase2_CriminalEntry;
        nextStates[ScenarioState.Phase2_CriminalEntry] = ScenarioState.Phase2_Interview;
        nextStates[ScenarioState.Phase2_Interview] = ScenarioState.Phase2_Approach;
        nextStates[ScenarioState.Phase2_Approach] = ScenarioState.Phase2_Resolution;
        nextStates[ScenarioState.Phase2_Resolution] = ScenarioState.Phase3Instructions;
        nextStates[ScenarioState.Phase3Instructions] = ScenarioState.Phase3_PhysicalDefense;
        nextStates[ScenarioState.Phase3_PhysicalDefense] = ScenarioState.Phase3_Escape;
        nextStates[ScenarioState.Phase3_Escape] = ScenarioState.PostIncident;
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
    /// Restarts the scenario from the Arrival state.
    /// Resets countdown and despawns all NPCs.
    /// </summary>
    public void RestartScenario()
    {
        Debug.Log("[ScenarioStateMachine] Restarting scenario...");

        // Properly dismiss any active instructional pause (clears isPaused flag)
        if (InstructionalPauseManager.Instance != null)
        {
            if (InstructionalPauseManager.Instance.IsPaused)
            {
                InstructionalPauseManager.Instance.ResumePause();
            }
            // Reset triggered pauses so they can show again
            InstructionalPauseManager.Instance.ResetTriggeredPauses();
        }
        else if (InstructionPanel.Instance != null)
        {
            InstructionPanel.Instance.HidePanel();
        }

        // Despawn all active NPCs
        if (NPCManager.Instance != null)
        {
            NPCManager.Instance.DespawnAll();
        }

        // Hide fence position guide
        if (FencePositionGuide.Instance != null)
        {
            FencePositionGuide.Instance.SetGuideVisible(false);
        }

        // Reset countdown
        scenarioStartTime = Time.time;
        currentCountdown = countdownDuration;
        countdownRunning = true;
        stateObjectiveComplete = false;

        // Force transition to Arrival (bypass the same-state check)
        currentState = ScenarioState.None;
        TransitionTo(ScenarioState.Arrival);

        Debug.Log("[ScenarioStateMachine] Scenario restarted.");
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
        stateObjectiveComplete = false; // Reset for new state

        Debug.Log($"[TRACE1][ScenarioStateMachine] TransitionTo: {previousState} -> {newState}");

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
        Debug.Log($"[TRACE1][ScenarioStateMachine] AdvanceToNextState called. CurrentState={currentState}");
        if (nextStates.TryGetValue(currentState, out ScenarioState next))
        {
            Debug.Log($"[TRACE1][ScenarioStateMachine] Advancing: {currentState} -> {next}");
            TransitionTo(next);
        }
        else
        {
            Debug.LogWarning($"[ScenarioStateMachine] No next state defined for {currentState}");
        }
    }

    /// <summary>
    /// Signals that a state's primary objective is complete.
    /// The state machine will transition immediately if minimum duration is met,
    /// otherwise it will transition as soon as minimum duration passes.
    /// </summary>
    public void SignalStateComplete()
    {
        stateObjectiveComplete = true;
        Debug.Log($"[ScenarioStateMachine] State {currentState} signaled complete.");

        // Check if we can transition immediately
        CheckTransition();
    }

    private void CheckTransition()
    {
        float minDuration = GetMinDuration(currentState);

        // Check if minimum duration has passed
        if (StateElapsedTime < minDuration)
            return;

        // For states that require objective completion, check the flag
        if (RequiresObjectiveCompletion(currentState) && !stateObjectiveComplete)
        {
            // Only log occasionally to avoid spam
            if (Time.frameCount % 300 == 0)
            {
                Debug.Log($"[ScenarioStateMachine] Waiting for {currentState} objective completion (elapsed: {StateElapsedTime:F1}s)");
            }
            return;
        }

        // Check custom transition conditions if any
        if (transitionConditions.TryGetValue(currentState, out Func<bool> condition))
        {
            if (!condition())
                return;
        }

        // All conditions met - advance to next state
        AdvanceToNextState();
    }

    /// <summary>
    /// Returns true if the state should wait for SignalStateComplete before transitioning.
    /// </summary>
    private bool RequiresObjectiveCompletion(ScenarioState state)
    {
        return state switch
        {
            ScenarioState.Arrival => true,                  // Wait for InstructionPanel dismissal
            ScenarioState.Scanning => true,                 // Wait for 4 objects to be scanned
            ScenarioState.PedestrianInstructions => true,   // Wait for InstructionPanel dismissal
            ScenarioState.Pedestrian => true,               // Wait for pedestrian to exit
            ScenarioState.OldLadyArrival => true,           // Wait for old lady to sit
            ScenarioState.Phase1Instructions => true,       // Wait for InstructionPanel dismissal
            ScenarioState.Phase2Instructions => true,       // Wait for InstructionPanel dismissal (fence position)
            ScenarioState.Phase3Instructions => true,       // Wait for InstructionPanel dismissal
            ScenarioState.Phase3_PhysicalDefense => true,   // Wait for player to push criminal
            ScenarioState.Phase3_Escape => true,            // Wait for player to reach exit
            _ => false
        };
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

    [ContextMenu("Restart Scenario")]
    private void DebugRestartScenario()
    {
        RestartScenario();
    }

    #endregion
}
