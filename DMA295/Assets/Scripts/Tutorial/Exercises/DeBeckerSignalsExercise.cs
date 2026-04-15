using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// De Becker manipulation signals exercise with AOI Triangle.
/// Per issue #107: Create interactive demonstrations of each manipulation signal
/// with NPC examples, plus AOI Triangle interactive.
/// </summary>
public class DeBeckerSignalsExercise : TutorialExercise
{
    [Header("Manipulation Signals")]
    [SerializeField] private List<ManipulationSignal> signals = new List<ManipulationSignal>();
    [SerializeField] private int currentSignalIndex = 0;

    [Header("AOI Triangle")]
    [SerializeField] private Transform aoiAttackerPoint;
    [SerializeField] private Transform aoiVictimPoint;
    [SerializeField] private Transform aoiEscapePoint;
    [SerializeField] private LineRenderer aoiTriangleLine;
    [SerializeField] private bool aoiPhaseActive = false;

    [Header("NPC Demonstration")]
    [SerializeField] private Transform demonstrationArea;
    [SerializeField] private GameObject demoNPCPrefab;
    [SerializeField] private AudioSource npcAudio;

    [Header("UI")]
    [SerializeField] private GameObject signalPanel;
    [SerializeField] private TMPro.TextMeshProUGUI signalNameText;
    [SerializeField] private TMPro.TextMeshProUGUI signalDescText;
    [SerializeField] private TMPro.TextMeshProUGUI exampleText;

    [Header("Quiz")]
    [SerializeField] private List<SignalQuizQuestion> quizQuestions = new List<SignalQuizQuestion>();
    [SerializeField] private int currentQuizIndex = 0;
    [SerializeField] private int correctAnswers = 0;

    [Header("Narrator")]
    [SerializeField] private AudioSource narratorAudio;

    [Header("State")]
    [SerializeField] private ExercisePhase currentPhase = ExercisePhase.SignalDemos;

    private GameObject currentDemoNPC;
    private List<GameObject> aoiMarkers = new List<GameObject>();

    public enum ExercisePhase
    {
        SignalDemos,
        SignalQuiz,
        AOITriangle,
        Results
    }

    public enum SignalType
    {
        ForcedTeaming,
        CharmNiceness,
        TooManyDetails,
        Typecasting,
        LoanSharking,
        UnsolicitedPromise,
        DiscountingNo
    }

    [System.Serializable]
    public class ManipulationSignal
    {
        public SignalType Type;
        public string Name;
        [TextArea(2, 4)]
        public string Description;
        [TextArea(2, 4)]
        public string Example;
        [TextArea(2, 3)]
        public string CounterTactic;
        public AudioClip DemoAudioClip;
        public AnimationClip DemoAnimation;
    }

    [System.Serializable]
    public class SignalQuizQuestion
    {
        [TextArea(2, 3)]
        public string Scenario;
        public SignalType CorrectSignal;
        [TextArea(2, 3)]
        public string Explanation;
    }

    // Events
    public event System.Action<SignalType> OnSignalDemonstrated;
    public event System.Action<ExercisePhase> OnPhaseChanged;
    public event System.Action<bool> OnQuizAnswered;
    public event System.Action OnAOIPositionChanged;

    // Public accessors
    public ExercisePhase CurrentPhase => currentPhase;
    public int CurrentSignalIndex => currentSignalIndex;
    public bool IsAOIPhaseActive => aoiPhaseActive;
    public int QuizCorrectAnswers => correctAnswers;

    protected override void OnExerciseStart()
    {
        currentPhase = ExercisePhase.SignalDemos;
        currentSignalIndex = 0;
        currentQuizIndex = 0;
        correctAnswers = 0;
        aoiPhaseActive = false;

        InitializeDefaultContent();

        if (signalPanel != null)
        {
            signalPanel.SetActive(true);
        }

        ShowSignal(0);
    }

    private void InitializeDefaultContent()
    {
        if (signals.Count == 0)
        {
            signals.Add(new ManipulationSignal
            {
                Type = SignalType.ForcedTeaming,
                Name = "Forced Teaming",
                Description = "Using 'we' to create a false sense of partnership and shared interest.",
                Example = "\"We don't need to involve the police, do we?\"\n\"We're in the same situation here.\"",
                CounterTactic = "Use 'I' statements. Maintain boundaries. \"I will decide what I need.\""
            });

            signals.Add(new ManipulationSignal
            {
                Type = SignalType.CharmNiceness,
                Name = "Charm and Niceness",
                Description = "Excessive friendliness used to disarm and manipulate. Charm is a verb, not a trait.",
                Example = "Overly helpful stranger insisting on carrying your bags.\nUnwarranted compliments from someone you just met.",
                CounterTactic = "Ask yourself: why is this person trying so hard to make me like them?"
            });

            signals.Add(new ManipulationSignal
            {
                Type = SignalType.TooManyDetails,
                Name = "Too Many Details",
                Description = "Providing excessive detail to seem credible. Liars often over-explain.",
                Example = "\"I'm just visiting my sister - she lives on Oak Street, number 47, the blue house...\"",
                CounterTactic = "Notice when someone provides more information than needed. Trust your instincts."
            });

            signals.Add(new ManipulationSignal
            {
                Type = SignalType.Typecasting,
                Name = "Typecasting",
                Description = "Slight insults designed to make you prove them wrong.",
                Example = "\"You're probably too stuck up to talk to someone like me.\"\n\"I bet you're one of those people who doesn't help strangers.\"",
                CounterTactic = "Don't take the bait. You don't need to prove anything to a stranger."
            });

            signals.Add(new ManipulationSignal
            {
                Type = SignalType.LoanSharking,
                Name = "Loan Sharking",
                Description = "Offering unsolicited help to create a sense of obligation.",
                Example = "Insisting on helping with groceries, then asking for a favor.\n\"I helped you, so you can help me, right?\"",
                CounterTactic = "You can decline help. Accepting help doesn't obligate you to anything."
            });

            signals.Add(new ManipulationSignal
            {
                Type = SignalType.UnsolicitedPromise,
                Name = "The Unsolicited Promise",
                Description = "Promising something you didn't ask for. A verbal contract you didn't request.",
                Example = "\"I promise I won't hurt you.\"\n\"I'll just walk you to your car and leave, I promise.\"",
                CounterTactic = "An unsolicited promise is a red flag. Why are they promising? What are they planning?"
            });

            signals.Add(new ManipulationSignal
            {
                Type = SignalType.DiscountingNo,
                Name = "Discounting 'No'",
                Description = "Refusing to accept your refusal. Testing boundaries for compliance.",
                Example = "\"Come on, just one drink.\"\n\"Don't be like that.\"\n\"I already said I'd help, it's no trouble.\"",
                CounterTactic = "\"No\" is a complete sentence. Someone who won't accept 'no' is dangerous."
            });
        }

        if (quizQuestions.Count == 0)
        {
            quizQuestions.Add(new SignalQuizQuestion
            {
                Scenario = "A stranger says: \"We should probably get out of this rain together, don't you think?\"",
                CorrectSignal = SignalType.ForcedTeaming,
                Explanation = "Using 'we' creates false partnership. You have no team with this person."
            });

            quizQuestions.Add(new SignalQuizQuestion
            {
                Scenario = "After you decline help, someone says: \"What, you're too good to accept help from people?\"",
                CorrectSignal = SignalType.Typecasting,
                Explanation = "This is designed to make you prove you're not 'too good' by accepting their help."
            });

            quizQuestions.Add(new SignalQuizQuestion
            {
                Scenario = "\"I promise I'll leave right after I use your phone, I swear.\"",
                CorrectSignal = SignalType.UnsolicitedPromise,
                Explanation = "You didn't ask for this promise. Why is it being offered?"
            });

            quizQuestions.Add(new SignalQuizQuestion
            {
                Scenario = "You say no, and they respond: \"Come on, it's no big deal, just let me...\"",
                CorrectSignal = SignalType.DiscountingNo,
                Explanation = "Your 'no' should be respected immediately. Pushing past it is a warning sign."
            });
        }
    }

    protected override void UpdateExercise()
    {
        if (aoiPhaseActive)
        {
            UpdateAOITriangle();
        }
    }

    #region Signal Demonstrations

    public void ShowSignal(int index)
    {
        if (index < 0 || index >= signals.Count) return;

        currentSignalIndex = index;
        var signal = signals[index];

        if (signalNameText != null)
            signalNameText.text = signal.Name;

        if (signalDescText != null)
            signalDescText.text = signal.Description;

        if (exampleText != null)
            exampleText.text = $"Example:\n{signal.Example}\n\nCounter:\n{signal.CounterTactic}";

        // Play demonstration
        StartCoroutine(PlaySignalDemo(signal));

        OnSignalDemonstrated?.Invoke(signal.Type);
    }

    private IEnumerator PlaySignalDemo(ManipulationSignal signal)
    {
        // Spawn demo NPC
        if (demoNPCPrefab != null && demonstrationArea != null)
        {
            if (currentDemoNPC != null) Destroy(currentDemoNPC);
            currentDemoNPC = Instantiate(demoNPCPrefab, demonstrationArea.position, demonstrationArea.rotation);

            // Play demo audio
            if (npcAudio != null && signal.DemoAudioClip != null)
            {
                npcAudio.PlayOneShot(signal.DemoAudioClip);
                yield return new WaitForSeconds(signal.DemoAudioClip.length);
            }
            else
            {
                yield return new WaitForSeconds(3f);
            }
        }
    }

    public void NextSignal()
    {
        if (currentPhase == ExercisePhase.SignalDemos)
        {
            if (currentSignalIndex < signals.Count - 1)
            {
                ShowSignal(currentSignalIndex + 1);
            }
            else
            {
                // Move to quiz
                StartQuizPhase();
            }
        }
    }

    public void PreviousSignal()
    {
        if (currentPhase == ExercisePhase.SignalDemos && currentSignalIndex > 0)
        {
            ShowSignal(currentSignalIndex - 1);
        }
    }

    #endregion

    #region Quiz Phase

    private void StartQuizPhase()
    {
        currentPhase = ExercisePhase.SignalQuiz;
        currentQuizIndex = 0;
        correctAnswers = 0;
        OnPhaseChanged?.Invoke(currentPhase);

        if (currentDemoNPC != null) Destroy(currentDemoNPC);

        ShowQuizQuestion(0);
    }

    private void ShowQuizQuestion(int index)
    {
        if (index >= quizQuestions.Count)
        {
            StartAOIPhase();
            return;
        }

        currentQuizIndex = index;
        var question = quizQuestions[index];

        if (signalNameText != null)
            signalNameText.text = $"Quiz {index + 1}/{quizQuestions.Count}";

        if (signalDescText != null)
            signalDescText.text = question.Scenario;

        if (exampleText != null)
        {
            string options = "What manipulation signal is being used?\n\n";
            for (int i = 0; i < signals.Count; i++)
            {
                options += $"{i + 1}. {signals[i].Name}\n";
            }
            exampleText.text = options;
        }
    }

    public void AnswerQuiz(int signalIndex)
    {
        if (currentPhase != ExercisePhase.SignalQuiz) return;
        if (currentQuizIndex >= quizQuestions.Count) return;

        var question = quizQuestions[currentQuizIndex];
        SignalType selectedType = signals[signalIndex].Type;
        bool isCorrect = selectedType == question.CorrectSignal;

        if (isCorrect)
        {
            correctAnswers++;
            AddScore(20f);
            ShowFeedback($"Correct! {question.Explanation}", Color.green, 3f);
        }
        else
        {
            ShowFeedback($"Incorrect. {question.Explanation}", Color.red, 3f);
        }

        OnQuizAnswered?.Invoke(isCorrect);

        StartCoroutine(ShowNextQuizQuestion(3f));
    }

    private IEnumerator ShowNextQuizQuestion(float delay)
    {
        yield return new WaitForSeconds(delay);
        currentQuizIndex++;
        ShowQuizQuestion(currentQuizIndex);
    }

    #endregion

    #region AOI Triangle Phase

    private void StartAOIPhase()
    {
        currentPhase = ExercisePhase.AOITriangle;
        aoiPhaseActive = true;
        OnPhaseChanged?.Invoke(currentPhase);

        if (signalNameText != null)
            signalNameText.text = "Area of Interest (AOI) Triangle";

        if (signalDescText != null)
            signalDescText.text = "The AOI Triangle shows the spatial relationship between:\n" +
                                 "- Attacker position\n" +
                                 "- Victim position (you)\n" +
                                 "- Escape route\n\n" +
                                 "Position the points to understand tactical positioning.";

        SetupAOITriangle();
    }

    private void SetupAOITriangle()
    {
        // Create default positions if not set
        if (aoiAttackerPoint == null)
        {
            var attackerObj = new GameObject("AOI_Attacker");
            attackerObj.transform.position = transform.position + Vector3.forward * 2f;
            aoiAttackerPoint = attackerObj.transform;
            aoiMarkers.Add(attackerObj);
        }

        if (aoiVictimPoint == null)
        {
            var victimObj = new GameObject("AOI_Victim");
            victimObj.transform.position = transform.position;
            aoiVictimPoint = victimObj.transform;
            aoiMarkers.Add(victimObj);
        }

        if (aoiEscapePoint == null)
        {
            var escapeObj = new GameObject("AOI_Escape");
            escapeObj.transform.position = transform.position + Vector3.left * 3f;
            aoiEscapePoint = escapeObj.transform;
            aoiMarkers.Add(escapeObj);
        }

        UpdateAOITriangle();
    }

    private void UpdateAOITriangle()
    {
        if (aoiTriangleLine != null)
        {
            aoiTriangleLine.positionCount = 4; // Triangle with closing point
            aoiTriangleLine.SetPosition(0, aoiAttackerPoint.position);
            aoiTriangleLine.SetPosition(1, aoiVictimPoint.position);
            aoiTriangleLine.SetPosition(2, aoiEscapePoint.position);
            aoiTriangleLine.SetPosition(3, aoiAttackerPoint.position);
        }

        // Analyze the triangle
        float attackerToVictim = Vector3.Distance(aoiAttackerPoint.position, aoiVictimPoint.position);
        float victimToEscape = Vector3.Distance(aoiVictimPoint.position, aoiEscapePoint.position);
        float attackerToEscape = Vector3.Distance(aoiAttackerPoint.position, aoiEscapePoint.position);

        // Update instruction based on positioning
        bool goodPosition = victimToEscape < attackerToEscape;

        if (exampleText != null)
        {
            string analysis = goodPosition
                ? "Good positioning! You are closer to the escape than the attacker."
                : "Dangerous! The attacker could cut off your escape route.";

            exampleText.text = $"Attacker to You: {attackerToVictim:F1}m\n" +
                              $"You to Escape: {victimToEscape:F1}m\n" +
                              $"Attacker to Escape: {attackerToEscape:F1}m\n\n" +
                              analysis;
        }

        OnAOIPositionChanged?.Invoke();
    }

    public void MoveAOIPoint(string pointName, Vector3 newPosition)
    {
        switch (pointName.ToLower())
        {
            case "attacker":
                if (aoiAttackerPoint != null) aoiAttackerPoint.position = newPosition;
                break;
            case "victim":
                if (aoiVictimPoint != null) aoiVictimPoint.position = newPosition;
                break;
            case "escape":
                if (aoiEscapePoint != null) aoiEscapePoint.position = newPosition;
                break;
        }
        UpdateAOITriangle();
    }

    public void CompleteAOIPhase()
    {
        aoiPhaseActive = false;
        AddScore(20f); // Bonus for completing AOI section
        CompleteExercise();
    }

    #endregion

    protected override void OnExerciseComplete()
    {
        currentPhase = ExercisePhase.Results;
        OnPhaseChanged?.Invoke(currentPhase);

        if (signalNameText != null)
            signalNameText.text = "Exercise Complete";

        if (signalDescText != null)
            signalDescText.text = $"Quiz Score: {correctAnswers}/{quizQuestions.Count}\n" +
                                 $"Total Score: {score:F0}\n\n" +
                                 "Trust your instincts. If something feels wrong, it probably is.";
    }

    protected override void OnExerciseReset()
    {
        if (currentDemoNPC != null) Destroy(currentDemoNPC);

        foreach (var marker in aoiMarkers)
        {
            if (marker != null) Destroy(marker);
        }
        aoiMarkers.Clear();

        if (signalPanel != null)
        {
            signalPanel.SetActive(false);
        }
    }

    protected override float CalculateFinalScore()
    {
        return Mathf.Clamp(score, 0f, 100f);
    }

    #region Public API

    /// <summary>
    /// Gets information about a specific signal.
    /// </summary>
    public ManipulationSignal GetSignalInfo(SignalType type)
    {
        return signals.Find(s => s.Type == type);
    }

    /// <summary>
    /// Gets the current AOI triangle positions.
    /// </summary>
    public (Vector3 attacker, Vector3 victim, Vector3 escape) GetAOIPositions()
    {
        return (
            aoiAttackerPoint?.position ?? Vector3.zero,
            aoiVictimPoint?.position ?? Vector3.zero,
            aoiEscapePoint?.position ?? Vector3.zero
        );
    }

    /// <summary>
    /// Gets the total number of signals.
    /// Ensures default content is initialized if needed (for testing).
    /// </summary>
    public int SignalCount
    {
        get
        {
            EnsureDefaultContent();
            return signals.Count;
        }
    }

    /// <summary>
    /// Ensures default content is initialized. Safe to call multiple times.
    /// </summary>
    private void EnsureDefaultContent()
    {
        if (signals.Count == 0)
        {
            InitializeDefaultContent();
        }
    }

    #endregion
}
