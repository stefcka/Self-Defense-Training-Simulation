using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Module 1: Situational Awareness
/// Per issue #103: Implement scoring and tech showcase verification.
///
/// Exercises:
/// 1. Cooper Color Code (existing)
/// 2. OODA Loop (existing)
/// 3. Left of Bang (issue #102)
///
/// Tech verification:
/// - Gaze tracking for scanning
/// - Post-processing for Cooper borders
/// - World-space UI for labels and panels
/// </summary>
public class Module1SituationalAwareness : TutorialModuleBase
{
    [Header("Module 1 Specific")]
    [SerializeField] private CooperColorCodeExercise cooperExercise;
    [SerializeField] private OODALoopExercise oodaExercise;
    [SerializeField] private LeftOfBangExercise leftOfBangExercise;

    [Header("Tech Verification")]
    [SerializeField] private bool gazeTrackingVerified = false;
    [SerializeField] private bool postProcessingVerified = false;
    [SerializeField] private bool worldSpaceUIVerified = false;

    [Header("Scoring")]
    [SerializeField] private float cooperWeight = 0.3f;
    [SerializeField] private float oodaWeight = 0.3f;
    [SerializeField] private float leftOfBangWeight = 0.4f;

    // Events
    public event System.Action<string, bool> OnTechVerified;

    public bool IsAllTechVerified => gazeTrackingVerified && postProcessingVerified && worldSpaceUIVerified;

    protected override void Start()
    {
        moduleName = "Situational Awareness";
        moduleIndex = 0;

        // Set up exercises list
        exercises.Clear();
        if (cooperExercise != null) exercises.Add(cooperExercise);
        if (oodaExercise != null) exercises.Add(oodaExercise);
        if (leftOfBangExercise != null) exercises.Add(leftOfBangExercise);

        base.Start();
    }

    public override void StartModule()
    {
        base.StartModule();

        // Begin tech verification
        StartCoroutine(VerifyTechShowcase());
    }

    private System.Collections.IEnumerator VerifyTechShowcase()
    {
        yield return new WaitForSeconds(1f);

        // Verify gaze tracking
        gazeTrackingVerified = VerifyGazeTracking();
        OnTechVerified?.Invoke("GazeTracking", gazeTrackingVerified);

        // Verify post-processing
        postProcessingVerified = VerifyPostProcessing();
        OnTechVerified?.Invoke("PostProcessing", postProcessingVerified);

        // Verify world-space UI
        worldSpaceUIVerified = VerifyWorldSpaceUI();
        OnTechVerified?.Invoke("WorldSpaceUI", worldSpaceUIVerified);

        if (IsAllTechVerified)
        {
            Debug.Log("[Module1] All tech showcases verified successfully");
        }
        else
        {
            Debug.LogWarning("[Module1] Some tech showcases failed verification");
        }
    }

    private bool VerifyGazeTracking()
    {
        // Check if gaze/head tracking is available
        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            return true;
        }

        // Fallback to main camera
        return Camera.main != null;
    }

    private bool VerifyPostProcessing()
    {
#if UNITY_URP
        // Check for URP volume or post-processing stack
        var volume = FindAnyObjectByType<UnityEngine.Rendering.Volume>();
        if (volume != null)
        {
            return true;
        }
#endif

        // Check for Cooper Border Renderer
        var cooperBorder = FindAnyObjectByType<CooperBorderRenderer>();
        return cooperBorder != null;
    }

    private bool VerifyWorldSpaceUI()
    {
        // Check for world-space canvases
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            if (canvas.renderMode == RenderMode.WorldSpace)
            {
                return true;
            }
        }

        return false;
    }

    protected override float CalculateModuleScore()
    {
        float totalScore = 0f;

        if (exerciseScores.Count >= 3)
        {
            totalScore += exerciseScores[0] * cooperWeight;
            totalScore += exerciseScores[1] * oodaWeight;
            totalScore += exerciseScores[2] * leftOfBangWeight;
        }
        else
        {
            // Fallback to average
            totalScore = base.CalculateModuleScore();
        }

        // Small bonus if all tech verified
        if (IsAllTechVerified)
        {
            totalScore = Mathf.Min(100f, totalScore + 5f);
        }

        return totalScore;
    }

    #region Public API

    /// <summary>
    /// Gets the tech verification status.
    /// </summary>
    public (bool gaze, bool postProcess, bool worldUI) GetTechStatus()
    {
        return (gazeTrackingVerified, postProcessingVerified, worldSpaceUIVerified);
    }

    /// <summary>
    /// Gets individual exercise scores.
    /// </summary>
    public (float cooper, float ooda, float leftOfBang) GetExerciseScores()
    {
        float cooper = exerciseScores.Count > 0 ? exerciseScores[0] : 0f;
        float ooda = exerciseScores.Count > 1 ? exerciseScores[1] : 0f;
        float leftOfBang = exerciseScores.Count > 2 ? exerciseScores[2] : 0f;
        return (cooper, ooda, leftOfBang);
    }

    /// <summary>
    /// Manually triggers tech verification (for testing).
    /// </summary>
    public void TriggerTechVerification()
    {
        StartCoroutine(VerifyTechShowcase());
    }

    #endregion
}
