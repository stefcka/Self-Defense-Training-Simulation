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
    [SerializeField] private float seatHeight = 0.45f; // Height of bench seat
    [SerializeField] private float seatOffset = 0.3f;  // How far forward from bench center to sit

    [Header("References")]
    [SerializeField] private Transform benchPosition;
    [SerializeField] private Transform sittingPosition; // Optional: specific sitting spot
    [SerializeField] private NavMeshAgent navAgent;

    [Header("Purse")]
    [SerializeField] private GameObject pursePrefab; // Optional: custom purse model
    [SerializeField] private Vector3 purseOffset = new Vector3(0.4f, 0.1f, 0f); // Position relative to sitting position (right side, on top of bench)
    private GameObject purseInstance;

    [Header("State")]
    [SerializeField] private OldLadyState oldLadyState = OldLadyState.Enter;

    [Header("Voice Lines")]
    [SerializeField] private AudioClip[] idleChatter;
    [SerializeField] private AudioClip[] distressedSounds;
    [SerializeField] private AudioClip[] gratefulLines;

    private float stateTimer = 0f;
    private bool playerOfferedHelp = false;
    private int supportStepsCompleted = 0;
    private bool hasBeenSeated = false; // Track if we've already positioned on bench
    private bool hasSetDestination = false; // Track if we've set the walk destination

    /// <summary>
    /// Returns true if the old lady has reached the bench and is seated (Idle state).
    /// Used by ScenarioStateMachine to gate progression to Phase1_SocialViolence.
    /// </summary>
    public bool HasReachedBench => oldLadyState == OldLadyState.Idle;

    /// <summary>
    /// The old lady's purse. Used by CriminalNPC during theft.
    /// </summary>
    public GameObject Purse => purseInstance;

    protected override void Awake()
    {
        base.Awake();
        npcType = NPCType.OldLady;

        // Get or add NavMeshAgent - required for navigation
        if (navAgent == null)
            navAgent = GetComponent<NavMeshAgent>();

        if (navAgent == null)
        {
            navAgent = gameObject.AddComponent<NavMeshAgent>();
            navAgent.speed = walkSpeed;
            navAgent.angularSpeed = 120f;
            navAgent.acceleration = 8f;
            navAgent.stoppingDistance = 0.5f;
            navAgent.autoBraking = true;
            Debug.Log("[OldLadyNPC] Added NavMeshAgent component at runtime");
        }

        // Get or add AudioSource - required for speaking grateful lines
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f; // 3D audio
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 10f;
            Debug.Log("[OldLadyNPC] Added AudioSource component at runtime");
        }
    }

    protected override void Start()
    {
        base.Start();

        // Find bench if not assigned
        if (benchPosition == null)
        {
            var bench = GameObject.Find("Bench");
            if (bench != null)
                benchPosition = bench.transform;
        }

        // Find sitting position if not assigned (child of bench)
        if (sittingPosition == null && benchPosition != null)
        {
            var sitPos = benchPosition.Find("SittingPosition");
            if (sitPos != null)
            {
                sittingPosition = sitPos;
                Debug.Log("[OldLadyNPC] Found SittingPosition on Bench");
            }
        }

        // Subscribe to scenario events
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<NPCInteractionEvent>(OnNPCInteraction);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<NPCInteractionEvent>(OnNPCInteraction);
    }

    public override void Activate()
    {
        base.Activate();

        // Reset state flags
        hasSetDestination = false;
        hasBeenSeated = false;

        // DEBUG: Log activation state to diagnose visibility issues
        Debug.Log($"[OldLadyNPC] Activating at position {transform.position}");
        Debug.Log($"[OldLadyNPC] NavMeshAgent: {(navAgent != null ? "exists" : "NULL")}");
        if (navAgent != null)
        {
            Debug.Log($"[OldLadyNPC] NavMeshAgent.enabled={navAgent.enabled}, isOnNavMesh={navAgent.isOnNavMesh}");
            if (!navAgent.isOnNavMesh)
            {
                Debug.LogWarning("[OldLadyNPC] NOT ON NAVMESH! NPC will not be able to navigate. Run Tools > StandGuard > Setup NavMesh on Sidewalk");
            }
        }
        Debug.Log($"[OldLadyNPC] benchPosition: {(benchPosition != null ? benchPosition.name : "NULL")}");
        if (benchPosition != null)
        {
            Debug.Log($"[OldLadyNPC] Bench position: {benchPosition.position}, distance: {Vector3.Distance(transform.position, benchPosition.position):F1}m");
        }

        SetState(OldLadyState.Enter);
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

        // Update animator - use walkSpeed when walking, 0 when stationary
        if (animator != null)
        {
            // Only walking during Enter state
            float speed = (oldLadyState == OldLadyState.Enter && navAgent != null && navAgent.enabled) ? walkSpeed : 0f;
            SetAnimatorFloat("Speed", speed);
        }
    }

    private void SetState(OldLadyState newState)
    {
        oldLadyState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());

        // Trigger animations
        if (animator != null)
        {
            SetAnimatorTrigger(newState.ToString());
        }
    }

    private void UpdateEnter()
    {
        // Walk to bench
        if (benchPosition != null && navAgent != null)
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
                    Debug.Log($"[OldLadyNPC] Warped to NavMesh at {hit.position}");
                }
                else
                {
                    // No NavMesh nearby - likely NavMesh not baked or spawn point too far from walkable area
                    Debug.LogWarning($"[OldLadyNPC] Cannot find NavMesh near {transform.position}. Ensure NavMesh is baked.");
                    return;
                }
            }

            // Set destination only once
            if (!hasSetDestination)
            {
                hasSetDestination = true;
                navAgent.speed = walkSpeed;
                navAgent.SetDestination(benchPosition.position);
                Debug.Log($"[OldLadyNPC] Walking to bench at {benchPosition.position}, distance: {Vector3.Distance(transform.position, benchPosition.position):F1}m");
                return; // Wait for path to be calculated
            }

            // Wait for path to be calculated
            if (navAgent.pathPending)
            {
                return;
            }

            // Check if we've arrived at the bench
            // Use actual distance check as backup in case remainingDistance is unreliable
            float distanceToBench = Vector3.Distance(transform.position, benchPosition.position);
            bool arrivedByNavAgent = navAgent.remainingDistance < 0.5f && !navAgent.pathPending;
            bool arrivedByDistance = distanceToBench < 1.0f;

            if (arrivedByNavAgent || arrivedByDistance)
            {
                Debug.Log($"[OldLadyNPC] Arrived at bench (remainingDist={navAgent.remainingDistance:F2}, actualDist={distanceToBench:F2})");
                SetState(OldLadyState.SitDown);
            }
        }
        else if (benchPosition == null)
        {
            // DEBUG: Log missing references to diagnose navigation failures
            Debug.LogWarning("[OldLadyNPC] benchPosition is null - cannot navigate to bench");
        }
        else if (navAgent == null)
        {
            Debug.LogWarning("[OldLadyNPC] navAgent is null - cannot navigate");
        }
    }

    private void UpdateSitDown()
    {
        // Only do setup once when entering this state
        if (!hasBeenSeated)
        {
            hasBeenSeated = true;

            // Stop and disable NavAgent (check isOnNavMesh to avoid error)
            if (navAgent != null)
            {
                if (navAgent.isOnNavMesh)
                {
                    navAgent.isStopped = true;
                }
                navAgent.enabled = false; // Disable NavAgent so we can manually position
            }

            // Position on bench seat
            if (benchPosition != null)
            {
                Vector3 sitPos;
                Quaternion sitRot;

                if (sittingPosition != null)
                {
                    // Use explicit sitting position if defined
                    sitPos = sittingPosition.position;
                    sitRot = sittingPosition.rotation;
                }
                else
                {
                    // Calculate sitting position:
                    // - Bench center + offset forward (so back is against bench back)
                    // - At seat height
                    // - Facing forward (away from bench back, which is at -Z local)
                    sitPos = benchPosition.position + benchPosition.forward * seatOffset;
                    sitPos.y = benchPosition.position.y + seatHeight;

                    // Face the same direction as the bench (forward)
                    sitRot = Quaternion.LookRotation(benchPosition.forward, Vector3.up);
                }

                transform.position = sitPos;
                transform.rotation = sitRot;

                Debug.Log($"[OldLadyNPC] Seated at {sitPos}, facing {benchPosition.forward}");

                // Spawn purse next to her on the bench
                SpawnPurse();
            }
        }

        // Transition to idle after sit animation completes
        if (stateTimer > 2f)
        {
            SetState(OldLadyState.Idle);
        }
    }

    private void UpdateIdle()
    {
        // Occasional small talk if player is nearby
        if (GetDistanceToPlayer() < 3f && stateTimer > 5f)
        {
            // Could initiate conversation
        }
    }

    private void UpdateDistressed_P1()
    {
        // Reacting to homeless harassment
        SetAnimatorBool("IsDistressed", true);

        // Flinching, gasping animations triggered by Homeless NPC events
    }

    private void UpdateRecovering()
    {
        SetAnimatorBool("IsDistressed", false);
        // Calmer but shaken
    }

    private void UpdateDistressed_P2()
    {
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

        // Re-enable NavAgent when standing up (once)
        if (stateTimer < 0.1f)
        {
            // Reset flags so she can walk/sit again if needed
            hasBeenSeated = false;
            hasSetDestination = false;

            if (navAgent != null)
            {
                navAgent.enabled = true;
                // Only set isStopped if on NavMesh
                if (navAgent.isOnNavMesh)
                {
                    navAgent.isStopped = false;
                }
            }
        }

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

        // Play grateful voice line
        if (stateTimer < 0.1f && gratefulLines.Length > 0)
        {
            Speak(gratefulLines[Random.Range(0, gratefulLines.Length)]);
        }
    }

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
    /// Spawns the purse on the bench next to the old lady.
    /// Uses pursePrefab if assigned, otherwise creates a simple primitive purse.
    /// </summary>
    private void SpawnPurse()
    {
        // Don't spawn if already exists
        if (purseInstance != null) return;

        // Calculate purse position (to the right of the old lady on the bench)
        Vector3 pursePos = transform.position + transform.right * purseOffset.x +
                          transform.up * purseOffset.y + transform.forward * purseOffset.z;

        if (pursePrefab != null)
        {
            // Use custom prefab
            purseInstance = Instantiate(pursePrefab, pursePos, transform.rotation);
        }
        else
        {
            // Create a simple purse from primitives
            purseInstance = CreateSimplePurse(pursePos);
        }

        purseInstance.name = "OldLadyPurse";
        Debug.Log($"[OldLadyNPC] Spawned purse at {pursePos}");
    }

    /// <summary>
    /// Creates a simple purse using Unity primitives.
    /// </summary>
    private GameObject CreateSimplePurse(Vector3 position)
    {
        // Create parent object
        GameObject purse = new GameObject("Purse");
        purse.transform.position = position;
        purse.transform.rotation = transform.rotation;

        // Main body - a flattened cube (handbag shape)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "PurseBody";
        body.transform.SetParent(purse.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.25f, 0.18f, 0.08f); // Width, height, depth

        // Create cherry red leather material
        Renderer bodyRenderer = body.GetComponent<Renderer>();
        Material purseMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        purseMaterial.color = new Color(0.78f, 0.1f, 0.18f); // Cherry red color
        bodyRenderer.material = purseMaterial;

        // Handle/strap - a thin cylinder bent over top
        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "PurseHandle";
        handle.transform.SetParent(purse.transform);
        handle.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        handle.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        handle.transform.localScale = new Vector3(0.02f, 0.1f, 0.02f);

        Renderer handleRenderer = handle.GetComponent<Renderer>();
        handleRenderer.material = purseMaterial;

        // Clasp - small gold-ish cube
        GameObject clasp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        clasp.name = "PurseClasp";
        clasp.transform.SetParent(purse.transform);
        clasp.transform.localPosition = new Vector3(0f, 0.09f, 0.045f);
        clasp.transform.localScale = new Vector3(0.04f, 0.02f, 0.01f);

        Renderer claspRenderer = clasp.GetComponent<Renderer>();
        Material claspMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        claspMaterial.color = new Color(0.83f, 0.69f, 0.22f); // Gold color
        claspRenderer.material = claspMaterial;

        // Remove colliders from decorative parts (keep only body collider for interaction)
        Destroy(handle.GetComponent<Collider>());
        Destroy(clasp.GetComponent<Collider>());

        // Add a component to identify this as the purse (tags require Unity setup)
        // To use tag-based detection, add "Interactable" tag via Edit > Project Settings > Tags and Layers
        purse.AddComponent<PurseMarker>();

        return purse;
    }

    /// <summary>
    /// Called when the purse is stolen. Clears the reference.
    /// </summary>
    public void OnPurseStolen()
    {
        purseInstance = null;
        Debug.Log("[OldLadyNPC] Purse was stolen!");
    }
}
