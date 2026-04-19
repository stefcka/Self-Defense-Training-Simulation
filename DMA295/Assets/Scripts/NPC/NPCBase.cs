using UnityEngine;

/// <summary>
/// Base class for all NPCs in StandGuard VR.
///
/// Per TDD Section 4.1:
/// "Each NPC prefab contains: a skinned mesh renderer with LOD,
/// a Mecanim Animator Controller, an AudioSource configured for
/// the Meta Spatializer, a collision volume for player proximity
/// detection, and a behavior component."
/// </summary>
public abstract class NPCBase : MonoBehaviour
{
    [Header("NPC Identity")]
    [SerializeField] protected string npcId;
    [SerializeField] protected NPCType npcType;

    [Header("References")]
    [SerializeField] protected Animator animator;
    [SerializeField] protected AudioSource audioSource;
    [SerializeField] protected Transform headBone;

    [Header("Prefab Source")]
    [SerializeField] protected GameObject sourcePrefab;

    [Header("State")]
    [SerializeField] protected string currentState = "Idle";
    [SerializeField] protected bool isActive = false;

    [Header("Proximity Detection")]
    [SerializeField] protected float proximityRadius = 5f;
    [SerializeField] protected float dangerRadius = 1.2f; // ~4 feet

    // Static tracking for debugging NPC destruction
    public static event System.Action<NPCBase, string> OnNPCDestroying;

    // Public properties
    public string NPCId => npcId;
    public NPCType Type => npcType;
    public string CurrentState => currentState;
    public bool IsActive => isActive;
    public Animator NPCAnimator => animator;
    public AudioSource NPCAudioSource => audioSource;
    public GameObject SourcePrefab => sourcePrefab;

    /// <summary>
    /// Sets the source prefab reference. Called by NPCManager after instantiation.
    /// </summary>
    public void SetSourcePrefab(GameObject prefab)
    {
        sourcePrefab = prefab;
    }

    // Events
    public event System.Action<string, string> OnStateChanged;
    public event System.Action<NPCBase, float> OnPlayerProximityChanged;

    // Cached references
    protected Transform playerHead;
    protected float lastPlayerDistance = float.MaxValue;

    protected virtual void Awake()
    {
        // Auto-assign components if not set
        if (animator == null)
            animator = GetComponent<Animator>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // Generate ID if not set
        if (string.IsNullOrEmpty(npcId))
            npcId = $"{npcType}_{System.Guid.NewGuid().ToString().Substring(0, 8)}";
    }

    protected virtual void Start()
    {
        // Find player head if not already set (may have been set earlier in Activate)
        FindPlayerHead();
    }

    /// <summary>
    /// Finds and caches the player head transform.
    /// Can be called from Activate() or Start() - whichever runs first.
    /// </summary>
    protected void FindPlayerHead()
    {
        if (playerHead != null) return; // Already found

        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            playerHead = HandTrackingState.Instance.HeadTransform;
            Debug.Log($"[{npcType}] Found playerHead via HandTrackingState: {playerHead.name}");
        }
        else
        {
            // Fallback: find CenterEyeAnchor directly
            var centerEye = GameObject.Find("CenterEyeAnchor");
            if (centerEye != null)
            {
                playerHead = centerEye.transform;
                Debug.Log($"[{npcType}] Found playerHead via CenterEyeAnchor: {playerHead.name}");
            }
            else
            {
                // Final fallback: main camera
                var camera = Camera.main;
                if (camera != null)
                {
                    playerHead = camera.transform;
                    Debug.Log($"[{npcType}] Found playerHead via Camera.main: {playerHead.name}");
                }
                else
                {
                    Debug.LogWarning($"[{npcType}] Could not find player head!");
                }
            }
        }
    }

    protected virtual void Update()
    {
        if (!isActive) return;

        UpdateProximity();
        UpdateBehavior();
    }

    #region Proximity

    protected virtual void UpdateProximity()
    {
        if (playerHead == null) return;

        float distance = Vector3.Distance(transform.position, playerHead.position);

        // Notify if distance changed significantly
        if (Mathf.Abs(distance - lastPlayerDistance) > 0.1f)
        {
            OnPlayerProximityChanged?.Invoke(this, distance);
            lastPlayerDistance = distance;
        }
    }

    /// <summary>
    /// Gets the distance to the player.
    /// </summary>
    public float GetDistanceToPlayer()
    {
        if (playerHead == null) return float.MaxValue;
        return Vector3.Distance(transform.position, playerHead.position);
    }

    /// <summary>
    /// Gets the distance zone the player is in relative to this NPC.
    /// </summary>
    public NPCDistanceZone GetPlayerDistanceZone()
    {
        float distance = GetDistanceToPlayer();

        if (distance < dangerRadius)
            return NPCDistanceZone.Red;
        else if (distance < dangerRadius * 1.5f)
            return NPCDistanceZone.Yellow;
        else if (distance < proximityRadius)
            return NPCDistanceZone.Green;
        else
            return NPCDistanceZone.Outside;
    }

    /// <summary>
    /// Checks if the player is looking at this NPC.
    /// </summary>
    public bool IsPlayerLookingAt(float coneAngle = 45f)
    {
        if (playerHead == null) return false;

        Vector3 toNPC = (GetHeadPosition() - playerHead.position).normalized;
        float angle = Vector3.Angle(playerHead.forward, toNPC);

        return angle <= coneAngle;
    }

    #endregion

    #region State Management

    /// <summary>
    /// Changes the NPC's state.
    /// </summary>
    protected virtual void ChangeState(string newState)
    {
        if (currentState == newState) return;

        string previousState = currentState;
        currentState = newState;

        OnStateChanged?.Invoke(previousState, newState);

        EventBus.Publish(new NPCStateChangedEvent
        {
            NPCId = npcId,
            PreviousState = previousState,
            NewState = newState,
            Timestamp = Time.time
        });

        OnStateEnter(newState);
    }

    /// <summary>
    /// Called when entering a new state.
    /// Override in derived classes.
    /// </summary>
    protected virtual void OnStateEnter(string state) { }

    /// <summary>
    /// Updates NPC behavior based on current state.
    /// Override in derived classes.
    /// </summary>
    protected abstract void UpdateBehavior();

    #endregion

    #region Activation

    /// <summary>
    /// Activates the NPC.
    /// </summary>
    public virtual void Activate()
    {
        isActive = true;
        gameObject.SetActive(true);

        // Find player head early - Start() may not have run yet when NPCManager calls Activate()
        FindPlayerHead();

        EventBus.Publish(new NPCSpawnedEvent
        {
            NPCId = npcId,
            Type = npcType,
            Position = transform.position
        });
    }

    /// <summary>
    /// Deactivates the NPC.
    /// </summary>
    public virtual void Deactivate()
    {
        Debug.Log($"[{npcType}] Deactivate() called");
        Debug.Log($"[{npcType}] Deactivate stack trace:\n{System.Environment.StackTrace}");

        isActive = false;

        EventBus.Publish(new NPCDespawnedEvent
        {
            NPCId = npcId,
            Type = npcType
        });

        gameObject.SetActive(false);
    }

    protected virtual void OnDisable()
    {
        // This runs when the object is disabled or being destroyed
        Debug.Log($"[{npcType}] OnDisable() called for {npcId}, isActive={isActive}");
        Debug.Log($"[{npcType}] OnDisable stack trace:\n{System.Environment.StackTrace}");

        // Fire static event for external tracking
        OnNPCDestroying?.Invoke(this, System.Environment.StackTrace);
    }

    protected virtual void OnDestroy()
    {
        Debug.Log($"[{npcType}] OnDestroy() called for {npcId}");
        Debug.Log($"[{npcType}] OnDestroy stack trace:\n{System.Environment.StackTrace}");
    }

    /// <summary>
    /// Resets the NPC state for pooling.
    /// Override in derived classes to reset specific state.
    /// </summary>
    public virtual void ResetState()
    {
        // Reset base state
        currentState = "Idle";
        lastPlayerDistance = float.MaxValue;

        // Reset transform
        transform.localScale = Vector3.one;

        // Reset animator
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        // Stop audio
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }

        Debug.Log($"[NPCBase] Reset state for {npcId}");
    }

    #endregion

    #region Position Helpers

    /// <summary>
    /// Gets the NPC's head position for gaze detection.
    /// </summary>
    public virtual Vector3 GetHeadPosition()
    {
        if (headBone != null)
            return headBone.position;

        // Approximate head position if no bone assigned
        return transform.position + Vector3.up * 1.6f;
    }

    /// <summary>
    /// Makes the NPC look at the player.
    /// </summary>
    public virtual void LookAtPlayer()
    {
        if (playerHead == null) return;

        Vector3 lookDir = playerHead.position - transform.position;
        lookDir.y = 0; // Keep upright
        if (lookDir != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }

    /// <summary>
    /// Gets the direction to the player.
    /// </summary>
    public Vector3 GetDirectionToPlayer()
    {
        if (playerHead == null) return Vector3.forward;
        return (playerHead.position - transform.position).normalized;
    }

    #endregion

    #region Animation

    // Cache to track which missing parameters we've already warned about
    private System.Collections.Generic.HashSet<string> _warnedMissingParams = new System.Collections.Generic.HashSet<string>();

    /// <summary>
    /// Checks if the animator has a parameter with the given name.
    /// </summary>
    private bool HasAnimatorParameter(string param)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return false;

        foreach (var p in animator.parameters)
        {
            if (p.name == param)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Logs a warning for a missing animator parameter (only once per parameter).
    /// </summary>
    private void WarnMissingAnimatorParam(string param)
    {
        if (_warnedMissingParams.Contains(param))
            return;

        _warnedMissingParams.Add(param);
        Debug.LogWarning($"[{npcType}] Animator parameter '{param}' not found");
    }

    /// <summary>
    /// Sets an animator bool parameter. Logs warning once if parameter doesn't exist.
    /// </summary>
    protected void SetAnimatorBool(string param, bool value)
    {
        if (animator == null) return;

        if (!HasAnimatorParameter(param))
        {
            WarnMissingAnimatorParam(param);
            return;
        }
        animator.SetBool(param, value);
    }

    /// <summary>
    /// Sets an animator float parameter. Logs warning once if parameter doesn't exist.
    /// </summary>
    protected void SetAnimatorFloat(string param, float value)
    {
        if (animator == null) return;

        if (!HasAnimatorParameter(param))
        {
            WarnMissingAnimatorParam(param);
            return;
        }
        animator.SetFloat(param, value);
    }

    /// <summary>
    /// Sets an animator trigger. Logs warning once if parameter doesn't exist.
    /// </summary>
    protected void SetAnimatorTrigger(string param)
    {
        if (animator == null) return;

        if (!HasAnimatorParameter(param))
        {
            WarnMissingAnimatorParam(param);
            return;
        }
        animator.SetTrigger(param);
    }

    #endregion

    #region Audio

    /// <summary>
    /// Plays a voice line.
    /// </summary>
    public virtual void Speak(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
        }
    }

    /// <summary>
    /// Stops any current speech.
    /// </summary>
    public virtual void StopSpeaking()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    public bool IsSpeaking => audioSource != null && audioSource.isPlaying;

    #endregion

    protected virtual void OnDrawGizmosSelected()
    {
        // Draw proximity zones
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, proximityRadius);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, dangerRadius * 1.5f);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, dangerRadius);

        // Draw head position
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(GetHeadPosition(), 0.1f);
    }
}

/// <summary>
/// Distance zones relative to an NPC (color-coded per Cooper system).
/// </summary>
public enum NPCDistanceZone
{
    Outside, // Beyond interaction range
    Green,   // 6-10 feet, conversation distance
    Yellow,  // 4-6 feet, reactionary gap
    Red      // < 4 feet, danger zone
}
