using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Generic object pooling system optimized for NPC spawning and despawning.
/// Supports pre-warming pools, automatic expansion, and clean reset of pooled objects.
///
/// Per Issue #9:
/// "Implement a generic object pooling system optimized for NPC spawning and despawning.
/// Support pre-warming pools, automatic expansion, and clean reset of pooled objects.
/// NPCs must fully reset state (animations, audio, position) when returned to pool."
/// </summary>
/// <typeparam name="T">The MonoBehaviour type to pool.</typeparam>
public class ObjectPool<T> where T : MonoBehaviour
{
    private readonly GameObject prefab;
    private readonly Transform parent;
    private readonly Stack<T> available;
    private readonly HashSet<T> inUse;
    private readonly Action<T> onGet;
    private readonly Action<T> onRelease;
    private readonly Action<T> onDestroy;
    private readonly int maxSize;
    private readonly bool autoExpand;

    public int CountAvailable => available.Count;
    public int CountInUse => inUse.Count;
    public int CountTotal => CountAvailable + CountInUse;

    /// <summary>
    /// Creates a new object pool.
    /// </summary>
    /// <param name="prefab">The prefab to instantiate.</param>
    /// <param name="parent">Optional parent transform for pooled objects.</param>
    /// <param name="initialSize">Number of objects to pre-warm.</param>
    /// <param name="maxSize">Maximum pool size (0 = unlimited).</param>
    /// <param name="autoExpand">Whether to create new objects when pool is empty.</param>
    /// <param name="onGet">Called when an object is retrieved from the pool.</param>
    /// <param name="onRelease">Called when an object is returned to the pool.</param>
    /// <param name="onDestroy">Called when an object is destroyed.</param>
    public ObjectPool(
        GameObject prefab,
        Transform parent = null,
        int initialSize = 5,
        int maxSize = 0,
        bool autoExpand = true,
        Action<T> onGet = null,
        Action<T> onRelease = null,
        Action<T> onDestroy = null)
    {
        this.prefab = prefab ?? throw new ArgumentNullException(nameof(prefab));
        this.parent = parent;
        this.maxSize = maxSize;
        this.autoExpand = autoExpand;
        this.onGet = onGet;
        this.onRelease = onRelease;
        this.onDestroy = onDestroy;

        available = new Stack<T>(initialSize);
        inUse = new HashSet<T>();

        // Pre-warm the pool
        PreWarm(initialSize);
    }

    /// <summary>
    /// Pre-warms the pool by creating objects ahead of time.
    /// </summary>
    public void PreWarm(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (maxSize > 0 && CountTotal >= maxSize)
                break;

            T obj = CreateInstance();
            obj.gameObject.SetActive(false);
            available.Push(obj);
        }

        Debug.Log($"[ObjectPool<{typeof(T).Name}>] Pre-warmed {count} objects");
    }

    /// <summary>
    /// Gets an object from the pool.
    /// </summary>
    /// <param name="position">Optional spawn position.</param>
    /// <param name="rotation">Optional spawn rotation.</param>
    /// <returns>The pooled object, or null if pool is exhausted and autoExpand is false.</returns>
    public T Get(Vector3? position = null, Quaternion? rotation = null)
    {
        T obj;

        if (available.Count > 0)
        {
            obj = available.Pop();
        }
        else if (autoExpand && (maxSize == 0 || CountTotal < maxSize))
        {
            obj = CreateInstance();
            Debug.Log($"[ObjectPool<{typeof(T).Name}>] Auto-expanded pool to {CountTotal} objects");
        }
        else
        {
            Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Pool exhausted (max: {maxSize})");
            return null;
        }

        // Set position and rotation
        if (position.HasValue)
            obj.transform.position = position.Value;
        if (rotation.HasValue)
            obj.transform.rotation = rotation.Value;

        obj.gameObject.SetActive(true);
        inUse.Add(obj);

        // Call get callback
        onGet?.Invoke(obj);

        return obj;
    }

    /// <summary>
    /// Returns an object to the pool.
    /// </summary>
    public void Release(T obj)
    {
        if (obj == null) return;

        if (!inUse.Contains(obj))
        {
            Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Tried to release object not from this pool");
            return;
        }

        inUse.Remove(obj);

        // Call release callback (for cleanup/reset)
        onRelease?.Invoke(obj);

        obj.gameObject.SetActive(false);

        // Move back to parent
        if (parent != null)
            obj.transform.SetParent(parent);

        available.Push(obj);
    }

    /// <summary>
    /// Releases all objects currently in use.
    /// </summary>
    public void ReleaseAll()
    {
        var inUseList = new List<T>(inUse);
        foreach (var obj in inUseList)
        {
            Release(obj);
        }
    }

    /// <summary>
    /// Destroys all pooled objects and clears the pool.
    /// </summary>
    public void Clear()
    {
        // Release all in-use objects first
        ReleaseAll();

        // Destroy all available objects
        while (available.Count > 0)
        {
            T obj = available.Pop();
            onDestroy?.Invoke(obj);
            if (obj != null && obj.gameObject != null)
            {
                // Use DestroyImmediate in edit mode, Destroy in play mode
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(obj.gameObject);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(obj.gameObject);
                }
            }
        }

        available.Clear();
        inUse.Clear();

        Debug.Log($"[ObjectPool<{typeof(T).Name}>] Pool cleared");
    }

    private T CreateInstance()
    {
        GameObject go = UnityEngine.Object.Instantiate(prefab, parent);
        T component = go.GetComponent<T>();

        if (component == null)
        {
            Debug.LogError($"[ObjectPool<{typeof(T).Name}>] Prefab missing required component");
            UnityEngine.Object.Destroy(go);
            return null;
        }

        return component;
    }
}

/// <summary>
/// Specialized interface for poolable objects.
/// Implement this to enable automatic state reset when pooled.
/// </summary>
public interface IPoolable
{
    /// <summary>
    /// Called when the object is retrieved from the pool.
    /// Use this to initialize the object for use.
    /// </summary>
    void OnSpawn();

    /// <summary>
    /// Called when the object is returned to the pool.
    /// Use this to reset all state (animations, audio, position, etc.).
    /// </summary>
    void OnDespawn();
}

/// <summary>
/// Manager for multiple object pools, organized by prefab type.
/// Provides a centralized interface for pooling different object types.
/// </summary>
public class ObjectPoolManager : MonoBehaviour
{
    public static ObjectPoolManager Instance { get; private set; }

    [Header("Pool Settings")]
    [SerializeField] private int defaultPoolSize = 5;
    [SerializeField] private int maxPoolSize = 20;
    [SerializeField] private bool autoExpand = true;

    private Dictionary<string, object> pools = new Dictionary<string, object>();
    private Transform poolContainer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Create container for pooled objects
        poolContainer = new GameObject("PooledObjects").transform;
        poolContainer.SetParent(transform);
    }

    /// <summary>
    /// Gets or creates a pool for the specified prefab.
    /// </summary>
    public ObjectPool<T> GetPool<T>(GameObject prefab) where T : MonoBehaviour
    {
        string key = prefab.name;

        if (!pools.TryGetValue(key, out object poolObj))
        {
            // Create container for this pool type
            Transform typeContainer = new GameObject($"Pool_{key}").transform;
            typeContainer.SetParent(poolContainer);

            // Create pool with IPoolable support
            var pool = new ObjectPool<T>(
                prefab,
                typeContainer,
                defaultPoolSize,
                maxPoolSize,
                autoExpand,
                onGet: OnObjectGet,
                onRelease: OnObjectRelease<T>
            );

            pools[key] = pool;
            poolObj = pool;

            Debug.Log($"[ObjectPoolManager] Created pool for {key}");
        }

        return (ObjectPool<T>)poolObj;
    }

    /// <summary>
    /// Gets an object from the appropriate pool.
    /// </summary>
    public T Get<T>(GameObject prefab, Vector3? position = null, Quaternion? rotation = null) where T : MonoBehaviour
    {
        var pool = GetPool<T>(prefab);
        return pool.Get(position, rotation);
    }

    /// <summary>
    /// Returns an object to its pool.
    /// </summary>
    public void Release<T>(T obj, GameObject prefab) where T : MonoBehaviour
    {
        string key = prefab.name;
        if (pools.TryGetValue(key, out object poolObj))
        {
            ((ObjectPool<T>)poolObj).Release(obj);
        }
        else
        {
            Debug.LogWarning($"[ObjectPoolManager] No pool found for {key}");
            Destroy(obj.gameObject);
        }
    }

    /// <summary>
    /// Pre-warms a pool with the specified number of objects.
    /// </summary>
    public void PreWarm<T>(GameObject prefab, int count) where T : MonoBehaviour
    {
        var pool = GetPool<T>(prefab);
        pool.PreWarm(count);
    }

    /// <summary>
    /// Clears all pools.
    /// </summary>
    public void ClearAll()
    {
        foreach (var pool in pools.Values)
        {
            // Use reflection to call Clear on the generic pool
            var clearMethod = pool.GetType().GetMethod("Clear");
            clearMethod?.Invoke(pool, null);
        }
        pools.Clear();
    }

    /// <summary>
    /// Gets statistics for a specific pool.
    /// </summary>
    public (int available, int inUse, int total) GetPoolStats<T>(GameObject prefab) where T : MonoBehaviour
    {
        string key = prefab.name;
        if (pools.TryGetValue(key, out object poolObj))
        {
            var pool = (ObjectPool<T>)poolObj;
            return (pool.CountAvailable, pool.CountInUse, pool.CountTotal);
        }
        return (0, 0, 0);
    }

    private void OnObjectGet<T>(T obj) where T : MonoBehaviour
    {
        if (obj is IPoolable poolable)
        {
            poolable.OnSpawn();
        }
    }

    private void OnObjectRelease<T>(T obj) where T : MonoBehaviour
    {
        if (obj is IPoolable poolable)
        {
            poolable.OnDespawn();
        }

        // Reset common state
        ResetObjectState(obj);
    }

    private void ResetObjectState<T>(T obj) where T : MonoBehaviour
    {
        // Reset transform
        obj.transform.localScale = Vector3.one;

        // Reset animator if present
        var animator = obj.GetComponent<Animator>();
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        // Stop all audio sources
        var audioSources = obj.GetComponentsInChildren<AudioSource>();
        foreach (var source in audioSources)
        {
            source.Stop();
        }

        // Reset rigidbody if present
        var rb = obj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}

/// <summary>
/// NPC-specific pool extension that handles NPC lifecycle.
/// </summary>
public class NPCPool
{
    private ObjectPool<NPCBase> pool;
    private NPCType npcType;

    public NPCPool(GameObject prefab, NPCType type, Transform parent, int initialSize = 3)
    {
        npcType = type;
        pool = new ObjectPool<NPCBase>(
            prefab,
            parent,
            initialSize,
            maxSize: 10,
            autoExpand: true,
            onGet: OnNPCGet,
            onRelease: OnNPCRelease
        );
    }

    public NPCBase Get(Vector3 position, Quaternion rotation)
    {
        return pool.Get(position, rotation);
    }

    public void Release(NPCBase npc)
    {
        pool.Release(npc);
    }

    public void ReleaseAll()
    {
        pool.ReleaseAll();
    }

    public void Clear()
    {
        pool.Clear();
    }

    private void OnNPCGet(NPCBase npc)
    {
        if (npc == null) return;

        // Initialize NPC for new spawn
        npc.Activate();
        Debug.Log($"[NPCPool] Spawned {npcType} from pool");
    }

    private void OnNPCRelease(NPCBase npc)
    {
        if (npc == null) return;

        // Full state reset for NPCs
        npc.Deactivate();

        // Reset NPC-specific state
        npc.ResetState();

        Debug.Log($"[NPCPool] Released {npcType} to pool");
    }
}
