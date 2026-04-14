using UnityEngine;
using System.Collections;

/// <summary>
/// Base class for all tutorial exercises.
/// Provides common functionality for scoring, timing, and progression.
/// </summary>
public abstract class TutorialExercise : MonoBehaviour
{
    [Header("Exercise Info")]
    [SerializeField] protected string exerciseName;
    [SerializeField] protected string instructions;
    [SerializeField] protected float timeLimit = 0f; // 0 = no limit

    [Header("State")]
    [SerializeField] protected bool isActive = false;
    [SerializeField] protected bool isCompleted = false;
    [SerializeField] protected float score = 0f;
    [SerializeField] protected float elapsedTime = 0f;

    [Header("UI References")]
    [SerializeField] protected GameObject instructionPanel;
    [SerializeField] protected TMPro.TextMeshProUGUI instructionText;
    [SerializeField] protected TMPro.TextMeshProUGUI timerText;
    [SerializeField] protected TMPro.TextMeshProUGUI scoreText;

    // Events
    public event System.Action OnExerciseStarted;
    public event System.Action<float> OnExerciseCompleted;
    public event System.Action<float> OnScoreChanged;

    public string ExerciseName => exerciseName;
    public bool IsActive => isActive;
    public bool IsCompleted => isCompleted;
    public float Score => score;

    protected virtual void Update()
    {
        if (!isActive) return;

        elapsedTime += Time.deltaTime;

        if (timerText != null && timeLimit > 0)
        {
            float remaining = Mathf.Max(0, timeLimit - elapsedTime);
            timerText.text = FormatTime(remaining);

            if (remaining <= 0)
            {
                OnTimeUp();
            }
        }

        UpdateExercise();
    }

    #region Lifecycle

    public virtual void StartExercise()
    {
        isActive = true;
        isCompleted = false;
        score = 0f;
        elapsedTime = 0f;

        if (instructionPanel != null)
            instructionPanel.SetActive(true);

        if (instructionText != null)
            instructionText.text = instructions;

        OnExerciseStarted?.Invoke();
        OnExerciseStart();
    }

    public virtual void CompleteExercise()
    {
        if (isCompleted) return;

        isActive = false;
        isCompleted = true;

        // Calculate final score
        score = CalculateFinalScore();

        // Notify
        OnExerciseCompleted?.Invoke(score);

        // Report to TutorialManager
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.CompleteExercise(
                TutorialManager.Instance.CurrentExercise,
                score
            );
        }

        OnExerciseComplete();
    }

    public virtual void ResetExercise()
    {
        isActive = false;
        isCompleted = false;
        score = 0f;
        elapsedTime = 0f;

        OnExerciseReset();
    }

    protected virtual void OnTimeUp()
    {
        CompleteExercise();
    }

    #endregion

    #region Abstract Methods

    /// <summary>
    /// Called when the exercise starts. Override to set up exercise state.
    /// </summary>
    protected abstract void OnExerciseStart();

    /// <summary>
    /// Called every frame while the exercise is active.
    /// </summary>
    protected abstract void UpdateExercise();

    /// <summary>
    /// Called when the exercise completes. Override for cleanup.
    /// </summary>
    protected abstract void OnExerciseComplete();

    /// <summary>
    /// Called when the exercise is reset.
    /// </summary>
    protected virtual void OnExerciseReset() { }

    /// <summary>
    /// Calculate the final score for this exercise (0-100).
    /// </summary>
    protected abstract float CalculateFinalScore();

    #endregion

    #region Scoring

    protected void AddScore(float points)
    {
        score += points;
        OnScoreChanged?.Invoke(score);
        UpdateScoreDisplay();
    }

    protected void SetScore(float newScore)
    {
        score = newScore;
        OnScoreChanged?.Invoke(score);
        UpdateScoreDisplay();
    }

    protected void UpdateScoreDisplay()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {score:F0}";
        }
    }

    #endregion

    #region UI

    public void ShowInstructions(string text)
    {
        if (instructionText != null)
            instructionText.text = text;

        if (instructionPanel != null)
            instructionPanel.SetActive(true);
    }

    public void HideInstructions()
    {
        if (instructionPanel != null)
            instructionPanel.SetActive(false);
    }

    protected void ShowFeedback(string message, Color color, float duration = 2f)
    {
        StartCoroutine(ShowFeedbackCoroutine(message, color, duration));
    }

    private IEnumerator ShowFeedbackCoroutine(string message, Color color, float duration)
    {
        if (instructionText != null)
        {
            string originalText = instructionText.text;
            Color originalColor = instructionText.color;

            instructionText.text = message;
            instructionText.color = color;

            yield return new WaitForSeconds(duration);

            instructionText.text = originalText;
            instructionText.color = originalColor;
        }
    }

    #endregion

    #region Helpers

    protected string FormatTime(float seconds)
    {
        int mins = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        return $"{mins}:{secs:00}";
    }

    protected float GetCompletionBonus()
    {
        if (timeLimit <= 0) return 0;

        // Bonus for finishing quickly
        float timeRatio = 1f - (elapsedTime / timeLimit);
        return Mathf.Clamp01(timeRatio) * 20f; // Up to 20 bonus points
    }

    #endregion
}
