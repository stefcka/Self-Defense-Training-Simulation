using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Pedestrian NPC that walks past the player, testing dodge/sidestep.
///
/// Per TDD Section 4.3.1:
/// States: Idle -> Walking -> Approaching -> StopClose -> Continue -> Exit
/// Note: PlayerNavMeshObstacle carves a hole in NavMesh where player stands,
/// forcing the pathfinder to route around the player automatically.
/// </summary>
public class PedestrianNPC : NPCBase
{
    public enum PedestrianState
    {
        Idle,
        Walking,
        Approaching,
        StopClose,
        Continue,
        Exit
    }

    [Header("Pedestrian Settings")]
    [SerializeField] private float walkSpeed = 1.4f;
    [SerializeField] private float approachTriggerDistance = 2f;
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

    // Stuck detection
    private Vector3 lastPosition;
    private float stuckTimer = 0f;
    private bool hasWarpedThisStuck = false;
    private const float STUCK_VELOCITY_THRESHOLD = 0.1f;
    private const float STUCK_TIME_THRESHOLD = 1.5f;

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
        npcType = NPCType.Pedestrian; // Set type BEFORE base.Awake() so ID is generated correctly
        base.Awake();

        // Scaling now handled by NPCManager.ApplyPlayerRelativeScale()

        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            // Add NavMeshAgent if prefab doesn't have one
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            Debug.Log("[PedestrianNPC] Added NavMeshAgent component at runtime");
        }

        // Configure NavMeshAgent
        navAgent.speed = walkSpeed;
        navAgent.angularSpeed = 120f;
        navAgent.acceleration = 8f;
        navAgent.stoppingDistance = 0.3f; // Stop before reaching target
        navAgent.autoBraking = true;
        // Disable local obstacle avoidance - trust the carved NavMesh path completely.
        // With carving enabled on PlayerNavMeshObstacle, the path already goes around the player.
        // Local avoidance would interfere and cause the agent to stop when near the carved hole.
        navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        navAgent.radius = 0.3f; // Agent radius for path width calculation

        // Add FirstGazeAudioTrigger for boundary test 2 audio
        if (GetComponent<FirstGazeAudioTrigger>() == null)
        {
            var gazeTrigger = gameObject.AddComponent<FirstGazeAudioTrigger>();
            Debug.Log("[PedestrianNPC] Added FirstGazeAudioTrigger for boundary test 2 audio");
        }

        // Add Scan360Reminder - plays "Scan 360!" if player doesn't see pedestrian within 1 second (Issue #204)
        if (GetComponent<Scan360Reminder>() == null)
        {
            gameObject.AddComponent<Scan360Reminder>();
            Debug.Log("[PedestrianNPC] Added Scan360Reminder for awareness prompt");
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

    private void OnDisable()
    {
        Debug.Log($"[PedestrianNPC] === OnDisable === state={pedestrianState}, pos={transform.position}, stateTimer={stateTimer:F1}s");
        Debug.Log($"[PedestrianNPC] OnDisable stack trace:\n{System.Environment.StackTrace}");
    }

    private void OnDestroy()
    {
        Debug.Log($"[PedestrianNPC] === OnDestroy === state={pedestrianState}, pos={transform.position}");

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

        // Heartbeat log every 2 seconds to confirm update is running
        if (Time.frameCount % 120 == 0)
        {
            float dist = GetDistanceToPlayer();
            Debug.Log($"[PedestrianNPC] HEARTBEAT: state={pedestrianState}, pos={transform.position}, dist={dist:F2}m, stateTimer={stateTimer:F1}s");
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
        Debug.Log($"[PedestrianNPC] State: {pedestrianState} -> {newState}");

        pedestrianState = newState;
        stateTimer = 0f;
        stuckTimer = 0f;
        hasWarpedThisStuck = false;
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
                    Debug.Log($"[PedestrianNPC] Walking to exit - remaining: {navAgent.remainingDistance:F1}m, pathPending: {navAgent.pathPending}, hasPath: {navAgent.hasPath}, velocity: {navAgent.velocity.magnitude:F2}");
                }

                // Stuck detection: if velocity is low and player is nearby, go to sidestep
                float distToPlayer = GetDistanceToPlayer();
                float velocity = navAgent.velocity.magnitude;

                if (velocity < STUCK_VELOCITY_THRESHOLD)
                {
                    stuckTimer += Time.deltaTime;

                    // If stuck for too long and player is within 5m, assume player is blocking
                    if (stuckTimer >= STUCK_TIME_THRESHOLD && distToPlayer <= 5f)
                    {
                        Debug.Log($"[PedestrianNPC] Stuck while walking (velocity={velocity:F2}, stuckTime={stuckTimer:F1}s, playerDist={distToPlayer:F1}m) - going to StopClose");
                        stuckTimer = 0f;
                        playerDodged = false;
                        SetState(PedestrianState.StopClose);
                        return;
                    }
                }
                else
                {
                    // Moving - reset stuck timer
                    stuckTimer = 0f;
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
            // Reset playerDodged when entering Approaching - only count dodges from now
            playerDodged = false;
            stuckTimer = 0f;
            SetState(PedestrianState.Approaching);
        }
    }

    private void UpdateApproaching()
    {
        float dist = GetDistanceToPlayer();

        // If player dodged/sidestepped out of the way, continue to exit
        if (playerDodged)
        {
            Debug.Log($"[PedestrianNPC] Player dodged while approaching, continuing to exit. dist={dist:F2}m");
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

        // If player moved significantly out of the way (use hysteresis to avoid flapping)
        // Player must be 1.5m beyond the trigger distance to count as "moved away"
        float exitThreshold = approachTriggerDistance + 1.5f; // 4.5m instead of 3m
        if (dist > exitThreshold)
        {
            Debug.Log($"[PedestrianNPC] Player moved away ({dist:F1}m > {exitThreshold}m), continuing");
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

            // Stuck detection: if velocity is very low, player is blocking - go to StopClose
            float velocity = navAgent.velocity.magnitude;
            if (velocity < STUCK_VELOCITY_THRESHOLD)
            {
                stuckTimer += Time.deltaTime;

                // Log every 0.5s while stuck
                if (Time.frameCount % 30 == 0)
                {
                    Debug.Log($"[PedestrianNPC] STUCK: velocity={velocity:F2} < {STUCK_VELOCITY_THRESHOLD}, stuckTimer={stuckTimer:F1}s/{STUCK_TIME_THRESHOLD}s");
                }

                if (stuckTimer >= STUCK_TIME_THRESHOLD)
                {
                    Debug.Log($"[PedestrianNPC] STUCK THRESHOLD REACHED (velocity={velocity:F2}, stuckTime={stuckTimer:F1}s) - going to StopClose");
                    navAgent.isStopped = true;
                    SetState(PedestrianState.StopClose);
                    return;
                }
            }
            else
            {
                if (stuckTimer > 0.1f)
                {
                    Debug.Log($"[PedestrianNPC] Stuck timer RESET: velocity={velocity:F2} >= {STUCK_VELOCITY_THRESHOLD}");
                }
                stuckTimer = 0f;
            }

            navAgent.SetDestination(exitPoint.position);

            // Log path status periodically
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log($"[PedestrianNPC] Approaching: dist={dist:F1}m, dotProduct={dotProduct:F2}, " +
                          $"velocity={navAgent.velocity.magnitude:F2}, hasPath={navAgent.hasPath}, " +
                          $"pathStatus={navAgent.pathStatus}, isStopped={navAgent.isStopped}, stuckTimer={stuckTimer:F1}s");
            }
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

        // After duration, try to continue walking (RVO will steer around player)
        float requiredDuration = stoppedForYellowZone ? yellowZoneStopDuration : stopCloseDuration;

        // Log timer progress every 0.5s
        if (Time.frameCount % 30 == 0)
        {
            float distToPlayer = GetDistanceToPlayer();
            Debug.Log($"[PedestrianNPC] StopClose: timer={stateTimer:F1}s/{requiredDuration}s, distToPlayer={distToPlayer:F2}m, pos={transform.position}");
        }

        if (stateTimer >= requiredDuration)
        {
            Debug.Log($"[PedestrianNPC] StopClose COMPLETE after {requiredDuration}s -> resuming walk");
            SetState(PedestrianState.Continue);
        }
    }

    private void UpdateContinue()
    {
        // Head to exit
        if (exitPoint != null && navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            navAgent.updateRotation = true;
            navAgent.updatePosition = true; // Ensure NavMeshAgent controls position

            // Check if we're directly on top of the player
            float dist = GetDistanceToPlayer();
            if (dist <= stopCloseDistance)
            {
                // Too close - stop and wait for player to move or path to update
                Debug.Log("[PedestrianNPC] Player blocking path during Continue - stopping");
                SetState(PedestrianState.StopClose);
                return;
            }

            navAgent.SetDestination(exitPoint.position);

            // Log path status every 0.5s to diagnose stuck issues
            if (Time.frameCount % 30 == 0)
            {
                Debug.Log($"[PedestrianNPC] Continue: dist={dist:F1}m, velocity={navAgent.velocity.magnitude:F2}, " +
                          $"desiredVelocity={navAgent.desiredVelocity.magnitude:F2}, " +
                          $"hasPath={navAgent.hasPath}, pathStatus={navAgent.pathStatus}, " +
                          $"remaining={navAgent.remainingDistance:F1}m, isStopped={navAgent.isStopped}, " +
                          $"isOnNavMesh={navAgent.isOnNavMesh}, speed={navAgent.speed:F1}");
            }

            // If path became invalid (player moved into the way), recalculate
            if (navAgent.pathStatus == NavMeshPathStatus.PathInvalid ||
                navAgent.pathStatus == NavMeshPathStatus.PathPartial)
            {
                Debug.Log($"[PedestrianNPC] Path invalidated (status={navAgent.pathStatus}), recalculating...");
                navAgent.SetDestination(exitPoint.position);
            }

            // Stuck detection in Continue state
            float velocity = navAgent.velocity.magnitude;
            float desiredVel = navAgent.desiredVelocity.magnitude;

            if (velocity < STUCK_VELOCITY_THRESHOLD)
            {
                stuckTimer += Time.deltaTime;

                // After 1.5 seconds stuck, try warping to reset agent state (once)
                if (stuckTimer >= STUCK_TIME_THRESHOLD && !hasWarpedThisStuck)
                {
                    hasWarpedThisStuck = true;
                    Debug.Log($"[PedestrianNPC] Stuck for {stuckTimer:F1}s, warping to reset agent. desiredVel={desiredVel:F2}");

                    // Warp to current position to reset internal NavMeshAgent state
                    Vector3 currentPos = transform.position;
                    if (NavMesh.SamplePosition(currentPos, out NavMeshHit hit, 1f, NavMesh.AllAreas))
                    {
                        navAgent.Warp(hit.position);
                        Debug.Log($"[PedestrianNPC] Warped to {hit.position}");
                    }

                    navAgent.SetDestination(exitPoint.position);
                }

                // After 3 seconds still stuck, go back to StopClose to wait
                if (stuckTimer >= STUCK_TIME_THRESHOLD * 2)
                {
                    Debug.LogWarning($"[PedestrianNPC] Still stuck after warp (velocity={velocity:F2}, desiredVel={desiredVel:F2}, stuckTime={stuckTimer:F1}s) - returning to StopClose");
                    SetState(PedestrianState.StopClose);
                }
            }
            else
            {
                stuckTimer = 0f;
                hasWarpedThisStuck = false;
            }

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

    /// <summary>
    /// Checks if there is NavMesh space to navigate around the player.
    /// </summary>
    private void DiagnoseNavMeshSpace()
    {
        if (playerHead == null || navAgent == null) return;

        Vector3 playerPos = playerHead.position;
        playerPos.y = transform.position.y;

        // Check if there's NavMesh space to the left and right of player
        Vector3 toExit = (exitPoint.position - transform.position).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, toExit).normalized;

        NavMeshHit hitLeft, hitRight, hitForward;
        float checkDistance = 2f;

        bool hasSpaceLeft = NavMesh.SamplePosition(playerPos - right * checkDistance, out hitLeft, 1f, NavMesh.AllAreas);
        bool hasSpaceRight = NavMesh.SamplePosition(playerPos + right * checkDistance, out hitRight, 1f, NavMesh.AllAreas);
        bool hasSpaceForward = NavMesh.SamplePosition(exitPoint.position, out hitForward, 1f, NavMesh.AllAreas);

        // Also check path validity
        NavMeshPath path = new NavMeshPath();
        bool canReachExit = navAgent.CalculatePath(exitPoint.position, path);

        Debug.Log($"[PedestrianNPC] NavMesh Diagnosis:" +
                  $"\n  Space left of player ({checkDistance}m): {hasSpaceLeft}" +
                  $"\n  Space right of player ({checkDistance}m): {hasSpaceRight}" +
                  $"\n  Exit point reachable: {hasSpaceForward}" +
                  $"\n  Path to exit valid: {canReachExit}, status: {path.status}" +
                  $"\n  Path corners: {path.corners.Length}");

        // If path goes through player location, RVO needs space to steer around
        if (path.corners.Length > 1)
        {
            for (int i = 0; i < path.corners.Length; i++)
            {
                Debug.Log($"[PedestrianNPC]   Path corner {i}: {path.corners[i]}");
            }
        }
    }

    private void OnPlayerDodged(Vector3 direction, float dodgeDistance)
    {
        float distToPlayer = GetDistanceToPlayer();
        Debug.Log($"[PedestrianNPC] OnPlayerDodged: state={pedestrianState}, dodgeMove={dodgeDistance:F2}m, distToPlayer={distToPlayer:F2}m, direction={direction}");

        // Only count dodges when:
        // 1. We're in a relevant state (Approaching or StopClose)
        // 2. Player is close enough that they were actually blocking us
        // 3. The dodge is large enough to be intentional (not VR jitter)
        const float MIN_DODGE_DISTANCE = 0.5f;  // Minimum dodge movement to count
        const float MAX_PLAYER_DISTANCE = 4f;   // Player must be within this to count as "blocking"

        bool isRelevantState = pedestrianState == PedestrianState.Approaching ||
                               pedestrianState == PedestrianState.StopClose;
        bool playerWasClose = distToPlayer < MAX_PLAYER_DISTANCE;
        bool dodgeWasSignificant = dodgeDistance >= MIN_DODGE_DISTANCE;

        Debug.Log($"[PedestrianNPC] Dodge check: relevantState={isRelevantState}, playerClose={playerWasClose} ({distToPlayer:F1}m < {MAX_PLAYER_DISTANCE}m), significant={dodgeWasSignificant} ({dodgeDistance:F2}m >= {MIN_DODGE_DISTANCE}m)");

        if (isRelevantState && playerWasClose && dodgeWasSignificant)
        {
            playerDodged = true;
            Debug.Log($"[PedestrianNPC] VALID dodge detected! Setting playerDodged=true");

            EventBus.Publish(new NPCInteractionEvent
            {
                NPCId = npcId,
                InteractionType = "PlayerDodged",
                Timestamp = Time.time
            });
        }
        else
        {
            Debug.Log($"[PedestrianNPC] Dodge IGNORED (didn't meet criteria)");
        }
    }
}
