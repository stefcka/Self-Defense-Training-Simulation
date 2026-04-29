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

    private bool navMeshWarningLogged = false;

    protected override void Awake()
    {
        base.Awake();
        npcType = NPCType.OldLady;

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
            Debug.Log("[OldLadyNPC] Added NavMeshAgent component at runtime");
        }

        // Find bench early (before Activate is called)
        FindBenchPosition();

        // Load audio clips
        LoadAudioClips();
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

        // Update animator
        if (animator != null && navAgent != null && navAgent.isOnNavMesh)
        {
            SetAnimatorFloat("Speed", navAgent.velocity.magnitude);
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
        if (benchPosition != null && navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.speed = walkSpeed;
            navAgent.SetDestination(benchPosition.position);

            // Check if path is computed and we've arrived
            if (!navAgent.pathPending && navAgent.remainingDistance < 0.5f)
            {
                Debug.Log("[OldLadyNPC] Reached bench, transitioning to SitDown");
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
                SetState(OldLadyState.SitDown);
            }
        }
        else if (benchPosition == null)
        {
            // No bench found - skip to sitting
            if (stateTimer > 1f)
            {
                Debug.Log("[OldLadyNPC] No bench position - transitioning to Idle");
                SetState(OldLadyState.Idle);
            }
        }
    }

    private void UpdateSitDown()
    {
        // Play sit animation
        if (navAgent != null && navAgent.isOnNavMesh)
            navAgent.isStopped = true;

        // Transition to idle after animation
        if (stateTimer > 2f)
        {
            Debug.Log("[OldLadyNPC] Sit animation complete, transitioning to Idle");
            SetState(OldLadyState.Idle);
        }
    }

    private void UpdateIdle()
    {
        // Play arrival line once when becoming idle (after sitting)
        if (!hasPlayedArrivalLine && stateTimer > 0.5f)
        {
            hasPlayedArrivalLine = true;
            PlayRandomClip(arrivalLines);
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

    private void UpdateDistressed_P1()
    {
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
}
