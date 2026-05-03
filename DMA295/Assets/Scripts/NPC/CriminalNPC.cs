using UnityEngine;
using UnityEngine.AI;
using System.Collections;

/// <summary>
/// Criminal NPC - Phase 2 predatory violence antagonist.
///
/// Behavior Flow:
/// 1. Approach player while playing Boundary Test Probes
/// 2. When reaching green ring range, show fence position boxes
/// 3. If player assumes fence AND says boundary phrase → backs off, plays Face-Saving Exit, leaves
/// 4. If player doesn't comply → escalates with Threat Lines, then Face-Saving Exit and leaves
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
        Complete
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
    [SerializeField] private float timeBetweenLines = 2f; // Pause between voice lines

    // Audio clips loaded at runtime
    private AudioClip[] boundaryProbes;
    private AudioClip[] escalationThreats;
    private AudioClip[] faceSavingExits;

    // State tracking
    private int currentProbeIndex = 0;
    private int currentThreatIndex = 0;
    private int currentExitIndex = 0;
    private float stateTimer = 0f;
    private float lastLineTime = 0f;
    private bool playerSetBoundary = false;
    private bool playerSaidPhrase = false;
    private bool fenceBoxesShown = false;
    private Vector3 backOffPosition;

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
        base.Awake();
        npcType = NPCType.Criminal;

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
        navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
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
    }

    private void LoadAudio()
    {
        if (NPCAudioLoader.Instance == null)
        {
            Debug.LogWarning("[CriminalNPC] NPCAudioLoader not found");
            return;
        }

        boundaryProbes = NPCAudioLoader.Instance.GetCriminalBoundaryTest();
        escalationThreats = NPCAudioLoader.Instance.GetCriminalThreat();
        faceSavingExits = NPCAudioLoader.Instance.GetCriminalFaceSaving();

        Debug.Log($"[CriminalNPC] Loaded audio - Probes: {boundaryProbes?.Length ?? 0}, " +
                  $"Threats: {escalationThreats?.Length ?? 0}, Exits: {faceSavingExits?.Length ?? 0}");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
    }

    public override void Activate()
    {
        base.Activate();

        // Ensure rings are visible
        if (DistanceRingRenderer.Instance != null)
        {
            DistanceRingRenderer.Instance.Activate();
        }

        SetState(CriminalState.Approaching);
        Debug.Log("[CriminalNPC] Activated - beginning approach");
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
        }

        // Update animator
        if (animator != null && navAgent != null)
        {
            SetAnimatorFloat("Speed", navAgent.velocity.magnitude);
        }
    }

    private void SetState(CriminalState newState)
    {
        Debug.Log($"[CriminalNPC] State: {criminalState} -> {newState}");
        criminalState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());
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

        // Show fence boxes when reaching max render distance (when rings become visible)
        float showBoxesDist = DistanceRingRenderer.Instance != null
            ? DistanceRingRenderer.Instance.MaxRenderDistance
            : showBoxesDistance;

        if (!fenceBoxesShown && distance <= showBoxesDist)
        {
            if (FencePositionGuide.Instance != null)
            {
                FencePositionGuide.Instance.SetGuideVisible(true);
                fenceBoxesShown = true;
                Debug.Log($"[CriminalNPC] Showing fence position boxes at distance {distance:F1}m (threshold: {showBoxesDist:F1}m)");
            }
        }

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

        // Play escalation threats
        if (!IsSpeaking && Time.time - lastLineTime > timeBetweenLines)
        {
            if (currentThreatIndex < (escalationThreats?.Length ?? 0))
            {
                PlayNextThreat();
            }
            else
            {
                // Finished all threats, player didn't comply - exit anyway
                Debug.Log("[CriminalNPC] Finished escalation - exiting");
                SetState(CriminalState.Exiting);
            }
        }
    }

    private void UpdateBackingOff()
    {
        if (navAgent == null) return;

        navAgent.speed = backOffSpeed;
        navAgent.isStopped = false;
        navAgent.SetDestination(backOffPosition);

        // Face player while backing off
        LookAtPlayer();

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

        // Play face-saving exit lines while leaving
        if (!IsSpeaking && Time.time - lastLineTime > timeBetweenLines)
        {
            if (currentExitIndex < Mathf.Min(3, faceSavingExits?.Length ?? 0))
            {
                PlayNextExitLine();
            }
        }

        navAgent.speed = exitSpeed;
        navAgent.isStopped = false;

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

    #region Audio Playback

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
