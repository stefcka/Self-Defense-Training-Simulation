using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages NPC spawn timing and pacing for optimal scenario flow.
/// Coordinates with ScenarioStateMachine and NPCManager.
///
/// Per issue #89:
/// "Ensure the homeless encounter has sufficient time to develop and resolve
/// before the criminal appears. Ensure pedestrian ambient walks do not interfere
/// with key encounters."
/// </summary>
public class NPCPacingManager : MonoBehaviour
{
    private static NPCPacingManager _instance;
    public static NPCPacingManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<NPCPacingManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Configuration")]
    [SerializeField] private NPCTimingConfig timingConfig;

    [Header("State Tracking")]
    [SerializeField] private bool isScenarioActive = false;
    [SerializeField] private float scenarioStartTime = 0f;
    [SerializeField] private NPCType currentEncounterNPC = NPCType.Pedestrian;
    [SerializeField] private bool isInKeyEncounter = false;

    [Header("Spawn Queue")]
    [SerializeField] private List<ScheduledSpawn> spawnQueue = new List<ScheduledSpawn>();

    [System.Serializable]
    public class ScheduledSpawn
    {
        public NPCType Type;
        public float ScheduledTime;
        public bool Spawned;
        public Vector3 SpawnPosition;
        public Quaternion SpawnRotation;
    }

    // Active NPC tracking
    private Dictionary<NPCType, NPCBase> activeEncounterNPCs = new Dictionary<NPCType, NPCBase>();
    private List<NPCBase> activeAmbientNPCs = new List<NPCBase>();
    private Coroutine ambientSpawnCoroutine;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    private void Start()
    {
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);

        // Create default config if not assigned
        if (timingConfig == null)
        {
            timingConfig = ScriptableObject.CreateInstance<NPCTimingConfig>();
            Debug.LogWarning("[NPCPacingManager] Using default timing config");
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void Update()
    {
        if (!isScenarioActive) return;

        ProcessSpawnQueue();
    }

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        switch (e.NewState)
        {
            case ScenarioState.Arrival:
                StartScenarioPacing();
                break;

            case ScenarioState.Scanning:
                // Scanning phase - no NPC spawns yet
                break;

            case ScenarioState.Pedestrian:
                currentEncounterNPC = NPCType.Pedestrian;
                isInKeyEncounter = false; // Pedestrian is ambient
                break;

            case ScenarioState.OldLadyArrival:
                currentEncounterNPC = NPCType.OldLady;
                isInKeyEncounter = false; // Old lady is setup
                break;

            case ScenarioState.Phase1_SocialViolence:
                currentEncounterNPC = NPCType.Homeless;
                isInKeyEncounter = true;
                PauseAmbientSpawns();
                break;

            case ScenarioState.Phase1_Resolution:
                // Homeless encounter resolving
                isInKeyEncounter = false;
                break;

            case ScenarioState.Phase2_CriminalEntry:
                currentEncounterNPC = NPCType.Criminal;
                isInKeyEncounter = true;
                PauseAmbientSpawns();
                break;

            case ScenarioState.Phase2_Interview:
            case ScenarioState.Phase2_Approach:
                isInKeyEncounter = true;
                break;

            case ScenarioState.Phase2_Resolution:
            case ScenarioState.PostIncident:
                isInKeyEncounter = false;
                break;

            case ScenarioState.BusArrival:
                ScheduleBusArrival();
                break;

            case ScenarioState.Debrief:
                StopScenarioPacing();
                break;
        }
    }

    #endregion

    #region Pacing Control

    /// <summary>
    /// Initializes pacing for a new scenario run.
    /// </summary>
    public void StartScenarioPacing()
    {
        isScenarioActive = true;
        scenarioStartTime = Time.time;
        spawnQueue.Clear();
        activeEncounterNPCs.Clear();
        activeAmbientNPCs.Clear();

        // Schedule all NPC spawns based on timing config
        ScheduleEncounterNPCs();

        // Start ambient NPC spawning if allowed
        if (timingConfig.allowAmbientDuringEncounters || !isInKeyEncounter)
        {
            StartAmbientSpawns();
        }

        Debug.Log("[NPCPacingManager] Scenario pacing started");
    }

    /// <summary>
    /// Stops all pacing activities.
    /// </summary>
    public void StopScenarioPacing()
    {
        isScenarioActive = false;

        if (ambientSpawnCoroutine != null)
        {
            StopCoroutine(ambientSpawnCoroutine);
            ambientSpawnCoroutine = null;
        }

        Debug.Log("[NPCPacingManager] Scenario pacing stopped");
    }

    private void ScheduleEncounterNPCs()
    {
        // Schedule pedestrian
        AddToSpawnQueue(NPCType.Pedestrian, timingConfig.GetSpawnDelay(NPCType.Pedestrian));

        // Schedule old lady
        AddToSpawnQueue(NPCType.OldLady, timingConfig.GetSpawnDelay(NPCType.OldLady));

        // Schedule homeless
        AddToSpawnQueue(NPCType.Homeless, timingConfig.GetSpawnDelay(NPCType.Homeless));

        // Schedule criminal
        AddToSpawnQueue(NPCType.Criminal, timingConfig.GetSpawnDelay(NPCType.Criminal));

        // Sort queue by time
        spawnQueue.Sort((a, b) => a.ScheduledTime.CompareTo(b.ScheduledTime));

        Debug.Log($"[NPCPacingManager] Scheduled {spawnQueue.Count} encounter NPCs");
    }

    private void AddToSpawnQueue(NPCType type, float delay)
    {
        var spawn = new ScheduledSpawn
        {
            Type = type,
            ScheduledTime = scenarioStartTime + delay,
            Spawned = false
        };

        // Get spawn position from NPCManager
        if (NPCManager.Instance != null)
        {
            var spawnPoint = GetSpawnPointForType(type);
            if (spawnPoint != null)
            {
                spawn.SpawnPosition = spawnPoint.position;
                spawn.SpawnRotation = spawnPoint.rotation;
            }
        }

        spawnQueue.Add(spawn);
    }

    private void ProcessSpawnQueue()
    {
        float currentTime = Time.time;

        foreach (var spawn in spawnQueue)
        {
            if (spawn.Spawned) continue;

            if (currentTime >= spawn.ScheduledTime)
            {
                // Check encounter gap requirements
                if (CanSpawnNow(spawn.Type))
                {
                    SpawnEncounterNPC(spawn);
                    spawn.Spawned = true;
                }
            }
        }
    }

    private bool CanSpawnNow(NPCType type)
    {
        // Check if minimum gap from last encounter is met
        if (!timingConfig.allowEncounterOverlap && isInKeyEncounter)
        {
            // Don't spawn new encounter NPCs during key encounters
            if (IsEncounterNPC(type))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsEncounterNPC(NPCType type)
    {
        return type == NPCType.Homeless || type == NPCType.Criminal;
    }

    private void SpawnEncounterNPC(ScheduledSpawn spawn)
    {
        if (NPCManager.Instance == null) return;

        var npc = NPCManager.Instance.SpawnNPC(spawn.Type);
        if (npc != null)
        {
            activeEncounterNPCs[spawn.Type] = npc;

            // Apply walk speed from config
            ApplyWalkSpeed(npc, spawn.Type);

            Debug.Log($"[NPCPacingManager] Spawned {spawn.Type} at scheduled time");
        }
    }

    private void ApplyWalkSpeed(NPCBase npc, NPCType type)
    {
        // Apply walk speed via animator or NavMeshAgent
        float speed = timingConfig.GetWalkSpeed(type);

        var animator = npc.NPCAnimator;
        if (animator != null)
        {
            animator.SetFloat("WalkSpeed", speed);
        }

        // Also set NavMeshAgent speed if present
        var agent = npc.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            agent.speed = speed;
        }
    }

    #endregion

    #region Ambient NPCs

    private void StartAmbientSpawns()
    {
        if (ambientSpawnCoroutine != null)
        {
            StopCoroutine(ambientSpawnCoroutine);
        }
        ambientSpawnCoroutine = StartCoroutine(AmbientSpawnLoop());
    }

    private void PauseAmbientSpawns()
    {
        if (!timingConfig.allowAmbientDuringEncounters && ambientSpawnCoroutine != null)
        {
            StopCoroutine(ambientSpawnCoroutine);
            ambientSpawnCoroutine = null;
        }
    }

    private IEnumerator AmbientSpawnLoop()
    {
        while (isScenarioActive)
        {
            // Wait for random interval
            float interval = Random.Range(
                timingConfig.ambientSpawnInterval.x,
                timingConfig.ambientSpawnInterval.y
            );
            yield return new WaitForSeconds(interval);

            // Check if we can spawn ambient NPC
            if (!isInKeyEncounter || timingConfig.allowAmbientDuringEncounters)
            {
                if (activeAmbientNPCs.Count < timingConfig.maxAmbientNPCs)
                {
                    SpawnAmbientNPC();
                }
            }
        }
    }

    private void SpawnAmbientNPC()
    {
        // Spawn a pedestrian as ambient NPC
        if (NPCManager.Instance == null) return;

        var npc = NPCManager.Instance.SpawnNPC(NPCType.Pedestrian);
        if (npc != null)
        {
            activeAmbientNPCs.Add(npc);
            ApplyWalkSpeed(npc, NPCType.Pedestrian);

            // Schedule despawn after walk duration
            StartCoroutine(DespawnAmbientAfterDelay(npc, timingConfig.pedestrianWalkDuration));
        }
    }

    private IEnumerator DespawnAmbientAfterDelay(NPCBase npc, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (npc != null && activeAmbientNPCs.Contains(npc))
        {
            activeAmbientNPCs.Remove(npc);
            NPCManager.Instance?.DespawnNPC(npc);
        }
    }

    #endregion

    #region Bus Arrival

    private void ScheduleBusArrival()
    {
        // Bus arrival is handled by BusArrivalManager
        // Just ensure timing is coordinated
        if (BusArrivalManager.Instance != null)
        {
            BusArrivalManager.Instance.StartBusSequence();
        }
    }

    #endregion

    #region Helpers

    private Transform GetSpawnPointForType(NPCType type)
    {
        // Delegate to NPCManager's spawn points
        var spawnPointsParent = GameObject.Find("SpawnPoints");
        if (spawnPointsParent == null) return null;

        string spawnName = type switch
        {
            NPCType.Pedestrian => "PedestrianSpawn",
            NPCType.OldLady => "OldLadySpawn",
            NPCType.Homeless => "HomelessSpawn",
            NPCType.Criminal => "CriminalSpawn",
            NPCType.BusDriver => "BusStop",
            _ => null
        };

        return spawnName != null ? spawnPointsParent.transform.Find(spawnName) : null;
    }

    /// <summary>
    /// Gets the current encounter NPC for query purposes.
    /// </summary>
    public NPCBase GetCurrentEncounterNPC()
    {
        activeEncounterNPCs.TryGetValue(currentEncounterNPC, out NPCBase npc);
        return npc;
    }

    /// <summary>
    /// Checks if scenario pacing is in a key encounter.
    /// </summary>
    public bool IsInKeyEncounter => isInKeyEncounter;

    /// <summary>
    /// Gets elapsed time since scenario start.
    /// </summary>
    public float ScenarioElapsedTime => isScenarioActive ? Time.time - scenarioStartTime : 0f;

    /// <summary>
    /// Manually signals that an encounter has resolved.
    /// </summary>
    public void SignalEncounterResolved(NPCType type)
    {
        if (activeEncounterNPCs.ContainsKey(type))
        {
            isInKeyEncounter = false;

            // Resume ambient spawns if they were paused
            if (!timingConfig.allowAmbientDuringEncounters)
            {
                StartAmbientSpawns();
            }

            Debug.Log($"[NPCPacingManager] Encounter resolved: {type}");
        }
    }

    /// <summary>
    /// Updates the movement state of an encounter NPC (affects walk speed).
    /// </summary>
    public void UpdateNPCMovementState(NPCType type, NPCMovementState state)
    {
        if (activeEncounterNPCs.TryGetValue(type, out NPCBase npc))
        {
            float speed = timingConfig.GetWalkSpeed(type, state);

            var animator = npc.NPCAnimator;
            if (animator != null)
            {
                animator.SetFloat("WalkSpeed", speed);
            }

            var agent = npc.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.speed = speed;
            }

            Debug.Log($"[NPCPacingManager] Updated {type} to {state} state (speed: {speed})");
        }
    }

    #endregion
}
