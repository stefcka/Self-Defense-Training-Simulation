using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Exercise teaching the OODA Loop (Observe, Orient, Decide, Act).
/// Presents frozen scene vignettes where player selects appropriate actions.
/// </summary>
public class OODALoopExercise : TutorialExercise
{
    [Header("Vignettes")]
    [SerializeField] private List<OODAVignette> vignettes = new List<OODAVignette>();

    [Header("UI")]
    [SerializeField] private GameObject vignettePanel;
    [SerializeField] private TMPro.TextMeshProUGUI sceneDescription;
    [SerializeField] private TMPro.TextMeshProUGUI phaseLabel;
    [SerializeField] private Transform optionsContainer;
    [SerializeField] private GameObject optionButtonPrefab;

    [Header("Narration")]
    [SerializeField] private AudioClip observeClip;
    [SerializeField] private AudioClip orientClip;
    [SerializeField] private AudioClip decideClip;
    [SerializeField] private AudioClip actClip;

    private int currentVignetteIndex = 0;
    private OODAPhase currentPhase = OODAPhase.Observe;
    private int correctChoices = 0;
    private int totalChoices = 0;
    private AudioSource audioSource;

    private enum OODAPhase
    {
        Observe,
        Orient,
        Decide,
        Act
    }

    protected override void OnExerciseStart()
    {
        audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        currentVignetteIndex = 0;
        correctChoices = 0;
        totalChoices = 0;

        ShowInstructions("OODA Loop: Observe, Orient, Decide, Act\n\nYou will analyze frozen scenes and make decisions at each step.");

        Invoke(nameof(StartVignette), 4f);
    }

    private void StartVignette()
    {
        if (currentVignetteIndex >= vignettes.Count)
        {
            CompleteExercise();
            return;
        }

        var vignette = vignettes[currentVignetteIndex];
        currentPhase = OODAPhase.Observe;

        if (vignettePanel != null)
            vignettePanel.SetActive(true);

        // Activate vignette scene objects
        if (vignette.sceneRoot != null)
            vignette.sceneRoot.SetActive(true);

        ShowPhase();
    }

    private void ShowPhase()
    {
        var vignette = vignettes[currentVignetteIndex];

        switch (currentPhase)
        {
            case OODAPhase.Observe:
                phaseLabel.text = "OBSERVE";
                phaseLabel.color = Color.cyan;
                sceneDescription.text = vignette.observePrompt;
                PlayNarration(observeClip);
                ShowOptions(vignette.observeOptions, vignette.correctObserveIndex);
                break;

            case OODAPhase.Orient:
                phaseLabel.text = "ORIENT";
                phaseLabel.color = Color.yellow;
                sceneDescription.text = vignette.orientPrompt;
                PlayNarration(orientClip);
                ShowOptions(vignette.orientOptions, vignette.correctOrientIndex);
                break;

            case OODAPhase.Decide:
                phaseLabel.text = "DECIDE";
                phaseLabel.color = Color.orange;
                sceneDescription.text = vignette.decidePrompt;
                PlayNarration(decideClip);
                ShowOptions(vignette.decideOptions, vignette.correctDecideIndex);
                break;

            case OODAPhase.Act:
                phaseLabel.text = "ACT";
                phaseLabel.color = Color.red;
                sceneDescription.text = vignette.actPrompt;
                PlayNarration(actClip);
                ShowOptions(vignette.actOptions, vignette.correctActIndex);
                break;
        }
    }

    private void ShowOptions(string[] options, int correctIndex)
    {
        // Clear existing options
        foreach (Transform child in optionsContainer)
        {
            Destroy(child.gameObject);
        }

        // Create option buttons
        for (int i = 0; i < options.Length; i++)
        {
            if (optionButtonPrefab != null)
            {
                var button = Instantiate(optionButtonPrefab, optionsContainer);
                var text = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (text != null)
                    text.text = options[i];

                int index = i;
                var btn = button.GetComponent<UnityEngine.UI.Button>();
                if (btn != null)
                {
                    btn.onClick.AddListener(() => OnOptionSelected(index, correctIndex));
                }
            }
        }
    }

    private void OnOptionSelected(int selectedIndex, int correctIndex)
    {
        totalChoices++;
        bool correct = selectedIndex == correctIndex;

        if (correct)
        {
            correctChoices++;
            ShowFeedback("Correct!", Color.green, 1f);
        }
        else
        {
            ShowFeedback("Not quite. Consider the situation more carefully.", Color.yellow, 1.5f);
        }

        // Advance to next phase
        Invoke(nameof(AdvancePhase), 1.5f);
    }

    private void AdvancePhase()
    {
        currentPhase++;

        if (currentPhase > OODAPhase.Act)
        {
            // Vignette complete
            var vignette = vignettes[currentVignetteIndex];
            if (vignette.sceneRoot != null)
                vignette.sceneRoot.SetActive(false);

            currentVignetteIndex++;
            currentPhase = OODAPhase.Observe;

            ShowFeedback($"Vignette {currentVignetteIndex} of {vignettes.Count} complete", Color.white, 2f);
            Invoke(nameof(StartVignette), 2.5f);
        }
        else
        {
            ShowPhase();
        }
    }

    private void PlayNarration(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
        }
    }

    protected override void UpdateExercise()
    {
        // Handled by button callbacks
    }

    protected override void OnExerciseComplete()
    {
        if (vignettePanel != null)
            vignettePanel.SetActive(false);
    }

    protected override float CalculateFinalScore()
    {
        if (totalChoices == 0) return 0f;
        return (float)correctChoices / totalChoices * 100f;
    }
}

[System.Serializable]
public class OODAVignette
{
    public string name;
    public GameObject sceneRoot;

    [Header("Observe")]
    public string observePrompt;
    public string[] observeOptions;
    public int correctObserveIndex;

    [Header("Orient")]
    public string orientPrompt;
    public string[] orientOptions;
    public int correctOrientIndex;

    [Header("Decide")]
    public string decidePrompt;
    public string[] decideOptions;
    public int correctDecideIndex;

    [Header("Act")]
    public string actPrompt;
    public string[] actOptions;
    public int correctActIndex;
}
