using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Pedestrian NPC that walks past the player, testing dodge/sidestep.
///
/// Per TDD Section 4.3.1:
/// States: Idle -> Walking -> Approaching -> StopClose/Continue -> Sidestep -> Continue -> Exit
/// </summary>
public class PedestrianNPC : NPCBase
{
    public enum PedestrianState
    {
        Idle,
        Walking,
        Approaching,
        StopClose,
        Sidestep,
        Continue,
        Exit
    }

    [Header("Pedestrian Settings")]
    [SerializeField] private float walkSpeed = 1.4f;
    [SerializeField] private float approachTriggerDistance = 3f;
    [SerializeField] private float stopCloseDistance = 0.3f;
    [SerializeField] private float stopCloseDuration = 1f;

    [Header("References")]
    [SerializeField] private Transform exitPoint;
    [SerializeField] private NavMeshAgent navAgent;

    [Header("State")]
    [SerializeField] private PedestrianState pedestrianState = PedestrianState.Idle;

    private float stateTimer = 0f;
    private bool playerDodged = false;

    protected override void Awake()
    {
        base.Awake();
        npcType = NPCType.Pedestrian;

        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();
    }

    protected override void Start()
    {
        base.Start();

        // Find exit point if not assigned
        if (exitPoint == null)
        {
            var exitObj = GameObject.Find("PedestrianExit");
            if (exitObj != null)
                exitPoint = exitObj.transform;
        }

        // Subscribe to dodge events
        if (DodgeDetector.Instance != null)
        {
            DodgeDetector.Instance.OnDodgeDetected += OnPlayerDodged;
        }
    }

    private void OnDestroy()
    {
        if (DodgeDetector.Instance != null)
        {
            DodgeDetector.Instance.OnDodgeDetected -= OnPlayerDodged;
        }
    }

    public override void Activate()
    {
        base.Activate();
        SetState(PedestrianState.Walking);
    }

    protected override void UpdateBehavior()
    {
        stateTimer += Time.deltaTime;

        switch (pedestrianState)
        {
            case PedestrianState.Walking:
                UpdateWalking();
                break;
            case PedestrianState.Approaching:
                UpdateApproaching();
                break;
            case PedestrianState.StopClose:
                UpdateStopClose();
                break;
            case PedestrianState.Sidestep:
                UpdateSidestep();
                break;
            case PedestrianState.Continue:
                UpdateContinue();
                break;
            case PedestrianState.Exit:
                UpdateExit();
                break;
        }

        // Update animator
        if (animator != null && navAgent != null)
        {
            SetAnimatorFloat("Speed", navAgent.velocity.magnitude);
        }
    }

    private void SetState(PedestrianState newState)
    {
        pedestrianState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());
    }

    private void UpdateWalking()
    {
        // Walk toward player's general direction
        if (playerHead != null && navAgent != null)
        {
            navAgent.speed = walkSpeed;
            navAgent.SetDestination(playerHead.position);
        }

        // Check if close enough to trigger approach
        float dist = GetDistanceToPlayer();
        if (dist <= approachTriggerDistance)
        {
            SetState(PedestrianState.Approaching);
        }
    }

    private void UpdateApproaching()
    {
        // Continue walking toward player
        if (playerHead != null && navAgent != null)
        {
            navAgent.SetDestination(playerHead.position);
        }

        float dist = GetDistanceToPlayer();

        // If player dodged, go to Continue
        if (playerDodged)
        {
            SetState(PedestrianState.Continue);
            return;
        }

        // If very close, stop
        if (dist <= stopCloseDistance)
        {
            SetState(PedestrianState.StopClose);
        }
    }

    private void UpdateStopClose()
    {
        // Stop and wait
        if (navAgent != null)
        {
            navAgent.isStopped = true;
        }

        // After duration, sidestep around player
        if (stateTimer >= stopCloseDuration)
        {
            SetState(PedestrianState.Sidestep);
        }
    }

    private void UpdateSidestep()
    {
        if (navAgent != null)
        {
            navAgent.isStopped = false;

            // Calculate sidestep position (to the right of player)
            Vector3 sidePos = playerHead.position + playerHead.right * 1.5f;
            navAgent.SetDestination(sidePos);

            // Once past player, continue
            if (navAgent.remainingDistance < 0.5f)
            {
                SetState(PedestrianState.Continue);
            }
        }
    }

    private void UpdateContinue()
    {
        // Head to exit
        if (exitPoint != null && navAgent != null)
        {
            navAgent.SetDestination(exitPoint.position);

            if (navAgent.remainingDistance < 0.5f)
            {
                SetState(PedestrianState.Exit);
            }
        }
        else
        {
            // No exit point, just walk forward
            transform.Translate(Vector3.forward * walkSpeed * Time.deltaTime);

            if (stateTimer > 5f)
            {
                SetState(PedestrianState.Exit);
            }
        }
    }

    private void UpdateExit()
    {
        // Signal scenario to advance
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.SignalStateComplete();
        }

        // Despawn
        if (NPCManager.Instance != null)
        {
            NPCManager.Instance.DespawnNPC(this);
        }
    }

    private void OnPlayerDodged(Vector3 direction, float distance)
    {
        if (pedestrianState == PedestrianState.Approaching ||
            pedestrianState == PedestrianState.Walking)
        {
            playerDodged = true;

            // Log successful dodge
            EventBus.Publish(new NPCInteractionEvent
            {
                NPCId = npcId,
                InteractionType = "PlayerDodged",
                Timestamp = Time.time
            });
        }
    }
}
