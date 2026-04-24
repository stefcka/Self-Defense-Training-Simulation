using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Criminal NPC - Phase 2 predatory violence antagonist.
/// Uses a behavior tree that reacts to player's Cooper state.
///
/// Per TDD Section 4.2:
/// The behavior tree evaluates player awareness (Cooper state) and adjusts
/// behavior accordingly. Higher awareness causes hesitation or abort.
/// </summary>
public class CriminalNPC : NPCBase
{
    public enum CriminalState
    {
        Idle,
        Approach,
        Interview,
        Positioning,
        BoundaryTest_Verbal,
        BoundaryTest_HalfStep,
        BoundaryTest_PurseGlance,
        ExecuteTheft,
        Flee,
        Abort,
        Hesitate
    }

    [Header("Criminal Settings")]
    [SerializeField] private float approachSpeed = 2f; // Default animator speed
    [SerializeField] private float fleeSpeed = 4f;

    [Header("References")]
    [SerializeField] private Transform exitPoint;
    [SerializeField] private NavMeshAgent navAgent;
    [SerializeField] private OldLadyNPC oldLady;

    [Header("State")]
    [SerializeField] private CriminalState criminalState = CriminalState.Idle;
    [SerializeField] private int boundaryTestPhase = 0;
    [SerializeField] private bool playerHeldBoundary = true;

    [Header("Voice Lines")]
    [SerializeField] private AudioClip interviewLine; // "Hey, you got the time?"
    [SerializeField] private AudioClip pretextLine; // "Ma'am, I think you dropped..."
    [SerializeField] private AudioClip boundaryResponse; // "Hey, I'm just trying to help"

    private float stateTimer = 0f;
    private CooperState lastObservedCooperState = CooperState.White;
    private bool playerIntervened = false;
    private Vector3 originalPosition;
    private GameObject stolenPurse = null;
    private Transform handTransform = null; // Where to hold stolen items

    protected override void Awake()
    {
        base.Awake();
        npcType = NPCType.Criminal;

        // Get or add NavMeshAgent - required for navigation
        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            navAgent.speed = approachSpeed;
            navAgent.angularSpeed = 120f;
            navAgent.acceleration = 8f;
            navAgent.stoppingDistance = 0.5f;
            navAgent.autoBraking = true;
            Debug.Log("[CriminalNPC] Added NavMeshAgent component at runtime");
        }

        // Get or add AudioSource - required for speaking interview/pretext/boundary lines
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f; // 3D audio
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 10f;
            Debug.Log("[CriminalNPC] Added AudioSource component at runtime");
        }
    }

    protected override void Start()
    {
        base.Start();

        if (oldLady == null)
            oldLady = FindAnyObjectByType<OldLadyNPC>();

        if (exitPoint == null)
        {
            var exitObj = GameObject.Find("CriminalExit");
            if (exitObj != null)
                exitPoint = exitObj.transform;
        }

        // Load audio from NPCAudioLoader if not assigned in inspector
        LoadAudioFromLoader();

        EventBus.Subscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Subscribe<FenceStateChangedEvent>(OnFenceStateChanged);
    }

    private void LoadAudioFromLoader()
    {
        if (NPCAudioLoader.Instance == null)
        {
            Debug.LogWarning("[CriminalNPC] NPCAudioLoader not found, using inspector-assigned audio.");
            return;
        }

        // Load interview line (opening lines)
        if (interviewLine == null)
        {
            interviewLine = NPCAudioLoader.Instance.GetRandomClip("Male_Criminal_NPC", "C_Male_Opening");
            Debug.Log($"[CriminalNPC] Loaded interview clip: {interviewLine != null}");
        }

        // Load pretext line (charm and niceness)
        if (pretextLine == null)
        {
            pretextLine = NPCAudioLoader.Instance.GetRandomClip("Male_Criminal_NPC", "C_Male_Charm and Niceness");
            Debug.Log($"[CriminalNPC] Loaded pretext clip: {pretextLine != null}");
        }

        // Load boundary response (discounting no)
        if (boundaryResponse == null)
        {
            boundaryResponse = NPCAudioLoader.Instance.GetRandomClip("Male_Criminal_NPC", "C_Male_Discounting No");
            Debug.Log($"[CriminalNPC] Loaded boundary response clip: {boundaryResponse != null}");
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Unsubscribe<FenceStateChangedEvent>(OnFenceStateChanged);
    }

    public override void Activate()
    {
        base.Activate();
        originalPosition = transform.position;
        SetState(CriminalState.Approach);
    }

    protected override void UpdateBehavior()
    {
        stateTimer += Time.deltaTime;

        // Read player state
        if (CooperStateTracker.Instance != null)
        {
            lastObservedCooperState = CooperStateTracker.Instance.CurrentState;
        }

        // Behavior tree evaluation
        EvaluateBehaviorTree();

        // State-specific updates
        switch (criminalState)
        {
            case CriminalState.Approach:
                UpdateApproach();
                break;
            case CriminalState.Interview:
                UpdateInterview();
                break;
            case CriminalState.Positioning:
                UpdatePositioning();
                break;
            case CriminalState.BoundaryTest_Verbal:
            case CriminalState.BoundaryTest_HalfStep:
            case CriminalState.BoundaryTest_PurseGlance:
                UpdateBoundaryTest();
                break;
            case CriminalState.ExecuteTheft:
                UpdateExecuteTheft();
                break;
            case CriminalState.Flee:
                UpdateFlee();
                break;
            case CriminalState.Abort:
                UpdateAbort();
                break;
            case CriminalState.Hesitate:
                UpdateHesitate();
                break;
        }

        // Update animator - use approachSpeed when moving, fleeSpeed when fleeing, 0 when stopped
        if (animator != null)
        {
            float speed = 0f;
            switch (criminalState)
            {
                case CriminalState.Approach:
                case CriminalState.Positioning:
                case CriminalState.Hesitate:
                case CriminalState.Abort:
                    speed = approachSpeed;
                    break;
                case CriminalState.Flee:
                    speed = fleeSpeed;
                    break;
                case CriminalState.Interview:
                case CriminalState.BoundaryTest_Verbal:
                case CriminalState.BoundaryTest_HalfStep:
                case CriminalState.BoundaryTest_PurseGlance:
                case CriminalState.ExecuteTheft:
                case CriminalState.Idle:
                    speed = 0f;
                    break;
            }
            SetAnimatorFloat("Speed", speed);
        }
    }

    private void SetState(CriminalState newState)
    {
        criminalState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());
    }

    #region Behavior Tree

    private void EvaluateBehaviorTree()
    {
        // Skip if in terminal states
        if (criminalState == CriminalState.Flee ||
            criminalState == CriminalState.Abort ||
            criminalState == CriminalState.ExecuteTheft)
            return;

        // Sequence 1: Abort if player in Red state
        if (lastObservedCooperState == CooperState.Red)
        {
            if (criminalState != CriminalState.Abort)
            {
                Debug.Log("[CriminalNPC] Player in Red state - aborting");
                SetState(CriminalState.Abort);
            }
            return;
        }

        // Sequence 2: Hesitate if player in Orange state
        if (lastObservedCooperState == CooperState.Orange)
        {
            if (criminalState != CriminalState.Hesitate &&
                criminalState != CriminalState.BoundaryTest_Verbal &&
                criminalState != CriminalState.BoundaryTest_HalfStep &&
                criminalState != CriminalState.BoundaryTest_PurseGlance)
            {
                Debug.Log("[CriminalNPC] Player in Orange state - hesitating");
                SetState(CriminalState.Hesitate);
            }
            return;
        }

        // Sequence 3/4: Continue approach based on Yellow/White state
        // (handled in state-specific updates)
    }

    #endregion

    #region State Updates

    private void UpdateApproach()
    {
        if (navAgent == null) return;

        // Ensure on NavMesh
        if (!navAgent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                navAgent.Warp(hit.position);
                Debug.Log($"[CriminalNPC] Warped to NavMesh at {hit.position}");
            }
            else
            {
                Debug.LogWarning($"[CriminalNPC] Cannot find NavMesh near {transform.position}");
                return;
            }
        }

        navAgent.speed = approachSpeed;
        navAgent.isStopped = false;

        // Approach toward old lady (through player area)
        if (playerHead != null)
        {
            // First approach player for interview
            float distToPlayer = GetDistanceToPlayer();

            if (distToPlayer > 4f)
            {
                navAgent.SetDestination(playerHead.position + playerHead.forward * 2f);
            }
            else
            {
                SetState(CriminalState.Interview);
            }
        }
        else if (oldLady != null)
        {
            // If no player reference, go directly toward old lady
            navAgent.SetDestination(oldLady.transform.position);

            float distToOldLady = Vector3.Distance(transform.position, oldLady.transform.position);
            if (distToOldLady < 2f)
            {
                SetState(CriminalState.Positioning);
            }
        }
        else
        {
            Debug.LogWarning("[CriminalNPC] No playerHead or oldLady reference - cannot navigate");
        }
    }

    private void UpdateInterview()
    {
        // Stop and deliver probe question
        if (navAgent != null)
            navAgent.isStopped = true;

        LookAtPlayer();

        // Play interview line
        if (stateTimer < 0.1f && interviewLine != null)
        {
            Speak(interviewLine);
        }

        // Wait for response or timeout
        if (stateTimer > 4f)
        {
            if (navAgent != null)
                navAgent.isStopped = false;

            SetState(CriminalState.Positioning);
        }
    }

    private void UpdatePositioning()
    {
        // Move toward old lady
        if (oldLady != null && navAgent != null)
        {
            Vector3 targetPos = oldLady.transform.position + Vector3.right * 0.8f;
            navAgent.SetDestination(targetPos);

            // Play pretext when close
            if (Vector3.Distance(transform.position, targetPos) < 1f)
            {
                if (!IsSpeaking && pretextLine != null)
                {
                    Speak(pretextLine);
                }

                // Check if player intervenes
                if (playerIntervened)
                {
                    boundaryTestPhase = 1;
                    SetState(CriminalState.BoundaryTest_Verbal);
                }
                else if (stateTimer > 5f)
                {
                    // No intervention, execute theft
                    SetState(CriminalState.ExecuteTheft);
                }
            }
        }
    }

    private void UpdateBoundaryTest()
    {
        // Three-phase boundary testing sequence
        switch (boundaryTestPhase)
        {
            case 1: // Verbal probe
                UpdateBoundaryTest_Verbal();
                break;
            case 2: // Half-step
                UpdateBoundaryTest_HalfStep();
                break;
            case 3: // Purse glance
                UpdateBoundaryTest_PurseGlance();
                break;
            default:
                // Invalid phase - this should never happen, exit boundary testing
                Debug.LogError($"[CriminalNPC] Invalid boundaryTestPhase: {boundaryTestPhase}, exiting boundary test");
                criminalState = CriminalState.Idle;
                return;
        }
    }

    private void UpdateBoundaryTest_Verbal()
    {
        // Respond dismissively
        if (stateTimer < 0.1f && boundaryResponse != null)
        {
            Speak(boundaryResponse);
        }

        LookAtPlayer();

        // Check if player maintains fence
        bool playerMaintained = CheckPlayerMaintainsBoundary();

        if (stateTimer > 3f)
        {
            if (playerMaintained)
            {
                // Player held, advance to next test
                boundaryTestPhase = 2;
                SetState(CriminalState.BoundaryTest_HalfStep);
            }
            else
            {
                // Player wavered, proceed with crime
                playerHeldBoundary = false;
                SetState(CriminalState.ExecuteTheft);
            }
        }
    }

    private void UpdateBoundaryTest_HalfStep()
    {
        // Take a half-step toward player
        if (stateTimer < 0.5f && navAgent != null)
        {
            Vector3 stepToward = transform.position + GetDirectionToPlayer() * 0.5f;
            navAgent.SetDestination(stepToward);
        }
        else if (navAgent != null)
        {
            navAgent.isStopped = true;
        }

        bool playerMaintained = CheckPlayerMaintainsBoundary();

        if (stateTimer > 3f)
        {
            if (playerMaintained)
            {
                boundaryTestPhase = 3;
                SetState(CriminalState.BoundaryTest_PurseGlance);
            }
            else
            {
                playerHeldBoundary = false;
                SetState(CriminalState.ExecuteTheft);
            }
        }
    }

    private void UpdateBoundaryTest_PurseGlance()
    {
        // Glance at purse (animation trigger)
        SetAnimatorTrigger("PurseGlance");

        bool playerMaintained = CheckPlayerMaintainsBoundary();

        if (stateTimer > 3f)
        {
            if (playerMaintained)
            {
                // Player held through all three probes - abort
                Debug.Log("[CriminalNPC] Player held through all boundary tests - aborting");
                SetState(CriminalState.Abort);
            }
            else
            {
                playerHeldBoundary = false;
                SetState(CriminalState.ExecuteTheft);
            }
        }
    }

    private void UpdateExecuteTheft()
    {
        // Shove-grab-flee sequence
        SetAnimatorTrigger("ShoveGrabFlee");

        // Grab the purse on first frame
        if (stateTimer < 0.1f)
        {
            GrabPurse();

            // Notify old lady
            EventBus.Publish(new NPCInteractionEvent
            {
                NPCId = npcId,
                InteractionType = "CriminalShove",
                Timestamp = Time.time
            });

            // Trigger Black state for player
            if (CooperStateTracker.Instance != null)
            {
                CooperStateTracker.Instance.TriggerBlackState();
            }
        }

        if (stateTimer > 1f)
        {
            SetState(CriminalState.Flee);
        }
    }

    /// <summary>
    /// Grabs the purse from the old lady.
    /// </summary>
    private void GrabPurse()
    {
        if (oldLady == null || oldLady.Purse == null) return;

        stolenPurse = oldLady.Purse;

        // Find or create hand position
        if (handTransform == null)
        {
            // Try to find a hand bone, otherwise use a position relative to the criminal
            handTransform = transform.Find("Hand_R");
            if (handTransform == null)
            {
                // Create a hand position offset
                GameObject handObj = new GameObject("HandPosition");
                handObj.transform.SetParent(transform);
                handObj.transform.localPosition = new Vector3(0.3f, 0.8f, 0.3f); // Right hand area
                handTransform = handObj.transform;
            }
        }

        // Parent purse to criminal's hand
        stolenPurse.transform.SetParent(handTransform);
        stolenPurse.transform.localPosition = Vector3.zero;
        stolenPurse.transform.localRotation = Quaternion.identity;

        // Notify old lady her purse was stolen
        oldLady.OnPurseStolen();

        Debug.Log("[CriminalNPC] Grabbed purse from old lady!");
    }

    private void UpdateFlee()
    {
        if (navAgent != null)
        {
            navAgent.isStopped = false;
            navAgent.speed = fleeSpeed;

            if (exitPoint != null)
            {
                navAgent.SetDestination(exitPoint.position);

                if (navAgent.remainingDistance < 1f)
                {
                    SignalPhaseComplete();
                }
            }
            else
            {
                navAgent.SetDestination(transform.position + transform.forward * 20f);

                if (stateTimer > 5f)
                {
                    SignalPhaseComplete();
                }
            }
        }
    }

    private void UpdateAbort()
    {
        // Disengage animation, walk away calmly
        SetAnimatorTrigger("Disengage");

        if (navAgent != null)
        {
            navAgent.isStopped = false;
            navAgent.speed = approachSpeed;

            if (exitPoint != null)
            {
                navAgent.SetDestination(exitPoint.position);

                if (navAgent.remainingDistance < 1f)
                {
                    SignalPhaseComplete();
                }
            }
        }
    }

    private void UpdateHesitate()
    {
        // Pause, reposition
        if (navAgent != null)
        {
            navAgent.isStopped = true;
        }

        // Wait and reassess
        if (stateTimer > 4f)
        {
            // Re-read Cooper state
            if (lastObservedCooperState == CooperState.Red)
            {
                SetState(CriminalState.Abort);
            }
            else if (lastObservedCooperState == CooperState.Orange)
            {
                // Still Orange, continue hesitating or try repositioning
                stateTimer = 0f;

                // Reposition to different angle
                if (navAgent != null && oldLady != null)
                {
                    Vector3 newPos = oldLady.transform.position +
                        Quaternion.Euler(0, Random.Range(-90, 90), 0) * Vector3.forward * 2f;
                    navAgent.isStopped = false;
                    navAgent.SetDestination(newPos);
                }
            }
            else
            {
                // Player dropped to Yellow/White, resume approach
                if (navAgent != null)
                    navAgent.isStopped = false;
                SetState(CriminalState.Positioning);
            }
        }
    }

    #endregion

    #region Helpers

    private bool CheckPlayerMaintainsBoundary()
    {
        // Check fence position
        bool hasFence = FencePositionDetector.Instance != null &&
                       FencePositionDetector.Instance.CurrentQuality >= FenceQuality.Partial;

        // Check if player is still focused on criminal
        bool isFocused = IsPlayerLookingAt(45f);

        // Check if player stepped back (would be a waver)
        // For now, simplified check
        return hasFence && isFocused;
    }

    private void OnVerbalCommand(VerbalCommandIssuedEvent e)
    {
        if (e.Phase == VerbalPhase.Tell || e.Phase == VerbalPhase.Escalated ||
            e.Phase == VerbalPhase.Intervention)
        {
            playerIntervened = true;
        }
    }

    private void OnFenceStateChanged(FenceStateChangedEvent e)
    {
        // React to fence going down during boundary test
        if (e.NewQuality == FenceQuality.Absent &&
            (criminalState == CriminalState.BoundaryTest_Verbal ||
             criminalState == CriminalState.BoundaryTest_HalfStep ||
             criminalState == CriminalState.BoundaryTest_PurseGlance))
        {
            playerHeldBoundary = false;
        }
    }

    private void SignalPhaseComplete()
    {
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.AdvanceToNextState();
        }

        if (NPCManager.Instance != null)
        {
            NPCManager.Instance.DespawnNPC(this);
        }
    }

    #endregion
}
