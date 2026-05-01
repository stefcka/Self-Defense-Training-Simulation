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
    [SerializeField] private float stopCloseDuration = 1.5f; // Face player for 1.5 seconds
    [SerializeField] private float dodgeMinDistance = 1f;    // Minimum distance to maintain when dodging
    [SerializeField] private float dodgeMaxDistance = 1.5f;  // Maximum distance when dodging

    [Header("References")]
    [SerializeField] private Transform exitPoint;
    [SerializeField] private NavMeshAgent navAgent;

    [Header("Audio")]
    [SerializeField] private AudioSource matteringAudioSource;
    [SerializeField] private AudioClip[] mutteringClips;

    [Header("State")]
    [SerializeField] private PedestrianState pedestrianState = PedestrianState.Idle;

    private float stateTimer = 0f;
    private bool playerDodged = false;
    private int currentMutteringIndex = 0;
    private bool navMeshWarningLogged = false;

    // Green ring warning tracking
    private const float GREEN_ZONE_MAX = 3f;  // Same as DistanceRingRenderer greenZoneMax
    private float timeInGreenZone = 0f;
    private float lastGreenZoneWarningTime = 0f;

    private void LoadMutteringClips()
    {
        mutteringClips = new AudioClip[5];
        for (int i = 0; i < 5; i++)
        {
            // Note: File names have a space: "H_Ambient Muttering_1" not "H_AmbientMuttering_1"
            string path = $"Audio/NPC/Homeless/H_Ambient Muttering_{i + 1}";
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

        // Check if player is inside green zone and warn them
        CheckGreenZoneWarning();
    }

    private void CheckGreenZoneWarning()
    {
        if (!isActive) return;

        float dist = GetDistanceToPlayer();

        if (dist <= GREEN_ZONE_MAX)
        {
            timeInGreenZone += Time.deltaTime;

            // Warn every second while player is in green zone
            if (timeInGreenZone >= 1f && Time.time - lastGreenZoneWarningTime >= 1f)
            {
                if (HeadsUpDisplay.Instance != null)
                {
                    HeadsUpDisplay.Instance.AddInfoLine("GET OUTSIDE THE GREEN RING!", new Color(0.2f, 0.8f, 0.2f));
                }
                lastGreenZoneWarningTime = Time.time;
            }
        }
        else
        {
            // Reset timer when player exits green zone
            timeInGreenZone = 0f;
        }
    }

    private void StopMuttering()
    {
        if (matteringAudioSource != null)
        {
            matteringAudioSource.Stop();
        }
    }

    protected override void Awake()
    {
        base.Awake();
        npcType = NPCType.Pedestrian;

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
            matteringAudioSource.volume = 1f;       // Max volume
            matteringAudioSource.minDistance = 0.5f; // Louder at close range
            matteringAudioSource.maxDistance = 15f;  // Audible from further away
            matteringAudioSource.playOnAwake = false;
        }

        // Load muttering clips
        LoadMutteringClips();

        // Find exit point early (before Activate is called)
        FindExitPoint();
    }

    private void FindExitPoint()
    {
        if (exitPoint != null) return;

        // Try NPCManager first
        if (NPCManager.Instance != null)
        {
            exitPoint = NPCManager.Instance.GetExitPointForType(NPCType.Pedestrian);
            if (exitPoint != null)
            {
                Debug.Log("[PedestrianNPC] Found exit point from NPCManager");
                return;
            }
        }

        // Fall back to scene search
        var exitObj = GameObject.Find("PedestrianExit");
        if (exitObj != null)
        {
            exitPoint = exitObj.transform;
            Debug.Log("[PedestrianNPC] Found exit point via scene search");
        }
        else
        {
            Debug.LogWarning("[PedestrianNPC] No exit point found! Will walk forward.");
        }
    }

    protected override void Start()
    {
        base.Start();

        // Try to find exit point again if not found in Awake
        FindExitPoint();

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
        if (animator != null && navAgent != null && navAgent.isOnNavMesh)
        {
            SetAnimatorFloat("Speed", navAgent.velocity.magnitude);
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
        // Walk toward exit point (pedestrian walks PAST player, not AT player)
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            if (exitPoint != null)
            {
                navAgent.speed = walkSpeed;
                navAgent.SetDestination(exitPoint.position);

                // Check if reached exit point
                if (!navAgent.pathPending && navAgent.remainingDistance < 0.5f)
                {
                    Debug.Log("[PedestrianNPC] Reached exit point during Walking state");
                    SetState(PedestrianState.Exit);
                    return;
                }

                // Debug: Log distance every few seconds
                if (Time.frameCount % 300 == 0)
                {
                    Debug.Log($"[PedestrianNPC] Walking to exit - remaining: {navAgent.remainingDistance:F1}m, pathPending: {navAgent.pathPending}, hasPath: {navAgent.hasPath}");
                }
            }
            else
            {
                // No exit point - walk forward in starting direction
                Vector3 forwardTarget = transform.position + transform.forward * 10f;
                navAgent.speed = walkSpeed;
                navAgent.SetDestination(forwardTarget);
            }
        }
        else if (navAgent != null && !navAgent.isOnNavMesh && !navMeshWarningLogged)
        {
            Debug.LogWarning("[PedestrianNPC] NavMeshAgent is not on a NavMesh. Bake NavMesh via Window > AI > Navigation > Bake");
            navMeshWarningLogged = true;
        }

        // Check if close enough to player to trigger approach state
        float dist = GetDistanceToPlayer();
        if (dist <= approachTriggerDistance)
        {
            SetState(PedestrianState.Approaching);
        }
    }

    private void UpdateApproaching()
    {
        // Continue walking toward exit (not toward player)
        if (navAgent != null && navAgent.isOnNavMesh && exitPoint != null)
        {
            navAgent.SetDestination(exitPoint.position);
        }

        float dist = GetDistanceToPlayer();

        // If player dodged/sidestepped out of the way, continue to exit
        if (playerDodged)
        {
            SetState(PedestrianState.Continue);
            return;
        }

        // If very close and player hasn't moved, stop
        if (dist <= stopCloseDistance)
        {
            SetState(PedestrianState.StopClose);
        }

        // If player moved out of the way (distance increased), continue
        if (dist > approachTriggerDistance)
        {
            SetState(PedestrianState.Continue);
        }
    }

    private void UpdateStopClose()
    {
        // Stop and face the player
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
        }

        // Face the player while stopped
        if (playerHead != null)
        {
            Vector3 lookDir = playerHead.position - transform.position;
            lookDir.y = 0; // Keep upright
            if (lookDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
            }
        }

        // After duration (1.5 seconds), sidestep around player
        if (stateTimer >= stopCloseDuration)
        {
            Debug.Log("[PedestrianNPC] Finished facing player, starting dodge");
            SetState(PedestrianState.Sidestep);
        }
    }

    private void UpdateSidestep()
    {
        if (navAgent != null && navAgent.isOnNavMesh && playerHead != null)
        {
            navAgent.isStopped = false;

            // Calculate distance to player
            float distToPlayer = Vector3.Distance(transform.position, playerHead.position);

            // Face the player while dodging
            Vector3 lookDir = playerHead.position - transform.position;
            lookDir.y = 0;
            if (lookDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
            }

            // Calculate dodge position to maintain 1m-1.5m distance
            // Move away from player toward a point between min and max distance
            float targetDistance = (dodgeMinDistance + dodgeMaxDistance) / 2f; // 1.25m
            Vector3 awayFromPlayer = (transform.position - playerHead.position).normalized;
            awayFromPlayer.y = 0;

            // Bias toward exit direction
            Vector3 toExit = exitPoint != null ?
                (exitPoint.position - transform.position).normalized :
                transform.forward;
            toExit.y = 0;

            // Blend away direction with exit direction
            Vector3 dodgeDirection = (awayFromPlayer + toExit * 0.5f).normalized;
            Vector3 dodgeTarget = playerHead.position + dodgeDirection * targetDistance;

            // Use NavMesh to find valid position
            UnityEngine.AI.NavMeshHit hit;
            if (UnityEngine.AI.NavMesh.SamplePosition(dodgeTarget, out hit, 2f, UnityEngine.AI.NavMesh.AllAreas))
            {
                navAgent.SetDestination(hit.position);
            }

            // Check if we've reached safe distance
            if (distToPlayer >= dodgeMinDistance)
            {
                // Once at safe distance for a moment, proceed to exit
                if (stateTimer >= 0.5f)
                {
                    Debug.Log($"[PedestrianNPC] Dodge complete, distance: {distToPlayer:F2}m, proceeding to exit");
                    SetState(PedestrianState.Continue);
                }
            }
            else
            {
                // Reset timer if still too close
                stateTimer = 0f;
            }
        }
    }

    private void UpdateContinue()
    {
        // Head to exit
        if (exitPoint != null && navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            navAgent.SetDestination(exitPoint.position);

            // Check if path is computed and we've arrived
            if (!navAgent.pathPending && navAgent.remainingDistance < 0.5f)
            {
                Debug.Log("[PedestrianNPC] Reached exit point, transitioning to Exit state");
                SetState(PedestrianState.Exit);
            }
        }
        else
        {
            // No exit point or no NavMesh, just walk forward
            transform.Translate(Vector3.forward * walkSpeed * Time.deltaTime);

            if (stateTimer > 5f)
            {
                Debug.Log("[PedestrianNPC] No exit point available, transitioning to Exit state after timeout");
                SetState(PedestrianState.Exit);
            }
        }
    }

    private void UpdateExit()
    {
        // Signal scenario to advance
        if (ScenarioStateMachine.Instance != null)
        {
            Debug.Log("[PedestrianNPC] Reached exit - signaling scenario to advance to OldLadyArrival");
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
