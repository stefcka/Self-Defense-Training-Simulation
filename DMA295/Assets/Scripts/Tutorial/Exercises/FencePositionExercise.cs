using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Fence position training exercise with color feedback.
/// Per issue #109: Player practices defensive fence position with real-time
/// color feedback (green=correct, yellow=partial, red=incorrect).
/// </summary>
public class FencePositionExercise : TutorialExercise
{
    [Header("Hand Tracking")]
    [SerializeField] private Transform leftHandTransform;
    [SerializeField] private Transform rightHandTransform;
    [SerializeField] private Transform headTransform;

    [Header("Fence Position Criteria")]
    [SerializeField] private float targetHandHeight = 0.3f; // Above chest level
    [SerializeField] private float targetHandDistance = 0.4f; // In front of body
    [SerializeField] private float handSpacing = 0.3f; // Between hands
    [SerializeField] private float palmAngleTolerance = 45f; // Degrees from facing forward
    [SerializeField] private float heightTolerance = 0.15f;
    [SerializeField] private float distanceTolerance = 0.15f;

    [Header("Distance Rings")]
    [SerializeField] private DistanceRingRenderer distanceRings;
    [SerializeField] private float interviewZone = 3f;
    [SerializeField] private float reactionalGap = 2f;
    [SerializeField] private float dangerZone = 1.5f;

    [Header("NPC Approach")]
    [SerializeField] private GameObject trainingNPCPrefab;
    [SerializeField] private Transform npcSpawnPoint;
    [SerializeField] private float approachSpeed = 0.5f;

    [Header("Color Feedback")]
    [SerializeField] private Color correctColor = Color.green;
    [SerializeField] private Color partialColor = Color.yellow;
    [SerializeField] private Color incorrectColor = Color.red;
    [SerializeField] private Renderer leftHandFeedback;
    [SerializeField] private Renderer rightHandFeedback;

    [Header("Phases")]
    [SerializeField] private ExercisePhase currentPhase = ExercisePhase.StaticHold;
    [SerializeField] private float phaseHoldTime = 5f;
    [SerializeField] private float correctHoldTime = 0f;

    [Header("Narrator")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip introClip;
    [SerializeField] private AudioClip handsHigherClip;
    [SerializeField] private AudioClip handsForwardClip;
    [SerializeField] private AudioClip goodFormClip;
    [SerializeField] private AudioClip phaseCompleteClip;

    private GameObject currentNPC;
    private FenceQuality lastQuality = FenceQuality.Incorrect;
    private float lastCorrectionTime = 0f;
    private const float CORRECTION_COOLDOWN = 3f;

    public enum ExercisePhase
    {
        StaticHold,
        NPCApproach,
        MaintainWhileSpeaking,
        Complete
    }

    public enum FenceQuality
    {
        Correct,
        Partial,
        Incorrect
    }

    [System.Serializable]
    public class FenceEvaluation
    {
        public FenceQuality OverallQuality;
        public bool HeightCorrect;
        public bool DistanceCorrect;
        public bool SpacingCorrect;
        public bool PalmsCorrect;
        public string CorrectionHint;
    }

    // Events
    public event System.Action<ExercisePhase> OnPhaseChanged;
    public event System.Action<FenceEvaluation> OnFenceEvaluated;
    public event System.Action<float> OnCorrectHoldUpdated;

    // Public accessors
    public ExercisePhase CurrentPhase => currentPhase;
    public float CorrectHoldTime => correctHoldTime;
    public FenceQuality LastQuality => lastQuality;

    protected override void OnExerciseStart()
    {
        currentPhase = ExercisePhase.StaticHold;
        correctHoldTime = 0f;
        lastCorrectionTime = 0f;

        // Get hand transforms from hand tracking
        if (HandTrackingState.Instance != null)
        {
            leftHandTransform = HandTrackingState.Instance.LeftHandTransform;
            rightHandTransform = HandTrackingState.Instance.RightHandTransform;
            headTransform = HandTrackingState.Instance.HeadTransform;
        }

        // Fallback to camera
        if (headTransform == null && Camera.main != null)
        {
            headTransform = Camera.main.transform;
        }

        // Setup distance rings
        SetupDistanceRings();

        // Play intro
        PlayNarration(introClip);

        ShowInstructions(
            "FENCE POSITION\n\n" +
            "Raise your hands to chest level, palms forward.\n" +
            "Keep hands between you and any threat.\n" +
            "Maintain this position as the NPC approaches.");
    }

    private void SetupDistanceRings()
    {
        if (distanceRings != null && headTransform != null)
        {
            distanceRings.SetCenter(headTransform);
            distanceRings.SetZones(interviewZone, reactionalGap, dangerZone);
            distanceRings.Activate();
        }
    }

    protected override void UpdateExercise()
    {
        // Evaluate fence position
        var evaluation = EvaluateFencePosition();
        lastQuality = evaluation.OverallQuality;

        // Update visual feedback
        UpdateColorFeedback(evaluation);

        // Track correct hold time
        if (evaluation.OverallQuality == FenceQuality.Correct)
        {
            correctHoldTime += Time.deltaTime;
            OnCorrectHoldUpdated?.Invoke(correctHoldTime);
        }
        else
        {
            // Provide correction hints
            if (Time.time - lastCorrectionTime > CORRECTION_COOLDOWN && !string.IsNullOrEmpty(evaluation.CorrectionHint))
            {
                ProvideCorrection(evaluation);
                lastCorrectionTime = Time.time;
            }
        }

        OnFenceEvaluated?.Invoke(evaluation);

        // Phase-specific updates
        switch (currentPhase)
        {
            case ExercisePhase.StaticHold:
                UpdateStaticHold();
                break;
            case ExercisePhase.NPCApproach:
                UpdateNPCApproach();
                break;
            case ExercisePhase.MaintainWhileSpeaking:
                UpdateMaintainWhileSpeaking();
                break;
        }
    }

    private FenceEvaluation EvaluateFencePosition()
    {
        var eval = new FenceEvaluation();

        if (leftHandTransform == null || rightHandTransform == null || headTransform == null)
        {
            eval.OverallQuality = FenceQuality.Incorrect;
            eval.CorrectionHint = "Hand tracking not available";
            return eval;
        }

        Vector3 headPos = headTransform.position;
        Vector3 leftPos = leftHandTransform.position;
        Vector3 rightPos = rightHandTransform.position;

        // Check height (relative to head)
        float leftHeight = leftPos.y - headPos.y + 0.3f; // Chest is ~0.3m below head
        float rightHeight = rightPos.y - headPos.y + 0.3f;
        eval.HeightCorrect = Mathf.Abs(leftHeight - targetHandHeight) < heightTolerance &&
                            Mathf.Abs(rightHeight - targetHandHeight) < heightTolerance;

        // Check distance from body
        Vector3 bodyForward = headTransform.forward;
        bodyForward.y = 0;
        bodyForward.Normalize();

        float leftDist = Vector3.Dot(leftPos - headPos, bodyForward);
        float rightDist = Vector3.Dot(rightPos - headPos, bodyForward);
        eval.DistanceCorrect = leftDist > targetHandDistance - distanceTolerance &&
                               rightDist > targetHandDistance - distanceTolerance;

        // Check spacing
        float spacing = Vector3.Distance(leftPos, rightPos);
        eval.SpacingCorrect = spacing > handSpacing * 0.7f && spacing < handSpacing * 1.5f;

        // Check palm orientation (palms facing forward)
        // Using hand forward direction as proxy for palm
        if (leftHandTransform != null && rightHandTransform != null)
        {
            float leftAngle = Vector3.Angle(leftHandTransform.forward, bodyForward);
            float rightAngle = Vector3.Angle(rightHandTransform.forward, bodyForward);
            eval.PalmsCorrect = leftAngle < palmAngleTolerance && rightAngle < palmAngleTolerance;
        }
        else
        {
            eval.PalmsCorrect = true; // Skip if not available
        }

        // Calculate overall quality
        int correctCount = (eval.HeightCorrect ? 1 : 0) +
                          (eval.DistanceCorrect ? 1 : 0) +
                          (eval.SpacingCorrect ? 1 : 0) +
                          (eval.PalmsCorrect ? 1 : 0);

        if (correctCount == 4)
        {
            eval.OverallQuality = FenceQuality.Correct;
        }
        else if (correctCount >= 2)
        {
            eval.OverallQuality = FenceQuality.Partial;
        }
        else
        {
            eval.OverallQuality = FenceQuality.Incorrect;
        }

        // Generate correction hint
        if (!eval.HeightCorrect)
        {
            eval.CorrectionHint = leftHeight < targetHandHeight - heightTolerance
                ? "Raise your hands higher"
                : "Lower your hands slightly";
        }
        else if (!eval.DistanceCorrect)
        {
            eval.CorrectionHint = "Extend your hands forward";
        }
        else if (!eval.SpacingCorrect)
        {
            eval.CorrectionHint = spacing < handSpacing * 0.7f
                ? "Spread your hands wider"
                : "Bring your hands closer together";
        }

        return eval;
    }

    private void UpdateColorFeedback(FenceEvaluation eval)
    {
        Color feedbackColor = eval.OverallQuality switch
        {
            FenceQuality.Correct => correctColor,
            FenceQuality.Partial => partialColor,
            _ => incorrectColor
        };

        if (leftHandFeedback != null)
        {
            leftHandFeedback.material.color = feedbackColor;
            leftHandFeedback.material.SetColor("_EmissionColor", feedbackColor * 0.5f);
        }

        if (rightHandFeedback != null)
        {
            rightHandFeedback.material.color = feedbackColor;
            rightHandFeedback.material.SetColor("_EmissionColor", feedbackColor * 0.5f);
        }
    }

    private void ProvideCorrection(FenceEvaluation eval)
    {
        if (!eval.HeightCorrect)
        {
            PlayNarration(handsHigherClip);
        }
        else if (!eval.DistanceCorrect)
        {
            PlayNarration(handsForwardClip);
        }

        ShowFeedback(eval.CorrectionHint, partialColor, 2f);
    }

    #region Phase Updates

    private void UpdateStaticHold()
    {
        if (correctHoldTime >= phaseHoldTime)
        {
            AddScore(30f);
            PlayNarration(goodFormClip);
            TransitionToPhase(ExercisePhase.NPCApproach);
        }
    }

    private void UpdateNPCApproach()
    {
        // Spawn NPC if needed
        if (currentNPC == null && trainingNPCPrefab != null && npcSpawnPoint != null)
        {
            currentNPC = Instantiate(trainingNPCPrefab, npcSpawnPoint.position, npcSpawnPoint.rotation);
        }

        // Move NPC toward player
        if (currentNPC != null && headTransform != null)
        {
            Vector3 targetPos = headTransform.position;
            targetPos.y = currentNPC.transform.position.y;

            float distance = Vector3.Distance(currentNPC.transform.position, targetPos);

            if (distance > dangerZone)
            {
                currentNPC.transform.position = Vector3.MoveTowards(
                    currentNPC.transform.position,
                    targetPos,
                    approachSpeed * Time.deltaTime
                );
                currentNPC.transform.LookAt(targetPos);
            }
            else
            {
                // NPC reached danger zone - check if fence was maintained
                float holdPercentage = correctHoldTime / (phaseHoldTime * 2);
                AddScore(holdPercentage * 30f);
                TransitionToPhase(ExercisePhase.MaintainWhileSpeaking);
            }
        }
    }

    private void UpdateMaintainWhileSpeaking()
    {
        // In this phase, the NPC speaks and player must maintain fence
        if (correctHoldTime >= phaseHoldTime * 3)
        {
            AddScore(40f);
            PlayNarration(phaseCompleteClip);
            TransitionToPhase(ExercisePhase.Complete);
            CompleteExercise();
        }
    }

    private void TransitionToPhase(ExercisePhase newPhase)
    {
        currentPhase = newPhase;
        correctHoldTime = 0f;
        OnPhaseChanged?.Invoke(newPhase);

        switch (newPhase)
        {
            case ExercisePhase.NPCApproach:
                ShowInstructions("Maintain your fence as the NPC approaches.\nDon't let them inside your reactionary gap.");
                break;
            case ExercisePhase.MaintainWhileSpeaking:
                ShowInstructions("The NPC is speaking to you.\nMaintain your fence while listening.");
                break;
        }

        Debug.Log($"[FencePosition] Transitioned to phase: {newPhase}");
    }

    #endregion

    protected override void OnExerciseComplete()
    {
        if (currentNPC != null)
        {
            Destroy(currentNPC);
        }

        if (distanceRings != null)
        {
            distanceRings.Deactivate();
        }

        ShowInstructions(
            $"Exercise Complete\n\n" +
            $"Score: {score:F0}\n\n" +
            "The fence position creates a barrier while appearing non-threatening.");
    }

    protected override void OnExerciseReset()
    {
        if (currentNPC != null)
        {
            Destroy(currentNPC);
        }

        if (distanceRings != null)
        {
            distanceRings.Deactivate();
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
    /// Gets the current fence evaluation.
    /// </summary>
    public FenceEvaluation GetCurrentEvaluation()
    {
        return EvaluateFencePosition();
    }

    /// <summary>
    /// Manually triggers a phase transition (for testing).
    /// </summary>
    public void TriggerPhaseTransition(ExercisePhase phase)
    {
        TransitionToPhase(phase);
    }

    /// <summary>
    /// Gets the distance zone the NPC is currently in.
    /// </summary>
    public string GetNPCDistanceZone()
    {
        if (currentNPC == null || headTransform == null) return "None";

        float distance = Vector3.Distance(currentNPC.transform.position, headTransform.position);

        if (distance <= dangerZone) return "Danger";
        if (distance <= reactionalGap) return "Reactionary";
        if (distance <= interviewZone) return "Interview";
        return "Outside";
    }

    #endregion
}
