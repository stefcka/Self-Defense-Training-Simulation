using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Stress inoculation drill combining all stress effects.
/// Per issue #121: Combine tunnel vision, auditory exclusion, and
/// fine motor degradation while performing trained responses.
/// </summary>
public class StressInoculationDrillExercise : TutorialExercise
{
    [Header("Stress Controllers")]
    [SerializeField] private TunnelVisionController tunnelVision;
    [SerializeField] private StressResponseSimulator stressResponse;

    [Header("Drill Configuration")]
    [SerializeField] private float drillDuration = 60f;
    [SerializeField] private float stressRampDuration = 30f;
    [SerializeField] private float recoveryDuration = 15f;
    [SerializeField] private int tasksPerPhase = 3;

    [Header("Breathing Guide")]
    [SerializeField] private GameObject breathingGuideUI;
    [SerializeField] private UnityEngine.UI.Image breathingCircle;
    [SerializeField] private float breatheInDuration = 4f;
    [SerializeField] private float breatheOutDuration = 6f;
    [SerializeField] private Color breatheInColor = Color.cyan;
    [SerializeField] private Color breatheOutColor = Color.blue;

    [Header("Phases")]
    [SerializeField] private DrillPhase currentPhase = DrillPhase.Warmup;
    [SerializeField] private float phaseTimer = 0f;
    [SerializeField] private float currentStressLevel = 0f;

    [Header("Tasks")]
    [SerializeField] private List<DrillTask> currentTasks = new List<DrillTask>();
    [SerializeField] private int tasksCompleted = 0;
    [SerializeField] private int tasksFailed = 0;

    [Header("Audio")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip warmupClip;
    [SerializeField] private AudioClip stressBuildClip;
    [SerializeField] private AudioClip maxStressClip;
    [SerializeField] private AudioClip recoveryClip;
    [SerializeField] private AudioClip breatheInClip;
    [SerializeField] private AudioClip breatheOutClip;

    private bool breathingPhase = false;
    private float breathingTimer = 0f;
    private bool breathingIn = true;

    public enum DrillPhase
    {
        Warmup,
        StressBuilding,
        MaxStress,
        Recovery,
        Complete
    }

    public enum TaskType
    {
        FencePosition,
        VerbalCommand,
        LateralMovement,
        TargetStrike,
        Breathing
    }

    [System.Serializable]
    public class DrillTask
    {
        public TaskType Type;
        public string Instruction;
        public float TimeLimit;
        public bool Completed;
        public bool Failed;
        public float CompletionTime;
    }

    [System.Serializable]
    public class DrillResult
    {
        public float TotalTime;
        public float MaxStressReached;
        public int TasksCompleted;
        public int TasksFailed;
        public float PerformanceDegradation; // How much worse under stress
        public float RecoverySpeed;
    }

    // Events
    public event System.Action<DrillPhase> OnPhaseChanged;
    public event System.Action<DrillTask> OnTaskAssigned;
    public event System.Action<DrillTask, bool> OnTaskCompleted;
    public event System.Action<float> OnStressLevelChanged;

    // Public accessors
    public DrillPhase CurrentPhase => currentPhase;
    public float CurrentStressLevel => currentStressLevel;
    public int TasksCompleted => tasksCompleted;
    public int TasksFailed => tasksFailed;

    protected override void OnExerciseStart()
    {
        currentPhase = DrillPhase.Warmup;
        phaseTimer = 0f;
        currentStressLevel = 0f;
        tasksCompleted = 0;
        tasksFailed = 0;
        currentTasks.Clear();

        // Find stress controllers
        if (tunnelVision == null)
            tunnelVision = TunnelVisionController.Instance;
        if (stressResponse == null)
            stressResponse = StressResponseSimulator.Instance;

        // Subscribe to events
        EventBus.Subscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);

        // Hide breathing guide initially
        if (breathingGuideUI != null)
            breathingGuideUI.SetActive(false);

        ShowInstructions(
            "STRESS INOCULATION DRILL\n\n" +
            "You will perform trained responses under increasing stress.\n" +
            "Complete the tasks as stress effects intensify.\n\n" +
            "Remember your training!");

        PlayNarration(warmupClip);
        StartCoroutine(StartDrillAfterDelay(3f));
    }

    private IEnumerator StartDrillAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        TransitionToPhase(DrillPhase.Warmup);
    }

    private void TransitionToPhase(DrillPhase newPhase)
    {
        currentPhase = newPhase;
        phaseTimer = 0f;
        OnPhaseChanged?.Invoke(newPhase);

        switch (newPhase)
        {
            case DrillPhase.Warmup:
                StartWarmup();
                break;
            case DrillPhase.StressBuilding:
                StartStressBuilding();
                break;
            case DrillPhase.MaxStress:
                StartMaxStress();
                break;
            case DrillPhase.Recovery:
                StartRecovery();
                break;
            case DrillPhase.Complete:
                CompleteExercise();
                break;
        }
    }

    private void StartWarmup()
    {
        // Low stress tasks to establish baseline
        currentStressLevel = 0.1f;
        ApplyStressEffects();

        GenerateTasks(tasksPerPhase, 10f);

        ShowInstructions("WARMUP\n\nComplete these tasks at low stress.");
    }

    private void StartStressBuilding()
    {
        PlayNarration(stressBuildClip);

        GenerateTasks(tasksPerPhase, 8f);

        ShowInstructions("STRESS BUILDING\n\nStress effects will increase.\nMaintain your performance.");
    }

    private void StartMaxStress()
    {
        PlayNarration(maxStressClip);
        currentStressLevel = 1f;
        ApplyStressEffects();

        GenerateTasks(tasksPerPhase, 6f);

        ShowInstructions("MAXIMUM STRESS\n\nPush through the effects.\nYour training prepares you for this.");
    }

    private void StartRecovery()
    {
        PlayNarration(recoveryClip);
        breathingPhase = true;

        if (breathingGuideUI != null)
            breathingGuideUI.SetActive(true);

        ShowInstructions("RECOVERY\n\nFollow the breathing guide.\nRegain control.");

        // Begin stress reduction
        if (stressResponse != null)
            stressResponse.RampDownStress(0f, recoveryDuration);
        if (tunnelVision != null)
            tunnelVision.FadeOut(recoveryDuration);
    }

    private void GenerateTasks(int count, float timeLimit)
    {
        currentTasks.Clear();

        TaskType[] types = new[]
        {
            TaskType.FencePosition,
            TaskType.VerbalCommand,
            TaskType.LateralMovement
        };

        for (int i = 0; i < count; i++)
        {
            TaskType type = types[Random.Range(0, types.Length)];
            string instruction = type switch
            {
                TaskType.FencePosition => "Assume FENCE position",
                TaskType.VerbalCommand => "Issue a verbal command",
                TaskType.LateralMovement => "Step laterally off the line",
                _ => "Complete the task"
            };

            var task = new DrillTask
            {
                Type = type,
                Instruction = instruction,
                TimeLimit = timeLimit,
                Completed = false,
                Failed = false
            };

            currentTasks.Add(task);
        }

        AssignNextTask();
    }

    private void AssignNextTask()
    {
        var pendingTask = currentTasks.Find(t => !t.Completed && !t.Failed);
        if (pendingTask != null)
        {
            OnTaskAssigned?.Invoke(pendingTask);
            ShowInstructions(pendingTask.Instruction);
        }
    }

    protected override void UpdateExercise()
    {
        phaseTimer += Time.deltaTime;

        switch (currentPhase)
        {
            case DrillPhase.Warmup:
                UpdateWarmup();
                break;
            case DrillPhase.StressBuilding:
                UpdateStressBuilding();
                break;
            case DrillPhase.MaxStress:
                UpdateMaxStress();
                break;
            case DrillPhase.Recovery:
                UpdateRecovery();
                break;
        }

        UpdateTaskTimeouts();

        if (breathingPhase)
        {
            UpdateBreathingGuide();
        }
    }

    private void UpdateWarmup()
    {
        if (AllTasksComplete())
        {
            TransitionToPhase(DrillPhase.StressBuilding);
        }
    }

    private void UpdateStressBuilding()
    {
        // Gradually increase stress
        float progress = phaseTimer / stressRampDuration;
        currentStressLevel = Mathf.Lerp(0.2f, 0.8f, progress);
        ApplyStressEffects();
        OnStressLevelChanged?.Invoke(currentStressLevel);

        if (phaseTimer >= stressRampDuration || AllTasksComplete())
        {
            TransitionToPhase(DrillPhase.MaxStress);
        }
    }

    private void UpdateMaxStress()
    {
        if (phaseTimer >= 20f || AllTasksComplete())
        {
            TransitionToPhase(DrillPhase.Recovery);
        }
    }

    private void UpdateRecovery()
    {
        // Reduce stress during recovery
        float progress = phaseTimer / recoveryDuration;
        currentStressLevel = Mathf.Lerp(1f, 0f, progress);
        OnStressLevelChanged?.Invoke(currentStressLevel);

        if (phaseTimer >= recoveryDuration)
        {
            breathingPhase = false;
            TransitionToPhase(DrillPhase.Complete);
        }
    }

    private void UpdateBreathingGuide()
    {
        breathingTimer += Time.deltaTime;

        float cycleDuration = breathingIn ? breatheInDuration : breatheOutDuration;

        if (breathingTimer >= cycleDuration)
        {
            breathingTimer = 0f;
            breathingIn = !breathingIn;

            if (breathingIn)
            {
                PlayNarration(breatheInClip);
            }
            else
            {
                PlayNarration(breatheOutClip);
            }
        }

        // Update breathing circle visual
        if (breathingCircle != null)
        {
            float progress = breathingTimer / cycleDuration;

            if (breathingIn)
            {
                // Expand
                breathingCircle.transform.localScale = Vector3.Lerp(Vector3.one * 0.5f, Vector3.one, progress);
                breathingCircle.color = Color.Lerp(breatheOutColor, breatheInColor, progress);
            }
            else
            {
                // Contract
                breathingCircle.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.5f, progress);
                breathingCircle.color = Color.Lerp(breatheInColor, breatheOutColor, progress);
            }
        }
    }

    private void UpdateTaskTimeouts()
    {
        var currentTask = currentTasks.Find(t => !t.Completed && !t.Failed);
        if (currentTask != null)
        {
            currentTask.CompletionTime += Time.deltaTime;
            if (currentTask.CompletionTime >= currentTask.TimeLimit)
            {
                FailTask(currentTask);
            }
        }
    }

    private void ApplyStressEffects()
    {
        if (tunnelVision != null)
            tunnelVision.SetIntensity(currentStressLevel);

        if (stressResponse != null)
            stressResponse.SetStressLevelImmediate(currentStressLevel);
    }

    private bool AllTasksComplete()
    {
        return currentTasks.TrueForAll(t => t.Completed || t.Failed);
    }

    private void OnVerbalCommand(VerbalCommandIssuedEvent evt)
    {
        var task = currentTasks.Find(t => t.Type == TaskType.VerbalCommand && !t.Completed && !t.Failed);
        if (task != null)
        {
            CompleteTask(task);
        }
    }

    /// <summary>
    /// Called by external systems when a task is completed.
    /// </summary>
    public void NotifyTaskCompleted(TaskType type)
    {
        var task = currentTasks.Find(t => t.Type == type && !t.Completed && !t.Failed);
        if (task != null)
        {
            CompleteTask(task);
        }
    }

    private void CompleteTask(DrillTask task)
    {
        task.Completed = true;
        tasksCompleted++;

        // Score based on speed and stress level
        float speedBonus = 1f - (task.CompletionTime / task.TimeLimit);
        float stressBonus = currentStressLevel * 0.5f; // Bonus for completing under stress
        AddScore(15f + speedBonus * 5f + stressBonus * 5f);

        ShowFeedback("Task Complete!", Color.green, 1f);
        OnTaskCompleted?.Invoke(task, true);

        AssignNextTask();
    }

    private void FailTask(DrillTask task)
    {
        task.Failed = true;
        tasksFailed++;

        ShowFeedback("Task Failed - Too Slow", Color.red, 1f);
        OnTaskCompleted?.Invoke(task, false);

        AssignNextTask();
    }

    protected override void OnExerciseComplete()
    {
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);

        // Clear stress effects
        if (tunnelVision != null)
            tunnelVision.Clear();
        if (stressResponse != null)
            stressResponse.ClearStress();

        if (breathingGuideUI != null)
            breathingGuideUI.SetActive(false);

        // Calculate performance metrics
        float successRate = (float)tasksCompleted / (tasksCompleted + tasksFailed);

        ShowInstructions(
            $"STRESS INOCULATION COMPLETE\n\n" +
            $"Tasks Completed: {tasksCompleted}\n" +
            $"Tasks Failed: {tasksFailed}\n" +
            $"Success Rate: {successRate * 100:F0}%\n" +
            $"Score: {score:F0}\n\n" +
            "You've trained your stress response.");
    }

    protected override void OnExerciseReset()
    {
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);

        if (tunnelVision != null)
            tunnelVision.Clear();
        if (stressResponse != null)
            stressResponse.ClearStress();

        if (breathingGuideUI != null)
            breathingGuideUI.SetActive(false);
    }

    protected override float CalculateFinalScore()
    {
        return Mathf.Clamp(score, 0f, 100f);
    }

    private void PlayNarration(AudioClip clip)
    {
        if (narratorAudio != null && clip != null)
        {
            narratorAudio.PlayOneShot(clip);
        }
    }

    #region Public API

    /// <summary>
    /// Gets the drill result summary.
    /// </summary>
    public DrillResult GetResult()
    {
        return new DrillResult
        {
            TotalTime = elapsedTime,
            MaxStressReached = 1f,
            TasksCompleted = tasksCompleted,
            TasksFailed = tasksFailed,
            PerformanceDegradation = 1f - ((float)tasksCompleted / (tasksCompleted + tasksFailed)),
            RecoverySpeed = recoveryDuration
        };
    }

    #endregion
}
