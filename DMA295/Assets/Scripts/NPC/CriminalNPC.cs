using UnityEngine;
using UnityEngine.AI;
using System.Collections;

/// <summary>
/// Criminal NPC - Phase 2 and Phase 3 antagonist.
///
/// Phase 2 Behavior Flow (Predatory Violence):
/// 1. Approach player while playing Boundary Test Probes
/// 2. When reaching green ring range, show fence position boxes
/// 3. If player assumes fence AND says boundary phrase → backs off, plays Face-Saving Exit, leaves
/// 4. If player doesn't comply → escalates with Threat Lines, then Face-Saving Exit and leaves
///
/// Phase 3 Behavior Flow (Physical Defense):
/// 1. Returns aggressively, running at player
/// 2. Gets in player's face, threatening
/// 3. Player must push (detected via PushGestureDetector)
/// 4. Staggers backward from push
/// 5. Flees to exit point
/// </summary>
public class CriminalNPC : NPCBase
{
    public enum CriminalState
    {
        Idle,
        Approaching,        // Walking toward player, playing boundary probes
        WaitingForResponse, // At green range, waiting for player to set boundary
        Escalating,         // Player didn't respond, playing threat lines
        BackingOff,         // Player set boundary, backing off to 3m
        Exiting,            // Playing face-saving exit and leaving
        Complete,
        // Phase 3 states
        Phase3_Approaching, // Aggressive return, running at player
        Phase3_Threatening, // In player's face, threatening
        Phase3_Staggering,  // Pushed by player, staggering backward
        Phase3_Fleeing      // Running to exit after being pushed
    }

    [Header("Criminal Settings")]
    [SerializeField] private float approachSpeed = 1.2f;
    [SerializeField] private float backOffSpeed = 1.0f;
    [SerializeField] private float exitSpeed = 1.5f;
    [SerializeField] private float confrontationDistance = 1f; // Distance to stop and confront player
    [SerializeField] private float showBoxesDistance = 3f;     // Distance at which to show fence boxes
    [SerializeField] private float backOffDistance = 3f;       // Distance to back off to when player sets boundary

    [Header("References")]
    [SerializeField] private Transform exitPoint;
    [SerializeField] private NavMeshAgent navAgent;

    [Header("State")]
    [SerializeField] private CriminalState criminalState = CriminalState.Idle;

    [Header("Timing")]
    [SerializeField] private float waitForResponseTimeout = 3f; // How long to wait for player response
    [SerializeField] private float timeBetweenLines = 1f; // Pause between voice lines (1 second)

    [Header("Phase 3 Settings")]
    [SerializeField] private float phase3ApproachSpeed = 1.5f;  // Running at player (slower to allow player to hit)
    [SerializeField] private float staggerDuration = 1.5f;      // How long to stagger after being pushed
    [SerializeField] private float staggerSpeed = 0.5f;         // Slow stumble speed during stagger
    [SerializeField] private float fleeSpeed = 1.2f;            // Speed when fleeing to exit (reduced for realism)
    [SerializeField] private float minStrikeForce = 1.5f;       // Minimum force required for palm strike to register

    // Audio clips loaded at runtime
    private AudioClip[] boundaryProbes;
    private AudioClip[] discountingNo;      // C_Male_Discounting No
    private AudioClip[] escalationThreats;  // C_Male_EscalationThreat Lines
    private AudioClip[] faceSavingExits;    // C_Male_Face-Saving Exit

    // State tracking
    private int currentProbeIndex = 0;
    private int interviewLineIndex = 0;  // Tracks which line in the interview sequence (0=Discounting, 1=Threat)
    private int currentThreatIndex = 0;
    private int currentExitIndex = 0;
    private bool exitLinePlayed = false; // Track if we've played the single exit line
    private float stateTimer = 0f;
    private float lastLineTime = 0f;
    private bool playerSetBoundary = false;
    private bool playerSaidPhrase = false;
    private bool fenceBoxesShown = false;
    private Vector3 backOffPosition;

    // Phase 3 tracking
    private bool isPhase3Active = false;
    private bool wasPushed = false;
    private Vector3 staggerDirection;

    // Exit backup tracking
    private bool hasBackedUpOnExit = false;
    private Vector3 exitBackupTarget;

    // Boundary phrases the player can say
    private readonly string[] boundaryPhrases = {
        "give me space",
        "stay back",
        "stop right there",
        "back off",
        "stop",
        "back up"
    };

    protected override void Awake()
    {
        npcType = NPCType.Criminal; // Set type BEFORE base.Awake() so ID is generated correctly
        base.Awake();

        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        // Add NavMeshAgent if prefab doesn't have one
        if (navAgent == null)
        {
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            Debug.Log("[CriminalNPC] Added NavMeshAgent component at runtime");
        }

        // Configure NavMeshAgent
        navAgent.speed = approachSpeed;
        navAgent.angularSpeed = 120f;
        navAgent.acceleration = 8f;
        navAgent.stoppingDistance = 0.5f;
        navAgent.autoBraking = true;
        // Disable local obstacle avoidance - trust the carved NavMesh path.
        // PlayerNavMeshObstacle carves a hole in NavMesh, so pathfinding already routes around.
        // With HighQualityObstacleAvoidance, agents get stuck when near the carved hole.
        navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        navAgent.avoidancePriority = 50;
        navAgent.radius = 0.3f;

        // Find exit point early
        FindExitPoint();
    }

    private void FindExitPoint()
    {
        if (exitPoint != null) return;

        // Try NPCManager first
        if (NPCManager.Instance != null)
        {
            exitPoint = NPCManager.Instance.GetExitPointForType(NPCType.Criminal);
            if (exitPoint != null)
            {
                Debug.Log("[CriminalNPC] Found exit point from NPCManager");
                return;
            }
        }

        // Fall back to scene search
        var exitObj = GameObject.Find("CriminalExit");
        if (exitObj != null)
        {
            exitPoint = exitObj.transform;
            Debug.Log("[CriminalNPC] Found exit point via scene search");
        }
        else
        {
            Debug.LogWarning("[CriminalNPC] No exit point found! Will walk away from player.");
        }
    }

    protected override void Start()
    {
        base.Start();

        // Find exit point
        if (exitPoint == null)
        {
            var exitObj = GameObject.Find("CriminalExit");
            if (exitObj != null)
                exitPoint = exitObj.transform;
        }

        // Load audio clips
        LoadAudio();

        // Subscribe to voice events
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);

        // Subscribe to Phase 3 events
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<PushDetectedEvent>(OnPushDetected);

        // Ensure PushGestureDetector exists for Phase 3
        if (PushGestureDetector.Instance == null)
        {
            var detectorObj = new GameObject("PushGestureDetector");
            detectorObj.AddComponent<PushGestureDetector>();
            Debug.Log("[CriminalNPC] Created PushGestureDetector at runtime");
        }
    }

    private void LoadAudio()
    {
        if (NPCAudioLoader.Instance == null)
        {
            Debug.LogWarning("[CriminalNPC] NPCAudioLoader not found");
            return;
        }

        boundaryProbes = NPCAudioLoader.Instance.GetCriminalBoundaryTest();
        discountingNo = NPCAudioLoader.Instance.GetCriminalDiscountingNo();
        escalationThreats = NPCAudioLoader.Instance.GetCriminalThreat();
        faceSavingExits = NPCAudioLoader.Instance.GetCriminalFaceSaving();

        // Load punch success audio
        punchSuccessAudio = Resources.Load<AudioClip>("Audio/StandGuard");
        if (punchSuccessAudio == null)
        {
            Debug.LogWarning("[CriminalNPC] Could not load punch success audio from Resources/Audio/StandGuard");
        }

        Debug.Log($"[CriminalNPC] Loaded audio - Probes: {boundaryProbes?.Length ?? 0}, " +
                  $"Discounting: {discountingNo?.Length ?? 0}, Threats: {escalationThreats?.Length ?? 0}, " +
                  $"Exits: {faceSavingExits?.Length ?? 0}, PunchSuccess: {(punchSuccessAudio != null ? "Yes" : "No")}");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<PushDetectedEvent>(OnPushDetected);
    }

    public override void Activate()
    {
        base.Activate();

        // Ensure rings are visible
        if (DistanceRingRenderer.Instance != null)
        {
            DistanceRingRenderer.Instance.Activate();
        }

        // Check current scenario state to determine if this is Phase 2 or Phase 3
        ScenarioState currentState = ScenarioStateMachine.Instance != null
            ? ScenarioStateMachine.Instance.CurrentState
            : ScenarioState.None;

        if (currentState == ScenarioState.Phase3_PhysicalDefense)
        {
            // Phase 3 - aggressive return
            isPhase3Active = true;
            wasPushed = false;
            SetState(CriminalState.Phase3_Approaching);
            Debug.Log("[CriminalNPC] Activated for Phase 3 - aggressive approach");

            // Show fence position guide immediately for Phase 3 (no distance check)
            // Player needs maximum preparation time since criminal is running at them
            ShowFenceGuideImmediately();
        }
        else
        {
            // Phase 2 - standard boundary test approach
            SetState(CriminalState.Approaching);
            Debug.Log("[CriminalNPC] Activated for Phase 2 - beginning approach");

            // Show fence position guide immediately for Phase 2
            // User should always see guide when criminal is present in green ring range
            ShowFenceGuideIfInRange();
        }
    }

    /// <summary>
    /// Shows fence position guide if player is within green ring range of criminal.
    /// Called on activation and continuously during approach.
    /// </summary>
    private void ShowFenceGuideIfInRange()
    {
        if (fenceBoxesShown) return; // Already showing

        // Ensure we have player head reference
        if (playerHead == null)
        {
            if (HandTrackingState.Instance?.HeadTransform != null)
                playerHead = HandTrackingState.Instance.HeadTransform;
            else if (Camera.main != null)
                playerHead = Camera.main.transform;
            else
            {
                var cameraRig = FindAnyObjectByType<OVRCameraRig>();
                if (cameraRig != null)
                    playerHead = cameraRig.centerEyeAnchor;
            }

            if (playerHead == null)
            {
                Debug.Log("[TRACE1][CriminalNPC] ShowFenceGuideIfInRange: playerHead still null, will retry");
                return;
            }
        }

        float distance = GetDistanceToPlayer();
        float greenZoneMax = DistanceRingRenderer.Instance != null
            ? DistanceRingRenderer.Instance.GreenZoneMax
            : showBoxesDistance;

        if (distance <= greenZoneMax)
        {
            // Ensure FencePositionGuide exists
            if (FencePositionGuide.Instance == null)
            {
                var guideObj = new GameObject("FencePositionGuide");
                guideObj.AddComponent<FencePositionGuide>();
                Debug.Log("[TRACE1][CriminalNPC] Created FencePositionGuide at runtime");
            }

            if (FencePositionGuide.Instance != null)
            {
                FencePositionGuide.Instance.SetGuideVisible(true);
                fenceBoxesShown = true;
                Debug.Log($"[TRACE1][CriminalNPC] ShowFenceGuideIfInRange: Showing fence boxes at distance {distance:F1}m (greenZoneMax={greenZoneMax:F1}m)");
            }
            else
            {
                Debug.LogWarning("[TRACE1][CriminalNPC] ShowFenceGuideIfInRange: FencePositionGuide.Instance still NULL after creation attempt!");
            }
        }
    }

    /// <summary>
    /// Shows fence position guide immediately without distance check.
    /// Used for Phase 3 where player needs maximum preparation time.
    /// </summary>
    private void ShowFenceGuideImmediately()
    {
        if (fenceBoxesShown) return;

        // Ensure FencePositionGuide exists
        if (FencePositionGuide.Instance == null)
        {
            var guideObj = new GameObject("FencePositionGuide");
            guideObj.AddComponent<FencePositionGuide>();
            Debug.Log("[TRACE1][CriminalNPC] Created FencePositionGuide at runtime");
        }

        if (FencePositionGuide.Instance != null)
        {
            FencePositionGuide.Instance.SetGuideVisible(true);
            fenceBoxesShown = true;
            Debug.Log("[TRACE1][CriminalNPC] ShowFenceGuideImmediately: Showing fence boxes for Phase 3");
        }
        else
        {
            Debug.LogWarning("[TRACE1][CriminalNPC] ShowFenceGuideImmediately: FencePositionGuide.Instance is NULL!");
        }
    }

    protected override void UpdateBehavior()
    {
        stateTimer += Time.deltaTime;

        switch (criminalState)
        {
            case CriminalState.Approaching:
                UpdateApproaching();
                break;
            case CriminalState.WaitingForResponse:
                UpdateWaitingForResponse();
                break;
            case CriminalState.Escalating:
                UpdateEscalating();
                break;
            case CriminalState.BackingOff:
                UpdateBackingOff();
                break;
            case CriminalState.Exiting:
                UpdateExiting();
                break;
            case CriminalState.Phase3_Approaching:
                UpdatePhase3Approaching();
                break;
            case CriminalState.Phase3_Threatening:
                UpdatePhase3Threatening();
                break;
            case CriminalState.Phase3_Staggering:
                UpdatePhase3Staggering();
                break;
            case CriminalState.Phase3_Fleeing:
                UpdatePhase3Fleeing();
                break;
        }

        // Update animator
        if (animator != null)
        {
            float speed = 0f;

            // Set animation speed based on state
            if (criminalState == CriminalState.Phase3_Approaching)
            {
                speed = phase3ApproachSpeed; // Running animation
            }
            else if (criminalState == CriminalState.Phase3_Threatening)
            {
                // Use a small speed for menacing shuffle/idle animation
                // NavAgent velocity is zero because we lock position, so we set explicitly
                speed = 0.5f;
            }
            else if (criminalState == CriminalState.Phase3_Staggering ||
                     criminalState == CriminalState.Phase3_Fleeing)
            {
                speed = navAgent != null ? navAgent.velocity.magnitude : backOffSpeed;
            }
            else if (navAgent != null)
            {
                speed = navAgent.velocity.magnitude;
            }

            SetAnimatorFloat("Speed", speed);
        }
    }

    private void SetState(CriminalState newState)
    {
        Debug.Log($"[CriminalNPC] State: {criminalState} -> {newState}");
        criminalState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());

        // Immediately stop audio when entering BackingOff
        if (newState == CriminalState.BackingOff)
        {
            StopSpeaking();
            Debug.Log("[CriminalNPC] SetState: Stopped audio for BackingOff");
        }
    }

    #region State Updates

    private void UpdateApproaching()
    {
        if (navAgent == null || playerHead == null)
        {
            // Log why we can't move (only occasionally to avoid spam)
            if (Time.frameCount % 120 == 0)
            {
                Debug.LogWarning($"[CriminalNPC] Cannot approach - navAgent={navAgent != null}, playerHead={playerHead != null}");

                // Try to find player head if missing
                if (playerHead == null)
                {
                    if (HandTrackingState.Instance?.HeadTransform != null)
                        playerHead = HandTrackingState.Instance.HeadTransform;
                    else if (Camera.main != null)
                        playerHead = Camera.main.transform;
                    else
                    {
                        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
                        if (cameraRig != null)
                            playerHead = cameraRig.centerEyeAnchor;
                    }

                    if (playerHead != null)
                        Debug.Log($"[CriminalNPC] Found playerHead: {playerHead.name}");
                }
            }
            return;
        }

        navAgent.speed = approachSpeed;
        navAgent.isStopped = false;

        // Walk toward player
        Vector3 targetPos = playerHead.position;
        targetPos.y = transform.position.y;
        navAgent.SetDestination(targetPos);

        // Look at player while approaching
        LookAtPlayer();

        // Play boundary probes while walking
        if (!IsSpeaking && Time.time - lastLineTime > timeBetweenLines)
        {
            PlayNextBoundaryProbe();
        }

        // Check distance to player
        float distance = GetDistanceToPlayer();

        // Continuously check if we should show fence boxes (player in green ring range)
        // This ensures guide shows immediately if criminal spawns within range
        ShowFenceGuideIfInRange();

        // Check if player sets boundary while approaching
        if (fenceBoxesShown)
        {
            bool inFencePosition = FencePositionGuide.Instance != null &&
                                   FencePositionGuide.Instance.BothHandsInBoxes;

            if (inFencePosition && playerSaidPhrase)
            {
                Debug.Log("[CriminalNPC] Player set boundary during approach - backing off");
                playerSetBoundary = true;
                CalculateBackOffPosition();
                SetState(CriminalState.BackingOff);
                return;
            }
        }

        // When we reach confrontation distance (1m), stop and wait for response
        if (distance <= confrontationDistance)
        {
            navAgent.isStopped = true;
            Debug.Log("[CriminalNPC] Reached confrontation distance - waiting for player response");
            SetState(CriminalState.WaitingForResponse);
        }
    }

    private void UpdateWaitingForResponse()
    {
        if (navAgent != null)
            navAgent.isStopped = true;

        LookAtPlayer();

        // Check if player has set boundary (fence position + verbal command)
        bool inFencePosition = FencePositionGuide.Instance != null &&
                               FencePositionGuide.Instance.BothHandsInBoxes;

        if (inFencePosition && playerSaidPhrase)
        {
            // Player successfully set boundary!
            Debug.Log("[CriminalNPC] Player set boundary - backing off");
            playerSetBoundary = true;

            // Calculate back off position (3m away from player)
            CalculateBackOffPosition();
            SetState(CriminalState.BackingOff);
            return;
        }

        // Timeout - player didn't respond, escalate
        if (stateTimer > waitForResponseTimeout)
        {
            Debug.Log("[CriminalNPC] No response from player - escalating");
            SetState(CriminalState.Escalating);
        }
    }

    private void UpdateEscalating()
    {
        if (navAgent != null)
            navAgent.isStopped = true;

        LookAtPlayer();

        // Check if player sets boundary during escalation
        bool inFencePosition = FencePositionGuide.Instance != null &&
                               FencePositionGuide.Instance.BothHandsInBoxes;

        if (inFencePosition && playerSaidPhrase)
        {
            Debug.Log("[CriminalNPC] Player set boundary during escalation - backing off");
            playerSetBoundary = true;
            CalculateBackOffPosition();
            SetState(CriminalState.BackingOff);
            return;
        }

        // Play interview sequence: Discounting No_1, then EscalationThreat_2
        if (!IsSpeaking && Time.time - lastLineTime > timeBetweenLines)
        {
            if (interviewLineIndex == 0)
            {
                // First line: C_Male_Discounting No_1 (index 0)
                if (discountingNo != null && discountingNo.Length > 0)
                {
                    Speak(discountingNo[0]);
                    Debug.Log("[CriminalNPC] Playing Discounting No_1");
                    lastLineTime = Time.time;
                    interviewLineIndex++;
                }
                else
                {
                    Debug.LogWarning("[CriminalNPC] No discounting clips available");
                    interviewLineIndex++;
                }
            }
            else if (interviewLineIndex == 1)
            {
                // Second line: C_Male_EscalationThreat Lines_2 (index 1)
                if (escalationThreats != null && escalationThreats.Length > 1)
                {
                    Speak(escalationThreats[1]);
                    Debug.Log("[CriminalNPC] Playing EscalationThreat Lines_2");
                    lastLineTime = Time.time;
                    interviewLineIndex++;
                }
                else
                {
                    Debug.LogWarning("[CriminalNPC] Not enough threat clips available");
                    interviewLineIndex++;
                }
            }
            else
            {
                // Finished interview sequence, player didn't comply - exit
                Debug.Log("[CriminalNPC] Finished interview sequence - exiting");
                SetState(CriminalState.Exiting);
            }
        }
    }

    private void UpdateBackingOff()
    {
        if (navAgent == null) return;

        // On state entry: stop audio immediately
        if (stateTimer < 0.1f)
        {
            StopSpeaking();
            Debug.Log("[CriminalNPC] BackingOff: Stopped audio immediately");
        }

        navAgent.speed = backOffSpeed;
        navAgent.isStopped = false;
        navAgent.SetDestination(backOffPosition);

        // Face player while backing off
        LookAtPlayer();

        // Keep fence boxes visible while player is in green ring
        ShowFenceGuideIfInRange();

        // Check if reached back off position
        if (!navAgent.pathPending && navAgent.remainingDistance < 0.5f)
        {
            Debug.Log("[CriminalNPC] Reached back off position - starting exit");
            SetState(CriminalState.Exiting);
        }
    }

    private void UpdateExiting()
    {
        if (navAgent == null) return;

        // On state entry: stop audio immediately and set up backup
        if (stateTimer < 0.1f)
        {
            hasBackedUpOnExit = false;

            // Calculate backup target 1.5m away from player
            if (playerHead != null)
            {
                Vector3 awayFromPlayer = (transform.position - playerHead.position).normalized;
                awayFromPlayer.y = 0; // Keep on same Y level
                exitBackupTarget = transform.position + awayFromPlayer * 1.5f;
                Debug.Log("[CriminalNPC] Exiting: Stopped audio, backing up 1.5m");
            }
            else
            {
                exitBackupTarget = transform.position - transform.forward * 1.5f;
            }
        }

        // Keep fence boxes visible while player is in green ring
        ShowFenceGuideIfInRange();

        navAgent.speed = backOffSpeed;
        navAgent.isStopped = false;

        // First back up 1.5 meters
        if (!hasBackedUpOnExit)
        {
            navAgent.SetDestination(exitBackupTarget);

            if (!navAgent.pathPending && navAgent.remainingDistance < 0.3f)
            {
                hasBackedUpOnExit = true;
                Debug.Log("[CriminalNPC] Backed up 1.5m, now proceeding to exit");
            }
            return;
        }

        // After backing up, play face-saving audio and proceed to exit
        navAgent.speed = exitSpeed;

        // Play face-saving exit line(s) while leaving
        if (!IsSpeaking && Time.time - lastLineTime > timeBetweenLines && !exitLinePlayed)
        {
            if (playerSetBoundary)
            {
                // Player successfully set boundary - play only Face-Saving Exit_1 once
                if (faceSavingExits != null && faceSavingExits.Length > 0)
                {
                    Speak(faceSavingExits[0]);
                    Debug.Log("[CriminalNPC] Playing Face-Saving Exit_1 (player set boundary)");
                    lastLineTime = Time.time;
                }
                exitLinePlayed = true;
            }
            else if (currentExitIndex < Mathf.Min(3, faceSavingExits?.Length ?? 0))
            {
                // Player didn't set boundary - play multiple exit lines
                PlayNextExitLine();
            }
        }

        bool reachedExit = false;

        if (exitPoint != null)
        {
            navAgent.SetDestination(exitPoint.position);
            reachedExit = !navAgent.pathPending && navAgent.remainingDistance < 1f;
        }
        else
        {
            // No exit point, just walk away from player
            Vector3 awayFromPlayer = transform.position + (transform.position - playerHead.position).normalized * 10f;
            navAgent.SetDestination(awayFromPlayer);
            reachedExit = stateTimer > 8f;
        }

        // Wait for audio to finish before completing
        if (reachedExit && !IsSpeaking)
        {
            SignalComplete();
        }
        else if (reachedExit && IsSpeaking)
        {
            // Stop moving while finishing audio
            navAgent.isStopped = true;
        }
    }

    #endregion

    #region Phase 3 State Updates

    private void UpdatePhase3Approaching()
    {
        if (navAgent == null || playerHead == null) return;

        navAgent.speed = phase3ApproachSpeed;
        navAgent.isStopped = false;

        // Run toward player aggressively
        Vector3 targetPos = playerHead.position;
        targetPos.y = transform.position.y;
        navAgent.SetDestination(targetPos);

        LookAtPlayer();

        // Play aggressive audio while approaching (same as Phase 2 threats)
        if (!IsSpeaking && Time.time - lastLineTime > timeBetweenLines)
        {
            PlayPhase3ThreatAudio();
        }

        // Check distance to player
        float distance = GetDistanceToPlayer();

        // Log hand tracking periodically during approach
        if (Time.frameCount % 90 == 0)
        {
            Debug.Log($"[TRACE1][CriminalNPC] Phase3_Approaching: dist to player={distance:F2}m, confrontation at {confrontationDistance}m");
            LogHandPositions();
        }

        // When we get close, stop and threaten
        if (distance <= confrontationDistance)
        {
            navAgent.isStopped = true;
            SetState(CriminalState.Phase3_Threatening);
            Debug.Log("[CriminalNPC] Phase3: Reached player - threatening");
        }
    }

    private void UpdatePhase3Threatening()
    {
        if (navAgent != null)
        {
            navAgent.isStopped = true;
            navAgent.velocity = Vector3.zero; // Stop all movement
            navAgent.updatePosition = false;  // Prevent NavMesh from moving us
        }

        // Smooth, slow rotation toward player (reduces jitter)
        if (playerHead != null)
        {
            Vector3 lookDir = playerHead.position - transform.position;
            lookDir.y = 0;
            if (lookDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 2f);
            }
        }

        // Continue playing threatening audio while in player's face
        if (!IsSpeaking && Time.time - lastLineTime > timeBetweenLines)
        {
            PlayPhase3ThreatAudio();
        }

        // Log waiting status and hand positions periodically
        if (Time.frameCount % 60 == 0)
        {
            Debug.Log($"[TRACE1][CriminalNPC] Phase3_Threatening: Waiting for palm strike... PushDetector exists: {PushGestureDetector.Instance != null}");
            LogHandPositions();
        }

        // Stay here until player palm strikes us
        // The PushDetectedEvent handler will transition us to Staggering
    }

    private int phase3ThreatIndex = 0;
    private bool phase3OpeningPlayed = false;

    private void PlayPhase3ThreatAudio()
    {
        if (escalationThreats == null || escalationThreats.Length < 2)
        {
            Debug.LogWarning("[CriminalNPC] Phase3: Not enough escalation threats loaded");
            return;
        }

        // First line: always play EscalationThreat Lines_2 (index 1)
        if (!phase3OpeningPlayed)
        {
            Speak(escalationThreats[1]);
            Debug.Log("[CriminalNPC] Phase3: Playing opening line - EscalationThreat Lines_2");
            phase3OpeningPlayed = true;
            lastLineTime = Time.time;
            return;
        }

        // After opening, cycle through other threat lines (skip index 1 since already played)
        int[] otherIndices = { 0, 2, 3 }; // Indices to cycle through after opening
        if (phase3ThreatIndex < otherIndices.Length)
        {
            int index = otherIndices[phase3ThreatIndex % otherIndices.Length];
            if (index < escalationThreats.Length)
            {
                Speak(escalationThreats[index]);
                Debug.Log($"[CriminalNPC] Phase3: Playing threat {index + 1}/{escalationThreats.Length}");
            }
        }
        phase3ThreatIndex++;
        lastLineTime = Time.time;
    }

    private void UpdatePhase3Staggering()
    {
        if (navAgent == null) return;

        // Re-enable NavMesh movement (was disabled in Threatening state)
        navAgent.updatePosition = true;
        navAgent.isStopped = false;
        navAgent.speed = staggerSpeed; // Slow stumble speed for realistic stagger

        // Move in stagger direction
        Vector3 staggerTarget = transform.position + staggerDirection * 2f;
        staggerTarget.y = transform.position.y;
        navAgent.SetDestination(staggerTarget);

        // After stagger duration, flee to exit
        if (stateTimer > staggerDuration)
        {
            SetState(CriminalState.Phase3_Fleeing);
            Debug.Log("[CriminalNPC] Phase3: Done staggering - fleeing to exit");
        }
    }

    private void UpdatePhase3Fleeing()
    {
        if (navAgent == null) return;

        navAgent.speed = fleeSpeed;
        navAgent.isStopped = false;

        bool reachedExit = false;

        if (exitPoint != null)
        {
            navAgent.SetDestination(exitPoint.position);
            reachedExit = !navAgent.pathPending && navAgent.remainingDistance < 1f;
        }
        else
        {
            // No exit point, just run away from player
            Vector3 awayFromPlayer = transform.position + (transform.position - playerHead.position).normalized * 15f;
            navAgent.SetDestination(awayFromPlayer);
            reachedExit = stateTimer > 6f;
        }

        if (reachedExit)
        {
            SignalPhase3Complete();
        }
    }

    #endregion

    #region Phase 3 Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // When Phase 3 Physical Defense starts, activate and approach aggressively
        if (e.NewState == ScenarioState.Phase3_PhysicalDefense)
        {
            Debug.Log("[CriminalNPC] Phase3: Scenario state changed to Phase3_PhysicalDefense - activating");
            isPhase3Active = true;
            wasPushed = false;

            // Activate if not already active
            if (!IsActive)
            {
                base.Activate();
            }

            // Start approaching aggressively
            SetState(CriminalState.Phase3_Approaching);
        }
    }

    [Header("Hit Detection")]
    [SerializeField] private float hitDetectionRadius = 0.8f; // How close hand must be to register a hit
    [SerializeField] private AudioClip hitReactionSound; // Optional: assign a grunt/hit sound in Inspector

    // Cached punch success audio (loaded from Resources)
    private AudioClip punchSuccessAudio;

    private void OnPushDetected(PushDetectedEvent e)
    {
        Debug.Log($"[TRACE1][CriminalNPC] OnPushDetected received! State={criminalState}, Force={e.Force:F2}, BothHands={e.BothHands}");

        // Check which phase we're in
        bool isPhase2State = criminalState == CriminalState.Approaching ||
                             criminalState == CriminalState.WaitingForResponse ||
                             criminalState == CriminalState.Escalating;
        bool isPhase3State = criminalState == CriminalState.Phase3_Approaching ||
                             criminalState == CriminalState.Phase3_Threatening;

        if (!isPhase2State && !isPhase3State)
        {
            Debug.Log($"[TRACE1][CriminalNPC] Ignoring push - not in active state (current: {criminalState})");
            return;
        }

        // Log hand positions at time of push detection
        Debug.Log($"[TRACE1][CriminalNPC] Push detected - checking if strike connects...");
        LogHandPositions();

        // Check if the strike actually hit the criminal
        if (!CheckStrikeHit(out Vector3 hitHandPos))
        {
            Debug.Log($"[TRACE1][CriminalNPC] Palm strike MISSED - hands not close enough to criminal (need <{hitDetectionRadius}m)");
            return;
        }

        // Check if strike force meets minimum threshold
        if (e.Force < minStrikeForce)
        {
            Debug.Log($"[TRACE1][CriminalNPC] Palm strike too WEAK! Force={e.Force:F2}, required={minStrikeForce:F2}");
            Debug.Log($"[TRACE1][CriminalNPC] TIP: Strike faster or use both hands for more force");
            return;
        }

        // Play hit reaction sound
        PlayHitReactionSound();

        // Play shove reaction animation
        SetAnimatorTrigger("ShoveReaction");

        // Calculate stagger direction (away from the hitting hand)
        staggerDirection = (transform.position - hitHandPos).normalized;
        staggerDirection.y = 0;
        if (staggerDirection.sqrMagnitude < 0.01f)
        {
            // Fallback to push direction if hand is at same position
            staggerDirection = e.Direction;
        }
        staggerDirection.Normalize();

        if (isPhase2State)
        {
            // Phase 2: Criminal reacts to hit by backing off and exiting
            Debug.Log($"[CriminalNPC] Phase2: Hit by player! Force={e.Force:F2} - backing off and exiting");

            wasPushed = true;

            // Stop any current audio
            StopSpeaking();

            // Calculate back off position
            CalculateBackOffPosition();

            // Transition to backing off, then will exit
            SetState(CriminalState.BackingOff);
        }
        else
        {
            // Phase 3: Full stagger and flee behavior
            Debug.Log($"[CriminalNPC] Phase3: Palm strike HIT! Force={e.Force:F2}, BothHands={e.BothHands}");

            wasPushed = true;

            // Transition to staggering
            SetState(CriminalState.Phase3_Staggering);

            // Signal that physical defense objective is complete
            if (ScenarioStateMachine.Instance != null)
            {
                ScenarioStateMachine.Instance.SignalStateComplete();
            }
        }
    }

    /// <summary>
    /// Checks if either hand is close enough to the criminal to register a hit.
    /// Returns true if hit detected, with the position of the hitting hand.
    /// </summary>
    private bool CheckStrikeHit(out Vector3 hitHandPos)
    {
        hitHandPos = Vector3.zero;

        if (HandTrackingState.Instance == null)
        {
            Debug.LogWarning("[CriminalNPC] CheckStrikeHit: HandTrackingState is null");
            return false;
        }

        // Get criminal's chest/head area position (where a palm strike would land)
        Vector3 targetPos = transform.position + Vector3.up * 1.5f; // Approximate chest/face height

        var leftHand = HandTrackingState.Instance.Left;
        var rightHand = HandTrackingState.Instance.Right;

        float leftDist = float.MaxValue;
        float rightDist = float.MaxValue;

        if (leftHand.IsTracked)
        {
            leftDist = Vector3.Distance(leftHand.WristPosition, targetPos);
        }
        if (rightHand.IsTracked)
        {
            rightDist = Vector3.Distance(rightHand.WristPosition, targetPos);
        }

        Debug.Log($"[TRACE1][CriminalNPC] CheckStrikeHit: L dist={leftDist:F2}m, R dist={rightDist:F2}m, threshold={hitDetectionRadius}m");

        // Check if either hand is close enough
        if (leftDist <= hitDetectionRadius && leftDist <= rightDist)
        {
            hitHandPos = leftHand.WristPosition;
            return true;
        }
        else if (rightDist <= hitDetectionRadius)
        {
            hitHandPos = rightHand.WristPosition;
            return true;
        }

        return false;
    }

    private void SignalPhase3Complete()
    {
        SetState(CriminalState.Complete);
        isPhase3Active = false;

        Debug.Log("[CriminalNPC] Phase3: Criminal fled - phase complete");

        // Signal scenario state machine to advance from Phase3_Escape to PostIncident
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

    #endregion

    #region Audio Playback

    private void PlayHitReactionSound()
    {
        // Play punch success audio for player feedback
        if (punchSuccessAudio != null)
        {
            AudioSource.PlayClipAtPoint(punchSuccessAudio, transform.position, 1.0f);
            Debug.Log("[CriminalNPC] Playing punch success audio (StandGuard)");
        }

        // Play criminal's reaction sound if available
        if (hitReactionSound != null)
        {
            Speak(hitReactionSound);
            Debug.Log("[CriminalNPC] Playing hit reaction sound");
            return;
        }

        // Fallback: use first face-saving exit as a reaction grunt
        if (faceSavingExits != null && faceSavingExits.Length > 0)
        {
            Speak(faceSavingExits[0]);
            Debug.Log("[CriminalNPC] Playing face-saving exit as hit reaction (no hit sound assigned)");
        }
    }

    private void PlayNextBoundaryProbe()
    {
        if (boundaryProbes == null || currentProbeIndex >= boundaryProbes.Length)
            return;

        AudioClip clip = boundaryProbes[currentProbeIndex];
        if (clip != null)
        {
            Speak(clip);
            Debug.Log($"[CriminalNPC] Playing Boundary Probe {currentProbeIndex + 1}/{boundaryProbes.Length}");
        }

        currentProbeIndex++;
        lastLineTime = Time.time;
    }

    private void PlayNextThreat()
    {
        if (escalationThreats == null || currentThreatIndex >= escalationThreats.Length)
            return;

        AudioClip clip = escalationThreats[currentThreatIndex];
        if (clip != null)
        {
            Speak(clip);
            Debug.Log($"[CriminalNPC] Playing Threat {currentThreatIndex + 1}/{escalationThreats.Length}");
        }

        currentThreatIndex++;
        lastLineTime = Time.time;
    }

    private void PlayNextExitLine()
    {
        if (faceSavingExits == null || currentExitIndex >= faceSavingExits.Length)
            return;

        AudioClip clip = faceSavingExits[currentExitIndex];
        if (clip != null)
        {
            Speak(clip);
            Debug.Log($"[CriminalNPC] Playing Face-Saving Exit {currentExitIndex + 1}/3");
        }

        currentExitIndex++;
        lastLineTime = Time.time;
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Logs detailed hand tracking information for debugging hit detection.
    /// </summary>
    private void LogHandPositions()
    {
        if (HandTrackingState.Instance == null)
        {
            Debug.Log("[TRACE1][CriminalNPC] HandTrackingState is NULL - cannot track hands");
            return;
        }

        Vector3 criminalTargetPos = transform.position + Vector3.up * 1.5f;
        var leftHand = HandTrackingState.Instance.Left;
        var rightHand = HandTrackingState.Instance.Right;

        string leftStatus = leftHand.IsTracked
            ? $"TRACKED at {leftHand.WristPosition}, dist={Vector3.Distance(leftHand.WristPosition, criminalTargetPos):F2}m"
            : "NOT TRACKED";
        string rightStatus = rightHand.IsTracked
            ? $"TRACKED at {rightHand.WristPosition}, dist={Vector3.Distance(rightHand.WristPosition, criminalTargetPos):F2}m"
            : "NOT TRACKED";

        Debug.Log($"[TRACE1][CriminalNPC] Criminal at {transform.position}, target zone at {criminalTargetPos}");
        Debug.Log($"[TRACE1][CriminalNPC] Left hand: {leftStatus}");
        Debug.Log($"[TRACE1][CriminalNPC] Right hand: {rightStatus}");
        Debug.Log($"[TRACE1][CriminalNPC] Hit radius threshold: {hitDetectionRadius}m, Min strike force: {minStrikeForce}");
    }

    private void CalculateBackOffPosition()
    {
        if (playerHead == null) return;

        // Calculate position 3m away from player, in opposite direction from player
        Vector3 directionFromPlayer = (transform.position - playerHead.position).normalized;
        directionFromPlayer.y = 0;

        backOffPosition = playerHead.position + directionFromPlayer * backOffDistance;
        backOffPosition.y = transform.position.y;

        Debug.Log($"[CriminalNPC] Back off position: {backOffPosition}");
    }

    private void OnVoicePhraseRecognized(VoicePhraseRecognizedEvent e)
    {
        // Accept boundary phrases during Approaching (after fence boxes shown), WaitingForResponse, or Escalating
        if (criminalState != CriminalState.Approaching &&
            criminalState != CriminalState.WaitingForResponse &&
            criminalState != CriminalState.Escalating)
            return;

        // During Approaching, only accept if fence boxes are shown
        if (criminalState == CriminalState.Approaching && !fenceBoxesShown)
            return;

        string phrase = e.Phrase.ToLower();

        foreach (string boundaryPhrase in boundaryPhrases)
        {
            if (phrase.Contains(boundaryPhrase))
            {
                Debug.Log($"[CriminalNPC] Player said boundary phrase: \"{e.Phrase}\"");
                playerSaidPhrase = true;
                return;
            }
        }
    }

    private void SignalComplete()
    {
        SetState(CriminalState.Complete);

        // Hide fence position guide
        if (FencePositionGuide.Instance != null)
        {
            FencePositionGuide.Instance.SetGuideVisible(false);
        }

        // Signal scenario state machine
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.AdvanceToNextState();
        }

        // Despawn
        if (NPCManager.Instance != null)
        {
            NPCManager.Instance.DespawnNPC(this);
        }

        Debug.Log($"[CriminalNPC] Complete - Player set boundary: {playerSetBoundary}");
    }

    #endregion
}
