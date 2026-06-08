using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Homeless NPC - Phase 1 social violence antagonist.
///
/// States: Enter -> ApproachPlayer -> Harassment -> Escalate/DeEscalate ->
///         FaceSavingExit -> ReEscalate -> Wander -> Despawn
///
/// The homeless NPC approaches and harasses the player directly, asking for money.
/// Player can respond with "I don't have any money" to make them back off.
/// </summary>
public class HomelessNPC : NPCBase
{
    public enum HomelessState
    {
        Enter,
        ApproachPlayer,  // Walking toward player
        Harassment,
        Escalate,
        DeEscalate,
        FaceSavingExit,
        ReEscalate,
        BackOff,        // Player said "no money" - back off to 2m then exit
        Wander,
        SelfResolve
    }

    [Header("Homeless Settings")]
    [SerializeField] private float walkSpeed = 1.8f; // Fast, erratic
    [SerializeField] private float harassmentDuration = 30f;
    [SerializeField] private float faceSavingExitWindow = 10f;
    [SerializeField] private float approachDistance = 4f; // Distance to trigger harassment

    [Header("References")]
    [SerializeField] private Transform exitPoint;
    [SerializeField] private NavMeshAgent navAgent;

    [Header("State")]
    [SerializeField] private HomelessState homelessState = HomelessState.Enter;

    [Header("Voice Lines")]
    [SerializeField] private AudioClip[] approachLines;   // Used during Enter and Harassment
    [SerializeField] private AudioClip[] escalatedLines;

    private float stateTimer = 0f;
    private float harassmentTimer = 0f;
    private bool playerIntervened = false;
    private bool playerUsedAggression = false;
    private bool playerSaidNoMoney = false;
    private VerbalPhase lastPlayerVerbalPhase = VerbalPhase.Ask;

    // Sequential approach line playback (3 -> 2 -> 1)
    private int currentApproachLineIndex = -1; // Will be set to last index when harassment starts
    private bool hasStartedApproachLines = false;

    protected override void Awake()
    {
        npcType = NPCType.Homeless; // Set type BEFORE base.Awake() so ID is generated correctly
        base.Awake();

        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        // Add NavMeshAgent if prefab doesn't have one
        if (navAgent == null)
        {
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            navAgent.speed = walkSpeed;
            navAgent.angularSpeed = 120f;
            navAgent.acceleration = 8f;
            navAgent.stoppingDistance = 0.5f;
            navAgent.autoBraking = true;
            // Disable local obstacle avoidance - trust the carved NavMesh path.
            // PlayerNavMeshObstacle carves a hole in NavMesh, so pathfinding already routes around.
            navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            Debug.Log("[HomelessNPC] Added NavMeshAgent component at runtime");
        }
        else
        {
            // Ensure existing NavMeshAgent has correct settings
            navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        }
    }

    protected override void Start()
    {
        base.Start();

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

        // Subscribe to raw voice input to detect "no money" phrases
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);

        Debug.Log("[HomelessNPC] Subscribed to VoicePhraseRecognizedEvent and VerbalCommandIssuedEvent");
    }

    private void LoadAudioFromLoader()
    {
        if (NPCAudioLoader.Instance == null)
        {
            Debug.LogWarning("[HomelessNPC] NPCAudioLoader not found, using inspector-assigned audio.");
            return;
        }

        // Load approach lines (used for both entering and harassment)
        if (approachLines == null || approachLines.Length == 0)
        {
            approachLines = NPCAudioLoader.Instance.GetHomelessApproach();
            Debug.Log($"[HomelessNPC] Loaded {approachLines?.Length ?? 0} approach clips.");
        }

        // Load escalated lines
        if (escalatedLines == null || escalatedLines.Length == 0)
        {
            escalatedLines = NPCAudioLoader.Instance.GetHomelessEscalation();
            Debug.Log($"[HomelessNPC] Loaded {escalatedLines?.Length ?? 0} escalated clips.");
        }

        // Summary of audio setup
        Debug.Log($"[HomelessNPC] Audio setup complete - AudioSource: {(audioSource != null ? $"OK (vol={audioSource.volume})" : "MISSING!")}, " +
                  $"Approach: {approachLines?.Length ?? 0}, Escalation: {escalatedLines?.Length ?? 0}");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
    }

    public override void Activate()
    {
        Debug.Log($"[TRACE1][HomelessNPC] Activate() called. Position: {transform.position}, Scale: {transform.localScale}");

        base.Activate();

        // Ensure playerHead is found
        if (playerHead == null)
        {
            Debug.LogWarning("[TRACE1][HomelessNPC] playerHead is NULL at Activate");
        }
        else
        {
            Debug.Log($"[TRACE1][HomelessNPC] playerHead found: {playerHead.name} at {playerHead.position}");
        }

        // Ensure NavMeshAgent is ready
        if (navAgent != null)
        {
            navAgent.enabled = true;
            navAgent.isStopped = false;

            if (!navAgent.isOnNavMesh)
            {
                Debug.LogWarning($"[TRACE1][HomelessNPC] NavMeshAgent not on NavMesh at position {transform.position}. Attempting to warp...");
                // Try to place on nearest NavMesh point
                UnityEngine.AI.NavMeshHit hit;
                if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    navAgent.Warp(hit.position);
                    Debug.Log($"[TRACE1][HomelessNPC] Warped to NavMesh at {hit.position}");
                }
                else
                {
                    Debug.LogError($"[TRACE1][HomelessNPC] Could not find NavMesh position within 5m of {transform.position}");
                }
            }
        }
        else
        {
            Debug.LogError("[TRACE1][HomelessNPC] navAgent is NULL at Activate!");
        }

        Debug.Log($"[TRACE1][HomelessNPC] Activated at {transform.position}. NavAgent: {navAgent != null}, OnNavMesh: {navAgent?.isOnNavMesh}, isStopped: {navAgent?.isStopped}");

        SetState(HomelessState.Enter);
    }

    protected override void UpdateBehavior()
    {
        stateTimer += Time.deltaTime;

        // Debug log every 2 seconds
        if (Mathf.FloorToInt(stateTimer * 0.5f) != Mathf.FloorToInt((stateTimer - Time.deltaTime) * 0.5f))
        {
            Debug.Log($"[HomelessNPC] State: {homelessState}, pos: {transform.position}, navAgent: {(navAgent != null ? (navAgent.isOnNavMesh ? $"OnMesh, vel={navAgent.velocity.magnitude:F1}" : "NOT_ON_MESH") : "NULL")}");
        }

        switch (homelessState)
        {
            case HomelessState.Enter:
                UpdateEnter();
                break;
            case HomelessState.ApproachPlayer:
                UpdateApproachPlayer();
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
            case HomelessState.BackOff:
                UpdateBackOff();
                break;
            case HomelessState.Wander:
                UpdateWander();
                break;
            case HomelessState.SelfResolve:
                UpdateSelfResolve();
                break;
        }

        // Update animator
        if (animator != null && navAgent != null)
        {
            SetAnimatorFloat("Speed", navAgent.velocity.magnitude);
            SetAnimatorBool("IsAgitated", homelessState == HomelessState.Escalate ||
                                          homelessState == HomelessState.ReEscalate);
        }
    }

    private void SetState(HomelessState newState)
    {
        Debug.Log($"[HomelessNPC] State: {homelessState} -> {newState}");
        homelessState = newState;
        stateTimer = 0f;

        // Reset approach line tracking when entering Harassment
        if (newState == HomelessState.Harassment)
        {
            hasStartedApproachLines = false;
            playerSaidNoMoney = false;
        }

        // Immediate visual feedback when backing off
        if (newState == HomelessState.BackOff)
        {
            // Stop movement instantly
            if (navAgent != null)
            {
                navAgent.isStopped = true;
                navAgent.velocity = Vector3.zero;
                navAgent.ResetPath();
            }
            Debug.Log("[HomelessNPC] BackOff: Stopped movement immediately");
        }

        ChangeState(newState.ToString());
    }

    private bool _loggedEnterState = false;
    private void UpdateEnter()
    {
        // Walk toward player, muttering
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            navAgent.speed = walkSpeed;

            // Head toward player
            if (playerHead != null)
            {
                Vector3 targetPos = playerHead.position;
                targetPos.y = transform.position.y; // Stay on ground level

                navAgent.SetDestination(targetPos);

                if (!_loggedEnterState)
                {
                    Debug.Log($"[HomelessNPC] Enter state - approaching player at {targetPos}, speed: {walkSpeed}");
                    _loggedEnterState = true;
                }
            }
            else
            {
                // Player not found - walk forward
                navAgent.SetDestination(transform.position + transform.forward * 10f);
                if (!_loggedEnterState)
                {
                    Debug.LogWarning("[HomelessNPC] Enter state - playerHead not found, walking forward");
                    _loggedEnterState = true;
                }
            }
        }
        else if (navAgent != null && !navAgent.isOnNavMesh && !_loggedEnterState)
        {
            Debug.LogWarning($"[HomelessNPC] NavMeshAgent not on NavMesh! Position: {transform.position}");
            _loggedEnterState = true;
        }

        // Play approach audio while entering
        if (!IsSpeaking && approachLines != null && approachLines.Length > 0)
        {
            Speak(approachLines[Random.Range(0, approachLines.Length)]);
        }

        // Transition when close to player
        if (playerHead != null)
        {
            float dist = Vector3.Distance(transform.position, playerHead.position);
            if (dist < approachDistance)
            {
                Debug.Log($"[HomelessNPC] Close to player (dist: {dist:F1}m), transitioning to ApproachPlayer");
                SetState(HomelessState.ApproachPlayer);
            }
        }
    }

    private void UpdateApproachPlayer()
    {
        // Stop and turn toward player
        if (navAgent != null)
            navAgent.isStopped = true;

        LookAtPlayer();

        if (stateTimer > 1.5f)
        {
            SetState(HomelessState.Harassment);
        }
    }

    private void UpdateHarassment()
    {
        harassmentTimer += Time.deltaTime;

        // Initialize approach line index on first entry
        if (!hasStartedApproachLines)
        {
            if (approachLines != null && approachLines.Length > 0)
            {
                currentApproachLineIndex = approachLines.Length - 1; // Start with last line (index 2 = line 3)
                Debug.Log($"[HomelessNPC] Starting approach lines from index {currentApproachLineIndex} (line {currentApproachLineIndex + 1})");
            }
            else
            {
                currentApproachLineIndex = 0; // No lines - set to 0 so we don't exit immediately
                Debug.LogWarning("[HomelessNPC] No harassment lines loaded - will rely on timer for state transition");
            }
            hasStartedApproachLines = true;
        }

        // Move toward player, maintaining harassment distance
        if (navAgent != null && playerHead != null)
        {
            navAgent.isStopped = false;
            float targetDist = 1.5f + Mathf.Sin(Time.time) * 0.3f; // Varies distance (closer than before)
            Vector3 targetPos = playerHead.position +
                (transform.position - playerHead.position).normalized * targetDist;
            targetPos.y = transform.position.y; // Stay on ground
            navAgent.SetDestination(targetPos);

            // Face the player
            LookAtPlayer();
        }

        // Play harassment lines sequentially (3 -> 2 -> 1)
        // Log audio state periodically for debugging
        if (Time.frameCount % 60 == 0)
        {
            Debug.Log($"[TRACE1][HomelessNPC] Audio check - IsSpeaking={IsSpeaking}, lines={approachLines?.Length ?? 0}, " +
                      $"timer={stateTimer:F1}s, lineIndex={currentApproachLineIndex}, audioSource={(audioSource != null ? (audioSource.isPlaying ? "PLAYING" : "idle") : "NULL")}");
        }

        if (!IsSpeaking && approachLines != null && approachLines.Length > 0 && stateTimer > 3f && currentApproachLineIndex >= 0)
        {
            AudioClip clip = approachLines[currentApproachLineIndex];
            Debug.Log($"[TRACE1][HomelessNPC] Playing approach line {currentApproachLineIndex + 1} (index {currentApproachLineIndex}) - clip={(clip != null ? clip.name : "NULL")}, length={(clip != null ? clip.length : 0):F1}s");
            Speak(clip);
            currentApproachLineIndex--;
            stateTimer = 0f;
        }

        // Check for player saying "I don't have any money" - homeless backs off to 2m then exits
        if (playerSaidNoMoney)
        {
            Debug.Log("[HomelessNPC] Player said 'I don't have any money' - backing off to 2m then exiting");
            SetState(HomelessState.BackOff);
            return;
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

        // Self-resolve after timeout or all lines played
        // Only exit early if we had lines to play and finished them all
        bool finishedAllLines = approachLines != null && approachLines.Length > 0 && currentApproachLineIndex < 0 && !IsSpeaking;
        if (harassmentTimer > harassmentDuration || finishedAllLines)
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

        // Turn partially away from player
        if (playerHead != null)
        {
            Vector3 awayDir = (transform.position - playerHead.position).normalized;
            awayDir.y = 0;
            if (awayDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(awayDir), Time.deltaTime * 2f);
            }
        }

        if (stateTimer > 2f)
        {
            SetState(HomelessState.FaceSavingExit);
        }
    }

    private void UpdateFaceSavingExit()
    {
        // Walking away slowly, muttering
        if (navAgent != null && playerHead != null)
        {
            navAgent.isStopped = false;
            navAgent.speed = walkSpeed * 0.5f;

            Vector3 awayDir = (transform.position - playerHead.position).normalized;
            awayDir.y = 0;
            Vector3 awayPos = transform.position + awayDir * 5f;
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
        if (navAgent == null || !navAgent.isOnNavMesh)
        {
            Debug.LogWarning("[HomelessNPC] Wander: No navAgent or not on NavMesh");
            if (stateTimer > 5f && !IsSpeaking)
            {
                SignalPhaseComplete();
                DespawnSelf();
            }
            return;
        }

        navAgent.isStopped = false;

        if (exitPoint != null)
        {
            navAgent.SetDestination(exitPoint.position);

            // Debug log periodically
            if (Mathf.FloorToInt(stateTimer) != Mathf.FloorToInt(stateTimer - Time.deltaTime))
            {
                Debug.Log($"[HomelessNPC] Wander: heading to exit, remaining={navAgent.remainingDistance:F1}m, pathPending={navAgent.pathPending}, hasPath={navAgent.hasPath}");
            }

            // Only check arrival after path is computed and we've been walking for at least 1 second
            bool reachedExit = !navAgent.pathPending && stateTimer > 1f && navAgent.remainingDistance < 1.5f;
            if (reachedExit)
            {
                // Stop the agent to prevent walking in place
                navAgent.isStopped = true;
                navAgent.velocity = Vector3.zero;

                // Stop any playing audio
                if (audioSource != null && audioSource.isPlaying)
                {
                    audioSource.Stop();
                }

                Debug.Log("[HomelessNPC] Reached exit point - despawning");
                SignalPhaseComplete();
                DespawnSelf();
            }
        }
        else
        {
            Debug.LogWarning("[HomelessNPC] Wander: No exit point found!");
            // Just walk away
            navAgent.SetDestination(transform.position + transform.forward * 10f);

            if (stateTimer > 10f && !IsSpeaking)
            {
                SignalPhaseComplete();
                DespawnSelf();
            }
        }
    }

    /// <summary>
    /// Properly despawns through NPCManager so distance rings are cleaned up.
    /// </summary>
    private void DespawnSelf()
    {
        if (NPCManager.Instance != null)
        {
            NPCManager.Instance.DespawnNPC(this);
        }
        else
        {
            // Fallback if NPCManager not available
            Deactivate();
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

    private void UpdateBackOff()
    {
        // Back off toward exit, facing player, then leave
        if (playerHead == null)
        {
            Debug.Log("[HomelessNPC] BackOff: playerHead is null, going to Wander");
            SetState(HomelessState.Wander);
            return;
        }

        float distToPlayer = Vector3.Distance(transform.position, playerHead.position);

        // Debug log every second
        if (Mathf.FloorToInt(stateTimer) != Mathf.FloorToInt(stateTimer - Time.deltaTime))
        {
            Debug.Log($"[HomelessNPC] BackOff: dist={distToPlayer:F1}m, timer={stateTimer:F1}s, navAgent={(navAgent != null ? (navAgent.isOnNavMesh ? "OK" : "NOT_ON_NAVMESH") : "NULL")}");
        }

        // Face the player while backing off
        Vector3 lookDir = playerHead.position - transform.position;
        lookDir.y = 0;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
        }

        // Brief "startled" pause for 0.5s - NPC stands frozen before moving
        // This makes the reaction visible to the player
        if (stateTimer < 0.5f)
        {
            if (navAgent != null)
            {
                navAgent.isStopped = true;
            }
            return; // Stay frozen for 0.5s
        }

        // If already at safe distance OR been trying for too long, just exit
        if (distToPlayer >= 2f || stateTimer > 3f)
        {
            if (navAgent != null)
            {
                navAgent.isStopped = false; // Make sure we can move to exit
            }
            Debug.Log($"[HomelessNPC] BackOff complete: dist={distToPlayer:F1}m, timer={stateTimer:F1}s - heading to exit");
            SetState(HomelessState.Wander);
            return;
        }

        // Move TOWARD EXIT, but sidestep if player is blocking the path
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            navAgent.speed = walkSpeed * 1.5f; // Back off faster than normal walk

            Vector3 targetPos;
            if (exitPoint != null)
            {
                Vector3 toExit = (exitPoint.position - transform.position).normalized;
                toExit.y = 0;
                Vector3 toPlayer = (playerHead.position - transform.position).normalized;
                toPlayer.y = 0;

                // Check if player is blocking the path to exit (dot product > 0.5 means similar direction)
                float dotProduct = Vector3.Dot(toExit, toPlayer);
                bool playerBlockingPath = dotProduct > 0.3f && distToPlayer < 2.5f;

                if (playerBlockingPath)
                {
                    // Player is between us and exit - sidestep first
                    // Move perpendicular to exit direction (pick the side away from player)
                    Vector3 perpendicular = Vector3.Cross(toExit, Vector3.up).normalized;

                    // Choose the side that's further from player
                    Vector3 sideA = transform.position + perpendicular * 2f;
                    Vector3 sideB = transform.position - perpendicular * 2f;
                    sideA.y = transform.position.y;
                    sideB.y = transform.position.y;

                    float distA = Vector3.Distance(sideA, playerHead.position);
                    float distB = Vector3.Distance(sideB, playerHead.position);

                    // Try preferred side first (further from player), validate it's on NavMesh with path to exit
                    Vector3 preferredSide = distA > distB ? sideA : sideB;
                    Vector3 alternateSide = distA > distB ? sideB : sideA;

                    bool preferredValid = NavMesh.SamplePosition(preferredSide, out NavMeshHit prefHit, 2f, NavMesh.AllAreas);
                    bool alternateValid = NavMesh.SamplePosition(alternateSide, out NavMeshHit altHit, 2f, NavMesh.AllAreas);

                    // Check if preferred side has a valid path to exit (not a dead end)
                    if (preferredValid && exitPoint != null)
                    {
                        NavMeshPath path = new NavMeshPath();
                        if (!navAgent.CalculatePath(exitPoint.position, path) || path.status != NavMeshPathStatus.PathComplete)
                        {
                            preferredValid = false; // Would lead to dead end
                        }
                    }

                    if (preferredValid)
                    {
                        targetPos = prefHit.position;
                        Debug.Log($"[HomelessNPC] BackOff: Player blocking, sidestepping to preferred side");
                    }
                    else if (alternateValid)
                    {
                        targetPos = altHit.position;
                        Debug.Log($"[HomelessNPC] BackOff: Player blocking, sidestepping to alternate side");
                    }
                    else
                    {
                        // Both sides blocked - just move toward exit and let NavMesh handle it
                        targetPos = transform.position + toExit * 2f;
                        targetPos.y = transform.position.y;
                        Debug.Log($"[HomelessNPC] BackOff: Both sidesteps blocked, moving toward exit");
                    }
                }
                else
                {
                    // Path is clear - move toward exit
                    targetPos = transform.position + toExit * 2f;
                    targetPos.y = transform.position.y;
                }
            }
            else
            {
                // Fallback: move away from player
                Vector3 awayFromPlayer = (transform.position - playerHead.position).normalized;
                awayFromPlayer.y = 0;
                targetPos = playerHead.position + awayFromPlayer * 2.5f;
            }

            if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                navAgent.SetDestination(hit.position);
            }
            else
            {
                // Can't find NavMesh position, just go to exit
                Debug.Log("[HomelessNPC] BackOff: Can't find NavMesh position, going to Wander");
                SetState(HomelessState.Wander);
            }
        }
        else
        {
            // No navAgent or not on NavMesh, just go to exit
            Debug.Log("[HomelessNPC] BackOff: No navAgent or not on NavMesh, going to Wander");
            SetState(HomelessState.Wander);
        }
    }

    private void OnVoicePhraseRecognized(VoicePhraseRecognizedEvent e)
    {
        if (string.IsNullOrEmpty(e.Phrase))
            return;

        Debug.Log($"[HomelessNPC] Voice phrase received: \"{e.Phrase}\", state: {homelessState}, isActive: {isActive}");

        // Only respond during active states (not BackOff, Wander, SelfResolve)
        if (homelessState == HomelessState.BackOff ||
            homelessState == HomelessState.Wander ||
            homelessState == HomelessState.SelfResolve)
        {
            Debug.Log($"[HomelessNPC] Ignoring voice - already exiting (state: {homelessState})");
            return;
        }

        string lower = e.Phrase.ToLower();

        // Check for "no money" type phrases - be specific to avoid false positives
        bool isNoMoneyPhrase = lower.Contains("money") ||
                               lower.Contains("change") ||
                               lower.Contains("cash") ||
                               lower.Contains("don't have") ||
                               lower.Contains("dont have") ||
                               lower.Contains("can't help") ||
                               lower.Contains("cant help") ||
                               lower.Contains("leave me") ||
                               lower.Contains("go away") ||
                               lower.Contains("get away") ||
                               (lower.Contains("sorry") && (lower.Contains("can't") || lower.Contains("cant") || lower.Contains("no")));

        if (isNoMoneyPhrase)
        {
            Debug.Log($"[HomelessNPC] Detected 'no money' phrase from voice: \"{e.Phrase}\" - stopping audio and transitioning to BackOff");

            // Immediately stop any playing audio
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
                Debug.Log("[HomelessNPC] Stopped audio immediately");
            }

            playerSaidNoMoney = true;

            // Transition to BackOff immediately from any active state
            if (homelessState != HomelessState.BackOff &&
                homelessState != HomelessState.Wander &&
                homelessState != HomelessState.SelfResolve)
            {
                Debug.Log($"[HomelessNPC] Transitioning to BackOff from {homelessState}");
                SetState(HomelessState.BackOff);
            }
        }
    }

    private void OnVerbalCommand(VerbalCommandIssuedEvent e)
    {
        if (homelessState != HomelessState.Harassment &&
            homelessState != HomelessState.Escalate &&
            homelessState != HomelessState.FaceSavingExit)
            return;

        lastPlayerVerbalPhase = e.Phase;

        // Check for "I don't have any money" (crisis_nomoney) - triggers immediate exit
        if (e.PhraseId != null && (e.PhraseId.Contains("nomoney") || e.PhraseId.ToLower().Contains("money")))
        {
            Debug.Log($"[HomelessNPC] Detected 'no money' phrase: {e.PhraseId} - heading to exit");
            playerSaidNoMoney = true;
            return;
        }

        playerIntervened = true;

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
