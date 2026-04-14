using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Volume Without Anger drill.
/// Per issue #114: Practice projecting voice at increasing volume levels
/// while maintaining a firm (not angry) tone.
/// </summary>
public class VolumeWithoutAngerExercise : TutorialExercise
{
    [Header("Volume Settings")]
    [SerializeField] private float[] volumeThresholds = { 0.3f, 0.5f, 0.7f }; // Low, Medium, High
    [SerializeField] private int currentVolumeLevel = 0;
    [SerializeField] private int attemptsPerLevel = 3;

    [Header("Audio Analysis")]
    [SerializeField] private float sampleDuration = 2f;
    [SerializeField] private float angerThreshold = 0.7f; // Pitch variance threshold
    [SerializeField] private bool isRecording = false;
    [SerializeField] private float currentVolume = 0f;
    [SerializeField] private float currentPitchVariance = 0f;

    [Header("Microphone")]
    [SerializeField] private string microphoneDevice = "";
    [SerializeField] private int sampleRate = 44100;
    private AudioClip microphoneClip;

    [Header("Visual Feedback")]
    [SerializeField] private UnityEngine.UI.Slider volumeMeter;
    [SerializeField] private UnityEngine.UI.Image toneIndicator;
    [SerializeField] private Color firmToneColor = Color.green;
    [SerializeField] private Color angryToneColor = Color.red;
    [SerializeField] private TMPro.TextMeshProUGUI feedbackText;

    [Header("Narrator")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip introClip;
    [SerializeField] private AudioClip louderClip;
    [SerializeField] private AudioClip tooAngryClip;
    [SerializeField] private AudioClip perfectClip;

    [Header("State")]
    [SerializeField] private int currentAttempt = 0;
    [SerializeField] private int successfulAttempts = 0;
    [SerializeField] private List<VolumeAttempt> attemptHistory = new List<VolumeAttempt>();

    [System.Serializable]
    public class VolumeAttempt
    {
        public int VolumeLevel;
        public float AchievedVolume;
        public float PitchVariance;
        public bool VolumeAchieved;
        public bool ToneCorrect;
        public bool Success;
    }

    // Events
    public event System.Action<int> OnVolumeLevelChanged;
    public event System.Action<VolumeAttempt> OnAttemptCompleted;
    public event System.Action<float, float> OnAudioAnalyzed;

    // Public accessors
    public int CurrentVolumeLevel => currentVolumeLevel;
    public float CurrentVolume => currentVolume;
    public bool IsRecording => isRecording;
    public int SuccessfulAttempts => successfulAttempts;

    protected override void OnExerciseStart()
    {
        currentVolumeLevel = 0;
        currentAttempt = 0;
        successfulAttempts = 0;
        attemptHistory.Clear();

        InitializeMicrophone();

        ShowInstructions(
            "VOLUME WITHOUT ANGER\n\n" +
            "Project your voice with AUTHORITY, not ANGER.\n\n" +
            "Firm tone = controlled, steady pitch\n" +
            "Angry tone = high pitch variance, shouting\n\n" +
            "Level 1: Conversational authority");

        PlayNarration(introClip);

        StartCoroutine(StartRecordingAfterDelay(3f));
    }

    private void InitializeMicrophone()
    {
        // Get default microphone
        if (Microphone.devices.Length > 0)
        {
            microphoneDevice = Microphone.devices[0];
            Debug.Log($"[VolumeWithoutAnger] Using microphone: {microphoneDevice}");
        }
        else
        {
            Debug.LogWarning("[VolumeWithoutAnger] No microphone found");
        }
    }

    private IEnumerator StartRecordingAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartRecording();
    }

    private void StartRecording()
    {
        if (string.IsNullOrEmpty(microphoneDevice)) return;

        isRecording = true;

        // Start microphone recording
        microphoneClip = Microphone.Start(microphoneDevice, true, 10, sampleRate);

        ShowInstructions($"Volume Level {currentVolumeLevel + 1}/3\n\nSpeak a command with firm authority.\n\n(Recording...)");

        StartCoroutine(AnalyzeAudioCoroutine());
    }

    private IEnumerator AnalyzeAudioCoroutine()
    {
        // Wait for sample duration
        yield return new WaitForSeconds(sampleDuration);

        // Analyze the recording
        AnalyzeRecording();

        // Stop recording
        Microphone.End(microphoneDevice);
        isRecording = false;
    }

    private void AnalyzeRecording()
    {
        if (microphoneClip == null) return;

        // Get audio samples
        float[] samples = new float[microphoneClip.samples * microphoneClip.channels];
        microphoneClip.GetData(samples, 0);

        // Calculate RMS volume
        float sum = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            sum += samples[i] * samples[i];
        }
        currentVolume = Mathf.Sqrt(sum / samples.Length);

        // Calculate pitch variance (simplified)
        currentPitchVariance = CalculatePitchVariance(samples);

        OnAudioAnalyzed?.Invoke(currentVolume, currentPitchVariance);

        // Evaluate attempt
        EvaluateAttempt();
    }

    private float CalculatePitchVariance(float[] samples)
    {
        // Simplified pitch variance calculation
        // In a real implementation, you'd use FFT or autocorrelation

        // For now, calculate variance of zero-crossing rate
        int zeroCrossings = 0;
        for (int i = 1; i < samples.Length; i++)
        {
            if ((samples[i] >= 0) != (samples[i - 1] >= 0))
            {
                zeroCrossings++;
            }
        }

        float crossingRate = (float)zeroCrossings / samples.Length;

        // Higher variance in crossing rate suggests unstable pitch (anger)
        // This is a simplified heuristic
        return Mathf.Abs(crossingRate - 0.1f) / 0.1f;
    }

    protected override void UpdateExercise()
    {
        // Update volume meter
        if (volumeMeter != null)
        {
            volumeMeter.value = currentVolume;
        }

        // Update tone indicator
        if (toneIndicator != null)
        {
            Color toneColor = Color.Lerp(firmToneColor, angryToneColor, currentPitchVariance);
            toneIndicator.color = toneColor;
        }
    }

    private void EvaluateAttempt()
    {
        float targetVolume = volumeThresholds[Mathf.Min(currentVolumeLevel, volumeThresholds.Length - 1)];

        bool volumeAchieved = currentVolume >= targetVolume;
        bool toneCorrect = currentPitchVariance < angerThreshold;
        bool success = volumeAchieved && toneCorrect;

        var attempt = new VolumeAttempt
        {
            VolumeLevel = currentVolumeLevel,
            AchievedVolume = currentVolume,
            PitchVariance = currentPitchVariance,
            VolumeAchieved = volumeAchieved,
            ToneCorrect = toneCorrect,
            Success = success
        };

        attemptHistory.Add(attempt);
        OnAttemptCompleted?.Invoke(attempt);

        // Provide feedback
        if (success)
        {
            successfulAttempts++;
            AddScore(CalculateAttemptScore(attempt));
            PlayNarration(perfectClip);
            ShowFeedback("Excellent! Firm and authoritative.", firmToneColor, 2f);
        }
        else if (!volumeAchieved)
        {
            PlayNarration(louderClip);
            ShowFeedback("Louder! Project your voice more.", Color.yellow, 2f);
        }
        else if (!toneCorrect)
        {
            PlayNarration(tooAngryClip);
            ShowFeedback("Too aggressive! Stay calm and controlled.", angryToneColor, 2f);
        }

        // Next attempt or level
        currentAttempt++;
        if (currentAttempt >= attemptsPerLevel)
        {
            currentAttempt = 0;
            currentVolumeLevel++;
            OnVolumeLevelChanged?.Invoke(currentVolumeLevel);

            if (currentVolumeLevel >= volumeThresholds.Length)
            {
                CompleteExercise();
                return;
            }
        }

        StartCoroutine(StartRecordingAfterDelay(2f));
    }

    private float CalculateAttemptScore(VolumeAttempt attempt)
    {
        float baseScore = 15f;

        // Bonus for hitting exact volume target
        float targetVolume = volumeThresholds[attempt.VolumeLevel];
        float volumeAccuracy = 1f - Mathf.Abs(attempt.AchievedVolume - targetVolume) / targetVolume;
        float volumeBonus = volumeAccuracy * 5f;

        // Bonus for lower pitch variance (more controlled)
        float controlBonus = (1f - attempt.PitchVariance) * 5f;

        return baseScore + volumeBonus + controlBonus;
    }

    protected override void OnExerciseComplete()
    {
        if (Microphone.IsRecording(microphoneDevice))
        {
            Microphone.End(microphoneDevice);
        }

        // Calculate stats
        int totalAttempts = attemptHistory.Count;
        float successRate = totalAttempts > 0 ? (float)successfulAttempts / totalAttempts * 100f : 0f;

        ShowInstructions(
            $"VOLUME WITHOUT ANGER COMPLETE\n\n" +
            $"Successful Attempts: {successfulAttempts}/{totalAttempts}\n" +
            $"Success Rate: {successRate:F0}%\n" +
            $"Score: {score:F0}\n\n" +
            "Authoritative voice projects confidence without aggression.");
    }

    protected override void OnExerciseReset()
    {
        if (Microphone.IsRecording(microphoneDevice))
        {
            Microphone.End(microphoneDevice);
        }
        isRecording = false;
    }

    protected override float CalculateFinalScore()
    {
        return Mathf.Clamp(score, 0f, 100f);
    }

    private void PlayNarration(AudioClip clip)
    {
        if (narratorAudio != null && clip != null)
        {
            narratorAudio.PlayOneShot(clip);
        }
    }

    #region Public API

    /// <summary>
    /// Gets the attempt history.
    /// </summary>
    public IReadOnlyList<VolumeAttempt> GetAttemptHistory()
    {
        return attemptHistory.AsReadOnly();
    }

    /// <summary>
    /// Gets the target volume for the current level.
    /// </summary>
    public float GetTargetVolume()
    {
        return volumeThresholds[Mathf.Min(currentVolumeLevel, volumeThresholds.Length - 1)];
    }

    /// <summary>
    /// Manually sets the current volume for testing.
    /// </summary>
    public void SetTestVolume(float volume, float pitchVariance)
    {
        currentVolume = volume;
        currentPitchVariance = pitchVariance;
    }

    #endregion
}
