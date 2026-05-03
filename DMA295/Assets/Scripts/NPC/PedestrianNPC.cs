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

    // Zone warning tracking
    private float lastGreenZoneWarningTime = 0f;
    private float yellowZoneStopDuration = 2f; // Stop for 2 seconds when player enters yellow zone
    private bool stoppedForYellowZone = false;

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
        if (DistanceRingRenderer.Instance == null) return;

        float dist = GetDistanceToPlayer();
        float yellowZoneMax = DistanceRingRenderer.Instance.YellowZoneMax;
        float greenZoneMax = DistanceRingRenderer.Instance.GreenZoneMax;

        // Yellow zone check - stop and face player for 2 seconds
        if (dist <= yellowZoneMax && !stoppedForYellowZone)
        {
            if (pedestrianState != PedestrianState.StopClose &&
                pedestrianState != PedestrianState.Exit &&
                pedestrianState != PedestrianState.Idle)
            {
                Debug.Log($"[PedestrianNPC] Player entered yellow zone at {dist:F2}m - stopping for 2 seconds");
                stoppedForYellowZone = true;
                SetState(PedestrianState.StopClose);
                return;
            }
        }
        else if (dist > yellowZoneMax)
        {
            // Reset yellow zone flag when player exits
            stoppedForYellowZone = false;
        }

        // Green zone check - warn immediately and every second
        if (dist <= greenZoneMax)
        {
            // Warn immediately on entry and every second thereafter
            if (Time.time - lastGreenZoneWarningTime >= 1f)
            {
                if (HeadsUpDisplay.Instance != null)
                {
                    HeadsUpDisplay.Instance.AddInfoLine("GET OUTSIDE THE GREEN RING!", new Color(0.2f, 0.8f, 0.2f));
                }
                lastGreenZoneWarningTime = Time.time;
            }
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
            Debug.Log("[PedestrianNPC] Added NavMeshAgent component at runtime");
        }

        // Configure NavMeshAgent to avoid walking through player
        navAgent.speed = walkSpeed;
        navAgent.angularSpeed = 120f;
        navAgent.acceleration = 8f;
        navAgent.stoppingDistance = 0.3f; // Stop before reaching target
        navAgent.autoBraking = true;
        navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        navAgent.avoidancePriority = 50; // Medium priority
        navAgent.radius = 0.3f; // Agent radius for avoidance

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

        // Hard stop: NEVER get closer than red zone distance to player
        float emergencyStopDistance = DistanceRingRenderer.Instance != null
            ? DistanceRingRenderer.Instance.RedZoneMax
            : 1.2f; // Fallback to 4 feet
        float distToPlayer = GetDistanceToPlayer();
        if (distToPlayer <= emergencyStopDistance && pedestrianState != PedestrianState.StopClose &&
            pedestrianState != PedestrianState.Exit && pedestrianState != PedestrianState.Idle)
        {
            Debug.Log($"[PedestrianNPC] Emergency stop at {emergencyStopDistance}m! Distance to player: {distToPlayer:F2}m");
            if (navAgent != null && navAgent.isOnNavMesh)
            {
                navAgent.isStopped = true;
                navAgent.velocity = Vector3.zero;
            }
            SetState(PedestrianState.StopClose);
            return;
        }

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
        float dist = GetDistanceToPlayer();

        // If player dodged/sidestepped out of the way, continue to exit
        if (playerDodged)
        {
            SetState(PedestrianState.Continue);
            return;
        }

        // If very close and player hasn't moved, stop immediately
        if (dist <= stopCloseDistance)
        {
            if (navAgent != null && navAgent.isOnNavMesh)
            {
                navAgent.isStopped = true;
            }
            SetState(PedestrianState.StopClose);
            return;
        }

        // If player moved out of the way (distance increased), continue
        if (dist > approachTriggerDistance)
        {
            SetState(PedestrianState.Continue);
            return;
        }

        // Continue walking toward exit but stop if we'd get too close to player
        if (navAgent != null && navAgent.isOnNavMesh && exitPoint != null)
        {
            // Check if path to exit goes through player
            Vector3 toPlayer = playerHead.position - transform.position;
            Vector3 toExit = exitPoint.position - transform.position;
            toPlayer.y = 0;
            toExit.y = 0;

            float dotProduct = Vector3.Dot(toPlayer.normalized, toExit.normalized);

            // If player is roughly between us and exit (dot > 0.5), slow down as we approach
            if (dotProduct > 0.5f && dist < dodgeMinDistance)
            {
                navAgent.isStopped = true;
                SetState(PedestrianState.StopClose);
                return;
            }

            navAgent.SetDestination(exitPoint.position);
        }
    }

    private void UpdateStopClose()
    {
        // Stop and face the player
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
        }

        // Set animator to Idle (Speed = 0)
        if (animator != null)
        {
            SetAnimatorFloat("Speed", 0f);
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

        // After duration (2 seconds for yellow zone, 1.5 seconds otherwise), sidestep around player
        float requiredDuration = stoppedForYellowZone ? yellowZoneStopDuration : stopCloseDuration;
        if (stateTimer >= requiredDuration)
        {
            Debug.Log($"[PedestrianNPC] Finished facing player after {requiredDuration}s, starting dodge");
            SetState(PedestrianState.Sidestep);
        }
    }

    private void UpdateSidestep()
    {
        if (navAgent == null || !navAgent.isOnNavMesh || playerHead == null)
            return;

        navAgent.isStopped = false;
        navAgent.updateRotation = false; // We control rotation to face player

        float distToPlayer = Vector3.Distance(transform.position, playerHead.position);

        // Always face the player while sidestepping
        Vector3 lookDir = playerHead.position - transform.position;
        lookDir.y = 0;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
        }

        // Calculate sidestep direction - go perpendicular to player, biased toward exit
        Vector3 toPlayer = (playerHead.position - transform.position).normalized;
        toPlayer.y = 0;

        Vector3 toExit = exitPoint != null ?
            (exitPoint.position - transform.position).normalized :
            transform.forward;
        toExit.y = 0;

        // Calculate perpendicular direction (left or right of player)
        // Choose the side that's closer to the exit direction
        Vector3 leftDir = Vector3.Cross(Vector3.up, toPlayer).normalized;
        Vector3 rightDir = -leftDir;

        // Pick the side that better aligns with exit direction
        Vector3 sideDir = Vector3.Dot(leftDir, toExit) > Vector3.Dot(rightDir, toExit) ? leftDir : rightDir;

        // Target position: maintain safe distance while moving around player toward exit
        float targetDistance = (dodgeMinDistance + dodgeMaxDistance) / 2f; // 1.25m

        Vector3 dodgeTarget;
        if (distToPlayer < dodgeMinDistance)
        {
            // Too close - move away from player while sidestepping
            Vector3 awayDir = (transform.position - playerHead.position).normalized;
            awayDir.y = 0;
            dodgeTarget = transform.position + (awayDir + sideDir).normalized * 1.5f;
        }
        else
        {
            // At safe distance - sidestep around player toward exit
            dodgeTarget = transform.position + (sideDir + toExit * 0.3f).normalized * 1.5f;
        }

        // Validate target is on NavMesh
        if (NavMesh.SamplePosition(dodgeTarget, out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            navAgent.SetDestination(hit.position);
        }

        // Check if we've successfully gotten around the player
        // We're done when: at safe distance AND exit is no longer blocked by player
        if (distToPlayer >= dodgeMinDistance)
        {
            // Check if we have a clear path to exit (player not between us and exit)
            Vector3 toExitNow = exitPoint != null ? (exitPoint.position - transform.position).normalized : transform.forward;
            Vector3 toPlayerNow = (playerHead.position - transform.position).normalized;
            toExitNow.y = 0;
            toPlayerNow.y = 0;

            float alignment = Vector3.Dot(toExitNow, toPlayerNow);

            // If player is no longer in our path to exit (alignment < 0.3) or we've been at safe distance for a bit
            if (alignment < 0.3f || stateTimer >= 1.5f)
            {
                Debug.Log($"[PedestrianNPC] Sidestep complete, distance: {distToPlayer:F2}m, alignment: {alignment:F2}, proceeding to exit");
                navAgent.updateRotation = true; // Restore normal rotation
                SetState(PedestrianState.Continue);
            }
        }
        else
        {
            // Reset timer if still too close
            stateTimer = 0f;
        }
    }

    private void UpdateContinue()
    {
        // Head to exit
        if (exitPoint != null && navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            navAgent.updateRotation = true;

            // Check if we're about to walk through player
            float dist = GetDistanceToPlayer();
            if (dist <= stopCloseDistance)
            {
                // Player is blocking - go back to sidestep
                Debug.Log("[PedestrianNPC] Player blocking path during Continue - returning to Sidestep");
                SetState(PedestrianState.Sidestep);
                return;
            }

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
        // Wait for any audio to finish before exiting
        if (IsSpeaking)
        {
            return;
        }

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
