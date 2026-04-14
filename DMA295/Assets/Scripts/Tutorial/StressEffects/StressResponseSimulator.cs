using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Simulates physiological stress responses.
/// Per issue #120: Auditory exclusion and fine motor degradation.
/// Both effects are adjustable in intensity.
/// </summary>
public class StressResponseSimulator : MonoBehaviour
{
    private static StressResponseSimulator _instance;
    public static StressResponseSimulator Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<StressResponseSimulator>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Stress Level")]
    [SerializeField] [Range(0f, 1f)] private float stressLevel = 0f;
    [SerializeField] private float transitionSpeed = 1f;

    [Header("Auditory Exclusion")]
    [SerializeField] private AudioMixer mainMixer;
    [SerializeField] private AudioSource heartbeatSource;
    [SerializeField] private AudioClip heartbeatClip;
    [SerializeField] private float maxEnvironmentMuffle = -20f; // dB
    [SerializeField] private float maxHeartbeatVolume = 0.8f;
    [SerializeField] private float heartbeatRateMin = 60f; // BPM at 0 stress
    [SerializeField] private float heartbeatRateMax = 180f; // BPM at max stress

    [Header("Fine Motor Degradation")]
    [SerializeField] private float maxHandNoise = 0.02f; // Max random offset
    [SerializeField] private float maxHandDelay = 0.1f; // Max input delay in seconds
    [SerializeField] private float trembleFrquency = 8f; // Hz

    [Header("State")]
    [SerializeField] private float currentAuditoryExclusion = 0f;
    [SerializeField] private float currentMotorDegradation = 0f;
    [SerializeField] private float targetStressLevel = 0f;

    // Internal state
    private float heartbeatTimer = 0f;
    private Vector3 handNoiseOffset = Vector3.zero;
    private float noisePhase = 0f;

    // Events
    public event System.Action<float> OnStressLevelChanged;
    public event System.Action OnHeartbeat;

    // Public accessors
    public float StressLevel => stressLevel;
    public float AuditoryExclusionLevel => currentAuditoryExclusion;
    public float MotorDegradationLevel => currentMotorDegradation;
    public Vector3 HandNoiseOffset => handNoiseOffset;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        InitializeHeartbeat();
    }

    private void InitializeHeartbeat()
    {
        if (heartbeatSource == null)
        {
            heartbeatSource = gameObject.AddComponent<AudioSource>();
            heartbeatSource.spatialBlend = 0f; // 2D sound
            heartbeatSource.loop = false;
            heartbeatSource.playOnAwake = false;
        }

        if (heartbeatClip != null)
        {
            heartbeatSource.clip = heartbeatClip;
        }
    }

    private void Update()
    {
        // Smoothly transition to target stress level
        if (Mathf.Abs(stressLevel - targetStressLevel) > 0.001f)
        {
            stressLevel = Mathf.MoveTowards(stressLevel, targetStressLevel, transitionSpeed * Time.deltaTime);
            OnStressLevelChanged?.Invoke(stressLevel);
        }

        // Update effects based on stress level
        UpdateAuditoryExclusion();
        UpdateMotorDegradation();
        UpdateHeartbeat();
    }

    #region Auditory Exclusion

    private void UpdateAuditoryExclusion()
    {
        currentAuditoryExclusion = stressLevel;

        // Muffle environment sounds
        if (mainMixer != null)
        {
            float muffleAmount = Mathf.Lerp(0f, maxEnvironmentMuffle, currentAuditoryExclusion);
            mainMixer.SetFloat("EnvironmentVolume", muffleAmount);

            // Apply low-pass filter effect
            float cutoffFrequency = Mathf.Lerp(22000f, 1000f, currentAuditoryExclusion);
            mainMixer.SetFloat("EnvironmentCutoff", cutoffFrequency);
        }

        // Adjust heartbeat volume
        if (heartbeatSource != null)
        {
            heartbeatSource.volume = currentAuditoryExclusion * maxHeartbeatVolume;
        }
    }

    private void UpdateHeartbeat()
    {
        if (heartbeatSource == null || heartbeatClip == null) return;
        if (stressLevel < 0.1f) return; // No heartbeat at low stress

        // Calculate heartbeat interval based on stress
        float bpm = Mathf.Lerp(heartbeatRateMin, heartbeatRateMax, stressLevel);
        float interval = 60f / bpm;

        heartbeatTimer += Time.deltaTime;
        if (heartbeatTimer >= interval)
        {
            heartbeatTimer = 0f;
            heartbeatSource.PlayOneShot(heartbeatClip);
            OnHeartbeat?.Invoke();

            // Haptic feedback with heartbeat
            TriggerHeartbeatHaptic();
        }
    }

    private void TriggerHeartbeatHaptic()
    {
        try
        {
            float hapticIntensity = stressLevel * 0.3f;
            OVRInput.SetControllerVibration(hapticIntensity, hapticIntensity, OVRInput.Controller.LTouch);
            OVRInput.SetControllerVibration(hapticIntensity, hapticIntensity, OVRInput.Controller.RTouch);
        }
        catch
        {
            // Haptics not available
        }
    }

    #endregion

    #region Fine Motor Degradation

    private void UpdateMotorDegradation()
    {
        currentMotorDegradation = stressLevel;

        // Calculate hand noise/tremor
        noisePhase += Time.deltaTime * trembleFrquency;

        float noiseAmount = currentMotorDegradation * maxHandNoise;
        handNoiseOffset = new Vector3(
            Mathf.Sin(noisePhase * 1.0f) * noiseAmount,
            Mathf.Sin(noisePhase * 1.3f + 0.5f) * noiseAmount,
            Mathf.Sin(noisePhase * 0.7f + 1.0f) * noiseAmount
        );

        // Add random jitter at high stress
        if (currentMotorDegradation > 0.5f)
        {
            float jitterAmount = (currentMotorDegradation - 0.5f) * 2f * maxHandNoise;
            handNoiseOffset += new Vector3(
                Random.Range(-jitterAmount, jitterAmount),
                Random.Range(-jitterAmount, jitterAmount),
                Random.Range(-jitterAmount, jitterAmount)
            );
        }
    }

    /// <summary>
    /// Applies motor degradation to a position (for hand tracking).
    /// </summary>
    public Vector3 ApplyMotorDegradation(Vector3 originalPosition)
    {
        if (currentMotorDegradation < 0.01f)
        {
            return originalPosition;
        }

        return originalPosition + handNoiseOffset;
    }

    /// <summary>
    /// Gets the input delay to simulate degraded reaction time.
    /// </summary>
    public float GetInputDelay()
    {
        return currentMotorDegradation * maxHandDelay;
    }

    /// <summary>
    /// Checks if fine gesture should fail due to degradation.
    /// </summary>
    public bool ShouldFineGestureFail()
    {
        // Higher stress = higher chance of gesture failure
        float failChance = currentMotorDegradation * 0.3f; // Up to 30% failure at max stress
        return Random.value < failChance;
    }

    #endregion

    #region Public API

    /// <summary>
    /// Sets the overall stress level (0-1).
    /// </summary>
    public void SetStressLevel(float level)
    {
        targetStressLevel = Mathf.Clamp01(level);
    }

    /// <summary>
    /// Sets the stress level immediately without transition.
    /// </summary>
    public void SetStressLevelImmediate(float level)
    {
        stressLevel = Mathf.Clamp01(level);
        targetStressLevel = stressLevel;
        OnStressLevelChanged?.Invoke(stressLevel);
    }

    /// <summary>
    /// Increases stress over duration.
    /// </summary>
    public void RampUpStress(float targetLevel, float duration)
    {
        transitionSpeed = Mathf.Abs(targetLevel - stressLevel) / Mathf.Max(0.1f, duration);
        SetStressLevel(targetLevel);
    }

    /// <summary>
    /// Decreases stress over duration.
    /// </summary>
    public void RampDownStress(float targetLevel, float duration)
    {
        transitionSpeed = Mathf.Abs(stressLevel - targetLevel) / Mathf.Max(0.1f, duration);
        SetStressLevel(targetLevel);
    }

    /// <summary>
    /// Clears all stress effects immediately.
    /// </summary>
    public void ClearStress()
    {
        SetStressLevelImmediate(0f);
        handNoiseOffset = Vector3.zero;

        // Reset audio mixer
        if (mainMixer != null)
        {
            mainMixer.SetFloat("EnvironmentVolume", 0f);
            mainMixer.SetFloat("EnvironmentCutoff", 22000f);
        }
    }

    #endregion
}
