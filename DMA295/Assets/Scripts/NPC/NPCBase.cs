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

    [Header("State")]
    [SerializeField] protected string currentState = "Idle";
    [SerializeField] protected bool isActive = false;

    [Header("Proximity Detection")]
    [SerializeField] protected float proximityRadius = 5f;
    [SerializeField] protected float dangerRadius = 1.2f; // ~4 feet

    // Public properties
    public string NPCId => npcId;
    public NPCType Type => npcType;
    public string CurrentState => currentState;
    public bool IsActive => isActive;
    public Animator NPCAnimator => animator;
    public AudioSource NPCAudioSource => audioSource;

    // Events
    public event System.Action<string, string> OnStateChanged;
    public event System.Action<NPCBase, float> OnPlayerProximityChanged;

    // Cached references
    protected Transform playerHead;
    protected float lastPlayerDistance = float.MaxValue;

    // Cached animator parameter names (to avoid errors when parameter doesn't exist)
    private System.Collections.Generic.HashSet<string> animatorParameters;

    protected virtual void Awake()
    {
        // Auto-assign components if not set
        if (animator == null)
            animator = GetComponent<Animator>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // Create AudioSource if prefab doesn't have one
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f; // 3D audio
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 15f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.volume = 1f;
            Debug.Log($"[NPCBase] Created AudioSource for {gameObject.name}");
        }

        // Cache animator parameters
        CacheAnimatorParameters();

        // Generate ID if not set
        if (string.IsNullOrEmpty(npcId))
            npcId = $"{npcType}_{System.Guid.NewGuid().ToString().Substring(0, 8)}";
    }

    private void CacheAnimatorParameters()
    {
        animatorParameters = new System.Collections.Generic.HashSet<string>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (var param in animator.parameters)
            {
                animatorParameters.Add(param.name);
            }
        }
    }

    protected virtual void Start()
    {
        // Find player head reference
        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            playerHead = HandTrackingState.Instance.HeadTransform;
        }
        else
        {
            var camera = Camera.main;
            if (camera != null)
                playerHead = camera.transform;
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
        isActive = false;

        EventBus.Publish(new NPCDespawnedEvent
        {
            NPCId = npcId,
            Type = npcType
        });

        gameObject.SetActive(false);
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

    /// <summary>
    /// Sets an animator parameter.
    /// </summary>
    protected void SetAnimatorBool(string param, bool value)
    {
        if (animator != null && animatorParameters != null && animatorParameters.Contains(param))
            animator.SetBool(param, value);
    }

    protected void SetAnimatorFloat(string param, float value)
    {
        if (animator != null && animatorParameters != null && animatorParameters.Contains(param))
            animator.SetFloat(param, value);
    }

    protected void SetAnimatorTrigger(string param)
    {
        if (animator != null && animatorParameters != null && animatorParameters.Contains(param))
            animator.SetTrigger(param);
    }

    #endregion

    #region Audio

    /// <summary>
    /// Plays a voice line.
    /// </summary>
    public virtual void Speak(AudioClip clip)
    {
        if (audioSource == null)
        {
            Debug.LogWarning($"[NPCBase] {npcId} cannot speak - AudioSource is null!");
            return;
        }

        if (clip == null)
        {
            Debug.LogWarning($"[NPCBase] {npcId} cannot speak - AudioClip is null!");
            return;
        }

        audioSource.clip = clip;
        audioSource.Play();
        Debug.Log($"[NPCBase] {npcId} speaking: {clip.name} (volume={audioSource.volume}, length={clip.length:F1}s)");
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
