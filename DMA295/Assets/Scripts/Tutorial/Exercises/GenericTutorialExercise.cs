using UnityEngine;

/// <summary>
/// A generic exercise implementation for tutorial exercises that don't have
/// specific implementations yet. Provides basic timer-based progression.
///
/// Use this for exercises that are primarily informational or demonstration-based,
/// such as GuidedVisualization in Module 5.
/// </summary>
public class GenericTutorialExercise : TutorialExercise
{
    [Header("Generic Exercise Settings")]
    [Tooltip("Time in seconds before the exercise auto-completes. Set to 0 for manual completion only.")]
    [SerializeField] private float autoCompleteTime = 30f;

    [Tooltip("Base score awarded for completing the exercise.")]
    [SerializeField] private float baseScore = 80f;

    [Tooltip("Bonus points for completing before the time limit.")]
    [SerializeField] private float timeBonus = 20f;

    private float exerciseTimer;
    private bool manuallyCompleted;
    private float manualScore;

    protected override void OnExerciseStart()
    {
        exerciseTimer = 0f;
        manuallyCompleted = false;

        Debug.Log($"[GenericExercise] Started: {exerciseName}");
        Debug.Log($"[GenericExercise] Instructions: {instructions}");
    }

    protected override void UpdateExercise()
    {
        exerciseTimer += Time.deltaTime;

        // Auto-complete after time limit if configured
        if (autoCompleteTime > 0 && exerciseTimer >= autoCompleteTime && !manuallyCompleted)
        {
            Debug.Log($"[GenericExercise] Auto-completing: {exerciseName}");
            CompleteExercise();
        }
    }

    protected override void OnExerciseComplete()
    {
        Debug.Log($"[GenericExercise] Completed: {exerciseName} with score {score:F1}");
    }

    protected override void OnExerciseReset()
    {
        exerciseTimer = 0f;
        manuallyCompleted = false;
        manualScore = 0f;
    }

    protected override float CalculateFinalScore()
    {
        // If manually completed with a specific score, use that score
        if (manuallyCompleted)
        {
            return Mathf.Clamp(manualScore, 0f, 100f);
        }

        float finalScore = baseScore;

        // Add time bonus for quick completion
        if (autoCompleteTime > 0 && exerciseTimer < autoCompleteTime)
        {
            float timeRatio = 1f - (exerciseTimer / autoCompleteTime);
            finalScore += timeBonus * timeRatio;
        }

        return Mathf.Clamp(finalScore, 0f, 100f);
    }

    /// <summary>
    /// Manually completes the exercise with a specific score.
    /// </summary>
    public void ManualComplete(float scoreValue)
    {
        manuallyCompleted = true;
        manualScore = scoreValue;
        CompleteExercise();
    }

    /// <summary>
    /// Manually completes the exercise with the default base score.
    /// </summary>
    public void ManualComplete()
    {
        ManualComplete(baseScore);
    }
}
