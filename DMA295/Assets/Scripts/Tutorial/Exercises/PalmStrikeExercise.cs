using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Palm strike detection and scoring exercise.
/// Per issue #116: Detect palm strikes, evaluate accuracy and power,
/// provide form feedback distinguishing palm strike from punch.
/// </summary>
public class PalmStrikeExercise : TutorialExercise
{
    [Header("Training Dummy")]
    [SerializeField] private TrainingDummy trainingDummy;

    [Header("Hand Tracking")]
    [SerializeField] private Transform leftHandTransform;
    [SerializeField] private Transform rightHandTransform;

    [Header("Strike Detection")]
    [SerializeField] private float minimumStrikeVelocity = 1.5f;
    [SerializeField] private float palmOrientationThreshold = 45f; // Degrees from palm-forward
    [SerializeField] private float strikeTimeout = 0.5f;

    [Header("Phases")]
    [SerializeField] private StrikePhase currentPhase = StrikePhase.FormIntro;
    [SerializeField] private TrainingDummy.TargetType currentTargetZone;
    [SerializeField] private int strikesPerTarget = 3;
    [SerializeField] private int currentStrikeCount = 0;

    [Header("Scoring")]
    [SerializeField] private float formWeight = 0.4f;
    [SerializeField] private float accuracyWeight = 0.3f;
    [SerializeField] private float powerWeight = 0.3f;

    [Header("Audio")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip formIntroClip;
    [SerializeField] private AudioClip goodFormClip;
    [SerializeField] private AudioClip punchNotPalmClip;
    [SerializeField] private AudioClip moreFollowThroughClip;
    [SerializeField] private AudioClip targetHitClip;

    [Header("Visual Feedback")]
    [SerializeField] private GameObject powerMeter;
    [SerializeField] private UnityEngine.UI.Slider powerSlider;
    [SerializeField] private TMPro.TextMeshProUGUI powerText;

    [Header("State")]
    [SerializeField] private Vector3 lastLeftHandPos;
    [SerializeField] private Vector3 lastRightHandPos;
    [SerializeField] private float leftHandVelocity;
    [SerializeField] private float rightHandVelocity;
    [SerializeField] private float lastStrikeTime = 0f;

    private List<StrikeAttempt> strikeHistory = new List<StrikeAttempt>();
    private TrainingDummy.TargetType[] targetSequence = new[]
    {
        TrainingDummy.TargetType.SolarPlexus, // Start with largest target
        TrainingDummy.TargetType.Face_Chin,
        TrainingDummy.TargetType.Face_Nose,
        TrainingDummy.TargetType.Throat,
        TrainingDummy.TargetType.Groin
    };
    private int currentTargetIndex = 0;

    public enum StrikePhase
    {
        FormIntro,
        Practice,
        Combo,
        Complete
    }

    [System.Serializable]
    public class StrikeAttempt
    {
        public TrainingDummy.TargetType TargetZone;
        public TrainingDummy.TargetType ActualHit;
        public float Velocity;
        public float FormScore; // 0-1 (palm orientation)
        public float AccuracyScore; // 0-1 (hit target)
        public float PowerScore; // 0-1 (velocity)
        public float TotalScore;
        public bool IsPalmStrike; // vs punch
    }

    // Events
    public event System.Action<StrikePhase> OnPhaseChanged;
    public event System.Action<StrikeAttempt> OnStrikeAttempt;
    public event System.Action<TrainingDummy.TargetType> OnTargetChanged;

    // Public accessors
    public StrikePhase CurrentPhase => currentPhase;
    public TrainingDummy.TargetType CurrentTarget => currentTargetZone;
    public int CurrentStrikeCount => currentStrikeCount;
    public float LeftHandVelocity => leftHandVelocity;
    public float RightHandVelocity => rightHandVelocity;

    protected override void OnExerciseStart()
    {
        currentPhase = StrikePhase.FormIntro;
        currentTargetIndex = 0;
        currentStrikeCount = 0;
        strikeHistory.Clear();

        // Get hand transforms
        if (HandTrackingState.Instance != null)
        {
            leftHandTransform = HandTrackingState.Instance.LeftHandTransform;
            rightHandTransform = HandTrackingState.Instance.RightHandTransform;
        }

        // Subscribe to dummy events
        if (trainingDummy != null)
        {
            trainingDummy.OnStrikeReceived += OnDummyStrikeReceived;
        }

        // Start form intro
        ShowFormIntro();
    }

    private void ShowFormIntro()
    {
        currentPhase = StrikePhase.FormIntro;
        OnPhaseChanged?.Invoke(currentPhase);

        PlayNarration(formIntroClip);

        ShowInstructions(
            "PALM STRIKE TECHNIQUE\n\n" +
            "1. Open palm, fingers together\n" +
            "2. Strike with heel of palm\n" +
            "3. Follow through the target\n" +
            "4. Retract quickly\n\n" +
            "Palm strike > Punch: Less injury risk to your hand");

        StartCoroutine(TransitionToPhaseAfterDelay(StrikePhase.Practice, 5f));
    }

    private IEnumerator TransitionToPhaseAfterDelay(StrikePhase phase, float delay)
    {
        yield return new WaitForSeconds(delay);
        TransitionToPhase(phase);
    }

    private void TransitionToPhase(StrikePhase phase)
    {
        currentPhase = phase;
        OnPhaseChanged?.Invoke(phase);

        switch (phase)
        {
            case StrikePhase.Practice:
                StartPractice();
                break;
            case StrikePhase.Combo:
                StartCombo();
                break;
            case StrikePhase.Complete:
                CompleteExercise();
                break;
        }
    }

    private void StartPractice()
    {
        currentTargetIndex = 0;
        SetCurrentTarget(targetSequence[0]);
        ShowInstructions($"Strike the {currentTargetZone} target.\n\n{strikesPerTarget} strikes per target.");
    }

    private void SetCurrentTarget(TrainingDummy.TargetType target)
    {
        currentTargetZone = target;
        currentStrikeCount = 0;

        // Highlight target on dummy
        if (trainingDummy != null)
        {
            // Clear previous highlight
            foreach (var zone in targetSequence)
            {
                trainingDummy.HighlightZone(zone, false);
            }
            trainingDummy.HighlightZone(target, true);
        }

        OnTargetChanged?.Invoke(target);

        // Show technique hint
        string hint = trainingDummy?.GetTechniqueHint(target) ?? "";
        ShowInstructions($"Target: {target}\n\n{hint}");
    }

    private void StartCombo()
    {
        ShowInstructions(
            "COMBO PRACTICE\n\n" +
            "Strike the highlighted targets in sequence.\n" +
            "Speed and accuracy both matter.");

        // Set up combo sequence
        currentTargetIndex = 0;
        SetCurrentTarget(targetSequence[0]);
    }

    protected override void UpdateExercise()
    {
        UpdateHandTracking();
        DetectStrike();
    }

    private void UpdateHandTracking()
    {
        if (leftHandTransform != null)
        {
            leftHandVelocity = (leftHandTransform.position - lastLeftHandPos).magnitude / Time.deltaTime;
            lastLeftHandPos = leftHandTransform.position;
        }

        if (rightHandTransform != null)
        {
            rightHandVelocity = (rightHandTransform.position - lastRightHandPos).magnitude / Time.deltaTime;
            lastRightHandPos = rightHandTransform.position;
        }

        // Update power meter
        if (powerSlider != null)
        {
            float maxVelocity = Mathf.Max(leftHandVelocity, rightHandVelocity);
            powerSlider.value = Mathf.Clamp01(maxVelocity / 5f);
        }
    }

    private void DetectStrike()
    {
        if (Time.time - lastStrikeTime < strikeTimeout) return;

        // Check for strike conditions
        float maxVelocity = Mathf.Max(leftHandVelocity, rightHandVelocity);
        if (maxVelocity < minimumStrikeVelocity) return;

        // Determine which hand
        Transform strikingHand = leftHandVelocity > rightHandVelocity ? leftHandTransform : rightHandTransform;
        if (strikingHand == null) return;

        // Check if strike is toward dummy
        if (trainingDummy == null) return;

        Vector3 toDummy = (trainingDummy.transform.position - strikingHand.position).normalized;
        float strikeDirection = Vector3.Dot(strikingHand.forward, toDummy);

        if (strikeDirection < 0.5f) return; // Not striking toward dummy

        // Process strike
        ProcessStrikeAttempt(strikingHand, maxVelocity);
    }

    private void OnDummyStrikeReceived(TrainingDummy.StrikeResult result)
    {
        // This is triggered by the dummy's own collision detection
        // We may have already processed this in ProcessStrikeAttempt
    }

    private void ProcessStrikeAttempt(Transform hand, float velocity)
    {
        lastStrikeTime = Time.time;

        // Evaluate form (palm orientation)
        float palmAngle = Vector3.Angle(hand.forward, Vector3.forward);
        bool isPalmStrike = palmAngle < palmOrientationThreshold;
        float formScore = isPalmStrike ? 1f - (palmAngle / palmOrientationThreshold) : 0f;

        // Process strike on dummy
        Vector3 hitDirection = hand.forward;
        var dummyResult = trainingDummy?.ProcessStrike(hand.position, hitDirection, velocity);

        // Calculate scores
        bool hitTarget = dummyResult != null && dummyResult.TargetHit == currentTargetZone;
        float accuracyScore = hitTarget ? 1f : (dummyResult != null ? 0.5f : 0f);
        float powerScore = Mathf.Clamp01(velocity / 4f); // 4 m/s = max power

        float totalScore = formScore * formWeight + accuracyScore * accuracyWeight + powerScore * powerWeight;

        var attempt = new StrikeAttempt
        {
            TargetZone = currentTargetZone,
            ActualHit = dummyResult?.TargetHit ?? currentTargetZone,
            Velocity = velocity,
            FormScore = formScore,
            AccuracyScore = accuracyScore,
            PowerScore = powerScore,
            TotalScore = totalScore,
            IsPalmStrike = isPalmStrike
        };

        strikeHistory.Add(attempt);
        OnStrikeAttempt?.Invoke(attempt);

        // Provide feedback
        ProvideFeedback(attempt);

        // Add score
        AddScore(totalScore * 20f);

        // Advance
        currentStrikeCount++;
        if (currentStrikeCount >= strikesPerTarget)
        {
            AdvanceTarget();
        }
    }

    private void ProvideFeedback(StrikeAttempt attempt)
    {
        if (!attempt.IsPalmStrike)
        {
            PlayNarration(punchNotPalmClip);
            ShowFeedback("Open your palm! Don't punch.", Color.yellow, 2f);
        }
        else if (attempt.FormScore > 0.7f && attempt.AccuracyScore > 0.7f)
        {
            PlayNarration(goodFormClip);
            ShowFeedback($"Excellent! Power: {attempt.PowerScore * 100:F0}%", Color.green, 2f);
        }
        else if (attempt.PowerScore < 0.5f)
        {
            PlayNarration(moreFollowThroughClip);
            ShowFeedback("More follow-through!", Color.yellow, 2f);
        }
        else
        {
            PlayNarration(targetHitClip);
            ShowFeedback($"Hit! Accuracy: {attempt.AccuracyScore * 100:F0}%", Color.white, 2f);
        }

        // Update power display
        if (powerText != null)
        {
            powerText.text = $"Power: {attempt.Velocity:F1} m/s";
        }
    }

    private void AdvanceTarget()
    {
        currentTargetIndex++;

        if (currentPhase == StrikePhase.Practice)
        {
            if (currentTargetIndex >= targetSequence.Length)
            {
                TransitionToPhase(StrikePhase.Combo);
            }
            else
            {
                SetCurrentTarget(targetSequence[currentTargetIndex]);
            }
        }
        else if (currentPhase == StrikePhase.Combo)
        {
            if (currentTargetIndex >= targetSequence.Length)
            {
                TransitionToPhase(StrikePhase.Complete);
            }
            else
            {
                SetCurrentTarget(targetSequence[currentTargetIndex]);
            }
        }
    }

    protected override void OnExerciseComplete()
    {
        if (trainingDummy != null)
        {
            trainingDummy.OnStrikeReceived -= OnDummyStrikeReceived;

            // Clear highlights
            foreach (var zone in targetSequence)
            {
                trainingDummy.HighlightZone(zone, false);
            }
        }

        // Calculate stats
        int totalStrikes = strikeHistory.Count;
        int palmStrikes = 0;
        float avgPower = 0f;
        float avgAccuracy = 0f;

        foreach (var strike in strikeHistory)
        {
            if (strike.IsPalmStrike) palmStrikes++;
            avgPower += strike.PowerScore;
            avgAccuracy += strike.AccuracyScore;
        }

        if (totalStrikes > 0)
        {
            avgPower /= totalStrikes;
            avgAccuracy /= totalStrikes;
        }

        ShowInstructions(
            $"PALM STRIKE TRAINING COMPLETE\n\n" +
            $"Total Strikes: {totalStrikes}\n" +
            $"Palm Strikes: {palmStrikes}/{totalStrikes}\n" +
            $"Avg Power: {avgPower * 100:F0}%\n" +
            $"Avg Accuracy: {avgAccuracy * 100:F0}%\n" +
            $"Score: {score:F0}");
    }

    protected override void OnExerciseReset()
    {
        if (trainingDummy != null)
        {
            trainingDummy.OnStrikeReceived -= OnDummyStrikeReceived;
            trainingDummy.ResetDummy();
        }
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
    /// Gets all strike attempts.
    /// </summary>
    public IReadOnlyList<StrikeAttempt> GetStrikeHistory()
    {
        return strikeHistory.AsReadOnly();
    }

    /// <summary>
    /// Gets average scores for the exercise.
    /// </summary>
    public (float form, float accuracy, float power) GetAverageScores()
    {
        if (strikeHistory.Count == 0) return (0f, 0f, 0f);

        float form = 0f, accuracy = 0f, power = 0f;
        foreach (var strike in strikeHistory)
        {
            form += strike.FormScore;
            accuracy += strike.AccuracyScore;
            power += strike.PowerScore;
        }
        int count = strikeHistory.Count;
        return (form / count, accuracy / count, power / count);
    }

    #endregion
}
