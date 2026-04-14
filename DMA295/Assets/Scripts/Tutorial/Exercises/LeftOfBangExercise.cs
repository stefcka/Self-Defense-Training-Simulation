using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Left of Bang exercise teaching baseline vs. anomaly recognition.
/// Per issue #102: Present a scene with normal activity (baseline), then
/// introduce subtle anomalies the player must detect by scanning.
///
/// Anomalies include:
/// - Behavioral (person acting unusually)
/// - Environmental (object out of place)
/// - Temporal (timing that breaks the pattern)
/// </summary>
public class LeftOfBangExercise : TutorialExercise
{
    [Header("Left of Bang Settings")]
    [SerializeField] private float baselinePhaseLength = 15f;
    [SerializeField] private float anomalyPhaseLength = 45f;
    [SerializeField] private int maxAnomalies = 5;
    [SerializeField] private float anomalySpawnInterval = 10f;

    [Header("Anomaly Prefabs")]
    [SerializeField] private List<AnomalyData> anomalyConfigs = new List<AnomalyData>();

    [Header("Narrator Audio")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip introClip;
    [SerializeField] private AudioClip baselineClip;
    [SerializeField] private AudioClip anomalyStartClip;
    [SerializeField] private AudioClip correctDetectionClip;
    [SerializeField] private AudioClip missedAnomalyClip;
    [SerializeField] private AudioClip completionClip;

    [Header("State")]
    [SerializeField] private ExercisePhase currentPhase = ExercisePhase.Intro;
    [SerializeField] private int anomaliesDetected = 0;
    [SerializeField] private int anomaliesSpawned = 0;
    [SerializeField] private int anomaliesMissed = 0;
    [SerializeField] private float phaseTimer = 0f;
    [SerializeField] private float lastAnomalySpawnTime = 0f;

    // Active anomalies
    private List<AnomalyInstance> activeAnomalies = new List<AnomalyInstance>();
    private Dictionary<string, float> detectionTimes = new Dictionary<string, float>();

    public enum ExercisePhase
    {
        Intro,
        Baseline,
        AnomalyDetection,
        Completion
    }

    public enum AnomalyType
    {
        Behavioral,
        Environmental,
        Temporal
    }

    [System.Serializable]
    public class AnomalyData
    {
        public string AnomalyId;
        public AnomalyType Type;
        public GameObject AnomalyPrefab;
        public Transform SpawnPoint;
        public string Description;
        public float ActiveDuration = 10f;
        [Tooltip("For ScanHighlightData label")]
        public string ScanLabel;
    }

    public class AnomalyInstance
    {
        public AnomalyData Data;
        public GameObject Instance;
        public float SpawnTime;
        public bool Detected;
    }

    // Events
    public event System.Action<ExercisePhase> OnPhaseChanged;
    public event System.Action<AnomalyInstance> OnAnomalyDetected;
    public event System.Action<AnomalyInstance> OnAnomalyMissed;

    // Public accessors
    public ExercisePhase CurrentPhase => currentPhase;
    public int AnomaliesDetected => anomaliesDetected;
    public int AnomaliesSpawned => anomaliesSpawned;
    public int AnomaliesMissed => anomaliesMissed;

    protected override void OnExerciseStart()
    {
        currentPhase = ExercisePhase.Intro;
        anomaliesDetected = 0;
        anomaliesSpawned = 0;
        anomaliesMissed = 0;
        phaseTimer = 0f;
        lastAnomalySpawnTime = 0f;
        activeAnomalies.Clear();
        detectionTimes.Clear();

        // Subscribe to scanning events
        EventBus.Subscribe<ScanningHighlightEvent>(OnObjectScanned);

        // Play intro narration
        PlayNarration(introClip);

        // Transition to baseline after intro
        float introLength = introClip != null ? introClip.length + 0.5f : 2f;
        StartCoroutine(TransitionToPhase(ExercisePhase.Baseline, introLength));
    }

    protected override void UpdateExercise()
    {
        phaseTimer += Time.deltaTime;

        switch (currentPhase)
        {
            case ExercisePhase.Baseline:
                UpdateBaselinePhase();
                break;
            case ExercisePhase.AnomalyDetection:
                UpdateAnomalyPhase();
                break;
        }

        // Update active anomalies
        UpdateActiveAnomalies();
    }

    private void UpdateBaselinePhase()
    {
        if (phaseTimer >= baselinePhaseLength)
        {
            SetPhase(ExercisePhase.AnomalyDetection);
            PlayNarration(anomalyStartClip);

            // Activate scanning highlight manager
            if (ScanningHighlightManager.Instance != null)
            {
                ScanningHighlightManager.Instance.Activate();
            }
        }
    }

    private void UpdateAnomalyPhase()
    {
        // Check if we should spawn a new anomaly
        if (anomaliesSpawned < maxAnomalies &&
            Time.time - lastAnomalySpawnTime >= anomalySpawnInterval)
        {
            SpawnNextAnomaly();
        }

        // Check for phase completion
        if (phaseTimer >= anomalyPhaseLength ||
            (anomaliesSpawned >= maxAnomalies && activeAnomalies.Count == 0))
        {
            SetPhase(ExercisePhase.Completion);
            CompleteExercise();
        }
    }

    private void UpdateActiveAnomalies()
    {
        for (int i = activeAnomalies.Count - 1; i >= 0; i--)
        {
            var anomaly = activeAnomalies[i];
            float activeTime = Time.time - anomaly.SpawnTime;

            if (!anomaly.Detected && activeTime >= anomaly.Data.ActiveDuration)
            {
                // Anomaly expired without detection
                OnAnomalyExpired(anomaly);
                RemoveAnomaly(anomaly);
            }
        }
    }

    private void SpawnNextAnomaly()
    {
        if (anomalyConfigs == null || anomalyConfigs.Count == 0) return;

        // Pick a random anomaly config
        int index = anomaliesSpawned % anomalyConfigs.Count;
        var config = anomalyConfigs[index];

        if (config.AnomalyPrefab == null || config.SpawnPoint == null) return;

        // Spawn the anomaly
        GameObject anomalyObj = Instantiate(config.AnomalyPrefab, config.SpawnPoint.position, config.SpawnPoint.rotation);

        // Add ScanHighlightData if not present
        var scanData = anomalyObj.GetComponent<ScanHighlightData>();
        if (scanData == null)
        {
            scanData = anomalyObj.AddComponent<ScanHighlightData>();
        }
        scanData.Label = config.ScanLabel;
        scanData.TacticalRelevance = $"Anomaly: {config.Description}";

        var instance = new AnomalyInstance
        {
            Data = config,
            Instance = anomalyObj,
            SpawnTime = Time.time,
            Detected = false
        };

        activeAnomalies.Add(instance);
        anomaliesSpawned++;
        lastAnomalySpawnTime = Time.time;

        Debug.Log($"[LeftOfBang] Spawned anomaly: {config.AnomalyId} ({config.Type})");
    }

    private void OnObjectScanned(ScanningHighlightEvent evt)
    {
        if (currentPhase != ExercisePhase.AnomalyDetection) return;

        // Check if this is one of our active anomalies
        for (int i = activeAnomalies.Count - 1; i >= 0; i--)
        {
            var anomaly = activeAnomalies[i];
            if (anomaly.Instance != null &&
                anomaly.Instance.name.Contains(evt.ObjectName) &&
                !anomaly.Detected)
            {
                DetectAnomaly(anomaly);
                break;
            }
        }
    }

    private void DetectAnomaly(AnomalyInstance anomaly)
    {
        anomaly.Detected = true;
        anomaliesDetected++;

        // Record detection time
        float detectionTime = Time.time - anomaly.SpawnTime;
        detectionTimes[anomaly.Data.AnomalyId] = detectionTime;

        // Award points based on speed
        float speedBonus = Mathf.Clamp01(1f - (detectionTime / anomaly.Data.ActiveDuration));
        AddScore(20f + speedBonus * 10f); // 20-30 points per detection

        // Play feedback
        PlayNarration(correctDetectionClip);
        ShowFeedback($"Anomaly Detected: {anomaly.Data.Description}", Color.green, 2f);

        // Fire event
        OnAnomalyDetected?.Invoke(anomaly);

        // Log event
        LogAnomalyDetection(anomaly, detectionTime);

        Debug.Log($"[LeftOfBang] Detected anomaly: {anomaly.Data.AnomalyId} in {detectionTime:F1}s");

        // Remove after brief delay
        StartCoroutine(RemoveAnomalyDelayed(anomaly, 1f));
    }

    private void OnAnomalyExpired(AnomalyInstance anomaly)
    {
        anomaliesMissed++;

        // Play feedback
        PlayNarration(missedAnomalyClip);
        ShowFeedback($"Missed: {anomaly.Data.Description}", Color.yellow, 2f);

        // Fire event
        OnAnomalyMissed?.Invoke(anomaly);

        Debug.Log($"[LeftOfBang] Missed anomaly: {anomaly.Data.AnomalyId}");
    }

    private void RemoveAnomaly(AnomalyInstance anomaly)
    {
        if (anomaly.Instance != null)
        {
            Destroy(anomaly.Instance);
        }
        activeAnomalies.Remove(anomaly);
    }

    private IEnumerator RemoveAnomalyDelayed(AnomalyInstance anomaly, float delay)
    {
        yield return new WaitForSeconds(delay);
        RemoveAnomaly(anomaly);
    }

    private void SetPhase(ExercisePhase newPhase)
    {
        currentPhase = newPhase;
        phaseTimer = 0f;
        OnPhaseChanged?.Invoke(newPhase);

        Debug.Log($"[LeftOfBang] Phase changed to: {newPhase}");
    }

    private IEnumerator TransitionToPhase(ExercisePhase phase, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (phase == ExercisePhase.Baseline)
        {
            SetPhase(ExercisePhase.Baseline);
            PlayNarration(baselineClip);
            ShowInstructions("Observe the scene. Establish what is normal (baseline).");
        }
    }

    protected override void OnExerciseComplete()
    {
        // Unsubscribe from events
        EventBus.Unsubscribe<ScanningHighlightEvent>(OnObjectScanned);

        // Deactivate scanning
        if (ScanningHighlightManager.Instance != null)
        {
            ScanningHighlightManager.Instance.Deactivate();
        }

        // Cleanup remaining anomalies
        foreach (var anomaly in activeAnomalies)
        {
            if (anomaly.Instance != null)
            {
                Destroy(anomaly.Instance);
            }
        }
        activeAnomalies.Clear();

        // Play completion narration
        PlayNarration(completionClip);

        // Show final results
        string resultText = $"Anomalies Detected: {anomaliesDetected}/{anomaliesSpawned}\n" +
                           $"Missed: {anomaliesMissed}\n" +
                           $"Score: {score:F0}";
        ShowInstructions(resultText);
    }

    protected override void OnExerciseReset()
    {
        EventBus.Unsubscribe<ScanningHighlightEvent>(OnObjectScanned);

        foreach (var anomaly in activeAnomalies)
        {
            if (anomaly.Instance != null)
            {
                Destroy(anomaly.Instance);
            }
        }
        activeAnomalies.Clear();

        if (ScanningHighlightManager.Instance != null)
        {
            ScanningHighlightManager.Instance.Deactivate();
        }
    }

    protected override float CalculateFinalScore()
    {
        if (anomaliesSpawned == 0) return 100f;

        // Base score from detection rate
        float detectionRate = (float)anomaliesDetected / anomaliesSpawned;
        float baseScore = detectionRate * 80f;

        // Speed bonus from average detection time
        float avgDetectionTime = 0f;
        if (detectionTimes.Count > 0)
        {
            foreach (var time in detectionTimes.Values)
            {
                avgDetectionTime += time;
            }
            avgDetectionTime /= detectionTimes.Count;

            // Faster detection = better score
            float speedFactor = Mathf.Clamp01(1f - (avgDetectionTime / 5f)); // 5 seconds baseline
            baseScore += speedFactor * 20f;
        }

        return Mathf.Clamp(baseScore, 0f, 100f);
    }

    private void PlayNarration(AudioClip clip)
    {
        if (narratorAudio != null && clip != null)
        {
            narratorAudio.PlayOneShot(clip);
        }
    }

    private void LogAnomalyDetection(AnomalyInstance anomaly, float detectionTime)
    {
        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.LogEvent(PlayerEventType.Custom, "LeftOfBang: AnomalyDetected",
                new Dictionary<string, string>
                {
                    { "AnomalyId", anomaly.Data.AnomalyId },
                    { "AnomalyType", anomaly.Data.Type.ToString() },
                    { "DetectionTime", detectionTime.ToString("F2") },
                    { "Description", anomaly.Data.Description }
                });
        }
    }

    #region Public API

    /// <summary>
    /// Manually registers an anomaly detection (for testing or alternative input).
    /// </summary>
    public void RegisterAnomalyDetection(string anomalyId)
    {
        foreach (var anomaly in activeAnomalies)
        {
            if (anomaly.Data.AnomalyId == anomalyId && !anomaly.Detected)
            {
                DetectAnomaly(anomaly);
                break;
            }
        }
    }

    /// <summary>
    /// Gets the current list of active anomalies (for testing).
    /// </summary>
    public IReadOnlyList<AnomalyInstance> GetActiveAnomalies()
    {
        return activeAnomalies.AsReadOnly();
    }

    /// <summary>
    /// Gets detection time for a specific anomaly.
    /// </summary>
    public float GetDetectionTime(string anomalyId)
    {
        return detectionTimes.TryGetValue(anomalyId, out float time) ? time : -1f;
    }

    #endregion
}
