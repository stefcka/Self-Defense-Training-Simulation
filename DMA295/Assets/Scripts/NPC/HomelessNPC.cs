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
        BackOff,        // Player said "no money" - back off to 2m then exit
        Wander,
        SelfResolve
    }

    [Header("Homeless Settings")]
    [SerializeField] private float walkSpeed = 1.8f; // Fast, erratic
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

        // Load muttering audio
        if (hallucinationMuttering == null || hallucinationMuttering.Length == 0)
        {
            hallucinationMuttering = NPCAudioLoader.Instance.GetHomelessMuttering();
            Debug.Log($"[HomelessNPC] Loaded {hallucinationMuttering?.Length ?? 0} muttering clips.");
        }

        // Load harassment lines (using approach lines)
        if (harassmentLines == null || harassmentLines.Length == 0)
        {
            harassmentLines = NPCAudioLoader.Instance.GetHomelessApproach();
            Debug.Log($"[HomelessNPC] Loaded {harassmentLines?.Length ?? 0} harassment/approach clips.");
        }

        // Load escalated lines
        if (escalatedLines == null || escalatedLines.Length == 0)
        {
            escalatedLines = NPCAudioLoader.Instance.GetHomelessEscalation();
            Debug.Log($"[HomelessNPC] Loaded {escalatedLines?.Length ?? 0} escalated clips.");
        }

        // Summary of audio setup
        Debug.Log($"[HomelessNPC] Audio setup complete - AudioSource: {(audioSource != null ? $"OK (vol={audioSource.volume})" : "MISSING!")}, " +
                  $"Muttering: {hallucinationMuttering?.Length ?? 0}, Approach: {harassmentLines?.Length ?? 0}, Escalation: {escalatedLines?.Length ?? 0}");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
    }

    public override void Activate()
    {
        base.Activate();

        // Ensure NavMeshAgent is ready
        if (navAgent != null)
        {
            navAgent.enabled = true;
            navAgent.isStopped = false;

            if (!navAgent.isOnNavMesh)
            {
                Debug.LogWarning($"[HomelessNPC] NavMeshAgent not on NavMesh at position {transform.position}. Attempting to warp...");
                // Try to place on nearest NavMesh point
                UnityEngine.AI.NavMeshHit hit;
                if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    navAgent.Warp(hit.position);
                    Debug.Log($"[HomelessNPC] Warped to NavMesh at {hit.position}");
                }
            }
        }

        Debug.Log($"[HomelessNPC] Activated at {transform.position}. NavAgent: {navAgent != null}, OnNavMesh: {navAgent?.isOnNavMesh}, OldLady: {oldLady != null}, isStopped: {navAgent?.isStopped}");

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

        ChangeState(newState.ToString());
    }

    private bool _loggedEnterState = false;
    private void UpdateEnter()
    {
        // Try to find old lady if not yet found
        if (oldLady == null)
        {
            oldLady = FindAnyObjectByType<OldLadyNPC>();
            if (oldLady != null)
            {
                Debug.Log("[HomelessNPC] Found OldLady during UpdateEnter");
            }
        }

        // Walk erratically, muttering to hallucination
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            navAgent.speed = walkSpeed;

            // Head toward bus stop area (in front of old lady, not behind hedge)
            if (oldLady != null)
            {
                // Approach from in front of old lady (along sidewalk, Z direction)
                // Use forward direction from old lady to stay on sidewalk
                Vector3 targetPos = oldLady.transform.position + oldLady.transform.forward * 2f;

                // Keep target on ground level (Y = old lady Y to stay on sidewalk)
                targetPos.y = oldLady.transform.position.y;

                navAgent.SetDestination(targetPos);

                if (!_loggedEnterState)
                {
                    Debug.Log($"[HomelessNPC] Enter state - moving to {targetPos} (in front of old lady), speed: {walkSpeed}");
                    _loggedEnterState = true;
                }
            }
            else if (!_loggedEnterState)
            {
                Debug.LogWarning("[HomelessNPC] Enter state - OldLady is NULL, cannot navigate toward her");
                _loggedEnterState = true;
            }
        }
        else if (navAgent != null && !navAgent.isOnNavMesh && !_loggedEnterState)
        {
            Debug.LogWarning($"[HomelessNPC] NavMeshAgent not on NavMesh! Position: {transform.position}");
            _loggedEnterState = true;
        }

        // Play muttering audio
        if (!IsSpeaking && hallucinationMuttering != null && hallucinationMuttering.Length > 0)
        {
            Speak(hallucinationMuttering[Random.Range(0, hallucinationMuttering.Length)]);
        }

        // Transition when close to old lady
        if (oldLady != null)
        {
            float dist = Vector3.Distance(transform.position, oldLady.transform.position);
            if (dist < 4f)
            {
                Debug.Log($"[HomelessNPC] Close to OldLady (dist: {dist:F1}m), transitioning to NoticeOldLady");
                SetState(HomelessState.NoticeOldLady);
            }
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

        // Initialize approach line index on first entry
        if (!hasStartedApproachLines && harassmentLines.Length > 0)
        {
            currentApproachLineIndex = harassmentLines.Length - 1; // Start with last line (index 2 = line 3)
            hasStartedApproachLines = true;
            Debug.Log($"[HomelessNPC] Starting approach lines from index {currentApproachLineIndex} (line {currentApproachLineIndex + 1})");
        }

        // Move toward old lady occasionally
        if (navAgent != null && oldLady != null)
        {
            navAgent.isStopped = false;
            float targetDist = 2f + Mathf.Sin(Time.time) * 0.5f; // Varies distance
            Vector3 targetPos = oldLady.transform.position +
                (transform.position - oldLady.transform.position).normalized * targetDist;
            navAgent.SetDestination(targetPos);
        }

        // Play harassment lines sequentially (3 -> 2 -> 1)
        if (!IsSpeaking && harassmentLines.Length > 0 && stateTimer > 3f && currentApproachLineIndex >= 0)
        {
            Debug.Log($"[HomelessNPC] Playing approach line {currentApproachLineIndex + 1} (index {currentApproachLineIndex})");
            Speak(harassmentLines[currentApproachLineIndex]);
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
        if (harassmentTimer > harassmentDuration || (currentApproachLineIndex < 0 && !IsSpeaking))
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
            bool reachedExit = !navAgent.pathPending && navAgent.hasPath && stateTimer > 1f && navAgent.remainingDistance < 1f;
            if (reachedExit)
            {
                // Wait for audio to finish before exiting
                if (IsSpeaking)
                {
                    navAgent.isStopped = true;
                    return;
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
        // Back off to 2m from player, facing them, then exit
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

        // Move away from player to reach 2m distance
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = false;
            Vector3 awayFromPlayer = (transform.position - playerHead.position).normalized;
            awayFromPlayer.y = 0;
            Vector3 targetPos = playerHead.position + awayFromPlayer * 2.5f;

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
            Debug.Log($"[HomelessNPC] Detected 'no money' phrase from voice: \"{e.Phrase}\" - setting playerSaidNoMoney=true");
            playerSaidNoMoney = true;

            // If in Enter or NoticeOldLady state, transition directly to BackOff
            if (homelessState == HomelessState.Enter || homelessState == HomelessState.NoticeOldLady)
            {
                Debug.Log($"[HomelessNPC] Early 'no money' response - transitioning to BackOff from {homelessState}");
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
