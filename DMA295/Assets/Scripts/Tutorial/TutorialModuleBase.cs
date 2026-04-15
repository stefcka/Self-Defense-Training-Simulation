using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Base class for tutorial modules.
/// Manages exercise progression and module scoring.
/// </summary>
public abstract class TutorialModuleBase : MonoBehaviour
{
    [Header("Module Info")]
    [SerializeField] protected int moduleIndex;
    [SerializeField] protected string moduleName;

    /// <summary>
    /// Gets the module index (0-4).
    /// </summary>
    public int ModuleIndex => moduleIndex;

    [Header("Exercises")]
    [SerializeField] protected List<TutorialExercise> exercises = new List<TutorialExercise>();
    [SerializeField] protected int currentExerciseIndex = 0;

    [Header("UI References")]
    [SerializeField] protected GameObject moduleUI;
    [SerializeField] protected TMPro.TextMeshProUGUI moduleTitle;
    [SerializeField] protected TMPro.TextMeshProUGUI progressText;
    [SerializeField] protected UnityEngine.UI.Button nextButton;
    [SerializeField] protected UnityEngine.UI.Button prevButton;
    [SerializeField] protected UnityEngine.UI.Button exitButton;

    [Header("Narrator")]
    [SerializeField] protected AudioSource narratorAudio;
    [SerializeField] protected AudioClip introClip;
    [SerializeField] protected AudioClip outroClip;

    [Header("State")]
    [SerializeField] protected bool isActive = false;
    [SerializeField] protected List<float> exerciseScores = new List<float>();

    // Events
    public event System.Action OnModuleStarted;
    public event System.Action<float> OnModuleCompleted;

    protected virtual void Start()
    {
        SetupUI();
        StartModule();
    }

    protected virtual void SetupUI()
    {
        if (moduleTitle != null)
            moduleTitle.text = moduleName;

        if (nextButton != null)
            nextButton.onClick.AddListener(NextExercise);

        if (prevButton != null)
            prevButton.onClick.AddListener(PreviousExercise);

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitModule);

        UpdateProgressDisplay();
    }

    #region Module Lifecycle

    public virtual void StartModule()
    {
        isActive = true;
        currentExerciseIndex = 0;
        exerciseScores.Clear();

        for (int i = 0; i < exercises.Count; i++)
        {
            exerciseScores.Add(0f);
        }

        OnModuleStarted?.Invoke();

        // Play intro narration
        if (narratorAudio != null && introClip != null)
        {
            narratorAudio.clip = introClip;
            narratorAudio.Play();
        }

        // Start first exercise after intro
        Invoke(nameof(StartCurrentExercise), introClip != null ? introClip.length + 0.5f : 0.5f);
    }

    public virtual void CompleteModule()
    {
        isActive = false;

        // Calculate overall score
        float totalScore = CalculateModuleScore();

        // Play outro narration
        if (narratorAudio != null && outroClip != null)
        {
            narratorAudio.clip = outroClip;
            narratorAudio.Play();
        }

        OnModuleCompleted?.Invoke(totalScore);

        // Report to TutorialManager
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.CompleteModule(moduleIndex, totalScore);
        }
    }

    public virtual void ExitModule()
    {
        isActive = false;

        // Stop any active exercise
        if (currentExerciseIndex < exercises.Count && exercises[currentExerciseIndex] != null)
        {
            exercises[currentExerciseIndex].ResetExercise();
        }

        // Return to hub
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.ReturnToHub();
        }
    }

    #endregion

    #region Exercise Navigation

    protected virtual void StartCurrentExercise()
    {
        if (currentExerciseIndex >= exercises.Count)
        {
            CompleteModule();
            return;
        }

        var exercise = exercises[currentExerciseIndex];
        if (exercise != null)
        {
            exercise.OnExerciseCompleted += OnExerciseCompleted;
            exercise.StartExercise();
        }

        UpdateProgressDisplay();
        UpdateNavigationButtons();
    }

    protected virtual void OnExerciseCompleted(float score)
    {
        // Store score
        if (currentExerciseIndex < exerciseScores.Count)
        {
            exerciseScores[currentExerciseIndex] = score;
        }

        // Unsubscribe
        var exercise = exercises[currentExerciseIndex];
        if (exercise != null)
        {
            exercise.OnExerciseCompleted -= OnExerciseCompleted;
        }

        UpdateProgressDisplay();
    }

    public virtual void NextExercise()
    {
        // Complete current if still active
        if (currentExerciseIndex < exercises.Count)
        {
            var current = exercises[currentExerciseIndex];
            if (current != null && current.IsActive)
            {
                current.CompleteExercise();
            }
        }

        currentExerciseIndex++;

        if (currentExerciseIndex >= exercises.Count)
        {
            CompleteModule();
        }
        else
        {
            StartCurrentExercise();
        }
    }

    public virtual void PreviousExercise()
    {
        if (currentExerciseIndex <= 0) return;

        // Reset current
        if (currentExerciseIndex < exercises.Count)
        {
            var current = exercises[currentExerciseIndex];
            if (current != null)
            {
                current.ResetExercise();
            }
        }

        currentExerciseIndex--;
        StartCurrentExercise();
    }

    #endregion

    #region Scoring

    protected virtual float CalculateModuleScore()
    {
        if (exerciseScores.Count == 0) return 0f;

        float total = 0f;
        foreach (float score in exerciseScores)
        {
            total += score;
        }

        return total / exerciseScores.Count;
    }

    #endregion

    #region UI

    protected virtual void UpdateProgressDisplay()
    {
        if (progressText != null)
        {
            int completed = 0;
            for (int i = 0; i < exerciseScores.Count; i++)
            {
                if (exerciseScores[i] > 0 || i < currentExerciseIndex)
                    completed++;
            }

            progressText.text = $"Exercise {currentExerciseIndex + 1} of {exercises.Count}";
        }
    }

    protected virtual void UpdateNavigationButtons()
    {
        if (prevButton != null)
            prevButton.interactable = currentExerciseIndex > 0;

        if (nextButton != null)
        {
            bool isLast = currentExerciseIndex >= exercises.Count - 1;
            var buttonText = nextButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.text = isLast ? "Finish" : "Next";
            }
        }
    }

    #endregion
}
