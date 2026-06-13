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
    [SerializeField] private GameObject oldLadySittingPrefab; //added

    [Header("State")]
    [SerializeField] private OldLadyState oldLadyState = OldLadyState.Enter;

    [Header("Voice Lines")]
    [SerializeField] private AudioClip[] arrivalLines;
    [SerializeField] private AudioClip[] distressedSounds;
    [SerializeField] private AudioClip[] gratefulLines;
    [SerializeField] private AudioClip[] postIncidentLines;

    private float stateTimer = 0f;
    private bool playerOfferedHelp = false;
    private int supportStepsCompleted = 0;
    private bool hasPlayedArrivalLine = false;
    private bool hasPlayedDistressLine = false;

    // Arrival audio looping during Enter state
    private int currentArrivalLineIndex = 0;
    private bool isPlayingArrivalLoop = false;
    private float arrivalLineDelayTimer = 0f;
    private const float DELAY_BETWEEN_LINES = 2f;

    private bool navMeshWarningLogged = false;

    // Purse
    [Header("Purse")]
    [SerializeField] private GameObject pursePrefab; // Optional: assign custom purse prefab
    [SerializeField] private Vector3 purseOffset = new Vector3(0.5f, 0.5f, 0f); // Position relative to old lady (on bench seat)
    [SerializeField] private float benchSeatHeight = 0.45f; // Height of bench seat from ground
    private GameObject purseInstance;

    /// <summary>
    /// The old lady's purse. Used by CriminalNPC during theft.
    /// </summary>
    public GameObject Purse => purseInstance;

    protected override void Awake()
    {
        npcType = NPCType.OldLady; // Set type BEFORE base.Awake() so ID is generated correctly
        base.Awake();

        // Scaling now handled by NPCManager.ApplyPlayerRelativeScale()

        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            navAgent.speed = walkSpeed;
            navAgent.angularSpeed = 120f;
            navAgent.acceleration = 8f;
            navAgent.stoppingDistance = 0.3f;
            navAgent.autoBraking = true;
            // Disable local obstacle avoidance - trust the carved NavMesh path.
            // PlayerNavMeshObstacle carves a hole in NavMesh, so pathfinding already routes around.
            navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            Debug.Log("[OldLadyNPC] Added NavMeshAgent component at runtime");
        }
        else
        {
            // Ensure existing NavMeshAgent has correct settings
            navAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        }

        // Add AudioSource if missing (needed for voice lines)
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f; // 3D audio
            audioSource.volume = 2f; // 2x louder
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.minDistance = 0.5f;
            audioSource.maxDistance = 500f;
            Debug.Log("[OldLadyNPC] Added AudioSource component at runtime (2x volume, linear rolloff, max 500)");
        }
        else
        {
            // Ensure existing audio source has correct settings
            audioSource.volume = Mathf.Max(audioSource.volume, 2f);
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.maxDistance = 500f;
        }

        // Find bench early (before Activate is called)
        FindBenchPosition();

        // Load audio clips
        LoadAudioClips();
    }
    private void SwapToSittingPrefab()
    {
        if (oldLadySittingPrefab == null)
        {
            Debug.LogWarning("[OldLadyNPC] OldLadySit is not assigned!");
            return;
        }

        // Spawn sitting prefab at the bench position, matching our current rotation
        Vector3 spawnPos = benchPosition != null ? benchPosition.position : transform.position;
        Quaternion spawnRot = benchPosition != null ? benchPosition.rotation : transform.rotation;

        GameObject sittingObj = Instantiate(oldLadySittingPrefab, spawnPos, spawnRot);
        sittingObj.SetActive(true);
        Debug.Log($"[OldLadyNPC] Spawned OldLadySit prefab at bench: {spawnPos}");

        // Initialize the sitting prefab's OldLadyNPC component
        var sittingNpc = sittingObj.GetComponent<OldLadyNPC>();
        if (sittingNpc != null)
        {
            sittingNpc.InitializeAsSitting(benchPosition);
            Debug.Log("[OldLadyNPC] Sitting prefab initialized to Idle state");

            // Register with NPCManager
            if (NPCManager.Instance != null)
            {
                NPCManager.Instance.RegisterExistingNPC(sittingNpc);
            }
        }

        // Signal scenario BEFORE destroying this object
        if (ScenarioStateMachine.Instance != null)
        {
            Debug.Log("[OldLadyNPC] Signaling scenario complete before swap");
            ScenarioStateMachine.Instance.SignalStateComplete();
        }

        // Remove from NPCManager tracking before destroying
        if (NPCManager.Instance != null)
            NPCManager.Instance.DespawnNPC(this);
        else
            Destroy(gameObject);
    }

    /// <summary>
    /// Initializes this OldLadyNPC as the sitting version (already at the bench).
    /// Called by the walking prefab when swapping to sitting prefab.
    /// Does NOT call Activate() to avoid restarting audio and resetting state.
    /// </summary>
    public void InitializeAsSitting(Transform bench)
    {
        benchPosition = bench;
        oldLadyState = OldLadyState.Idle;
        hasPlayedArrivalLine = true; // Don't play arrival line again
        isPlayingArrivalLoop = false; // Ensure no audio loop

        // Manually activate without calling Activate() which would reset state and start audio
        isActive = true;
        gameObject.SetActive(true);

        Debug.Log("[OldLadyNPC] Initialized as sitting - no audio");
    }

    private void LoadAudioClips()
    {
        // Load arrival lines (G_Arrival_1, G_Arrival_2, G_Arrival_3)
        arrivalLines = new AudioClip[3];
        for (int i = 0; i < 3; i++)
        {
            string path = $"Audio/NPC/OldLady/G_Arrival_{i + 1}";
            arrivalLines[i] = Resources.Load<AudioClip>(path);
            if (arrivalLines[i] == null)
                Debug.LogWarning($"[OldLadyNPC] Could not load: {path}");
        }

        // Load distressed sounds (G_During Harassment_1 through 4)
        distressedSounds = new AudioClip[4];
        for (int i = 0; i < 4; i++)
        {
            string path = $"Audio/NPC/OldLady/G_During Harassment_{i + 1}";
            distressedSounds[i] = Resources.Load<AudioClip>(path);
            if (distressedSounds[i] == null)
                Debug.LogWarning($"[OldLadyNPC] Could not load: {path}");
        }

        // Load grateful/after intervention lines (G_After Player Intervention_1 through 4)
        gratefulLines = new AudioClip[4];
        for (int i = 0; i < 4; i++)
        {
            string path = $"Audio/NPC/OldLady/G_After Player Intervention_{i + 1}";
            gratefulLines[i] = Resources.Load<AudioClip>(path);
            if (gratefulLines[i] == null)
                Debug.LogWarning($"[OldLadyNPC] Could not load: {path}");
        }

        // Load post-incident support lines
        postIncidentLines = new AudioClip[3];
        for (int i = 0; i < 3; i++)
        {
            string path = $"Audio/NPC/OldLady/G_Post-Incident Support_{i + 1}";
            postIncidentLines[i] = Resources.Load<AudioClip>(path);
            if (postIncidentLines[i] == null)
                Debug.LogWarning($"[OldLadyNPC] Could not load: {path}");
        }

        Debug.Log("[OldLadyNPC] Audio clips loaded");
    }

    private void FindBenchPosition()
    {
        if (benchPosition != null) return;

        var bench = GameObject.Find("Bench");
        if (bench != null)
        {
            benchPosition = bench.transform;
            Debug.Log("[OldLadyNPC] Found bench position via scene search");
        }
        else
        {
            Debug.LogWarning("[OldLadyNPC] No bench found! Old lady will stay in place.");
        }
    }

    protected override void Start()
    {
        base.Start();

        // Try to find bench again if not found in Awake
        FindBenchPosition();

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

        // Face the player when spawning
        FacePlayer();

        SetState(OldLadyState.Enter);

        // Start arrival audio loop immediately
        StartArrivalAudioLoop();
    }

    private void FacePlayer()
    {
        Transform playerTransform = null;

        // Try to get player position from HandTrackingState
        if (HandTrackingState.Instance != null && HandTrackingState.Instance.HeadTransform != null)
        {
            playerTransform = HandTrackingState.Instance.HeadTransform;
        }
        else
        {
            // Fallback to OVRCameraRig
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null)
            {
                playerTransform = cameraRig.centerEyeAnchor ?? cameraRig.transform;
            }
        }

        if (playerTransform != null)
        {
            Vector3 directionToPlayer = playerTransform.position - transform.position;
            directionToPlayer.y = 0; // Keep upright
            if (directionToPlayer.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(directionToPlayer);
                Debug.Log($"[OldLadyNPC] Facing player at {playerTransform.position}");
            }
        }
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
        if (animator != null && navAgent != null && navAgent.isOnNavMesh)
        {
            SetAnimatorFloat("Speed", navAgent.velocity.magnitude);
        }
    }

    private void SetState(OldLadyState newState)
    {
        Debug.Log($"[OldLadyNPC] State: {oldLadyState} -> {newState}");
        oldLadyState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());

        // Swap to sitting prefab when sitting down
        if (newState == OldLadyState.SitDown)
        {
            SwapToSittingPrefab();
            return; // Early return - this GameObject is being destroyed
        }

        // For seated states, stop NavAgent immediately before animation triggers
        if (newState == OldLadyState.Idle ||
            newState == OldLadyState.SitDown ||
            newState == OldLadyState.Distressed_P1 ||
            newState == OldLadyState.Recovering ||
            newState == OldLadyState.Distressed_P2)
        {
            if (navAgent != null && navAgent.isOnNavMesh)
            {
                navAgent.isStopped = true;
                navAgent.velocity = Vector3.zero;
                navAgent.ResetPath();
            }
            // Disable root motion to prevent animator from moving character
            if (animator != null)
            {
                animator.applyRootMotion = false;
            }
        }

        // Trigger animations
        if (animator != null)
        {
            SetAnimatorTrigger(newState.ToString());
        }
    }

    private bool hasSetDestination = false;

    private void UpdateEnter()
    {
        // Continue arrival audio loop - play next clip when current finishes (with delay)
        if (isPlayingArrivalLoop && audioSource != null && !audioSource.isPlaying)
        {
            arrivalLineDelayTimer += Time.deltaTime;
            if (arrivalLineDelayTimer >= DELAY_BETWEEN_LINES)
            {
                arrivalLineDelayTimer = 0f;
                PlayNextArrivalLine();
            }
        }

        // Walk to bench
        if (benchPosition != null && navAgent != null && navAgent.isOnNavMesh)
        {
            // Only set destination once to avoid interfering with path calculation
            if (!hasSetDestination)
            {
                navAgent.speed = walkSpeed;
                navAgent.SetDestination(benchPosition.position);
                hasSetDestination = true;
                Debug.Log($"[OldLadyNPC] Set destination to bench at {benchPosition.position}");
            }

            // Check if path is computed and we've arrived
            // Must have a valid path AND be close to destination
            // remainingDistance can be 0 before path is calculated, so check hasPath
            if (!navAgent.pathPending && navAgent.hasPath && navAgent.remainingDistance < 0.5f)
            {
                Debug.Log($"[OldLadyNPC] Reached bench (remainingDistance={navAgent.remainingDistance:F2}), transitioning to SitDown");
                StopArrivalAudioLoop();
                SetState(OldLadyState.SitDown);
            }
        }
        else if (navAgent != null && !navAgent.isOnNavMesh && !navMeshWarningLogged)
        {
            Debug.LogWarning("[OldLadyNPC] NavMeshAgent is not on a NavMesh. Bake NavMesh via Window > AI > Navigation > Bake");
            navMeshWarningLogged = true;
            // Fall back: just transition to SitDown after a delay
            if (stateTimer > 3f)
            {
                Debug.Log("[OldLadyNPC] No NavMesh - skipping walk, transitioning to SitDown");
                StopArrivalAudioLoop();
                SetState(OldLadyState.SitDown);
            }
        }
        else if (benchPosition == null)
        {
            // No bench found - skip to sitting
            if (stateTimer > 1f)
            {
                Debug.Log("[OldLadyNPC] No bench position - transitioning to Idle");
                StopArrivalAudioLoop();
                SetState(OldLadyState.Idle);
            }
        }
    }

    private void UpdateSitDown()
    {
        // Play sit animation
        if (navAgent != null && navAgent.isOnNavMesh)
            navAgent.isStopped = true;

        // Purse spawning disabled
        // if (stateTimer > 0.5f && purseInstance == null)
        // {
        //     Debug.Log("[OldLadyNPC] SitDown timer elapsed, spawning purse...");
        //     SpawnPurse();
        // }

        // Transition to idle after animation
        if (stateTimer > 2f)
        {
            Debug.Log("[OldLadyNPC] Sit animation complete, transitioning to Idle");
            SetState(OldLadyState.Idle);
        }
    }

    private void UpdateIdle()
    {
        // Stay seated - ensure NavAgent is stopped
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
            navAgent.velocity = Vector3.zero;
            if (navAgent.hasPath)
                navAgent.ResetPath();
        }

        // Disable root motion and set animator to sitting idle
        if (animator != null)
        {
            animator.applyRootMotion = false;
            SetAnimatorFloat("Speed", 0f);
        }

        // Arrival audio already played during Enter state (walk to bench)
        // Just signal scenario to advance once seated
        if (!hasPlayedArrivalLine && stateTimer > 0.5f)
        {
            hasPlayedArrivalLine = true;

            // Signal scenario that old lady has arrived and is seated
            if (ScenarioStateMachine.Instance != null)
            {
                Debug.Log("[OldLadyNPC] Seated and idle - signaling scenario to advance");
                ScenarioStateMachine.Instance.SignalStateComplete();
            }
        }
    }

    private void PlayRandomClip(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;

        // Find a valid clip
        var validClips = System.Array.FindAll(clips, c => c != null);
        if (validClips.Length == 0) return;

        AudioClip clip = validClips[Random.Range(0, validClips.Length)];
        Speak(clip);
    }

    #region Arrival Audio Loop

    private void StartArrivalAudioLoop()
    {
        if (arrivalLines == null || arrivalLines.Length == 0)
        {
            Debug.LogWarning("[OldLadyNPC] No arrival lines to play");
            return;
        }

        isPlayingArrivalLoop = true;
        currentArrivalLineIndex = 0;
        arrivalLineDelayTimer = 0f;
        PlayNextArrivalLine(); // First line plays immediately
        Debug.Log("[OldLadyNPC] Started arrival audio loop");
    }

    private void StopArrivalAudioLoop()
    {
        isPlayingArrivalLoop = false;
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
        Debug.Log("[OldLadyNPC] Stopped arrival audio loop");
    }

    private void PlayNextArrivalLine()
    {
        if (arrivalLines == null || arrivalLines.Length == 0) return;

        // Find next valid clip (loop through array)
        int startIndex = currentArrivalLineIndex;
        AudioClip clipToPlay = null;

        do
        {
            if (arrivalLines[currentArrivalLineIndex] != null)
            {
                clipToPlay = arrivalLines[currentArrivalLineIndex];
            }
            currentArrivalLineIndex = (currentArrivalLineIndex + 1) % arrivalLines.Length;
        }
        while (clipToPlay == null && currentArrivalLineIndex != startIndex);

        if (clipToPlay != null)
        {
            Speak(clipToPlay);
            Debug.Log($"[OldLadyNPC] Playing arrival line {currentArrivalLineIndex}: {clipToPlay.name}");
        }
    }

    #endregion

    private void UpdateDistressed_P1()
    {
        // Stay seated on bench - do not move
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
            navAgent.velocity = Vector3.zero;
            if (navAgent.hasPath)
                navAgent.ResetPath();
        }

        // Disable root motion and set animator to sitting (no walking)
        if (animator != null)
        {
            animator.applyRootMotion = false;
            SetAnimatorFloat("Speed", 0f);
        }

        // Reacting to homeless harassment
        SetAnimatorBool("IsDistressed", true);

        // Play distressed sound once when entering this state
        if (!hasPlayedDistressLine && stateTimer > 0.5f)
        {
            hasPlayedDistressLine = true;
            PlayRandomClip(distressedSounds);
        }
    }

    private void UpdateRecovering()
    {
        // Stay seated on bench - do not move
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
            navAgent.velocity = Vector3.zero;
            if (navAgent.hasPath)
                navAgent.ResetPath();
        }

        // Disable root motion and set animator to sitting (no walking)
        if (animator != null)
        {
            animator.applyRootMotion = false;
            SetAnimatorFloat("Speed", 0f);
        }

        SetAnimatorBool("IsDistressed", false);
        // Calmer but shaken
    }

    private void UpdateDistressed_P2()
    {
        // Stay seated on bench - do not move
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.isStopped = true;
            navAgent.velocity = Vector3.zero;
            if (navAgent.hasPath)
                navAgent.ResetPath();
        }

        // Disable root motion and set animator to sitting (no walking)
        if (animator != null)
        {
            animator.applyRootMotion = false;
            SetAnimatorFloat("Speed", 0f);
        }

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

        // Play post-incident line once
        if (stateTimer < 0.1f)
        {
            PlayRandomClip(postIncidentLines);
        }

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

        // Play grateful voice line once
        if (stateTimer < 0.1f)
        {
            PlayRandomClip(gratefulLines);
        }
    }

    #region Purse

    private void SpawnPurse()
    {
        // Don't spawn if already exists
        if (purseInstance != null) return;

        // Calculate purse position on the bench next to old lady
        // Use old lady's position (she should be sitting on bench) and place purse beside her
        Vector3 basePos = transform.position;
        Quaternion baseRot = benchPosition != null ? benchPosition.rotation : transform.rotation;

        // Ensure purse is at bench seat height (not on ground)
        basePos.y = benchSeatHeight;

        Debug.Log($"[OldLadyNPC] SpawnPurse - oldLady pos: {transform.position}, benchSeatHeight: {benchSeatHeight}");

        // Position purse to the side on the bench (bench-relative coordinates)
        Vector3 pursePos = basePos + baseRot * purseOffset;

        // Get prefab from NPCManager first, then fall back to serialized field, then Resources
        GameObject prefabToUse = pursePrefab;
        string prefabSource = "serialized field";

        if (prefabToUse == null && NPCManager.Instance != null)
        {
            prefabToUse = NPCManager.Instance.PursePrefab;
            prefabSource = "NPCManager";
        }

        if (prefabToUse == null)
        {
            prefabToUse = Resources.Load<GameObject>("Prefabs/NPC/Purse");
            prefabSource = "Resources";
        }

        Debug.Log($"[OldLadyNPC] Purse prefab from {prefabSource}: {(prefabToUse != null ? prefabToUse.name : "NULL")}");

        if (prefabToUse != null)
        {
            // Use prefab - orient to bench if available
            Quaternion purseRot = benchPosition != null ? benchPosition.rotation : transform.rotation;
            purseInstance = Instantiate(prefabToUse, pursePos, purseRot);
            Debug.Log($"[OldLadyNPC] Instantiated purse prefab at {pursePos}");
        }
        else
        {
            // Create a simple purse from primitives as fallback
            Debug.LogWarning("[OldLadyNPC] No purse prefab found - creating primitive purse");
            purseInstance = CreateSimplePurse(pursePos);
        }

        purseInstance.name = "OldLadyPurse";
        Debug.Log($"[OldLadyNPC] Spawned purse '{purseInstance.name}' at {pursePos}, active: {purseInstance.activeSelf}");
    }

    /// <summary>
    /// Creates a simple purse using Unity primitives as fallback.
    /// </summary>
    private GameObject CreateSimplePurse(Vector3 position)
    {
        Debug.Log($"[OldLadyNPC] CreateSimplePurse at position: {position}");

        // Create parent object
        GameObject purse = new GameObject("Purse");
        purse.transform.position = position;
        purse.transform.rotation = benchPosition != null ? benchPosition.rotation : transform.rotation;

        // Add PurseMarker for CriminalNPC to find
        purse.AddComponent<PurseMarker>();

        // Main body - a flattened cube (handbag shape) - slightly larger for visibility
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "PurseBody";
        body.transform.SetParent(purse.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.30f, 0.22f, 0.12f); // Width, height, depth - larger for visibility

        // Create bright cherry red material (more saturated for visibility)
        Renderer bodyRenderer = body.GetComponent<Renderer>();
        Shader urpShader = Shader.Find("Universal Render Pipeline/Lit");
        if (urpShader == null)
        {
            urpShader = Shader.Find("Lit"); // Try shorter name
        }
        Material purseMaterial = new Material(urpShader != null ? urpShader : Shader.Find("Standard"));

        // Bright cherry red - highly saturated for visibility
        Color cherryRed = new Color(0.9f, 0.1f, 0.15f, 1f);
        if (purseMaterial.HasProperty("_BaseColor"))
        {
            purseMaterial.SetColor("_BaseColor", cherryRed);
        }
        purseMaterial.color = cherryRed;
        bodyRenderer.material = purseMaterial;

        Debug.Log($"[OldLadyNPC] Purse body created with shader: {purseMaterial.shader.name}, color: {cherryRed}");

        // Handle - a thin cylinder
        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "PurseHandle";
        handle.transform.SetParent(purse.transform);
        handle.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        handle.transform.localScale = new Vector3(0.025f, 0.08f, 0.025f);
        handle.GetComponent<Renderer>().material = purseMaterial;

        // Clasp - gold sphere (larger for visibility)
        GameObject clasp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        clasp.name = "PurseClasp";
        clasp.transform.SetParent(purse.transform);
        clasp.transform.localPosition = new Vector3(0f, 0.11f, 0.06f);
        clasp.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);

        Material claspMaterial = new Material(purseMaterial.shader);
        Color gold = new Color(1f, 0.84f, 0f, 1f); // Bright gold
        if (claspMaterial.HasProperty("_BaseColor"))
        {
            claspMaterial.SetColor("_BaseColor", gold);
        }
        claspMaterial.color = gold;
        clasp.GetComponent<Renderer>().material = claspMaterial;

        Debug.Log($"[OldLadyNPC] Purse created successfully at {position}, scale: {body.transform.localScale}");

        return purse;
    }

    /// <summary>
    /// Called when the purse is stolen by the criminal.
    /// </summary>
    public void OnPurseStolen()
    {
        purseInstance = null;
        Debug.Log("[OldLadyNPC] Purse was stolen!");
    }

    #endregion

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

    /// <summary>
    /// Called by NPCManager to assign the sitting prefab at spawn time.
    /// </summary>
    public void SetSittingPrefab(GameObject sittingPrefab)
    {
        if (sittingPrefab != null)
            oldLadySittingPrefab = sittingPrefab;
    }
}
