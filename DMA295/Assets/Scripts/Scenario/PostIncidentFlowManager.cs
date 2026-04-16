using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages the post-incident phase after the criminal encounter resolves.
/// Handles NPC reactions, phone availability, and emotional decompression.
///
/// Per issue #55:
/// "Implement the post-incident flow that plays after the criminal encounter
/// resolves (regardless of outcome). Include: aftermath reactions from nearby NPCs,
/// the player's opportunity to call for help (phone gesture), and emotional
/// decompression time before the bus arrives."
/// </summary>
public class PostIncidentFlowManager : MonoBehaviour
{
    private static PostIncidentFlowManager _instance;
    public static PostIncidentFlowManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<PostIncidentFlowManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Phase Settings")]
    [SerializeField] private float aftermathDuration = 15f;
    [SerializeField] private float recoveryDuration = 10f;
    [SerializeField] private float resolutionDuration = 5f;

    [Header("NPC Reaction Settings")]
    [SerializeField] private float npcReactionDelay = 2f;
    [SerializeField] private float oldLadyApproachDistance = 2f;
    [SerializeField] private float pedestrianApproachDistance = 3f;

    [Header("State")]
    [SerializeField] private PostIncidentPhase currentPhase = PostIncidentPhase.None;
    [SerializeField] private IncidentOutcome incidentOutcome = IncidentOutcome.Unknown;
    [SerializeField] private float phaseTimer = 0f;
    [SerializeField] private bool isActive = false;

    // NPC references (populated at runtime)
    private OldLadyNPC oldLady;
    private PedestrianNPC[] pedestrians;

    // Tracked interactions
    private HashSet<string> completedInteractions = new HashSet<string>();

    public enum PostIncidentPhase
    {
        None,
        Aftermath,    // Immediate reaction
        Recovery,     // Decompression
        Resolution    // Wrap-up before bus
    }

    public enum IncidentOutcome
    {
        Unknown,
        PhysicalConfrontation,  // Player or criminal used force
        VerbalDeEscalation,     // Resolved through words
        CriminalFled,           // Criminal left on their own
        PlayerFled,             // Player ran away
        BystanderIntervention   // Someone else intervened
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    private void Start()
    {
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void Update()
    {
        if (!isActive) return;

        phaseTimer += Time.deltaTime;

        switch (currentPhase)
        {
            case PostIncidentPhase.Aftermath:
                if (phaseTimer >= aftermathDuration)
                {
                    TransitionToPhase(PostIncidentPhase.Recovery);
                }
                break;

            case PostIncidentPhase.Recovery:
                if (phaseTimer >= recoveryDuration)
                {
                    TransitionToPhase(PostIncidentPhase.Resolution);
                }
                break;

            case PostIncidentPhase.Resolution:
                if (phaseTimer >= resolutionDuration)
                {
                    CompletePostIncident();
                }
                break;
        }
    }

    #region Phase Management

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        if (e.NewState == ScenarioState.PostIncident)
        {
            StartPostIncident();
        }
        else if (e.PreviousState == ScenarioState.PostIncident)
        {
            EndPostIncident();
        }
    }

    private void StartPostIncident()
    {
        isActive = true;

        // Determine incident outcome from event log
        DetermineIncidentOutcome();

        // Find NPCs in scene
        FindNPCs();

        // Start with aftermath phase
        TransitionToPhase(PostIncidentPhase.Aftermath);

        // Log event
        EventBus.Publish(new PostIncidentPhaseEvent
        {
            Phase = PostIncidentPhase.Aftermath,
            Outcome = incidentOutcome.ToString()
        });

        Debug.Log($"[PostIncident] Started with outcome: {incidentOutcome}");
    }

    private void TransitionToPhase(PostIncidentPhase newPhase)
    {
        currentPhase = newPhase;
        phaseTimer = 0f;

        EventBus.Publish(new PostIncidentPhaseEvent
        {
            Phase = newPhase,
            Outcome = incidentOutcome.ToString()
        });

        switch (newPhase)
        {
            case PostIncidentPhase.Aftermath:
                StartCoroutine(AftermathSequence());
                break;

            case PostIncidentPhase.Recovery:
                StartCoroutine(RecoverySequence());
                break;

            case PostIncidentPhase.Resolution:
                StartCoroutine(ResolutionSequence());
                break;
        }

        Debug.Log($"[PostIncident] Entered phase: {newPhase}");
    }

    private void CompletePostIncident()
    {
        isActive = false;
        currentPhase = PostIncidentPhase.None;

        // Signal scenario state machine to continue
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.SignalStateComplete();
        }

        Debug.Log("[PostIncident] Completed.");
    }

    private void EndPostIncident()
    {
        isActive = false;
        currentPhase = PostIncidentPhase.None;
        StopAllCoroutines();
    }

    #endregion

    #region Outcome Determination

    private void DetermineIncidentOutcome()
    {
        if (EventLogger.Instance == null)
        {
            incidentOutcome = IncidentOutcome.Unknown;
            return;
        }

        var events = EventLogger.Instance.EventLog;

        // Check for physical confrontation
        var strikeEvents = events.FindAll(e => e.EventType == PlayerEventType.StrikeDetected);
        if (strikeEvents.Count > 0)
        {
            incidentOutcome = IncidentOutcome.PhysicalConfrontation;
            return;
        }

        // Check for verbal de-escalation success
        var npcStateEvents = events.FindAll(e =>
            e.EventType == PlayerEventType.NPCStateChange &&
            e.Metadata.TryGetValue("NewState", out string state) &&
            (state == "DeEscalated" || state == "Retreated"));

        if (npcStateEvents.Count > 0)
        {
            incidentOutcome = IncidentOutcome.VerbalDeEscalation;
            return;
        }

        // Check for player fleeing
        var chaseEvents = events.FindAll(e =>
            e.EventType == PlayerEventType.NPCInteraction &&
            e.Metadata.TryGetValue("InteractionType", out string type) &&
            type == "PlayerFled");

        if (chaseEvents.Count > 0)
        {
            incidentOutcome = IncidentOutcome.PlayerFled;
            return;
        }

        // Default: criminal fled
        incidentOutcome = IncidentOutcome.CriminalFled;
    }

    #endregion

    #region NPC Management

    private void FindNPCs()
    {
        oldLady = Object.FindAnyObjectByType<OldLadyNPC>();
        pedestrians = Object.FindObjectsByType<PedestrianNPC>(FindObjectsInactive.Exclude);
    }

    private IEnumerator AftermathSequence()
    {
        yield return new WaitForSeconds(npcReactionDelay);

        // Trigger NPC reactions based on outcome
        switch (incidentOutcome)
        {
            case IncidentOutcome.PhysicalConfrontation:
                yield return HandlePhysicalAftermathReactions();
                break;

            case IncidentOutcome.VerbalDeEscalation:
                yield return HandleVerbalSuccessReactions();
                break;

            case IncidentOutcome.CriminalFled:
                yield return HandleCriminalFledReactions();
                break;

            case IncidentOutcome.PlayerFled:
                // Player left the scene - minimal NPC interaction
                break;
        }
    }

    private IEnumerator HandlePhysicalAftermathReactions()
    {
        // Old lady checks on player
        if (oldLady != null)
        {
            // Approach player
            yield return MoveNPCToPlayer(oldLady.transform, oldLadyApproachDistance);

            // Show concern dialogue
            if (SubtitleManager.Instance != null)
            {
                SubtitleManager.Instance.ShowSubtitle("OldLady", "Old Lady",
                    "Oh my goodness! Are you alright?", 3f);
            }

            yield return new WaitForSeconds(3.5f);

            SubtitleManager.Instance?.ShowSubtitle("OldLady", "Old Lady",
                "I can't believe what just happened... Should I call someone?", 4f);

            LogInteraction("OldLadyCheckIn");
        }

        // Pedestrians may gather
        if (pedestrians != null && pedestrians.Length > 0)
        {
            foreach (var ped in pedestrians)
            {
                if (ped != null)
                {
                    yield return MoveNPCToPlayer(ped.transform, pedestrianApproachDistance);
                }
            }
        }
    }

    private IEnumerator HandleVerbalSuccessReactions()
    {
        // Positive acknowledgment from old lady
        if (oldLady != null)
        {
            yield return new WaitForSeconds(1f);

            SubtitleManager.Instance?.ShowSubtitle("OldLady", "Old Lady",
                "That was very brave of you to speak up.", 3f);

            yield return new WaitForSeconds(3.5f);

            SubtitleManager.Instance?.ShowSubtitle("OldLady", "Old Lady",
                "Thank you for helping.", 2f);

            LogInteraction("OldLadyThankYou");
        }
    }

    private IEnumerator HandleCriminalFledReactions()
    {
        // Relief reaction
        if (oldLady != null)
        {
            yield return new WaitForSeconds(1f);

            SubtitleManager.Instance?.ShowSubtitle("OldLady", "Old Lady",
                "Oh... I'm glad they left. That was scary.", 3f);

            LogInteraction("OldLadyRelief");
        }
    }

    private IEnumerator MoveNPCToPlayer(Transform npcTransform, float targetDistance)
    {
        if (npcTransform == null) yield break;

        Transform playerHead = HandTrackingState.Instance?.HeadTransform ?? Camera.main?.transform;
        if (playerHead == null) yield break;

        Vector3 dirToPlayer = (playerHead.position - npcTransform.position).normalized;
        dirToPlayer.y = 0;

        Vector3 targetPos = playerHead.position - dirToPlayer * targetDistance;
        targetPos.y = npcTransform.position.y;

        float moveSpeed = 1.5f;
        float timeout = 5f;
        float elapsed = 0f;

        while (Vector3.Distance(npcTransform.position, targetPos) > 0.3f && elapsed < timeout)
        {
            npcTransform.position = Vector3.MoveTowards(npcTransform.position, targetPos, moveSpeed * Time.deltaTime);
            npcTransform.LookAt(new Vector3(playerHead.position.x, npcTransform.position.y, playerHead.position.z));
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    #endregion

    #region Recovery & Resolution

    private IEnumerator RecoverySequence()
    {
        // This is the emotional decompression period
        // Player can use phone, speak to NPCs, etc.

        yield return new WaitForSeconds(2f);

        // Prompt for phone use if 911 wasn't called
        if (PhoneUIManager.Instance != null && !PhoneUIManager.Instance.Has911BeenCalled)
        {
            SubtitleManager.Instance?.ShowSubtitle("Narrator", "Narrator",
                "You can use your phone to call for help or reach out to someone.", 4f);
        }
    }

    private IEnumerator ResolutionSequence()
    {
        // Wrap up interactions before bus arrives
        yield return new WaitForSeconds(1f);

        // Final check-in
        if (oldLady != null && !completedInteractions.Contains("FinalCheckIn"))
        {
            SubtitleManager.Instance?.ShowSubtitle("OldLady", "Old Lady",
                "The bus should be here soon.", 2f);

            LogInteraction("FinalCheckIn");
        }
    }

    #endregion

    #region Interaction Logging

    private void LogInteraction(string interactionType)
    {
        completedInteractions.Add(interactionType);

        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.LogEvent(PlayerEventType.NPCInteraction,
                $"Post-incident: {interactionType}",
                new Dictionary<string, string>
                {
                    { "InteractionType", $"SupportStep_{interactionType}" },
                    { "Phase", currentPhase.ToString() },
                    { "Outcome", incidentOutcome.ToString() }
                });
        }
    }

    #endregion

    #region Public Access

    public PostIncidentPhase CurrentPhase => currentPhase;
    public IncidentOutcome Outcome => incidentOutcome;
    public bool IsActive => isActive;

    /// <summary>
    /// Records that the player interacted with a specific support behavior.
    /// </summary>
    public void RecordSupportInteraction(string interactionName)
    {
        LogInteraction(interactionName);
    }

    /// <summary>
    /// Programmatically starts the post-incident flow.
    /// Used for testing and direct scenario control.
    /// </summary>
    public void StartPostIncidentFlow(IncidentOutcome? outcome = null)
    {
        if (!isActive)
        {
            if (outcome.HasValue)
            {
                incidentOutcome = outcome.Value;
            }
            StartPostIncident();
        }
    }

    #endregion
}

/// <summary>
/// Event published during post-incident phase transitions.
/// </summary>
public struct PostIncidentPhaseEvent
{
    public PostIncidentFlowManager.PostIncidentPhase Phase;
    public string Outcome;
}
