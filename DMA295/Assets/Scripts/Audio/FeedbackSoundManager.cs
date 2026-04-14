using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages feedback sound effects for UI interactions, exercise feedback,
/// and game events.
///
/// Per issue #86: "Create feedback sound effects for:
/// - UI interactions (button clicks, panel selections)
/// - Exercise feedback (correct/incorrect, progress indicators)
/// - Zone transitions
/// - Stress effect cues"
/// </summary>
public class FeedbackSoundManager : MonoBehaviour
{
    private static FeedbackSoundManager _instance;
    public static FeedbackSoundManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<FeedbackSoundManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("UI Sounds")]
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip buttonHover;
    [SerializeField] private AudioClip panelOpen;
    [SerializeField] private AudioClip panelClose;
    [SerializeField] private AudioClip toggleOn;
    [SerializeField] private AudioClip toggleOff;
    [SerializeField] private AudioClip sliderTick;

    [Header("Exercise Feedback")]
    [SerializeField] private AudioClip correctFeedback;
    [SerializeField] private AudioClip incorrectFeedback;
    [SerializeField] private AudioClip progressTick;
    [SerializeField] private AudioClip exerciseComplete;
    [SerializeField] private AudioClip exerciseStart;
    [SerializeField] private AudioClip phaseTransition;

    [Header("Alert Sounds")]
    [SerializeField] private AudioClip warningAlert;
    [SerializeField] private AudioClip dangerAlert;
    [SerializeField] private AudioClip successChime;
    [SerializeField] private AudioClip failureChime;

    [Header("Zone Transition Sounds")]
    [SerializeField] private AudioClip enterInterviewZone;
    [SerializeField] private AudioClip enterReactionalZone;
    [SerializeField] private AudioClip enterDangerZone;
    [SerializeField] private AudioClip exitZone;

    [Header("Stress Effect Sounds")]
    [SerializeField] private AudioClip heartbeatSlow;
    [SerializeField] private AudioClip heartbeatFast;
    [SerializeField] private AudioClip breathingLabored;
    [SerializeField] private AudioClip tunnelVisionOnset;
    [SerializeField] private AudioClip stressIncrease;
    [SerializeField] private AudioClip stressDecrease;

    [Header("Gesture Recognition")]
    [SerializeField] private AudioClip gestureRecognized;
    [SerializeField] private AudioClip gestureStarted;
    [SerializeField] private AudioClip pinchConfirm;

    [Header("Strike Feedback")]
    [SerializeField] private AudioClip strikeImpactLight;
    [SerializeField] private AudioClip strikeImpactMedium;
    [SerializeField] private AudioClip strikeImpactHeavy;
    [SerializeField] private AudioClip strikeMiss;
    [SerializeField] private AudioClip strikeBlocked;

    [Header("Settings")]
    [SerializeField] private float masterVolume = 1f;
    [SerializeField] private float uiVolume = 0.7f;
    [SerializeField] private float feedbackVolume = 0.8f;
    [SerializeField] private float alertVolume = 1f;
    [SerializeField] private bool enableHaptics = true;

    [Header("Audio Source Pool")]
    [SerializeField] private int poolSize = 5;

    private List<AudioSource> audioSourcePool = new List<AudioSource>();
    private int poolIndex = 0;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        CreateAudioSourcePool();
        LoadVolumeSettings();
    }

    private void Start()
    {
        SubscribeToEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }

    private void CreateAudioSourcePool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject sourceObj = new GameObject($"FeedbackAudioSource_{i}");
            sourceObj.transform.SetParent(transform);

            AudioSource source = sourceObj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D sound for UI feedback
            source.priority = 128; // Medium priority

            audioSourcePool.Add(source);
        }
    }

    private AudioSource GetAvailableSource()
    {
        // Find first non-playing source
        for (int i = 0; i < poolSize; i++)
        {
            if (!audioSourcePool[i].isPlaying)
            {
                return audioSourcePool[i];
            }
        }

        // Use round-robin if all are playing
        poolIndex = (poolIndex + 1) % poolSize;
        AudioSource source = audioSourcePool[poolIndex];
        source.Stop();
        return source;
    }

    private void LoadVolumeSettings()
    {
        masterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        uiVolume = PlayerPrefs.GetFloat("UIVolume", 0.7f);
        feedbackVolume = PlayerPrefs.GetFloat("FeedbackVolume", 0.8f);
    }

    #region Event Subscriptions

    private void SubscribeToEvents()
    {
        // Exercise events
        EventBus.Subscribe<ExerciseCompletedEvent>(OnExerciseCompleted);
        EventBus.Subscribe<ExerciseProgressEvent>(OnExerciseProgress);
        EventBus.Subscribe<PhaseChangedEvent>(OnPhaseChanged);

        // Zone events
        EventBus.Subscribe<ZoneChangedEvent>(OnZoneChanged);

        // Gesture events
        EventBus.Subscribe<GestureRecognizedEvent>(OnGestureRecognized);

        // UI events
        EventBus.Subscribe<UIButtonClickedEvent>(OnUIButtonClicked);

        // Stress events
        EventBus.Subscribe<StressLevelChangedEvent>(OnStressLevelChanged);
    }

    private void UnsubscribeFromEvents()
    {
        EventBus.Unsubscribe<ExerciseCompletedEvent>(OnExerciseCompleted);
        EventBus.Unsubscribe<ExerciseProgressEvent>(OnExerciseProgress);
        EventBus.Unsubscribe<PhaseChangedEvent>(OnPhaseChanged);
        EventBus.Unsubscribe<ZoneChangedEvent>(OnZoneChanged);
        EventBus.Unsubscribe<GestureRecognizedEvent>(OnGestureRecognized);
        EventBus.Unsubscribe<UIButtonClickedEvent>(OnUIButtonClicked);
        EventBus.Unsubscribe<StressLevelChangedEvent>(OnStressLevelChanged);
    }

    #endregion

    #region Event Handlers

    private void OnExerciseCompleted(ExerciseCompletedEvent e)
    {
        if (e.Score >= 0.7f)
            PlaySound(exerciseComplete ?? successChime, feedbackVolume);
        else
            PlaySound(failureChime, feedbackVolume);
    }

    private void OnExerciseProgress(ExerciseProgressEvent e)
    {
        if (e.IsCorrect)
            PlaySound(correctFeedback, feedbackVolume * 0.8f);
        else
            PlaySound(incorrectFeedback, feedbackVolume * 0.8f);
    }

    private void OnPhaseChanged(PhaseChangedEvent e)
    {
        PlaySound(phaseTransition, feedbackVolume);
    }

    private void OnZoneChanged(ZoneChangedEvent e)
    {
        AudioClip clip = e.Zone switch
        {
            DistanceZone.Interview => enterInterviewZone,
            DistanceZone.Reactional => enterReactionalZone,
            DistanceZone.Danger => enterDangerZone,
            _ => exitZone
        };

        PlaySound(clip, alertVolume);
    }

    private void OnGestureRecognized(GestureRecognizedEvent e)
    {
        PlaySound(gestureRecognized, uiVolume);

        if (enableHaptics)
        {
            TriggerHapticPulse(0.3f, 0.2f);
        }
    }

    private void OnUIButtonClicked(UIButtonClickedEvent e)
    {
        PlaySound(buttonClick, uiVolume);
    }

    private void OnStressLevelChanged(StressLevelChangedEvent e)
    {
        if (e.NewLevel > e.OldLevel)
        {
            PlaySound(stressIncrease, feedbackVolume * 0.5f);
        }
        else if (e.NewLevel < e.OldLevel)
        {
            PlaySound(stressDecrease, feedbackVolume * 0.3f);
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Plays a sound at the specified volume.
    /// </summary>
    public void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
            return;

        AudioSource source = GetAvailableSource();
        source.clip = clip;
        source.volume = volume * masterVolume;
        source.pitch = 1f;
        source.Play();
    }

    /// <summary>
    /// Plays a sound with pitch variation.
    /// </summary>
    public void PlaySoundWithPitch(AudioClip clip, float volume, float pitchMin, float pitchMax)
    {
        if (clip == null)
            return;

        AudioSource source = GetAvailableSource();
        source.clip = clip;
        source.volume = volume * masterVolume;
        source.pitch = Random.Range(pitchMin, pitchMax);
        source.Play();
    }

    /// <summary>
    /// Plays a 3D positioned sound.
    /// </summary>
    public void PlaySoundAtPosition(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null)
            return;

        AudioSource.PlayClipAtPoint(clip, position, volume * masterVolume);
    }

    // UI Sounds
    public void PlayButtonClick() => PlaySound(buttonClick, uiVolume);
    public void PlayButtonHover() => PlaySound(buttonHover, uiVolume * 0.5f);
    public void PlayPanelOpen() => PlaySound(panelOpen, uiVolume);
    public void PlayPanelClose() => PlaySound(panelClose, uiVolume);
    public void PlayToggle(bool isOn) => PlaySound(isOn ? toggleOn : toggleOff, uiVolume);
    public void PlaySliderTick() => PlaySound(sliderTick, uiVolume * 0.3f);

    // Exercise Feedback
    public void PlayCorrect() => PlaySound(correctFeedback, feedbackVolume);
    public void PlayIncorrect() => PlaySound(incorrectFeedback, feedbackVolume);
    public void PlayProgress() => PlaySound(progressTick, feedbackVolume * 0.5f);
    public void PlayExerciseComplete() => PlaySound(exerciseComplete, feedbackVolume);
    public void PlayExerciseStart() => PlaySound(exerciseStart, feedbackVolume);

    // Alert Sounds
    public void PlayWarning() => PlaySound(warningAlert, alertVolume);
    public void PlayDanger() => PlaySound(dangerAlert, alertVolume);
    public void PlaySuccess() => PlaySound(successChime, feedbackVolume);
    public void PlayFailure() => PlaySound(failureChime, feedbackVolume);

    // Zone Transitions
    public void PlayZoneEnter(DistanceZone zone)
    {
        AudioClip clip = zone switch
        {
            DistanceZone.Interview => enterInterviewZone,
            DistanceZone.Reactional => enterReactionalZone,
            DistanceZone.Danger => enterDangerZone,
            _ => null
        };

        if (clip != null)
        {
            PlaySound(clip, alertVolume);
        }
    }

    public void PlayZoneExit() => PlaySound(exitZone, alertVolume * 0.7f);

    // Stress Effects
    public void PlayHeartbeat(float stressLevel)
    {
        AudioClip clip = stressLevel > 0.5f ? heartbeatFast : heartbeatSlow;
        PlaySound(clip, feedbackVolume * stressLevel);
    }

    public void PlayTunnelVisionOnset() => PlaySound(tunnelVisionOnset, feedbackVolume);

    // Strike Feedback
    public void PlayStrikeImpact(float force)
    {
        AudioClip clip;
        if (force > 0.8f)
            clip = strikeImpactHeavy;
        else if (force > 0.4f)
            clip = strikeImpactMedium;
        else
            clip = strikeImpactLight;

        PlaySoundWithPitch(clip, feedbackVolume, 0.9f, 1.1f);

        if (enableHaptics)
        {
            TriggerHapticPulse(force, 0.1f + force * 0.2f);
        }
    }

    public void PlayStrikeMiss() => PlaySound(strikeMiss, feedbackVolume * 0.5f);
    public void PlayStrikeBlocked() => PlaySound(strikeBlocked, feedbackVolume);

    // Gesture Sounds
    public void PlayGestureRecognized() => PlaySound(gestureRecognized, uiVolume);
    public void PlayGestureStarted() => PlaySound(gestureStarted, uiVolume * 0.5f);
    public void PlayPinchConfirm() => PlaySound(pinchConfirm, uiVolume);

    #endregion

    #region Haptics

    private void TriggerHapticPulse(float amplitude, float duration)
    {
        if (!enableHaptics)
            return;

        #if UNITY_ANDROID && !UNITY_EDITOR
        // Use OVRInput for Quest haptics
        OVRInput.SetControllerVibration(amplitude, amplitude, OVRInput.Controller.RTouch);
        OVRInput.SetControllerVibration(amplitude, amplitude, OVRInput.Controller.LTouch);

        StartCoroutine(StopHapticsAfterDelay(duration));
        #endif
    }

    private System.Collections.IEnumerator StopHapticsAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        #if UNITY_ANDROID && !UNITY_EDITOR
        OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.RTouch);
        OVRInput.SetControllerVibration(0, 0, OVRInput.Controller.LTouch);
        #endif
    }

    #endregion

    #region Settings

    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);
    }

    public void SetUIVolume(float volume)
    {
        uiVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat("UIVolume", uiVolume);
    }

    public void SetFeedbackVolume(float volume)
    {
        feedbackVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat("FeedbackVolume", feedbackVolume);
    }

    public void SetHapticsEnabled(bool enabled)
    {
        enableHaptics = enabled;
        PlayerPrefs.SetInt("HapticsEnabled", enabled ? 1 : 0);
    }

    #endregion
}

#region Supporting Events

public struct ExerciseCompletedEvent
{
    public string ExerciseId;
    public float Score;
    public bool Passed;
}

public struct ExerciseProgressEvent
{
    public string ExerciseId;
    public float Progress;
    public bool IsCorrect;
}

public struct PhaseChangedEvent
{
    public int OldPhase;
    public int NewPhase;
    public string PhaseName;
}

public struct ZoneChangedEvent
{
    public DistanceZone OldZone;
    public DistanceZone Zone;
    public float Distance;
}

public enum DistanceZone
{
    Outside,
    Interview,
    Reactional,
    Danger
}

public struct GestureRecognizedEvent
{
    public GestureType Gesture;
    public float Confidence;
}

public struct UIButtonClickedEvent
{
    public string ButtonId;
}

public struct StressLevelChangedEvent
{
    public float OldLevel;
    public float NewLevel;
}

#endregion
