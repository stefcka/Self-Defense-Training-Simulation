using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Homeless NPC - Phase 1 social violence antagonist.
///
/// Per TDD Section 4.3.2:
/// States: Enter -> NoticeOldLady -> Harassment -> Escalate/DeEscalate ->
///         FaceSavingExit -> ReEscalate -> Wander -> Despawn
/// </summary>
public class HomelessNPC : NPCBase
{
    public enum HomelessState
    {
        Enter,
        NoticeOldLady,
        Harassment,
        Escalate,
        DeEscalate,
        FaceSavingExit,
        ReEscalate,
        Wander,
        SelfResolve
    }

    [Header("Homeless Settings")]
    [SerializeField] private float walkSpeed = 2f; // Fast, erratic
    [SerializeField] private float harassmentDuration = 30f;
    [SerializeField] private float faceSavingExitWindow = 10f;

    [Header("References")]
    [SerializeField] private Transform exitPoint;
    [SerializeField] private NavMeshAgent navAgent;
    [SerializeField] private OldLadyNPC oldLady;

    [Header("State")]
    [SerializeField] private HomelessState homelessState = HomelessState.Enter;

    [Header("Voice Lines")]
    [SerializeField] private AudioClip[] hallucinationMuttering;
    [SerializeField] private AudioClip[] harassmentLines;
    [SerializeField] private AudioClip[] escalatedLines;

    private float stateTimer = 0f;
    private float harassmentTimer = 0f;
    private bool playerIntervened = false;
    private bool playerUsedAggression = false;
    private VerbalPhase lastPlayerVerbalPhase = VerbalPhase.Ask;

    protected override void Awake()
    {
        base.Awake();
        npcType = NPCType.Homeless;

        // Get or add NavMeshAgent - required for navigation
        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            navAgent.speed = walkSpeed;
            navAgent.angularSpeed = 120f;
            navAgent.acceleration = 8f;
            navAgent.stoppingDistance = 0.5f;
            navAgent.autoBraking = true;
            Debug.Log("[HomelessNPC] Added NavMeshAgent component at runtime");
        }

        // Get or add AudioSource - required for speaking hallucination/harassment/escalated lines
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f; // 3D audio
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 10f;
            Debug.Log("[HomelessNPC] Added AudioSource component at runtime");
        }
    }

    protected override void Start()
    {
        base.Start();

        // Find Old Lady
        if (oldLady == null)
            oldLady = FindAnyObjectByType<OldLadyNPC>();

        // Find exit point
        if (exitPoint == null)
        {
            var exitObj = GameObject.Find("HomelessExit");
            if (exitObj != null)
                exitPoint = exitObj.transform;
        }

        // Load audio from NPCAudioLoader if not assigned in inspector
        LoadAudioFromLoader();

        // Subscribe to verbal commands
        EventBus.Subscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
    }

    private void LoadAudioFromLoader()
    {
        if (NPCAudioLoader.Instance == null)
        {
            Debug.LogWarning("[HomelessNPC] NPCAudioLoader not found, using inspector-assigned audio.");
            return;
        }

        // Load muttering audio
        if (hallucinationMuttering == null || hallucinationMuttering.Length == 0)
        {
            hallucinationMuttering = NPCAudioLoader.Instance.GetHomelessMuttering();
            Debug.Log($"[HomelessNPC] Loaded {hallucinationMuttering.Length} muttering clips.");
        }

        // Load harassment lines (using approach lines)
        if (harassmentLines == null || harassmentLines.Length == 0)
        {
            harassmentLines = NPCAudioLoader.Instance.GetHomelessApproach();
            Debug.Log($"[HomelessNPC] Loaded {harassmentLines.Length} harassment clips.");
        }

        // Load escalated lines
        if (escalatedLines == null || escalatedLines.Length == 0)
        {
            escalatedLines = NPCAudioLoader.Instance.GetHomelessEscalation();
            Debug.Log($"[HomelessNPC] Loaded {escalatedLines.Length} escalated clips.");
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
    }

    public override void Activate()
    {
        base.Activate();
        SetState(HomelessState.Enter);
    }

    protected override void UpdateBehavior()
    {
        stateTimer += Time.deltaTime;

        switch (homelessState)
        {
            case HomelessState.Enter:
                UpdateEnter();
                break;
            case HomelessState.NoticeOldLady:
                UpdateNoticeOldLady();
                break;
            case HomelessState.Harassment:
                UpdateHarassment();
                break;
            case HomelessState.Escalate:
                UpdateEscalate();
                break;
            case HomelessState.DeEscalate:
                UpdateDeEscalate();
                break;
            case HomelessState.FaceSavingExit:
                UpdateFaceSavingExit();
                break;
            case HomelessState.ReEscalate:
                UpdateReEscalate();
                break;
            case HomelessState.Wander:
                UpdateWander();
                break;
            case HomelessState.SelfResolve:
                UpdateSelfResolve();
                break;
        }

        // Update animator - use walkSpeed when moving, 0 when stopped
        if (animator != null)
        {
            bool isMoving = homelessState == HomelessState.Enter ||
                           homelessState == HomelessState.Harassment ||
                           homelessState == HomelessState.FaceSavingExit ||
                           homelessState == HomelessState.Wander;
            float speed = isMoving ? walkSpeed : 0f;
            SetAnimatorFloat("Speed", speed);
            SetAnimatorBool("IsAgitated", homelessState == HomelessState.Escalate ||
                                          homelessState == HomelessState.ReEscalate);
        }
    }

    private void SetState(HomelessState newState)
    {
        homelessState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());
    }

    private void UpdateEnter()
    {
        // Walk erratically, muttering to hallucination
        if (navAgent != null)
        {
            // Ensure on NavMesh
            if (!navAgent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    navAgent.Warp(hit.position);
                    Debug.Log($"[HomelessNPC] Warped to NavMesh at {hit.position}");
                }
                else
                {
                    Debug.LogWarning($"[HomelessNPC] Cannot find NavMesh near {transform.position}");
                    return;
                }
            }

            navAgent.speed = walkSpeed;

            // Head toward bus stop area
            if (oldLady != null)
            {
                navAgent.SetDestination(oldLady.transform.position + Vector3.right * 2f);
            }
        }

        // Play muttering audio
        if (!IsSpeaking && hallucinationMuttering.Length > 0)
        {
            Speak(hallucinationMuttering[Random.Range(0, hallucinationMuttering.Length)]);
        }

        // Transition when close to old lady
        if (oldLady != null && Vector3.Distance(transform.position, oldLady.transform.position) < 4f)
        {
            SetState(HomelessState.NoticeOldLady);
        }
    }

    private void UpdateNoticeOldLady()
    {
        // Stop and turn toward old lady
        if (navAgent != null)
            navAgent.isStopped = true;

        if (oldLady != null)
        {
            Vector3 lookDir = oldLady.transform.position - transform.position;
            lookDir.y = 0;
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(lookDir), Time.deltaTime * 3f);
        }

        if (stateTimer > 1.5f)
        {
            SetState(HomelessState.Harassment);
        }
    }

    private void UpdateHarassment()
    {
        harassmentTimer += Time.deltaTime;

        // Move toward old lady occasionally
        if (navAgent != null && oldLady != null)
        {
            navAgent.isStopped = false;
            float targetDist = 2f + Mathf.Sin(Time.time) * 0.5f; // Varies distance
            Vector3 targetPos = oldLady.transform.position +
                (transform.position - oldLady.transform.position).normalized * targetDist;
            navAgent.SetDestination(targetPos);
        }

        // Play harassment lines
        if (!IsSpeaking && harassmentLines.Length > 0 && stateTimer > 3f)
        {
            Speak(harassmentLines[Random.Range(0, harassmentLines.Length)]);
            stateTimer = 0f;
        }

        // Check for player intervention
        if (playerIntervened)
        {
            if (playerUsedAggression)
            {
                SetState(HomelessState.Escalate);
            }
            else
            {
                SetState(HomelessState.DeEscalate);
            }
            return;
        }

        // Self-resolve after timeout
        if (harassmentTimer > harassmentDuration)
        {
            SetState(HomelessState.SelfResolve);
        }
    }

    private void UpdateEscalate()
    {
        // Become louder and more agitated
        SetAnimatorBool("IsAgitated", true);

        if (!IsSpeaking && escalatedLines.Length > 0)
        {
            Speak(escalatedLines[Random.Range(0, escalatedLines.Length)]);
        }

        // After escalation peaks, de-escalate
        if (stateTimer > 10f)
        {
            SetState(HomelessState.DeEscalate);
        }
    }

    private void UpdateDeEscalate()
    {
        // Begin disengaging
        SetAnimatorBool("IsAgitated", false);

        // Turn partially away
        Vector3 awayDir = (transform.position - oldLady.transform.position).normalized;
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(awayDir), Time.deltaTime * 2f);

        if (stateTimer > 2f)
        {
            SetState(HomelessState.FaceSavingExit);
        }
    }

    private void UpdateFaceSavingExit()
    {
        // Walking away slowly, muttering
        if (navAgent != null)
        {
            navAgent.isStopped = false;
            navAgent.speed = walkSpeed * 0.5f;

            Vector3 awayPos = transform.position +
                (transform.position - oldLady.transform.position).normalized * 5f;
            navAgent.SetDestination(awayPos);
        }

        // Monitor for player re-engagement (which would be a mistake)
        if (playerUsedAggression && stateTimer < faceSavingExitWindow)
        {
            // Player re-engaged aggressively during face-saving exit
            SetState(HomelessState.ReEscalate);
            return;
        }

        if (stateTimer > faceSavingExitWindow)
        {
            SetState(HomelessState.Wander);
        }
    }

    private void UpdateReEscalate()
    {
        // Player violated face-saving exit, situation worsens
        SetAnimatorBool("IsAgitated", true);

        // Turn back toward player
        LookAtPlayer();

        if (!IsSpeaking && escalatedLines.Length > 0)
        {
            Speak(escalatedLines[Random.Range(0, escalatedLines.Length)]);
        }

        // Eventually de-escalate again
        if (stateTimer > 8f)
        {
            SetState(HomelessState.DeEscalate);
        }
    }

    private void UpdateWander()
    {
        // Wander away from scene
        if (navAgent != null)
        {
            if (exitPoint != null)
            {
                navAgent.SetDestination(exitPoint.position);

                if (navAgent.remainingDistance < 1f)
                {
                    SignalPhaseComplete();
                    Deactivate();
                }
            }
            else
            {
                // Just walk away
                navAgent.SetDestination(transform.position + transform.forward * 10f);

                if (stateTimer > 10f)
                {
                    SignalPhaseComplete();
                    Deactivate();
                }
            }
        }
    }

    private void UpdateSelfResolve()
    {
        // Lost interest, transitions to wander
        if (stateTimer > 2f)
        {
            SetState(HomelessState.Wander);
        }
    }

    private void OnVerbalCommand(VerbalCommandIssuedEvent e)
    {
        if (homelessState != HomelessState.Harassment &&
            homelessState != HomelessState.Escalate &&
            homelessState != HomelessState.FaceSavingExit)
            return;

        playerIntervened = true;
        lastPlayerVerbalPhase = e.Phase;

        // Determine if aggressive
        if (e.Phase == VerbalPhase.Tell || e.Phase == VerbalPhase.Escalated)
        {
            playerUsedAggression = true;
        }
        else
        {
            playerUsedAggression = false;
        }
    }

    private void SignalPhaseComplete()
    {
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.AdvanceToNextState();
        }
    }
}
