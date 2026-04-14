using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Module 2: Criminal Psychology
/// Per issue #108: Implement Module 2 scoring and violence type vignettes.
///
/// Exercises:
/// 1. CAP Presentation (#104)
/// 2. Five Stages Timeline (#105)
/// 3. Rule of Three (#106)
/// 4. De Becker Signals (#107)
/// 5. Violence Type Vignettes (this issue)
/// 6. Five Don'ts Presentation
/// </summary>
public class Module2CriminalPsychology : TutorialModuleBase
{
    [Header("Module 2 Exercises")]
    [SerializeField] private CAPPresentationExercise capExercise;
    [SerializeField] private FiveStagesTimelineExercise fiveStagesExercise;
    [SerializeField] private RuleOfThreeExercise ruleOfThreeExercise;
    [SerializeField] private DeBeckerSignalsExercise deBeckerExercise;

    [Header("Violence Vignettes")]
    [SerializeField] private List<ViolenceVignette> socialViolenceVignettes = new List<ViolenceVignette>();
    [SerializeField] private List<ViolenceVignette> predatoryViolenceVignettes = new List<ViolenceVignette>();

    [Header("Five Don'ts Panel")]
    [SerializeField] private GameObject fiveDontsPanel;
    [SerializeField] private TMPro.TextMeshProUGUI fiveDontsText;

    [Header("Scoring Weights")]
    [SerializeField] private float capWeight = 0.2f;
    [SerializeField] private float fiveStagesWeight = 0.15f;
    [SerializeField] private float ruleOfThreeWeight = 0.25f;
    [SerializeField] private float deBeckerWeight = 0.25f;
    [SerializeField] private float vignettesWeight = 0.15f;

    [Header("State")]
    [SerializeField] private bool vignettesShown = false;
    [SerializeField] private bool fiveDontsShown = false;

    public enum ViolenceType
    {
        Social,     // Status-driven, ego-based
        Predatory   // Resource-driven, planned
    }

    [System.Serializable]
    public class ViolenceVignette
    {
        public string Title;
        [TextArea(2, 4)]
        public string Description;
        public ViolenceType Type;
        public GameObject VignettePrefab;
        public AudioClip NarrationClip;
        [TextArea(2, 3)]
        public string KeyTakeaway;
    }

    // Events
    public event System.Action<ViolenceType> OnVignetteShown;
    public event System.Action OnFiveDontsPresented;

    protected override void Start()
    {
        moduleName = "Criminal Psychology";
        moduleIndex = 1;

        // Set up exercises list
        exercises.Clear();
        if (capExercise != null) exercises.Add(capExercise);
        if (fiveStagesExercise != null) exercises.Add(fiveStagesExercise);
        if (ruleOfThreeExercise != null) exercises.Add(ruleOfThreeExercise);
        if (deBeckerExercise != null) exercises.Add(deBeckerExercise);

        InitializeDefaultContent();

        base.Start();
    }

    private void InitializeDefaultContent()
    {
        if (socialViolenceVignettes.Count == 0)
        {
            socialViolenceVignettes.Add(new ViolenceVignette
            {
                Title = "Bar Confrontation",
                Description = "Two men argue over a perceived insult. The conflict escalates from words to shoving to punches.",
                Type = ViolenceType.Social,
                KeyTakeaway = "Social violence is about status and can often be avoided by not engaging."
            });

            socialViolenceVignettes.Add(new ViolenceVignette
            {
                Title = "Road Rage",
                Description = "A driver feels disrespected and follows another car to confront the driver.",
                Type = ViolenceType.Social,
                KeyTakeaway = "The goal is making the other person 'pay' for the perceived slight."
            });
        }

        if (predatoryViolenceVignettes.Count == 0)
        {
            predatoryViolenceVignettes.Add(new ViolenceVignette
            {
                Title = "The Mugger",
                Description = "A criminal identifies a distracted target, approaches from a blind angle, and demands valuables.",
                Type = ViolenceType.Predatory,
                KeyTakeaway = "Predatory violence is planned and targets perceived easy victims."
            });

            predatoryViolenceVignettes.Add(new ViolenceVignette
            {
                Title = "The Interview",
                Description = "A predator uses social engineering to test a potential victim's awareness and compliance.",
                Type = ViolenceType.Predatory,
                KeyTakeaway = "Predators select targets based on vulnerability signals."
            });
        }
    }

    public override void StartModule()
    {
        vignettesShown = false;
        fiveDontsShown = false;
        base.StartModule();
    }

    protected override void OnExerciseCompleted(float score)
    {
        base.OnExerciseCompleted(score);

        // After De Becker exercise, show violence vignettes
        if (currentExerciseIndex == 3 && !vignettesShown)
        {
            StartCoroutine(ShowViolenceVignettes());
        }
    }

    private IEnumerator ShowViolenceVignettes()
    {
        vignettesShown = true;

        // Show social violence vignettes
        foreach (var vignette in socialViolenceVignettes)
        {
            yield return StartCoroutine(ShowVignette(vignette));
        }

        // Show predatory violence vignettes
        foreach (var vignette in predatoryViolenceVignettes)
        {
            yield return StartCoroutine(ShowVignette(vignette));
        }

        // Show Five Don'ts
        yield return StartCoroutine(ShowFiveDonts());
    }

    private IEnumerator ShowVignette(ViolenceVignette vignette)
    {
        // Display vignette info
        if (SubtitleManager.Instance != null)
        {
            SubtitleManager.Instance.ShowSubtitle("Narrator", "Narrator",
                $"{vignette.Title}\n{vignette.Description}", 5f);
        }

        // Play vignette if prefab available
        GameObject vignetteInstance = null;
        if (vignette.VignettePrefab != null)
        {
            vignetteInstance = Instantiate(vignette.VignettePrefab);
        }

        // Play narration
        if (narratorAudio != null && vignette.NarrationClip != null)
        {
            narratorAudio.PlayOneShot(vignette.NarrationClip);
            yield return new WaitForSeconds(vignette.NarrationClip.length);
        }
        else
        {
            yield return new WaitForSeconds(5f);
        }

        // Show takeaway
        if (SubtitleManager.Instance != null)
        {
            SubtitleManager.Instance.ShowSubtitle("Narrator", "Narrator",
                vignette.KeyTakeaway, 3f);
        }

        yield return new WaitForSeconds(3f);

        // Cleanup
        if (vignetteInstance != null)
        {
            Destroy(vignetteInstance);
        }

        OnVignetteShown?.Invoke(vignette.Type);
    }

    private IEnumerator ShowFiveDonts()
    {
        fiveDontsShown = true;

        if (fiveDontsPanel != null)
        {
            fiveDontsPanel.SetActive(true);
        }

        string fiveDontsContent =
            "THE FIVE DON'TS\n\n" +
            "1. Don't be PREDICTABLE\n" +
            "   - Vary your routines\n\n" +
            "2. Don't be DISTRACTED\n" +
            "   - Stay aware of your surroundings\n\n" +
            "3. Don't be an EASY TARGET\n" +
            "   - Project confidence and awareness\n\n" +
            "4. Don't FREEZE\n" +
            "   - Have a plan, take action\n\n" +
            "5. Don't ESCALATE UNNECESSARILY\n" +
            "   - Choose your battles wisely";

        if (fiveDontsText != null)
        {
            fiveDontsText.text = fiveDontsContent;
        }

        // Narration for each Don't
        yield return new WaitForSeconds(15f);

        OnFiveDontsPresented?.Invoke();

        if (fiveDontsPanel != null)
        {
            fiveDontsPanel.SetActive(false);
        }
    }

    protected override float CalculateModuleScore()
    {
        float totalScore = 0f;

        if (exerciseScores.Count >= 4)
        {
            totalScore += exerciseScores[0] * capWeight;
            totalScore += exerciseScores[1] * fiveStagesWeight;
            totalScore += exerciseScores[2] * ruleOfThreeWeight;
            totalScore += exerciseScores[3] * deBeckerWeight;

            // Bonus for completing vignettes and Five Don'ts
            if (vignettesShown && fiveDontsShown)
            {
                totalScore += 100f * vignettesWeight;
            }
        }
        else
        {
            totalScore = base.CalculateModuleScore();
        }

        return Mathf.Clamp(totalScore, 0f, 100f);
    }

    #region Public API

    /// <summary>
    /// Gets whether violence vignettes have been shown.
    /// </summary>
    public bool VignettesShown => vignettesShown;

    /// <summary>
    /// Gets whether Five Don'ts have been presented.
    /// </summary>
    public bool FiveDontsShown => fiveDontsShown;

    /// <summary>
    /// Gets individual exercise scores.
    /// </summary>
    public (float cap, float fiveStages, float ruleOfThree, float deBecker) GetExerciseScores()
    {
        float cap = exerciseScores.Count > 0 ? exerciseScores[0] : 0f;
        float fiveStages = exerciseScores.Count > 1 ? exerciseScores[1] : 0f;
        float ruleOfThree = exerciseScores.Count > 2 ? exerciseScores[2] : 0f;
        float deBecker = exerciseScores.Count > 3 ? exerciseScores[3] : 0f;
        return (cap, fiveStages, ruleOfThree, deBecker);
    }

    /// <summary>
    /// Manually triggers violence vignettes (for testing).
    /// </summary>
    public void TriggerVignettes()
    {
        if (!vignettesShown)
        {
            StartCoroutine(ShowViolenceVignettes());
        }
    }

    /// <summary>
    /// Gets the Five Don'ts content as a list.
    /// </summary>
    public List<string> GetFiveDontsList()
    {
        return new List<string>
        {
            "Don't be PREDICTABLE",
            "Don't be DISTRACTED",
            "Don't be an EASY TARGET",
            "Don't FREEZE",
            "Don't ESCALATE UNNECESSARILY"
        };
    }

    #endregion
}
