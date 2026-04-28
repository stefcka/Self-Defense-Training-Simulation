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
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float approachTriggerDistance = 3f;
    [SerializeField] private float stopCloseDistance = 0.3f;
    [SerializeField] private float stopCloseDuration = 1f;

    [Header("References")]
    [SerializeField] private Transform exitPoint;
    [SerializeField] private NavMeshAgent navAgent;

    [Header("State")]
    [SerializeField] private PedestrianState pedestrianState = PedestrianState.Idle;

    [Header("Audio")]
    [SerializeField] private AudioSource matteringAudioSource;
    private AudioClip[] mutteringClips;
    private int currentMutteringIndex = 0;

    private float stateTimer = 0f;
    private bool playerDodged = false;

    /// <summary>
    /// Returns true if the player has successfully dodged this pedestrian.
    /// Used by ScenarioStateMachine to gate progression to OldLadyArrival.
    /// </summary>
    public bool HasPlayerDodged => playerDodged;

    /// <summary>
    /// Returns true if the pedestrian has completed their interaction (reached exit point).
    /// State transition to OldLadyArrival only happens after pedestrian exits the scene.
    /// </summary>
    public bool HasCompletedInteraction => pedestrianState == PedestrianState.Exit;

    protected override void Awake()
    {
        base.Awake();
        npcType = NPCType.Pedestrian;

        // Get or add NavMeshAgent - required for navigation
        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            // Add NavMeshAgent if prefab doesn't have one
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            navAgent.speed = walkSpeed;
            navAgent.angularSpeed = 120f;
            navAgent.acceleration = 8f;
            navAgent.stoppingDistance = 0.5f;
            navAgent.autoBraking = true;
            Debug.Log("[PedestrianNPC] Added NavMeshAgent component at runtime");
        }

        // Add FirstGazeAudioTrigger for boundary test 2 audio
        if (GetComponent<FirstGazeAudioTrigger>() == null)
        {
            var gazeTrigger = gameObject.AddComponent<FirstGazeAudioTrigger>();
            Debug.Log("[PedestrianNPC] Added FirstGazeAudioTrigger for boundary test 2 audio");
        }

        // Setup audio source for muttering
        if (matteringAudioSource == null)
        {
            matteringAudioSource = gameObject.AddComponent<AudioSource>();
            matteringAudioSource.spatialBlend = 1f; // 3D audio
            matteringAudioSource.minDistance = 1f;
            matteringAudioSource.maxDistance = 10f;
            matteringAudioSource.playOnAwake = false;
        }

        // Load muttering clips
        LoadMutteringClips();
    }

    private void LoadMutteringClips()
    {
        mutteringClips = new AudioClip[5];
        for (int i = 0; i < 5; i++)
        {
            string path = $"Audio/NPC/Homeless/H_AmbientMuttering_{i + 1}";
            mutteringClips[i] = Resources.Load<AudioClip>(path);
            if (mutteringClips[i] == null)
            {
                Debug.LogWarning($"[PedestrianNPC] Could not load audio clip: {path}");
            }
        }
    }

    private void StartMuttering()
    {
        if (mutteringClips == null || mutteringClips.Length == 0) return;
        if (matteringAudioSource == null) return;

        currentMutteringIndex = Random.Range(0, mutteringClips.Length);
        PlayNextMutteringClip();
    }

    private void PlayNextMutteringClip()
    {
        if (matteringAudioSource == null || mutteringClips == null) return;

        var clip = mutteringClips[currentMutteringIndex];
        if (clip != null)
        {
            matteringAudioSource.clip = clip;
            matteringAudioSource.Play();
        }

        // Advance to next clip (loop through 1-5)
        currentMutteringIndex = (currentMutteringIndex + 1) % mutteringClips.Length;
    }

    protected override void Update()
    {
        base.Update(); // Call base class to run UpdateBehavior()

        // Loop muttering audio when clip finishes
        if (matteringAudioSource != null && !matteringAudioSource.isPlaying &&
            (pedestrianState == PedestrianState.Walking || pedestrianState == PedestrianState.Approaching))
        {
            PlayNextMutteringClip();
        }
    }

    private void StopMuttering()
    {
        if (matteringAudioSource != null)
        {
            matteringAudioSource.Stop();
        }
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

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (DodgeDetector.Instance != null)
        {
            DodgeDetector.Instance.OnDodgeDetected -= OnPlayerDodged;
        }
    }

    public override void Activate()
    {
        base.Activate();

        // DEBUG: Log activation state to diagnose visibility issues
        // Added because NPCs were spawning but not visible - need to verify:
        // 1. Position is correct and in view
        // 2. NavMeshAgent exists and is on NavMesh (required for movement)
        // 3. Player reference exists (required for navigation target)
        Debug.Log($"[PedestrianNPC] Activating at position {transform.position}");
        Debug.Log($"[PedestrianNPC] NavMeshAgent: {(navAgent != null ? "exists" : "NULL")}");
        if (navAgent != null)
        {
            Debug.Log($"[PedestrianNPC] NavMeshAgent.enabled={navAgent.enabled}, isOnNavMesh={navAgent.isOnNavMesh}");
            if (!navAgent.isOnNavMesh)
            {
                // Critical warning - without NavMesh, NPC cannot navigate
                Debug.LogWarning("[PedestrianNPC] NOT ON NAVMESH! NPC will not be able to navigate. Run Tools > StandGuard > Setup NavMesh on Sidewalk");
            }
        }
        Debug.Log($"[PedestrianNPC] playerHead: {(playerHead != null ? playerHead.name : "NULL")}");
        if (playerHead != null)
        {
            Debug.Log($"[PedestrianNPC] Player position: {playerHead.position}, distance: {Vector3.Distance(transform.position, playerHead.position):F1}m");
        }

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

        // Update animator - use walkSpeed when moving, 0 when stopped
        if (animator != null)
        {
            bool isMoving = pedestrianState == PedestrianState.Walking ||
                           pedestrianState == PedestrianState.Approaching ||
                           pedestrianState == PedestrianState.Continue ||
                           pedestrianState == PedestrianState.Exit ||
                           pedestrianState == PedestrianState.Sidestep;
            float speed = isMoving ? walkSpeed : 0f;
            SetAnimatorFloat("Speed", speed);
        }
    }

    private void SetState(PedestrianState newState)
    {
        pedestrianState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());

        // Start muttering when walking
        if (newState == PedestrianState.Walking)
        {
            StartMuttering();
        }
        // Stop muttering when exiting or stopping
        else if (newState == PedestrianState.Exit || newState == PedestrianState.StopClose)
        {
            StopMuttering();
        }
    }

    private void UpdateWalking()
    {
        // Walk toward player's general direction
        if (playerHead != null && navAgent != null)
        {
            // FIX: If NPC spawns off NavMesh (e.g., spawn point not on baked NavMesh),
            // attempt to warp it to the nearest valid NavMesh position.
            // This prevents the NPC from being stuck and invisible/immobile.
            if (!navAgent.isOnNavMesh)
            {
                // Sample NavMesh within 5 meters to find a valid position
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    navAgent.Warp(hit.position);
                    Debug.Log($"[PedestrianNPC] Warped to NavMesh at {hit.position}");
                }
                else
                {
                    // No NavMesh nearby - likely NavMesh not baked or spawn point too far from walkable area
                    Debug.LogWarning($"[PedestrianNPC] Cannot find NavMesh near {transform.position}. Ensure NavMesh is baked.");
                    return;
                }
            }

            navAgent.speed = walkSpeed;
            navAgent.SetDestination(playerHead.position);
        }
        else if (playerHead == null)
        {
            // DEBUG: Log missing references to diagnose navigation failures
            Debug.LogWarning("[PedestrianNPC] playerHead is null - cannot navigate");
        }
        else if (navAgent == null)
        {
            Debug.LogWarning("[PedestrianNPC] navAgent is null - cannot navigate");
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
