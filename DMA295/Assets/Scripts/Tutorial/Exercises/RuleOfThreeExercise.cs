using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Rule of Three exercise teaching pre-attack indicators.
/// Per issue #106: Present scenarios where the player must identify
/// three or more boundary violations or pre-attack indicators.
/// </summary>
public class RuleOfThreeExercise : TutorialExercise
{
    [Header("Exercise Configuration")]
    [SerializeField] private List<IndicatorScenario> scenarios = new List<IndicatorScenario>();
    [SerializeField] private int currentScenarioIndex = 0;
    [SerializeField] private float scenarioDuration = 30f;

    [Header("Indicator Demonstrations")]
    [SerializeField] private List<PreAttackIndicator> indicatorDemos = new List<PreAttackIndicator>();
    [SerializeField] private Transform demonstrationArea;

    [Header("UI")]
    [SerializeField] private GameObject scenarioPanel;
    [SerializeField] private TMPro.TextMeshProUGUI scenarioDescText;
    [SerializeField] private TMPro.TextMeshProUGUI indicatorCountText;
    [SerializeField] private GameObject[] indicatorIcons; // Visual indicators for found

    [Header("Narrator")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip ruleOfThreeExplanation;
    [SerializeField] private AudioClip indicatorFoundClip;
    [SerializeField] private AudioClip scenarioCompleteClip;

    [Header("State")]
    [SerializeField] private ExercisePhase currentPhase = ExercisePhase.Explanation;
    [SerializeField] private List<string> identifiedIndicators = new List<string>();
    [SerializeField] private float scenarioTimer = 0f;

    public enum ExercisePhase
    {
        Explanation,
        Demonstration,
        Practice,
        Results
    }

    public enum IndicatorType
    {
        TargetGlance,
        WeightShift,
        ThousandYardStare,
        GroomingCue,
        Flanking,
        HandConcealment,
        BladeStance,
        VocalEscalation,
        SpaceInvasion,
        WeaponCheck
    }

    [System.Serializable]
    public class PreAttackIndicator
    {
        public IndicatorType Type;
        public string Name;
        [TextArea(2, 3)]
        public string Description;
        public GameObject DemonstrationPrefab;
        public AudioClip ExplanationClip;
        public Sprite Icon;
    }

    [System.Serializable]
    public class IndicatorScenario
    {
        public string ScenarioName;
        [TextArea(2, 3)]
        public string Setup;
        public GameObject ScenarioPrefab;
        public List<IndicatorType> PresentIndicators;
        public AudioClip ScenarioAudio;
    }

    [System.Serializable]
    public class ScenarioIndicatorInstance
    {
        public IndicatorType Type;
        public GameObject Marker;
        public bool Identified;
    }

    private List<ScenarioIndicatorInstance> activeIndicators = new List<ScenarioIndicatorInstance>();
    private GameObject currentScenarioInstance;

    // Events
    public event System.Action<ExercisePhase> OnPhaseChanged;
    public event System.Action<IndicatorType> OnIndicatorIdentified;
    public event System.Action<int> OnScenarioCompleted;

    // Public accessors
    public ExercisePhase CurrentPhase => currentPhase;
    public int IdentifiedCount => identifiedIndicators.Count;
    public int CurrentScenarioIndex => currentScenarioIndex;

    protected override void OnExerciseStart()
    {
        currentPhase = ExercisePhase.Explanation;
        currentScenarioIndex = 0;
        identifiedIndicators.Clear();
        scenarioTimer = 0f;

        InitializeDefaultContent();

        // Subscribe to scanning events for indicator detection
        EventBus.Subscribe<ScanningHighlightEvent>(OnObjectScanned);

        // Start with explanation
        StartExplanationPhase();
    }

    private void InitializeDefaultContent()
    {
        if (indicatorDemos.Count == 0)
        {
            indicatorDemos.Add(new PreAttackIndicator
            {
                Type = IndicatorType.TargetGlance,
                Name = "Target Glance",
                Description = "The attacker quickly looks at the target area (chin, throat, groin) before striking."
            });

            indicatorDemos.Add(new PreAttackIndicator
            {
                Type = IndicatorType.WeightShift,
                Name = "Weight Shift",
                Description = "Shifting weight to the rear leg, preparing to launch forward."
            });

            indicatorDemos.Add(new PreAttackIndicator
            {
                Type = IndicatorType.ThousandYardStare,
                Name = "Thousand-Yard Stare",
                Description = "A distant, unfocused look as the attacker mentally prepares for violence."
            });

            indicatorDemos.Add(new PreAttackIndicator
            {
                Type = IndicatorType.GroomingCue,
                Name = "Grooming Cue",
                Description = "Touching face, adjusting clothing, or clearing the path for a weapon."
            });

            indicatorDemos.Add(new PreAttackIndicator
            {
                Type = IndicatorType.Flanking,
                Name = "Flanking Movement",
                Description = "Moving to your side or behind you to gain positional advantage."
            });

            indicatorDemos.Add(new PreAttackIndicator
            {
                Type = IndicatorType.HandConcealment,
                Name = "Hand Concealment",
                Description = "Keeping hands hidden in pockets or behind the back."
            });

            indicatorDemos.Add(new PreAttackIndicator
            {
                Type = IndicatorType.BladeStance,
                Name = "Blade Stance",
                Description = "Turning sideways, making a smaller target while preparing to strike."
            });

            indicatorDemos.Add(new PreAttackIndicator
            {
                Type = IndicatorType.VocalEscalation,
                Name = "Vocal Escalation",
                Description = "Voice getting louder, faster, or more aggressive."
            });
        }

        if (scenarios.Count == 0)
        {
            scenarios.Add(new IndicatorScenario
            {
                ScenarioName = "The Approach",
                Setup = "A stranger approaches asking for directions. Watch for indicators.",
                PresentIndicators = new List<IndicatorType>
                {
                    IndicatorType.Flanking,
                    IndicatorType.TargetGlance,
                    IndicatorType.WeightShift
                }
            });

            scenarios.Add(new IndicatorScenario
            {
                ScenarioName = "The Escalation",
                Setup = "An argument is heating up. Identify when it's about to become physical.",
                PresentIndicators = new List<IndicatorType>
                {
                    IndicatorType.VocalEscalation,
                    IndicatorType.BladeStance,
                    IndicatorType.GroomingCue,
                    IndicatorType.ThousandYardStare
                }
            });

            scenarios.Add(new IndicatorScenario
            {
                ScenarioName = "The Ambush",
                Setup = "Someone seems to be following you. Watch for setup behaviors.",
                PresentIndicators = new List<IndicatorType>
                {
                    IndicatorType.Flanking,
                    IndicatorType.HandConcealment,
                    IndicatorType.WeaponCheck
                }
            });
        }
    }

    private void StartExplanationPhase()
    {
        currentPhase = ExercisePhase.Explanation;
        OnPhaseChanged?.Invoke(currentPhase);

        ShowInstructions(
            "THE RULE OF THREE\n\n" +
            "One indicator might be innocent.\n" +
            "Two indicators could be coincidence.\n" +
            "Three or more indicators = THREAT.\n\n" +
            "Learn to recognize pre-attack indicators."
        );

        if (narratorAudio != null && ruleOfThreeExplanation != null)
        {
            narratorAudio.PlayOneShot(ruleOfThreeExplanation);
        }

        // Transition to demonstration after explanation
        float delay = ruleOfThreeExplanation != null ? ruleOfThreeExplanation.length + 1f : 5f;
        StartCoroutine(TransitionToPhase(ExercisePhase.Demonstration, delay));
    }

    private IEnumerator TransitionToPhase(ExercisePhase phase, float delay)
    {
        yield return new WaitForSeconds(delay);
        SetPhase(phase);
    }

    private void SetPhase(ExercisePhase phase)
    {
        currentPhase = phase;
        OnPhaseChanged?.Invoke(phase);

        switch (phase)
        {
            case ExercisePhase.Demonstration:
                StartDemonstration();
                break;
            case ExercisePhase.Practice:
                StartPracticeScenario();
                break;
            case ExercisePhase.Results:
                ShowResults();
                break;
        }
    }

    private void StartDemonstration()
    {
        StartCoroutine(DemonstrationSequence());
    }

    private IEnumerator DemonstrationSequence()
    {
        foreach (var indicator in indicatorDemos)
        {
            // Show indicator info
            ShowInstructions($"{indicator.Name}\n\n{indicator.Description}");

            // Play demonstration if available
            if (indicator.DemonstrationPrefab != null && demonstrationArea != null)
            {
                var demo = Instantiate(indicator.DemonstrationPrefab, demonstrationArea.position, demonstrationArea.rotation);
                yield return new WaitForSeconds(3f);
                Destroy(demo);
            }
            else
            {
                yield return new WaitForSeconds(3f);
            }

            // Play explanation audio
            if (narratorAudio != null && indicator.ExplanationClip != null)
            {
                narratorAudio.PlayOneShot(indicator.ExplanationClip);
                yield return new WaitForSeconds(indicator.ExplanationClip.length);
            }

            yield return new WaitForSeconds(1f);
        }

        // Move to practice
        SetPhase(ExercisePhase.Practice);
    }

    private void StartPracticeScenario()
    {
        if (currentScenarioIndex >= scenarios.Count)
        {
            SetPhase(ExercisePhase.Results);
            return;
        }

        var scenario = scenarios[currentScenarioIndex];
        identifiedIndicators.Clear();
        activeIndicators.Clear();
        scenarioTimer = 0f;

        // Setup scenario
        if (scenario.ScenarioPrefab != null && demonstrationArea != null)
        {
            currentScenarioInstance = Instantiate(scenario.ScenarioPrefab, demonstrationArea.position, demonstrationArea.rotation);

            // Find indicator markers in the scenario
            var markers = currentScenarioInstance.GetComponentsInChildren<IndicatorMarker>();
            foreach (var marker in markers)
            {
                activeIndicators.Add(new ScenarioIndicatorInstance
                {
                    Type = marker.IndicatorType,
                    Marker = marker.gameObject,
                    Identified = false
                });
            }
        }

        ShowInstructions($"Scenario: {scenario.ScenarioName}\n\n{scenario.Setup}\n\nIdentify the pre-attack indicators.");
        UpdateIndicatorDisplay();

        // Activate scanning
        if (ScanningHighlightManager.Instance != null)
        {
            ScanningHighlightManager.Instance.Activate();
        }
    }

    protected override void UpdateExercise()
    {
        if (currentPhase == ExercisePhase.Practice)
        {
            scenarioTimer += Time.deltaTime;

            if (scenarioTimer >= scenarioDuration)
            {
                EndCurrentScenario();
            }
        }
    }

    private void OnObjectScanned(ScanningHighlightEvent evt)
    {
        if (currentPhase != ExercisePhase.Practice) return;

        // Check if this is an indicator marker
        foreach (var indicator in activeIndicators)
        {
            if (indicator.Marker != null &&
                evt.ObjectName.Contains(indicator.Marker.name) &&
                !indicator.Identified)
            {
                IdentifyIndicator(indicator);
                break;
            }
        }
    }

    private void IdentifyIndicator(ScenarioIndicatorInstance indicator)
    {
        indicator.Identified = true;
        identifiedIndicators.Add(indicator.Type.ToString());

        // Find indicator info
        var info = indicatorDemos.Find(i => i.Type == indicator.Type);
        string name = info != null ? info.Name : indicator.Type.ToString();

        AddScore(15f);
        ShowFeedback($"Identified: {name}", Color.green, 2f);

        if (narratorAudio != null && indicatorFoundClip != null)
        {
            narratorAudio.PlayOneShot(indicatorFoundClip);
        }

        OnIndicatorIdentified?.Invoke(indicator.Type);
        UpdateIndicatorDisplay();

        // Check Rule of Three
        if (identifiedIndicators.Count >= 3)
        {
            ShowFeedback("RULE OF THREE: Threat Confirmed!", Color.yellow, 2f);
            AddScore(20f); // Bonus for recognizing the rule
        }

        // Check if all indicators found
        int totalIndicators = activeIndicators.Count;
        if (identifiedIndicators.Count >= totalIndicators)
        {
            StartCoroutine(EndScenarioAfterDelay(2f));
        }
    }

    private void UpdateIndicatorDisplay()
    {
        if (indicatorCountText != null)
        {
            int found = identifiedIndicators.Count;
            int total = activeIndicators.Count;
            indicatorCountText.text = $"Indicators: {found}/{total}";

            // Color based on Rule of Three
            indicatorCountText.color = found >= 3 ? Color.red : Color.white;
        }

        // Update indicator icons
        if (indicatorIcons != null)
        {
            for (int i = 0; i < indicatorIcons.Length; i++)
            {
                if (indicatorIcons[i] != null)
                {
                    indicatorIcons[i].SetActive(i < identifiedIndicators.Count);
                }
            }
        }
    }

    private IEnumerator EndScenarioAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        EndCurrentScenario();
    }

    private void EndCurrentScenario()
    {
        // Cleanup
        if (currentScenarioInstance != null)
        {
            Destroy(currentScenarioInstance);
        }

        if (ScanningHighlightManager.Instance != null)
        {
            ScanningHighlightManager.Instance.Deactivate();
        }

        OnScenarioCompleted?.Invoke(currentScenarioIndex);

        // Move to next scenario or results
        currentScenarioIndex++;
        if (currentScenarioIndex < scenarios.Count)
        {
            StartCoroutine(TransitionToPhase(ExercisePhase.Practice, 2f));
        }
        else
        {
            SetPhase(ExercisePhase.Results);
        }
    }

    private void ShowResults()
    {
        if (narratorAudio != null && scenarioCompleteClip != null)
        {
            narratorAudio.PlayOneShot(scenarioCompleteClip);
        }

        CompleteExercise();
    }

    protected override void OnExerciseComplete()
    {
        EventBus.Unsubscribe<ScanningHighlightEvent>(OnObjectScanned);

        ShowInstructions(
            $"Exercise Complete\n\n" +
            $"Scenarios completed: {scenarios.Count}\n" +
            $"Score: {score:F0}\n\n" +
            "Remember: Three or more indicators = Time to act."
        );
    }

    protected override void OnExerciseReset()
    {
        EventBus.Unsubscribe<ScanningHighlightEvent>(OnObjectScanned);

        if (currentScenarioInstance != null)
        {
            Destroy(currentScenarioInstance);
        }

        if (ScanningHighlightManager.Instance != null)
        {
            ScanningHighlightManager.Instance.Deactivate();
        }
    }

    protected override float CalculateFinalScore()
    {
        return Mathf.Clamp(score, 0f, 100f);
    }

    #region Public API

    /// <summary>
    /// Gets indicator information by type.
    /// </summary>
    public PreAttackIndicator GetIndicatorInfo(IndicatorType type)
    {
        return indicatorDemos.Find(i => i.Type == type);
    }

    /// <summary>
    /// Gets whether a specific indicator has been identified in current scenario.
    /// </summary>
    public bool IsIndicatorIdentified(IndicatorType type)
    {
        return identifiedIndicators.Contains(type.ToString());
    }

    /// <summary>
    /// Manually identifies an indicator (for testing).
    /// </summary>
    public void ManuallyIdentifyIndicator(IndicatorType type)
    {
        foreach (var indicator in activeIndicators)
        {
            if (indicator.Type == type && !indicator.Identified)
            {
                IdentifyIndicator(indicator);
                break;
            }
        }
    }

    #endregion
}

/// <summary>
/// Marker component for indicator objects in scenarios.
/// </summary>
public class IndicatorMarker : MonoBehaviour
{
    public RuleOfThreeExercise.IndicatorType IndicatorType;
}
