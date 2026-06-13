using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages lifecycle of all NPC instances in the scene.
///
/// Per TDD Section 4.1:
/// "The NPC Manager is responsible for spawning, despawning, and lifecycle
/// management of all NPC instances. It subscribes to the Scenario State Machine's
/// state-change events and spawns or despawns NPCs according to the scenario timeline."
/// </summary>
public class NPCManager : MonoBehaviour
{
    public static NPCManager Instance { get; private set; }

    [Header("NPC Prefabs")]
    [SerializeField] private GameObject pedestrianPrefab;
    [SerializeField] private GameObject oldLadyPrefab;
    [SerializeField] private GameObject oldLadySittingPrefab; // added
    [SerializeField] private GameObject homelessPrefab;
    [SerializeField] private GameObject criminalPrefab;
    [SerializeField] private GameObject busDriverPrefab;

    [Header("Prop Prefabs")]
    [SerializeField] private GameObject pursePrefab;

    /// <summary>
    /// The purse prefab for the old lady. Used by OldLadyNPC.SpawnPurse().
    /// </summary>
    public GameObject PursePrefab => pursePrefab;

    [Header("Spawn Points")]
    [SerializeField] private Transform pedestrianSpawn;
    [SerializeField] private Transform pedestrianExit;
    [SerializeField] private Transform oldLadySpawn;
    [SerializeField] private Transform homelessSpawn;
    [SerializeField] private Transform criminalSpawn;
    [SerializeField] private Transform criminalExit;
    [SerializeField] private Transform busDriverSpawn;

    [Header("Settings")]
    [SerializeField] private int maxVisibleNPCs = 4;

    [Header("Active NPCs")]
    [SerializeField] private List<NPCBase> activeNPCs = new List<NPCBase>();

    // NPC registry
    private Dictionary<string, NPCBase> npcRegistry = new Dictionary<string, NPCBase>();

    // Public access
    public IReadOnlyList<NPCBase> ActiveNPCs => activeNPCs.AsReadOnly();
    public int ActiveNPCCount => activeNPCs.Count;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        EnsureAudioLoaderExists();
        FindSpawnPoints();
        SubscribeToScenarioEvents();
    }

    /// <summary>
    /// Ensures NPCAudioLoader exists for NPC voice lines.
    /// </summary>
    private void EnsureAudioLoaderExists()
    {
        if (NPCAudioLoader.Instance == null)
        {
            var loaderObj = new GameObject("NPCAudioLoader");
            loaderObj.AddComponent<NPCAudioLoader>();
            DontDestroyOnLoad(loaderObj);
            Debug.Log("[NPCManager] Created NPCAudioLoader");
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromScenarioEvents();
    }

    private void FindSpawnPoints()
    {
        // Auto-find spawn points if not assigned
        var spawnPointsParent = GameObject.Find("SpawnPoints");
        if (spawnPointsParent == null) return;

        if (pedestrianSpawn == null)
            pedestrianSpawn = spawnPointsParent.transform.Find("PedestrianSpawn");
        if (pedestrianExit == null)
            pedestrianExit = spawnPointsParent.transform.Find("PedestrianExit");
        if (oldLadySpawn == null)
            oldLadySpawn = spawnPointsParent.transform.Find("OldLadySpawn");
        if (homelessSpawn == null)
            homelessSpawn = spawnPointsParent.transform.Find("HomelessSpawn");
        if (criminalSpawn == null)
            criminalSpawn = spawnPointsParent.transform.Find("CriminalSpawn");
        if (criminalExit == null)
            criminalExit = spawnPointsParent.transform.Find("CriminalExit");
        if (busDriverSpawn == null)
            busDriverSpawn = spawnPointsParent.transform.Find("BusStop");
    }

    private void SubscribeToScenarioEvents()
    {
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void UnsubscribeFromScenarioEvents()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        Debug.Log($"[TRACE1][NPCManager] State changed: {e.PreviousState} -> {e.NewState}");

        // Spawn/despawn NPCs based on scenario state
        switch (e.NewState)
        {
            case ScenarioState.Pedestrian:
                Debug.Log($"[TRACE1][NPCManager] Pedestrian state entered. Prefab={(pedestrianPrefab != null ? pedestrianPrefab.name : "NULL")}, SpawnPoint={(pedestrianSpawn != null ? pedestrianSpawn.name : "NULL")}");
                SpawnNPC(NPCType.Pedestrian);
                break;

            case ScenarioState.OldLadyArrival:
                Debug.Log("[NPCManager] Spawning OldLady...");
                SpawnNPC(NPCType.OldLady);
                break;

            case ScenarioState.Phase1_SocialViolence:
                Debug.Log($"[TRACE1][NPCManager] Phase1_SocialViolence: Spawning Homeless. " +
                          $"Prefab={(homelessPrefab != null ? homelessPrefab.name : "NULL")}, " +
                          $"SpawnPoint={(homelessSpawn != null ? homelessSpawn.name : "NULL")}");
                SpawnNPC(NPCType.Homeless);
                break;

            case ScenarioState.Phase1_Resolution:
                // Homeless exits during this phase
                break;

            case ScenarioState.Phase2_CriminalEntry:
                Debug.Log("[TRACE1][NPCManager] Phase2_CriminalEntry: Spawning Criminal");
                SpawnNPC(NPCType.Criminal);
                break;

            case ScenarioState.Phase3_PhysicalDefense:
                // Spawn criminal for Phase 3 - returns aggressively
                Debug.Log("[NPCManager] Phase 3: Spawning Criminal for physical defense...");
                SpawnNPC(NPCType.Criminal);
                break;

            case ScenarioState.BusArrival:
                SpawnNPC(NPCType.BusDriver);
                break;
        }
    }

    #region Spawn/Despawn

    /// <summary>
    /// Spawns an NPC of the specified type.
    /// </summary>
    public NPCBase SpawnNPC(NPCType type)
    {
        // Check max NPCs limit
        if (activeNPCs.Count >= maxVisibleNPCs)
        {
            Debug.LogWarning($"[NPCManager] Max NPCs ({maxVisibleNPCs}) reached. Consider despawning first.");
        }

        GameObject prefab = GetPrefabForType(type);
        Transform spawnPoint = GetSpawnPointForType(type);

        if (prefab == null)
        {
            // Check if this is a destroyed reference vs never assigned
            Debug.LogError($"[NPCManager] No prefab assigned for {type}. " +
                          $"Checking all prefabs - Pedestrian: {pedestrianPrefab}, OldLady: {oldLadyPrefab}, " +
                          $"Homeless: {homelessPrefab}, Criminal: {criminalPrefab}, BusDriver: {busDriverPrefab}");
            return null;
        }

        Vector3 position = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        Quaternion rotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        GameObject npcObj = Instantiate(prefab, position, rotation, transform);
        npcObj.SetActive(true); // Enable since placeholder may be disabled
        NPCBase npc = npcObj.GetComponent<NPCBase>();

        if (npc == null)
        {
            Debug.LogError($"[NPCManager] Spawned prefab has no NPCBase component: {type}");
            Destroy(npcObj);
            return null;
        }

        // Register and activate
        activeNPCs.Add(npc);
        npcRegistry[npc.NPCId] = npc;
        npc.Activate();

        // Scale NPC relative to player height
        ApplyPlayerRelativeScale(npc, type);

        // Hand off sitting prefab to OldLadyNPC
        if (type == NPCType.OldLady)
        {
            var oldLady = npc as OldLadyNPC;
            if (oldLady != null)
                oldLady.SetSittingPrefab(oldLadySittingPrefab);
        }

        Debug.Log($"[NPCManager] Spawned {type} at {position}");

        return npc;
    }

    /// <summary>
    /// Despawns an NPC by reference.
    /// </summary>
    public void DespawnNPC(NPCBase npc)
    {
        if (npc == null) return;

        npc.Deactivate();
        activeNPCs.Remove(npc);
        npcRegistry.Remove(npc.NPCId);

        Debug.Log($"[NPCManager] Despawned {npc.Type}");

        Destroy(npc.gameObject);
    }

    /// <summary>
    /// Despawns an NPC by ID.
    /// </summary>
    public void DespawnNPC(string npcId)
    {
        if (npcRegistry.TryGetValue(npcId, out NPCBase npc))
        {
            DespawnNPC(npc);
        }
    }

    /// <summary>
    /// Despawns all NPCs of a type.
    /// </summary>
    public void DespawnAllOfType(NPCType type)
    {
        var toRemove = activeNPCs.FindAll(n => n.Type == type);
        foreach (var npc in toRemove)
        {
            DespawnNPC(npc);
        }
    }

    /// <summary>
    /// Despawns all active NPCs.
    /// </summary>
    public void DespawnAll()
    {
        var allNPCs = new List<NPCBase>(activeNPCs);
        foreach (var npc in allNPCs)
        {
            DespawnNPC(npc);
        }
    }

    #endregion

    #region Lookup

    /// <summary>
    /// Gets an NPC by ID.
    /// </summary>
    public NPCBase GetNPC(string npcId)
    {
        npcRegistry.TryGetValue(npcId, out NPCBase npc);
        return npc;
    }

    /// <summary>
    /// Gets the first NPC of a type.
    /// </summary>
    public NPCBase GetNPCOfType(NPCType type)
    {
        return activeNPCs.Find(n => n.Type == type);
    }

    /// <summary>
    /// Gets all NPCs of a type.
    /// </summary>
    public List<NPCBase> GetAllOfType(NPCType type)
    {
        return activeNPCs.FindAll(n => n.Type == type);
    }

    /// <summary>
    /// Gets the closest NPC to the player.
    /// </summary>
    public NPCBase GetClosestNPC()
    {
        NPCBase closest = null;
        float closestDist = float.MaxValue;

        foreach (var npc in activeNPCs)
        {
            float dist = npc.GetDistanceToPlayer();
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = npc;
            }
        }

        return closest;
    }

    /// <summary>
    /// Gets NPCs within a radius of the player.
    /// </summary>
    public List<NPCBase> GetNPCsInRadius(float radius)
    {
        return activeNPCs.FindAll(n => n.GetDistanceToPlayer() <= radius);
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Scales NPC relative to player height.
    /// OldLady: 0.8x player height
    /// Pedestrian, Homeless, Criminal: 1.1x player height
    /// </summary>
    private void ApplyPlayerRelativeScale(NPCBase npc, NPCType type)
    {
        float playerHeight = 1.7f; // Default average height

        if (PlayerController.Instance != null)
        {
            float calibrated = PlayerController.Instance.CalibratedPlayerHeight;
            // Only use calibrated height if it's reasonable (1.2m to 2.2m)
            if (calibrated >= 1.2f && calibrated <= 2.2f)
            {
                playerHeight = calibrated;
            }
            else
            {
                Debug.LogWarning($"[NPCManager] CalibratedPlayerHeight ({calibrated:F2}m) out of bounds, using default {playerHeight:F2}m");
            }
        }

        // Determine scale multiplier based on NPC type
        float scaleMultiplier = type switch
        {
            NPCType.OldLady => 0.8f,
            NPCType.Pedestrian => 1.1f,
            NPCType.Homeless => 1.1f,
            NPCType.Criminal => 1.1f,
            _ => 1.0f // BusDriver and others stay at default
        };

        // Calculate scale: (playerHeight * multiplier) / designHeight
        // NPCs are designed for 1.7m average height
        float designHeight = 1.7f;
        float targetHeight = playerHeight * scaleMultiplier;
        float scaleFactor = targetHeight / designHeight;

        // Clamp scale factor to reasonable range
        scaleFactor = Mathf.Clamp(scaleFactor, 0.5f, 1.5f);

        // Store original scale for logging
        Vector3 originalScale = npc.transform.localScale;

        // Multiply existing scale rather than overwrite (preserves prefab proportions)
        npc.transform.localScale = originalScale * scaleFactor;

        Debug.Log($"[NPCManager] Scaled {type}: original={originalScale}, factor={scaleFactor:F2}x, result={npc.transform.localScale} (player: {playerHeight:F2}m)");
    }

    private GameObject GetPrefabForType(NPCType type)
    {
        return type switch
        {
            NPCType.Pedestrian => pedestrianPrefab,
            NPCType.OldLady => oldLadyPrefab,
            NPCType.Homeless => homelessPrefab,
            NPCType.Criminal => criminalPrefab,
            NPCType.BusDriver => busDriverPrefab,
            _ => null
        };
    }

    private Transform GetSpawnPointForType(NPCType type)
    {
        return type switch
        {
            NPCType.Pedestrian => pedestrianSpawn,
            NPCType.OldLady => oldLadySpawn,
            NPCType.Homeless => homelessSpawn,
            NPCType.Criminal => criminalSpawn,
            NPCType.BusDriver => busDriverSpawn,
            _ => null
        };
    }

    /// <summary>
    /// Gets the exit point for an NPC type.
    /// </summary>
    public Transform GetExitPointForType(NPCType type)
    {
        return type switch
        {
            NPCType.Pedestrian => pedestrianExit,
            NPCType.Criminal => criminalExit,
            _ => null
        };
    }

    #endregion

    #region Editor Helpers

    /// <summary>
    /// Finds scene placeholder NPCs and converts them to managed NPCs.
    /// Call this in editor or at scene start.
    /// </summary>
    [ContextMenu("Find Scene NPCs")]
    public void FindSceneNPCs()
    {
        var sceneNPCs = FindObjectsByType<NPCBase>(FindObjectsInactive.Exclude);

        foreach (var npc in sceneNPCs)
        {
            if (!activeNPCs.Contains(npc))
            {
                activeNPCs.Add(npc);
                npcRegistry[npc.NPCId] = npc;
                Debug.Log($"[NPCManager] Registered scene NPC: {npc.NPCId}");
            }
        }
    }

    #endregion
}
