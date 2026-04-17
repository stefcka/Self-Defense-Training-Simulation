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
    [SerializeField] private GameObject homelessPrefab;
    [SerializeField] private GameObject criminalPrefab;
    [SerializeField] private GameObject busDriverPrefab;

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
        ResolvePrefabs();
        FindSpawnPoints();
        SubscribeToScenarioEvents();
    }

    /// <summary>
    /// Resolves prefabs for all NPC types using this priority:
    /// 1. Inspector-assigned prefab (if it's a true prefab asset)
    /// 2. Resources folder (Prefabs/NPC/{Type})
    /// 3. Scene placeholder as template (disabled, cloned when spawning)
    /// </summary>
    private void ResolvePrefabs()
    {
        pedestrianPrefab = ResolvePrefab(pedestrianPrefab, NPCType.Pedestrian, "Pedestrian_Placeholder");
        oldLadyPrefab = ResolvePrefab(oldLadyPrefab, NPCType.OldLady, "OldLady_Placeholder");
        homelessPrefab = ResolvePrefab(homelessPrefab, NPCType.Homeless, "Homeless_Placeholder");
        criminalPrefab = ResolvePrefab(criminalPrefab, NPCType.Criminal, "Criminal_Placeholder");
        busDriverPrefab = ResolvePrefab(busDriverPrefab, NPCType.BusDriver, "BusDriver_Placeholder");

        Debug.Log($"[NPCManager] Prefabs resolved - " +
                  $"Pedestrian: {GetPrefabStatus(pedestrianPrefab)}, " +
                  $"OldLady: {GetPrefabStatus(oldLadyPrefab)}, " +
                  $"Homeless: {GetPrefabStatus(homelessPrefab)}, " +
                  $"Criminal: {GetPrefabStatus(criminalPrefab)}, " +
                  $"BusDriver: {GetPrefabStatus(busDriverPrefab)}");
    }

    private string GetPrefabStatus(GameObject prefab)
    {
        if (prefab == null) return "NULL";
        // Scene objects have a valid scene, prefab assets don't
        return prefab.scene.IsValid() ? $"{prefab.name} (template)" : $"{prefab.name} (prefab)";
    }

    private GameObject ResolvePrefab(GameObject inspectorPrefab, NPCType type, string placeholderName)
    {
        // 1. Check if inspector-assigned prefab is a true prefab asset (not a scene object)
        if (inspectorPrefab != null && !inspectorPrefab.scene.IsValid())
        {
            Debug.Log($"[NPCManager] Using inspector-assigned prefab for {type}: {inspectorPrefab.name}");
            DisablePlaceholder(placeholderName);
            return inspectorPrefab;
        }

        // 2. Try loading from Resources
        string resourcePath = $"Prefabs/NPC/{type}";
        GameObject resourcePrefab = Resources.Load<GameObject>(resourcePath);
        if (resourcePrefab != null)
        {
            Debug.Log($"[NPCManager] Loaded prefab from Resources for {type}: {resourcePath}");
            DisablePlaceholder(placeholderName);
            // Also disable inspector-assigned scene object if it exists
            if (inspectorPrefab != null && inspectorPrefab.scene.IsValid())
            {
                inspectorPrefab.SetActive(false);
            }
            return resourcePrefab;
        }

        // 3. Use scene placeholder as template (will be cloned when spawning)
        GameObject placeholder = FindPlaceholderInScene(placeholderName);
        if (placeholder != null)
        {
            placeholder.SetActive(false);
            Debug.Log($"[NPCManager] Using scene placeholder as template for {type}: {placeholderName}");
            return placeholder;
        }

        // 4. Last resort: use inspector-assigned scene object as template
        if (inspectorPrefab != null)
        {
            inspectorPrefab.SetActive(false);
            Debug.Log($"[NPCManager] Using inspector scene object as template for {type}: {inspectorPrefab.name}");
            return inspectorPrefab;
        }

        Debug.LogWarning($"[NPCManager] No prefab, resource, or placeholder found for {type}");
        return null;
    }

    private void DisablePlaceholder(string placeholderName)
    {
        GameObject placeholder = FindPlaceholderInScene(placeholderName);
        if (placeholder != null)
        {
            placeholder.SetActive(false);
        }
    }

    private GameObject FindPlaceholderInScene(string placeholderName)
    {
        // First try active objects (faster)
        GameObject found = GameObject.Find(placeholderName);
        if (found != null) return found;

        // Search all objects including inactive
        var allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (var t in allTransforms)
        {
            // Skip prefab assets - only look at scene objects
            if (!t.gameObject.scene.IsValid()) continue;
            if (t.gameObject.name == placeholderName)
            {
                return t.gameObject;
            }
        }

        return null;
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
        // Spawn/despawn NPCs based on scenario state
        switch (e.NewState)
        {
            case ScenarioState.Pedestrian:
                SpawnNPC(NPCType.Pedestrian);
                break;

            case ScenarioState.OldLadyArrival:
                SpawnNPC(NPCType.OldLady);
                break;

            case ScenarioState.Phase1_SocialViolence:
                SpawnNPC(NPCType.Homeless);
                break;

            case ScenarioState.Phase1_Resolution:
                // Homeless exits during this phase
                break;

            case ScenarioState.Phase2_CriminalEntry:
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

        // Store reference to source prefab for re-instantiation if needed
        npc.SetSourcePrefab(prefab);

        // Register and activate
        activeNPCs.Add(npc);
        npcRegistry[npc.NPCId] = npc;
        npc.Activate();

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
