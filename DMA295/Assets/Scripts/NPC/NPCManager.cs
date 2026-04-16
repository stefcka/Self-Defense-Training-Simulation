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
        FindPlaceholderPrefabs();
        FindSpawnPoints();
        SubscribeToScenarioEvents();
    }

    private void FindPlaceholderPrefabs()
    {
        // Find placeholder objects and extract their source prefabs (or use pre-assigned)
        pedestrianPrefab = ResolvePrefab(pedestrianPrefab, "Pedestrian_Placeholder");
        oldLadyPrefab = ResolvePrefab(oldLadyPrefab, "OldLady_Placeholder");
        homelessPrefab = ResolvePrefab(homelessPrefab, "Homeless_Placeholder");
        criminalPrefab = ResolvePrefab(criminalPrefab, "Criminal_Placeholder");
        busDriverPrefab = ResolvePrefab(busDriverPrefab, "BusDriver_Placeholder");

        // Verify all prefabs resolved
        Debug.Log($"[NPCManager] Prefabs resolved - Pedestrian: {(pedestrianPrefab != null ? pedestrianPrefab.name : "NULL")}, " +
                  $"OldLady: {(oldLadyPrefab != null ? oldLadyPrefab.name : "NULL")}, " +
                  $"Homeless: {(homelessPrefab != null ? homelessPrefab.name : "NULL")}, " +
                  $"Criminal: {(criminalPrefab != null ? criminalPrefab.name : "NULL")}, " +
                  $"BusDriver: {(busDriverPrefab != null ? busDriverPrefab.name : "NULL")}");
    }

    private GameObject ResolvePrefab(GameObject existingPrefab, string placeholderName)
    {
        // Find the placeholder in scene (including inactive objects)
        GameObject placeholder = FindPlaceholderByName(placeholderName);

        // If prefab already assigned, extract source prefab from it and disable it
        if (existingPrefab != null)
        {
            // The assigned "prefab" might be a scene object - extract actual prefab
            GameObject resolved = ExtractSourcePrefab(existingPrefab, placeholderName);

            // Disable the placeholder if it's a different object, or disable the assigned object if it's the placeholder
            if (placeholder != null && placeholder != existingPrefab)
                placeholder.SetActive(false);
            else if (existingPrefab.scene.IsValid()) // It's a scene object, not a prefab asset
                existingPrefab.SetActive(false);

            return resolved;
        }

        // No prefab assigned - try to find and extract from placeholder
        if (placeholder != null)
        {
            placeholder.SetActive(false);
            return ExtractSourcePrefab(placeholder, placeholderName);
        }

        Debug.LogWarning($"[NPCManager] No prefab or placeholder found for {placeholderName}");
        return null;
    }

    private GameObject FindPlaceholderByName(string placeholderName)
    {
        // First try active objects (faster)
        GameObject found = GameObject.Find(placeholderName);
        if (found != null) return found;

        // Search all objects including inactive
        var allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (var t in allTransforms)
        {
            // Skip prefabs and non-scene objects
            if (!t.gameObject.scene.IsValid()) continue;
            if (t.gameObject.name == placeholderName)
            {
                Debug.Log($"[NPCManager] Found inactive placeholder: {placeholderName}");
                return t.gameObject;
            }
        }

        return null;
    }

    private GameObject ExtractSourcePrefab(GameObject sceneObject, string context)
    {
#if UNITY_EDITOR
        // In editor, extract the source prefab from the prefab instance
        GameObject sourcePrefab = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(sceneObject);
        if (sourcePrefab != null)
        {
            Debug.Log($"[NPCManager] Extracted source prefab for {context}: {sourcePrefab.name}");
            return sourcePrefab;
        }
#endif

        // Fallback: use the scene object as template (works for Instantiate but no prefab link)
        if (sceneObject.scene.IsValid())
        {
            Debug.Log($"[NPCManager] Using scene object as template for {context}");
        }
        return sceneObject;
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
