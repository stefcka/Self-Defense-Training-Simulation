using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Old Lady NPC - the victim who sits on the bench.
///
/// Per TDD Section 4.3.3:
/// States: Enter -> SitDown -> Idle -> Distressed_P1 -> Recovering ->
///         Distressed_P2 -> OnGround -> BeingHelped -> SittingShaken -> Grateful
/// </summary>
public class OldLadyNPC : NPCBase
{
    public enum OldLadyState
    {
        Enter,
        SitDown,
        Idle,
        Distressed_P1,
        Recovering,
        Distressed_P2,
        OnGround,
        BeingHelped,
        SittingShaken,
        Grateful
    }

    [Header("Old Lady Settings")]
    [SerializeField] private float walkSpeed = 0.8f;

    [Header("References")]
    [SerializeField] private Transform benchPosition;
    [SerializeField] private NavMeshAgent navAgent;

    [Header("State")]
    [SerializeField] private OldLadyState oldLadyState = OldLadyState.Enter;

    [Header("Voice Lines")]
    [SerializeField] private AudioClip[] idleChatter;
    [SerializeField] private AudioClip[] distressedSounds;
    [SerializeField] private AudioClip[] gratefulLines;

    private float stateTimer = 0f;
    private bool playerOfferedHelp = false;
    private int supportStepsCompleted = 0;

    protected override void Awake()
    {
        base.Awake();
        npcType = NPCType.OldLady;

        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();
    }

    protected override void Start()
    {
        base.Start();

        // Find bench if not assigned
        if (benchPosition == null)
        {
            var bench = GameObject.Find("Bench");
            if (bench != null)
                benchPosition = bench.transform;
        }

        // Subscribe to scenario events
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<NPCInteractionEvent>(OnNPCInteraction);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<NPCInteractionEvent>(OnNPCInteraction);
    }

    public override void Activate()
    {
        base.Activate();
        SetState(OldLadyState.Enter);
    }

    protected override void UpdateBehavior()
    {
        stateTimer += Time.deltaTime;

        switch (oldLadyState)
        {
            case OldLadyState.Enter:
                UpdateEnter();
                break;
            case OldLadyState.SitDown:
                UpdateSitDown();
                break;
            case OldLadyState.Idle:
                UpdateIdle();
                break;
            case OldLadyState.Distressed_P1:
                UpdateDistressed_P1();
                break;
            case OldLadyState.Recovering:
                UpdateRecovering();
                break;
            case OldLadyState.Distressed_P2:
                UpdateDistressed_P2();
                break;
            case OldLadyState.OnGround:
                UpdateOnGround();
                break;
            case OldLadyState.BeingHelped:
                UpdateBeingHelped();
                break;
            case OldLadyState.SittingShaken:
                UpdateSittingShaken();
                break;
            case OldLadyState.Grateful:
                UpdateGrateful();
                break;
        }

        // Update animator
        if (animator != null && navAgent != null)
        {
            SetAnimatorFloat("Speed", navAgent.velocity.magnitude);
        }
    }

    private void SetState(OldLadyState newState)
    {
        oldLadyState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());

        // Trigger animations
        if (animator != null)
        {
            SetAnimatorTrigger(newState.ToString());
        }
    }

    private void UpdateEnter()
    {
        // Walk to bench
        if (benchPosition != null && navAgent != null)
        {
            navAgent.speed = walkSpeed;
            navAgent.SetDestination(benchPosition.position);

            if (navAgent.remainingDistance < 0.5f)
            {
                SetState(OldLadyState.SitDown);
            }
        }
    }

    private void UpdateSitDown()
    {
        // Play sit animation
        if (navAgent != null)
            navAgent.isStopped = true;

        // Transition to idle after animation
        if (stateTimer > 2f)
        {
            SetState(OldLadyState.Idle);
        }
    }

    private void UpdateIdle()
    {
        // Occasional small talk if player is nearby
        if (GetDistanceToPlayer() < 3f && stateTimer > 5f)
        {
            // Could initiate conversation
        }
    }

    private void UpdateDistressed_P1()
    {
        // Reacting to homeless harassment
        SetAnimatorBool("IsDistressed", true);

        // Flinching, gasping animations triggered by Homeless NPC events
    }

    private void UpdateRecovering()
    {
        SetAnimatorBool("IsDistressed", false);
        // Calmer but shaken
    }

    private void UpdateDistressed_P2()
    {
        // Growing discomfort as Criminal approaches
        SetAnimatorBool("IsDistressed", true);
    }

    private void UpdateOnGround()
    {
        // Sitting on ground after being shoved
        SetAnimatorBool("OnGround", true);

        // Check if player offers help (proximity + verbal command)
        if (playerOfferedHelp || (GetDistanceToPlayer() < 1.5f && stateTimer > 2f))
        {
            // Player is close and stayed, consider it help offered
            if (GetDistanceToPlayer() < 1.5f)
            {
                SetState(OldLadyState.BeingHelped);
            }
        }
    }

    private void UpdateBeingHelped()
    {
        SetAnimatorBool("OnGround", false);
        SetAnimatorTrigger("StandUp");

        // Stand up animation
        if (stateTimer > 3f)
        {
            SetState(OldLadyState.SittingShaken);
        }
    }

    private void UpdateSittingShaken()
    {
        // Back on bench, subdued
        SetAnimatorBool("IsShaken", true);

        // If player completes support steps, become grateful
        if (supportStepsCompleted >= 3)
        {
            SetState(OldLadyState.Grateful);
        }
    }

    private void UpdateGrateful()
    {
        SetAnimatorBool("IsShaken", false);
        SetAnimatorBool("IsGrateful", true);

        // Play grateful voice line
        if (stateTimer < 0.1f && gratefulLines.Length > 0)
        {
            Speak(gratefulLines[Random.Range(0, gratefulLines.Length)]);
        }
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        switch (e.NewState)
        {
            case ScenarioState.Phase1_SocialViolence:
                if (oldLadyState == OldLadyState.Idle)
                    SetState(OldLadyState.Distressed_P1);
                break;

            case ScenarioState.Phase1_Resolution:
                if (oldLadyState == OldLadyState.Distressed_P1)
                    SetState(OldLadyState.Recovering);
                break;

            case ScenarioState.Phase2_Approach:
                if (oldLadyState == OldLadyState.Recovering || oldLadyState == OldLadyState.Idle)
                    SetState(OldLadyState.Distressed_P2);
                break;
        }
    }

    private void OnNPCInteraction(NPCInteractionEvent e)
    {
        // React to criminal shove
        if (e.InteractionType == "CriminalShove" && oldLadyState == OldLadyState.Distressed_P2)
        {
            SetState(OldLadyState.OnGround);
        }
    }

    /// <summary>
    /// Called when player offers verbal support.
    /// </summary>
    public void ReceiveSupport()
    {
        supportStepsCompleted++;

        EventBus.Publish(new NPCInteractionEvent
        {
            NPCId = npcId,
            InteractionType = $"SupportStep_{supportStepsCompleted}",
            Timestamp = Time.time
        });
    }

    /// <summary>
    /// Called when player offers to help up.
    /// </summary>
    public void OfferHelp()
    {
        playerOfferedHelp = true;
    }
}
