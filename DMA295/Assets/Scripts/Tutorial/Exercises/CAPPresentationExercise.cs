using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Criminal Assessment Profile (CAP) presentation exercise.
/// Per issue #104: Present resource predator vs. process predator distinction,
/// target selection criteria, and how criminals evaluate victims.
/// </summary>
public class CAPPresentationExercise : TutorialExercise
{
    [Header("Presentation Settings")]
    [SerializeField] private List<CAPSlide> slides = new List<CAPSlide>();
    [SerializeField] private int currentSlideIndex = 0;
    [SerializeField] private float autoAdvanceDelay = 0f; // 0 = manual advance only

    [Header("World Space Panels")]
    [SerializeField] private GameObject presentationPanel;
    [SerializeField] private TMPro.TextMeshProUGUI titleText;
    [SerializeField] private TMPro.TextMeshProUGUI contentText;
    [SerializeField] private UnityEngine.UI.Image illustrationImage;
    [SerializeField] private Transform panelPosition;

    [Header("Quiz")]
    [SerializeField] private List<CAPQuizQuestion> quizQuestions = new List<CAPQuizQuestion>();
    [SerializeField] private int currentQuizIndex = 0;
    [SerializeField] private int correctAnswers = 0;

    [Header("Narrator")]
    [SerializeField] private AudioSource narratorAudio;

    [Header("State")]
    [SerializeField] private PresentationPhase currentPhase = PresentationPhase.Presentation;

    public enum PresentationPhase
    {
        Presentation,
        Quiz,
        Results
    }

    public enum PredatorType
    {
        Resource,
        Process
    }

    [System.Serializable]
    public class CAPSlide
    {
        public string Title;
        [TextArea(3, 5)]
        public string Content;
        public Sprite Illustration;
        public AudioClip NarrationClip;
        public PredatorType? RelatedPredatorType;
    }

    [System.Serializable]
    public class CAPQuizQuestion
    {
        [TextArea(2, 3)]
        public string Question;
        public string[] Answers;
        public int CorrectAnswerIndex;
        public PredatorType CorrectType;
        [TextArea(2, 3)]
        public string Explanation;
    }

    // Events
    public event System.Action<int> OnSlideChanged;
    public event System.Action<PresentationPhase> OnPhaseChanged;
    public event System.Action<bool> OnQuizAnswered;

    // Public accessors
    public PresentationPhase CurrentPhase => currentPhase;
    public int CurrentSlideIndex => currentSlideIndex;
    public int CurrentQuizIndex => currentQuizIndex;
    public int CorrectAnswers => correctAnswers;
    public int TotalQuestions => quizQuestions.Count;

    protected override void OnExerciseStart()
    {
        currentSlideIndex = 0;
        currentQuizIndex = 0;
        correctAnswers = 0;
        currentPhase = PresentationPhase.Presentation;

        InitializeDefaultContent();

        if (presentationPanel != null)
        {
            presentationPanel.SetActive(true);
            PositionPanel();
        }

        ShowSlide(0);
    }

    private void InitializeDefaultContent()
    {
        if (slides.Count == 0)
        {
            // Create default slides for CAP presentation
            slides.Add(new CAPSlide
            {
                Title = "Criminal Assessment Profile",
                Content = "Understanding how criminals think helps you avoid becoming a target.\n\n" +
                         "Criminals evaluate potential victims based on specific criteria.",
                RelatedPredatorType = null
            });

            slides.Add(new CAPSlide
            {
                Title = "Resource Predators",
                Content = "Resource predators want something specific:\n" +
                         "- Money, valuables, vehicle\n" +
                         "- Quick transaction preferred\n" +
                         "- Violence is a tool, not the goal\n" +
                         "- May respond to compliance or negotiation",
                RelatedPredatorType = PredatorType.Resource
            });

            slides.Add(new CAPSlide
            {
                Title = "Process Predators",
                Content = "Process predators seek the experience itself:\n" +
                         "- Violence IS the goal\n" +
                         "- Power, control, dominance\n" +
                         "- Compliance may escalate the situation\n" +
                         "- More dangerous, requires escape/resistance",
                RelatedPredatorType = PredatorType.Process
            });

            slides.Add(new CAPSlide
            {
                Title = "Target Selection Criteria",
                Content = "Criminals look for:\n" +
                         "- Distracted targets (phones, headphones)\n" +
                         "- Isolated individuals\n" +
                         "- Submissive body language\n" +
                         "- Predictable routines\n" +
                         "- Lack of awareness",
                RelatedPredatorType = null
            });

            slides.Add(new CAPSlide
            {
                Title = "Hard Target Signals",
                Content = "Appear as a harder target:\n" +
                         "- Maintain awareness (Yellow state)\n" +
                         "- Make eye contact with strangers\n" +
                         "- Walk with purpose and confidence\n" +
                         "- Vary your routines\n" +
                         "- Trust your instincts",
                RelatedPredatorType = null
            });
        }

        if (quizQuestions.Count == 0)
        {
            // Create default quiz questions
            quizQuestions.Add(new CAPQuizQuestion
            {
                Question = "A mugger demands your wallet and says 'Give me your money and I'll leave.' What type of predator is this likely?",
                Answers = new[] { "Resource Predator", "Process Predator" },
                CorrectAnswerIndex = 0,
                CorrectType = PredatorType.Resource,
                Explanation = "Resource predators want something specific (money) and prefer a quick transaction."
            });

            quizQuestions.Add(new CAPQuizQuestion
            {
                Question = "An attacker corners you and seems to enjoy your fear, making threats without clear demands. What type?",
                Answers = new[] { "Resource Predator", "Process Predator" },
                CorrectAnswerIndex = 1,
                CorrectType = PredatorType.Process,
                Explanation = "Process predators seek the experience of domination and control."
            });

            quizQuestions.Add(new CAPQuizQuestion
            {
                Question = "With a resource predator, compliance (giving them what they want):",
                Answers = new[] { "Usually ends the encounter", "Usually escalates the situation", "Has no effect" },
                CorrectAnswerIndex = 0,
                CorrectType = PredatorType.Resource,
                Explanation = "Resource predators typically leave once they get what they want."
            });

            quizQuestions.Add(new CAPQuizQuestion
            {
                Question = "With a process predator, compliance may:",
                Answers = new[] { "End the encounter safely", "Escalate the violence", "Make them lose interest" },
                CorrectAnswerIndex = 1,
                CorrectType = PredatorType.Process,
                Explanation = "Process predators feed on submission and may escalate when victims comply."
            });
        }
    }

    protected override void UpdateExercise()
    {
        // Handle auto-advance if configured
        if (autoAdvanceDelay > 0 && currentPhase == PresentationPhase.Presentation)
        {
            // Auto-advance logic would go here
        }
    }

    private void PositionPanel()
    {
        if (presentationPanel != null && panelPosition != null)
        {
            presentationPanel.transform.position = panelPosition.position;
            presentationPanel.transform.rotation = panelPosition.rotation;
        }
    }

    #region Slide Navigation

    public void ShowSlide(int index)
    {
        if (index < 0 || index >= slides.Count) return;

        currentSlideIndex = index;
        var slide = slides[index];

        if (titleText != null)
            titleText.text = slide.Title;

        if (contentText != null)
            contentText.text = slide.Content;

        if (illustrationImage != null)
        {
            illustrationImage.sprite = slide.Illustration;
            illustrationImage.gameObject.SetActive(slide.Illustration != null);
        }

        // Play narration
        if (narratorAudio != null && slide.NarrationClip != null)
        {
            narratorAudio.PlayOneShot(slide.NarrationClip);
        }

        OnSlideChanged?.Invoke(index);
    }

    public void NextSlide()
    {
        if (currentPhase == PresentationPhase.Presentation)
        {
            if (currentSlideIndex < slides.Count - 1)
            {
                ShowSlide(currentSlideIndex + 1);
            }
            else
            {
                // Transition to quiz
                StartQuiz();
            }
        }
        else if (currentPhase == PresentationPhase.Quiz)
        {
            // Next quiz question is handled by AnswerQuestion
        }
    }

    public void PreviousSlide()
    {
        if (currentPhase == PresentationPhase.Presentation && currentSlideIndex > 0)
        {
            ShowSlide(currentSlideIndex - 1);
        }
    }

    #endregion

    #region Quiz

    private void StartQuiz()
    {
        currentPhase = PresentationPhase.Quiz;
        currentQuizIndex = 0;
        correctAnswers = 0;
        OnPhaseChanged?.Invoke(currentPhase);

        ShowQuizQuestion(0);
    }

    private void ShowQuizQuestion(int index)
    {
        if (index >= quizQuestions.Count)
        {
            EndQuiz();
            return;
        }

        currentQuizIndex = index;
        var question = quizQuestions[index];

        if (titleText != null)
            titleText.text = $"Quiz Question {index + 1}/{quizQuestions.Count}";

        if (contentText != null)
        {
            string answerOptions = "";
            for (int i = 0; i < question.Answers.Length; i++)
            {
                answerOptions += $"\n{(char)('A' + i)}. {question.Answers[i]}";
            }
            contentText.text = question.Question + "\n" + answerOptions;
        }
    }

    public void AnswerQuestion(int answerIndex)
    {
        if (currentPhase != PresentationPhase.Quiz) return;
        if (currentQuizIndex >= quizQuestions.Count) return;

        var question = quizQuestions[currentQuizIndex];
        bool isCorrect = answerIndex == question.CorrectAnswerIndex;

        if (isCorrect)
        {
            correctAnswers++;
            AddScore(25f); // 25 points per correct answer
            ShowFeedback($"Correct! {question.Explanation}", Color.green, 3f);
        }
        else
        {
            ShowFeedback($"Incorrect. {question.Explanation}", Color.red, 3f);
        }

        OnQuizAnswered?.Invoke(isCorrect);

        // Move to next question after delay
        StartCoroutine(ShowNextQuestionAfterDelay(3f));
    }

    private IEnumerator ShowNextQuestionAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        currentQuizIndex++;
        if (currentQuizIndex < quizQuestions.Count)
        {
            ShowQuizQuestion(currentQuizIndex);
        }
        else
        {
            EndQuiz();
        }
    }

    private void EndQuiz()
    {
        currentPhase = PresentationPhase.Results;
        OnPhaseChanged?.Invoke(currentPhase);

        float quizScore = (float)correctAnswers / quizQuestions.Count * 100f;

        if (titleText != null)
            titleText.text = "Quiz Complete";

        if (contentText != null)
            contentText.text = $"You got {correctAnswers} out of {quizQuestions.Count} questions correct.\n\n" +
                              $"Score: {quizScore:F0}%\n\n" +
                              "Understanding predator types helps you choose appropriate responses.";

        // Complete the exercise
        CompleteExercise();
    }

    #endregion

    protected override void OnExerciseComplete()
    {
        if (presentationPanel != null)
        {
            // Keep panel visible to show results
        }
    }

    protected override void OnExerciseReset()
    {
        if (presentationPanel != null)
        {
            presentationPanel.SetActive(false);
        }
    }

    protected override float CalculateFinalScore()
    {
        // Score based on quiz performance
        if (quizQuestions.Count == 0) return 100f;

        float quizScore = (float)correctAnswers / quizQuestions.Count * 100f;
        return quizScore;
    }

    #region Public API

    /// <summary>
    /// Gets information about a specific predator type.
    /// </summary>
    public string GetPredatorDescription(PredatorType type)
    {
        foreach (var slide in slides)
        {
            if (slide.RelatedPredatorType == type)
            {
                return slide.Content;
            }
        }
        return "";
    }

    /// <summary>
    /// Gets the total number of slides.
    /// </summary>
    public int SlideCount => slides.Count;

    /// <summary>
    /// Gets whether the quiz phase has been reached.
    /// </summary>
    public bool HasReachedQuiz => currentPhase != PresentationPhase.Presentation;

    #endregion
}
