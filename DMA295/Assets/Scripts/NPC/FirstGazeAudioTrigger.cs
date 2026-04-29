using UnityEngine;

/// <summary>
/// Plays an audio clip when the player first looks at this NPC.
/// Attach to any NPC that should trigger audio on first gaze.
/// </summary>
[RequireComponent(typeof(NPCBase))]
public class FirstGazeAudioTrigger : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioClip gazeAudioClip;
    [SerializeField] private string audioResourcePath = "Audio/Instructional/N_Boundary Testing_2";

    [Header("Settings")]
    [SerializeField] private float gazeAngleThreshold = 30f;
    [SerializeField] private float gazeTimeRequired = 0.3f;
    [SerializeField] private bool waitForScenarioStart = false; // Temporarily disabled for testing
    [SerializeField] private bool enableDebugLogging = true;

    [Header("State")]
    [SerializeField] private bool hasTriggered = false;
    [SerializeField] private float currentGazeTime = 0f;

    private NPCBase npcBase;
    private AudioSource audioSource;
    private Transform playerHead;
    private float lastLogTime = 0f;

    private void OnEnable()
    {
        Debug.Log($"[FirstGazeAudioTrigger] ===== OnEnable on {gameObject.name} =====");
    }

    private void OnDisable()
    {
        Debug.Log($"[FirstGazeAudioTrigger] ===== OnDisable on {gameObject.name} =====");
        // Don't log stack trace every time - too verbose
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        Debug.Log($"[FirstGazeAudioTrigger] OnApplicationFocus: {hasFocus}, enabled: {enabled}");
        if (hasFocus && !enabled && gameObject.activeInHierarchy)
        {
            Debug.Log("[FirstGazeAudioTrigger] Re-enabling after focus regained!");
            enabled = true;
        }
    }

    private void Awake()
    {
        Debug.Log($"[FirstGazeAudioTrigger] ===== AWAKE on {gameObject.name} =====");
        Debug.Log($"[FirstGazeAudioTrigger] enabled={enabled}, activeInHierarchy={gameObject.activeInHierarchy}");

        // TEMP: Force disable scenario wait for audio testing
        waitForScenarioStart = false;
        Debug.Log("[FirstGazeAudioTrigger] FORCED waitForScenarioStart = false for testing");

        // Ensure component is enabled (it may have been disabled in editor)
        if (!enabled)
        {
            Debug.Log("[FirstGazeAudioTrigger] Component was disabled - enabling it now!");
            enabled = true;
        }

        npcBase = GetComponent<NPCBase>();
        audioSource = GetComponent<AudioSource>();

        // Create audio source if needed
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.5f; // Partial 3D
            audioSource.volume = 2f; // 2x louder for narrator
        }
        else
        {
            // Ensure existing audio source is loud enough
            audioSource.volume = Mathf.Max(audioSource.volume, 2f);
        }
    }

    private void Start()
    {
        Debug.Log($"[FirstGazeAudioTrigger] ===== START on {gameObject.name} =====");
        Debug.Log($"[FirstGazeAudioTrigger] enableDebugLogging={enableDebugLogging}, hasTriggered={hasTriggered}");

        // Get player head reference (will retry in Update if not found)
        TryGetPlayerHead();
        if (playerHead == null)
        {
            Debug.LogWarning("[FirstGazeAudioTrigger] playerHead not found in Start - will retry in Update");
        }

        // Load audio from Resources if not assigned
        if (gazeAudioClip == null && !string.IsNullOrEmpty(audioResourcePath))
        {
            gazeAudioClip = Resources.Load<AudioClip>(audioResourcePath);
            if (gazeAudioClip != null)
            {
                DebugLog($"Loaded audio: {audioResourcePath} (length: {gazeAudioClip.length}s)");
            }
            else
            {
                Debug.LogError($"[FirstGazeAudioTrigger] FAILED to load audio from: {audioResourcePath}");
            }
        }
        else if (gazeAudioClip != null)
        {
            DebugLog($"Audio already assigned: {gazeAudioClip.name} (length: {gazeAudioClip.length}s)");
        }

        // Log audio source status
        if (audioSource != null)
        {
            DebugLog($"AudioSource volume: {audioSource.volume}, mute: {audioSource.mute}, spatialBlend: {audioSource.spatialBlend}");
        }
        else
        {
            Debug.LogError("[FirstGazeAudioTrigger] No AudioSource found!");
        }
    }

    private bool _loggedFirstUpdate = false;
    private void Update()
    {
        try
        {
            if (!_loggedFirstUpdate)
            {
                Debug.Log($"[FirstGazeAudioTrigger] ===== FIRST UPDATE on {gameObject.name} =====");
                Debug.Log($"[FirstGazeAudioTrigger] AudioListener.volume: {AudioListener.volume}");
                Debug.Log($"[FirstGazeAudioTrigger] enabled: {enabled}, gameObject.activeInHierarchy: {gameObject.activeInHierarchy}");
                _loggedFirstUpdate = true;
            }

            if (hasTriggered) return;

            // Retry getting player head if not found
            if (playerHead == null)
            {
                TryGetPlayerHead();
                if (playerHead == null)
                {
                    DebugLogThrottled("Waiting for playerHead reference...");
                    return;
                }
            }

        // Wait for scenario to start if configured
        if (waitForScenarioStart)
        {
            if (ScenarioStateMachine.Instance == null)
            {
                DebugLogThrottled("Waiting for ScenarioStateMachine...");
                return;
            }

            var state = ScenarioStateMachine.Instance.CurrentState;
            // Activate during Arrival and later phases (not during None or Debrief)
            if (state == ScenarioState.None || state == ScenarioState.Debrief)
            {
                DebugLogThrottled($"Waiting for scenario to progress. Current state: {state}");
                return;
            }
        }

        // Check if player is looking at this NPC
        bool isLooking = IsPlayerLookingAtMe(out float angle);

        if (isLooking)
        {
            currentGazeTime += Time.deltaTime;
            DebugLogThrottled($"Player looking at NPC! Angle: {angle:F1}°, GazeTime: {currentGazeTime:F2}s / {gazeTimeRequired}s");

            if (currentGazeTime >= gazeTimeRequired)
            {
                TriggerAudio();
            }
        }
        else
        {
            // Reset gaze timer if player looks away
            if (currentGazeTime > 0)
            {
                DebugLogThrottled($"Player looked away. Angle: {angle:F1}° (threshold: {gazeAngleThreshold}°)");
            }
            currentGazeTime = 0f;
        }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FirstGazeAudioTrigger] EXCEPTION in Update: {e.Message}\n{e.StackTrace}");
        }
    }

    private bool IsPlayerLookingAtMe(out float angle)
    {
        angle = 180f;
        if (playerHead == null) return false;

        // Get NPC head position (or approximate)
        Vector3 npcHeadPos = npcBase != null ? npcBase.GetHeadPosition() : (transform.position + Vector3.up * 1.6f);

        // Direction from player to NPC
        Vector3 toNPC = (npcHeadPos - playerHead.position).normalized;

        // Angle between player forward and direction to NPC
        angle = Vector3.Angle(playerHead.forward, toNPC);

        return angle <= gazeAngleThreshold;
    }

    private void TriggerAudio()
    {
        hasTriggered = true;

        Debug.Log($"[FirstGazeAudioTrigger] ====== TRIGGERING AUDIO ======");
        Debug.Log($"[FirstGazeAudioTrigger] AudioClip: {(gazeAudioClip != null ? gazeAudioClip.name : "NULL")}");
        Debug.Log($"[FirstGazeAudioTrigger] AudioSource: {(audioSource != null ? "Valid" : "NULL")}");

        if (gazeAudioClip != null && audioSource != null)
        {
            Debug.Log($"[FirstGazeAudioTrigger] AudioSource.volume: {audioSource.volume}");
            Debug.Log($"[FirstGazeAudioTrigger] AudioSource.mute: {audioSource.mute}");
            Debug.Log($"[FirstGazeAudioTrigger] AudioListener.volume: {AudioListener.volume}");
            Debug.Log($"[FirstGazeAudioTrigger] AudioClip.length: {gazeAudioClip.length}s");

            // Ensure volume is audible
            if (AudioListener.volume < 0.1f)
            {
                Debug.LogWarning($"[FirstGazeAudioTrigger] AudioListener.volume is very low ({AudioListener.volume})!");
            }

            audioSource.clip = gazeAudioClip;
            audioSource.Play();

            Debug.Log($"[FirstGazeAudioTrigger] >>>>>> PLAYING AUDIO: {gazeAudioClip.name} <<<<<<");
            Debug.Log($"[FirstGazeAudioTrigger] AudioSource.isPlaying: {audioSource.isPlaying}");

            // Log the event
            if (EventLogger.Instance != null)
            {
                EventLogger.Instance.LogEvent(PlayerEventType.Custom, "FirstGazeAudioTriggered",
                    new System.Collections.Generic.Dictionary<string, string>
                    {
                        { "NPCId", npcBase?.NPCId ?? "Unknown" },
                        { "AudioClip", gazeAudioClip.name }
                    });
            }
        }
        else
        {
            Debug.LogError($"[FirstGazeAudioTrigger] CANNOT PLAY AUDIO - clip: {(gazeAudioClip != null ? "OK" : "NULL")}, source: {(audioSource != null ? "OK" : "NULL")}");
        }
    }

    /// <summary>
    /// Resets the trigger so it can fire again (for replay).
    /// </summary>
    public void ResetTrigger()
    {
        hasTriggered = false;
        currentGazeTime = 0f;
    }

    /// <summary>
    /// Manually sets the audio clip to play.
    /// </summary>
    public void SetAudioClip(AudioClip clip)
    {
        gazeAudioClip = clip;
    }

    /// <summary>
    /// Attempts to get the player head transform reference.
    /// Called from Start and retried in Update if not found initially.
    /// </summary>
    private void TryGetPlayerHead()
    {
        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            playerHead = HandTrackingState.Instance.HeadTransform;
            Debug.Log($"[FirstGazeAudioTrigger] Got playerHead from HandTrackingState: {playerHead.name}");
        }
        else
        {
            var camera = Camera.main;
            if (camera != null)
            {
                playerHead = camera.transform;
                Debug.Log($"[FirstGazeAudioTrigger] Got playerHead from Camera.main: {playerHead.name}");
            }
        }
    }

    private void DebugLog(string message)
    {
        if (enableDebugLogging)
        {
            Debug.Log($"[FirstGazeAudioTrigger] {message}");
        }
    }

    private void DebugLogThrottled(string message)
    {
        if (enableDebugLogging && Time.time - lastLogTime > 1f)
        {
            Debug.Log($"[FirstGazeAudioTrigger] {message}");
            lastLogTime = Time.time;
        }
    }
}
