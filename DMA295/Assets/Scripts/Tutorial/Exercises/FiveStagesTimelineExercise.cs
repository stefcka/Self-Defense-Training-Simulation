using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Five Stages of Violent Crime walkable timeline exercise.
/// Per issue #105: Create a physical walkable timeline showing Intent,
/// Interview, Positioning, Attack, and Reaction stages.
/// </summary>
public class FiveStagesTimelineExercise : TutorialExercise
{
    [Header("Timeline Configuration")]
    [SerializeField] private List<TimelineStage> stages = new List<TimelineStage>();
    [SerializeField] private float stageSpacing = 2f; // Meters between stages
    [SerializeField] private float triggerRadius = 1f;

    [Header("Visualization")]
    [SerializeField] private LineRenderer timelineLine;
    [SerializeField] private Material activeStageGlow;
    [SerializeField] private Material inactiveStageGlow;
    [SerializeField] private float stageMarkerHeight = 0.1f;

    [Header("Vignettes")]
    [SerializeField] private AudioSource vignetteAudio;
    [SerializeField] private Transform vignetteSpawnPoint;
    [SerializeField] private float vignetteDuration = 10f;

    [Header("World Space Panels")]
    [SerializeField] private GameObject stageInfoPanel;
    [SerializeField] private TMPro.TextMeshProUGUI stageTitleText;
    [SerializeField] private TMPro.TextMeshProUGUI stageDescriptionText;

    [Header("State")]
    [SerializeField] private int currentStageIndex = -1;
    [SerializeField] private List<int> visitedStages = new List<int>();
    [SerializeField] private bool vignetteActive = false;

    private Transform playerTransform;
    private GameObject currentVignetteInstance;

    public enum ViolentCrimeStage
    {
        Intent,
        Interview,
        Positioning,
        Attack,
        Reaction
    }

    [System.Serializable]
    public class TimelineStage
    {
        public ViolentCrimeStage Stage;
        public string Title;
        [TextArea(2, 4)]
        public string Description;
        public Transform MarkerPosition;
        public GameObject StagePrefab;
        public GameObject VignettePrefab;
        public AudioClip NarrationClip;
        public AudioClip VignetteAudio;
        public Color StageColor = Color.white;
    }

    // Events
    public event System.Action<int> OnStageEntered;
    public event System.Action<int> OnVignetteStarted;
    public event System.Action<int> OnVignetteEnded;

    // Public accessors
    public int CurrentStageIndex => currentStageIndex;
    public int VisitedStageCount => visitedStages.Count;

    /// <summary>
    /// Returns true if all stages have been visited.
    /// Note: Returns false if stages haven't been initialized yet.
    /// </summary>
    public bool AllStagesVisited
    {
        get
        {
            EnsureDefaultStages();
            // Only return true if we have stages AND all are visited
            return stages.Count > 0 && visitedStages.Count >= stages.Count;
        }
    }

    /// <summary>
    /// Ensures default stages are initialized. Safe to call multiple times.
    /// </summary>
    private void EnsureDefaultStages()
    {
        if (stages.Count == 0)
        {
            InitializeDefaultStages();
        }
    }

    protected override void OnExerciseStart()
    {
        currentStageIndex = -1;
        visitedStages.Clear();
        vignetteActive = false;

        // Get player reference
        playerTransform = PlayerController.Instance?.transform;
        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        InitializeDefaultStages();
        SetupTimeline();

        if (stageInfoPanel != null)
        {
            stageInfoPanel.SetActive(false);
        }

        ShowInstructions("Walk along the timeline to learn about the Five Stages of Violent Crime.");
    }

    private void InitializeDefaultStages()
    {
        if (stages.Count == 0)
        {
            stages.Add(new TimelineStage
            {
                Stage = ViolentCrimeStage.Intent,
                Title = "Stage 1: Intent",
                Description = "The criminal decides to commit a crime.\n\n" +
                             "At this point, violence is still in the planning stage. " +
                             "The criminal has motivation but hasn't selected a target yet.",
                StageColor = new Color(0.5f, 0.5f, 1f) // Blue
            });

            stages.Add(new TimelineStage
            {
                Stage = ViolentCrimeStage.Interview,
                Title = "Stage 2: Interview",
                Description = "The criminal tests potential targets.\n\n" +
                             "This is when you might be approached with seemingly innocent questions: " +
                             "'Got the time?', 'Got a light?', 'Can I ask you something?'\n\n" +
                             "They're evaluating your awareness and response.",
                StageColor = new Color(1f, 1f, 0.5f) // Yellow
            });

            stages.Add(new TimelineStage
            {
                Stage = ViolentCrimeStage.Positioning,
                Title = "Stage 3: Positioning",
                Description = "The criminal moves to an advantageous position.\n\n" +
                             "They may try to get behind you, corner you, or move you to an isolated location. " +
                             "This is often the last chance to safely disengage.",
                StageColor = new Color(1f, 0.7f, 0.3f) // Orange
            });

            stages.Add(new TimelineStage
            {
                Stage = ViolentCrimeStage.Attack,
                Title = "Stage 4: Attack",
                Description = "The violence begins.\n\n" +
                             "Once the attack starts, options narrow significantly. " +
                             "Action beats reaction - they've had time to plan while you're caught off guard.",
                StageColor = new Color(1f, 0.3f, 0.3f) // Red
            });

            stages.Add(new TimelineStage
            {
                Stage = ViolentCrimeStage.Reaction,
                Title = "Stage 5: Reaction",
                Description = "Your response to the attack.\n\n" +
                             "Training and preparation determine your reaction. " +
                             "Options: comply, escape, resist. The right choice depends on context.",
                StageColor = new Color(0.8f, 0.3f, 0.8f) // Purple
            });
        }
    }

    private void SetupTimeline()
    {
        if (timelineLine != null && stages.Count > 0)
        {
            // Set up line renderer points
            timelineLine.positionCount = stages.Count;
            for (int i = 0; i < stages.Count; i++)
            {
                Vector3 pos = stages[i].MarkerPosition != null
                    ? stages[i].MarkerPosition.position
                    : transform.position + Vector3.forward * (i * stageSpacing);
                timelineLine.SetPosition(i, new Vector3(pos.x, stageMarkerHeight, pos.z));
            }
        }

        // Set up stage markers
        UpdateStageMarkers();
    }

    private void UpdateStageMarkers()
    {
        for (int i = 0; i < stages.Count; i++)
        {
            var stage = stages[i];
            if (stage.StagePrefab != null)
            {
                // Update marker appearance based on visited state
                var renderer = stage.StagePrefab.GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    renderer.material = visitedStages.Contains(i) ? activeStageGlow : inactiveStageGlow;
                }
            }
        }
    }

    protected override void UpdateExercise()
    {
        if (playerTransform == null) return;
        if (vignetteActive) return;

        // Check player proximity to each stage
        for (int i = 0; i < stages.Count; i++)
        {
            Vector3 stagePos = stages[i].MarkerPosition != null
                ? stages[i].MarkerPosition.position
                : transform.position + Vector3.forward * (i * stageSpacing);

            float distance = Vector3.Distance(
                new Vector3(playerTransform.position.x, 0, playerTransform.position.z),
                new Vector3(stagePos.x, 0, stagePos.z)
            );

            if (distance <= triggerRadius && currentStageIndex != i)
            {
                EnterStage(i);
                break;
            }
        }
    }

    private void EnterStage(int stageIndex)
    {
        currentStageIndex = stageIndex;
        var stage = stages[stageIndex];

        // Mark as visited
        if (!visitedStages.Contains(stageIndex))
        {
            visitedStages.Add(stageIndex);
            AddScore(20f); // 20 points per stage visited
        }

        // Show stage info panel
        if (stageInfoPanel != null)
        {
            stageInfoPanel.SetActive(true);
            if (stageTitleText != null) stageTitleText.text = stage.Title;
            if (stageDescriptionText != null) stageDescriptionText.text = stage.Description;

            // Position panel in front of player
            Vector3 panelPos = playerTransform.position + playerTransform.forward * 1.5f;
            panelPos.y = playerTransform.position.y + 0.3f;
            stageInfoPanel.transform.position = panelPos;
            stageInfoPanel.transform.LookAt(playerTransform);
            stageInfoPanel.transform.Rotate(0, 180, 0);
        }

        // Play narration
        if (vignetteAudio != null && stage.NarrationClip != null)
        {
            vignetteAudio.PlayOneShot(stage.NarrationClip);
        }

        OnStageEntered?.Invoke(stageIndex);

        // Start vignette if available
        if (stage.VignettePrefab != null)
        {
            StartCoroutine(PlayVignette(stageIndex));
        }

        UpdateStageMarkers();

        // Check for completion
        if (AllStagesVisited)
        {
            StartCoroutine(CompleteAfterDelay(3f));
        }

        Debug.Log($"[FiveStages] Entered stage: {stage.Stage}");
    }

    private IEnumerator PlayVignette(int stageIndex)
    {
        var stage = stages[stageIndex];
        vignetteActive = true;
        OnVignetteStarted?.Invoke(stageIndex);

        // Spawn vignette
        Vector3 spawnPos = vignetteSpawnPoint != null
            ? vignetteSpawnPoint.position
            : playerTransform.position + playerTransform.forward * 3f;

        currentVignetteInstance = Instantiate(stage.VignettePrefab, spawnPos, Quaternion.identity);

        // Play vignette audio
        if (vignetteAudio != null && stage.VignetteAudio != null)
        {
            vignetteAudio.PlayOneShot(stage.VignetteAudio);
        }

        // Wait for vignette duration
        yield return new WaitForSeconds(vignetteDuration);

        // Cleanup vignette
        if (currentVignetteInstance != null)
        {
            Destroy(currentVignetteInstance);
        }

        vignetteActive = false;
        OnVignetteEnded?.Invoke(stageIndex);
    }

    private IEnumerator CompleteAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        CompleteExercise();
    }

    protected override void OnExerciseComplete()
    {
        if (stageInfoPanel != null)
        {
            stageTitleText.text = "Timeline Complete";
            stageDescriptionText.text = $"You've learned about all {stages.Count} stages.\n\n" +
                                        "Remember: Your best defense is recognizing these stages early " +
                                        "and disengaging before the attack phase.";
        }
    }

    protected override void OnExerciseReset()
    {
        if (currentVignetteInstance != null)
        {
            Destroy(currentVignetteInstance);
        }

        if (stageInfoPanel != null)
        {
            stageInfoPanel.SetActive(false);
        }

        visitedStages.Clear();
        UpdateStageMarkers();
    }

    protected override float CalculateFinalScore()
    {
        // Score based on stages visited
        float visitScore = (float)visitedStages.Count / stages.Count * 100f;
        return visitScore;
    }

    #region Public API

    /// <summary>
    /// Gets the stage info for a specific index.
    /// </summary>
    public TimelineStage GetStage(int index)
    {
        if (index < 0 || index >= stages.Count) return null;
        return stages[index];
    }

    /// <summary>
    /// Gets whether a specific stage has been visited.
    /// </summary>
    public bool IsStageVisited(int index)
    {
        return visitedStages.Contains(index);
    }

    /// <summary>
    /// Gets the stage count.
    /// </summary>
    public int StageCount => stages.Count;

    /// <summary>
    /// Manually triggers a stage entry (for testing).
    /// </summary>
    public void TriggerStage(int stageIndex)
    {
        if (stageIndex >= 0 && stageIndex < stages.Count)
        {
            EnterStage(stageIndex);
        }
    }

    #endregion
}
