using UnityEngine;
using System.Collections;

/// <summary>
/// Tueller Drill exercise teaching the 21-foot rule.
/// Per issue #111: Three phases - Observation, Reaction, Full Drill.
/// Teaches the 1.5-second reaction window.
/// </summary>
public class TuellerDrillExercise : TutorialExercise
{
    [Header("Tueller Drill Settings")]
    [SerializeField] private float tuellerDistance = 6.4f; // 21 feet in meters
    [SerializeField] private float chargeTime = 1.5f; // Standard Tueller time
    [SerializeField] private float reactionTimeThreshold = 1.5f;

    [Header("Training Dummy")]
    [SerializeField] private GameObject dummyPrefab;
    [SerializeField] private Transform dummySpawnPoint;
    [SerializeField] private float dummyRunSpeed = 4.27f; // ~21ft in 1.5s

    [Header("Player")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform playerStartPosition;

    [Header("Phases")]
    [SerializeField] private DrillPhase currentPhase = DrillPhase.Observation;
    [SerializeField] private int currentAttempt = 0;
    [SerializeField] private int attemptsPerPhase = 3;

    [Header("Timing")]
    [SerializeField] private float reactionStartTime = 0f;
    [SerializeField] private float playerReactionTime = 0f;
    [SerializeField] private bool reactionDetected = false;

    [Header("Narrator")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip observationIntroClip;
    [SerializeField] private AudioClip reactionIntroClip;
    [SerializeField] private AudioClip fullDrillIntroClip;
    [SerializeField] private AudioClip goSignalClip;
    [SerializeField] private AudioClip successClip;
    [SerializeField] private AudioClip failClip;

    [Header("State")]
    [SerializeField] private bool drillActive = false;
    [SerializeField] private float[] recordedTimes;

    private GameObject currentDummy;
    private Vector3 playerStartPos;
    private float drillStartTime;

    public enum DrillPhase
    {
        Observation,
        Reaction,
        FullDrill,
        Complete
    }

    // Events
    public event System.Action<DrillPhase> OnPhaseChanged;
    public event System.Action<float> OnReactionTimeRecorded;
    public event System.Action OnDrillStarted;
    public event System.Action<bool> OnDrillEnded;

    // Public accessors
    public DrillPhase CurrentPhase => currentPhase;
    public float LastReactionTime => playerReactionTime;
    public bool IsDrillActive => drillActive;
    public int CurrentAttempt => currentAttempt;

    protected override void OnExerciseStart()
    {
        currentPhase = DrillPhase.Observation;
        currentAttempt = 0;
        recordedTimes = new float[attemptsPerPhase * 3]; // 3 phases

        // Get player transform
        if (PlayerController.Instance != null)
        {
            playerTransform = PlayerController.Instance.transform;
        }
        else if (Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        // Subscribe to events for reaction detection
        EventBus.Subscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Subscribe<TuellerVoiceCommandEvent>(OnTuellerVoiceCommand);

        // Activate voice command context
        if (TuellerVoiceCommands.Instance != null)
        {
            TuellerVoiceCommands.Instance.ActivateContext(this);
        }

        ShowPhaseIntro(DrillPhase.Observation);
    }

    private void ShowPhaseIntro(DrillPhase phase)
    {
        currentPhase = phase;
        OnPhaseChanged?.Invoke(phase);

        switch (phase)
        {
            case DrillPhase.Observation:
                PlayNarration(observationIntroClip);
                ShowInstructions(
                    "PHASE 1: OBSERVATION\n\n" +
                    "Watch the dummy charge from 21 feet (6.4 meters).\n" +
                    "Notice how quickly they close the distance.\n" +
                    "Standard time: 1.5 seconds.");
                StartCoroutine(StartDrillAfterDelay(3f));
                break;

            case DrillPhase.Reaction:
                PlayNarration(reactionIntroClip);
                ShowInstructions(
                    "PHASE 2: REACTION\n\n" +
                    "When the dummy charges, you must:\n" +
                    "1. Issue a verbal command\n" +
                    "2. Move laterally (off the line)\n\n" +
                    "Try to react BEFORE they reach you.");
                StartCoroutine(StartDrillAfterDelay(4f));
                break;

            case DrillPhase.FullDrill:
                PlayNarration(fullDrillIntroClip);
                ShowInstructions(
                    "PHASE 3: FULL DRILL\n\n" +
                    "Combine all skills:\n" +
                    "1. Verbal command\n" +
                    "2. Lateral movement\n" +
                    "3. Fence position\n\n" +
                    "React as fast as you can!");
                StartCoroutine(StartDrillAfterDelay(4f));
                break;

            case DrillPhase.Complete:
                CompleteExercise();
                break;
        }
    }

    private IEnumerator StartDrillAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        // Random delay before GO signal (to prevent anticipation)
        float randomDelay = Random.Range(1f, 3f);
        yield return new WaitForSeconds(randomDelay);

        StartDrill();
    }

    private void StartDrill()
    {
        drillActive = true;
        reactionDetected = false;
        playerReactionTime = 0f;

        // Record player start position
        if (playerTransform != null)
        {
            playerStartPos = playerTransform.position;
        }

        // Spawn dummy at 21-foot distance
        if (dummyPrefab != null)
        {
            Vector3 spawnPos = dummySpawnPoint != null
                ? dummySpawnPoint.position
                : playerTransform.position + playerTransform.forward * tuellerDistance;

            if (currentDummy != null) Destroy(currentDummy);
            currentDummy = Instantiate(dummyPrefab, spawnPos, Quaternion.identity);
            currentDummy.transform.LookAt(playerTransform);
        }

        // Play GO signal
        PlayNarration(goSignalClip);

        drillStartTime = Time.time;
        reactionStartTime = Time.time;

        OnDrillStarted?.Invoke();

        // Publish event for voice commands
        EventBus.Publish(new TuellerDrillStartedEvent { Exercise = this });

        Debug.Log($"[TuellerDrill] Drill started - Phase: {currentPhase}, Attempt: {currentAttempt + 1}");
    }

    protected override void UpdateExercise()
    {
        if (!drillActive) return;

        // Update dummy charge
        UpdateDummyMovement();

        // Check for player movement (lateral reaction)
        CheckPlayerMovement();

        // Check if dummy reached player
        if (currentDummy != null && playerTransform != null)
        {
            float distance = Vector3.Distance(currentDummy.transform.position, playerTransform.position);
            if (distance < 0.5f)
            {
                EndDrill(false);
            }
        }
    }

    private void UpdateDummyMovement()
    {
        if (currentDummy == null || playerTransform == null) return;

        // Calculate speed to reach player in chargeTime
        float speed = tuellerDistance / chargeTime;

        Vector3 targetPos = playerTransform.position;
        targetPos.y = currentDummy.transform.position.y;

        currentDummy.transform.position = Vector3.MoveTowards(
            currentDummy.transform.position,
            targetPos,
            speed * Time.deltaTime
        );

        currentDummy.transform.LookAt(new Vector3(targetPos.x, currentDummy.transform.position.y, targetPos.z));
    }

    private void CheckPlayerMovement()
    {
        if (playerTransform == null || reactionDetected) return;
        if (currentDummy == null) return; // Guard against null dummy in test environment

        // Check for lateral movement (more than 0.3m from start)
        Vector3 lateralMovement = playerTransform.position - playerStartPos;
        lateralMovement.y = 0;

        // Project onto lateral axis (perpendicular to forward)
        Vector3 forward = (currentDummy.transform.position - playerStartPos).normalized;
        forward.y = 0;
        Vector3 lateral = Vector3.Cross(forward, Vector3.up);
        float lateralDistance = Mathf.Abs(Vector3.Dot(lateralMovement, lateral));

        if (lateralDistance > 0.3f)
        {
            RegisterReaction();
        }
    }

    private void OnVerbalCommand(VerbalCommandIssuedEvent evt)
    {
        if (!drillActive || reactionDetected) return;

        // Any verbal command counts as reaction
        RegisterReaction();
    }

    private void OnTuellerVoiceCommand(TuellerVoiceCommandEvent evt)
    {
        if (!drillActive || reactionDetected) return;

        // "Stop" command triggers verbal reaction
        if (evt.Command == TuellerCommand.Stop)
        {
            Debug.Log($"[TuellerDrill] Voice command 'Stop' detected (latency: {evt.Latency:F3}s)");
            RegisterReaction();
        }
        // "Move" command indicates lateral movement intent
        else if (evt.Command == TuellerCommand.Move)
        {
            Debug.Log($"[TuellerDrill] Voice command 'Move' detected (latency: {evt.Latency:F3}s)");
            RegisterReaction();
        }
    }

    private void RegisterReaction()
    {
        if (reactionDetected) return;

        reactionDetected = true;
        playerReactionTime = Time.time - reactionStartTime;

        OnReactionTimeRecorded?.Invoke(playerReactionTime);

        // In observation phase, just observe
        if (currentPhase == DrillPhase.Observation)
        {
            return;
        }

        // Check if reaction was fast enough
        bool success = playerReactionTime < reactionTimeThreshold;
        EndDrill(success);
    }

    private void EndDrill(bool success)
    {
        drillActive = false;

        // Record time
        int timeIndex = (int)currentPhase * attemptsPerPhase + currentAttempt;
        if (timeIndex < recordedTimes.Length)
        {
            recordedTimes[timeIndex] = playerReactionTime;
        }

        // Cleanup dummy
        if (currentDummy != null)
        {
            Destroy(currentDummy);
        }

        // Provide feedback
        if (currentPhase == DrillPhase.Observation)
        {
            ShowFeedback($"Charge completed in {chargeTime:F2}s", Color.white, 2f);
        }
        else if (success)
        {
            PlayNarration(successClip);
            AddScore(CalculateAttemptScore(playerReactionTime));
            ShowFeedback($"Reaction Time: {playerReactionTime:F2}s - Success!", Color.green, 2f);
        }
        else
        {
            PlayNarration(failClip);
            ShowFeedback($"Too slow! Time: {playerReactionTime:F2}s", Color.red, 2f);
        }

        OnDrillEnded?.Invoke(success);

        // Next attempt or phase
        currentAttempt++;
        if (currentAttempt >= attemptsPerPhase)
        {
            currentAttempt = 0;
            DrillPhase nextPhase = (DrillPhase)((int)currentPhase + 1);
            StartCoroutine(TransitionToPhase(nextPhase, 3f));
        }
        else
        {
            StartCoroutine(StartDrillAfterDelay(2f));
        }

        Debug.Log($"[TuellerDrill] Drill ended - Success: {success}, Time: {playerReactionTime:F2}s");
    }

    private IEnumerator TransitionToPhase(DrillPhase phase, float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowPhaseIntro(phase);
    }

    private float CalculateAttemptScore(float reactionTime)
    {
        // Better scores for faster reactions
        float speedFactor = Mathf.Clamp01(1f - (reactionTime / reactionTimeThreshold));
        return 10f + speedFactor * 10f; // 10-20 points per success
    }

    protected override void OnExerciseComplete()
    {
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Unsubscribe<TuellerVoiceCommandEvent>(OnTuellerVoiceCommand);

        // Deactivate voice commands
        if (TuellerVoiceCommands.Instance != null)
        {
            TuellerVoiceCommands.Instance.DeactivateContext();
        }

        // Publish drill ended event
        EventBus.Publish(new TuellerDrillEndedEvent
        {
            Success = true,
            ReactionTime = playerReactionTime
        });

        if (currentDummy != null) Destroy(currentDummy);

        // Calculate average reaction time
        float totalTime = 0f;
        int count = 0;
        foreach (float time in recordedTimes)
        {
            if (time > 0)
            {
                totalTime += time;
                count++;
            }
        }
        float avgTime = count > 0 ? totalTime / count : 0f;

        ShowInstructions(
            $"TUELLER DRILL COMPLETE\n\n" +
            $"Average Reaction Time: {avgTime:F2}s\n" +
            $"Score: {score:F0}\n\n" +
            "Remember: 21 feet = 1.5 seconds\n" +
            "Action beats reaction.");
    }

    protected override void OnExerciseReset()
    {
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommand);
        EventBus.Unsubscribe<TuellerVoiceCommandEvent>(OnTuellerVoiceCommand);

        // Deactivate voice commands
        if (TuellerVoiceCommands.Instance != null)
        {
            TuellerVoiceCommands.Instance.DeactivateContext();
        }

        if (currentDummy != null) Destroy(currentDummy);
        drillActive = false;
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
    /// Gets the Tueller distance in meters.
    /// </summary>
    public float TuellerDistanceMeters => tuellerDistance;

    /// <summary>
    /// Gets the expected charge time.
    /// </summary>
    public float ExpectedChargeTime => chargeTime;

    /// <summary>
    /// Gets all recorded reaction times.
    /// </summary>
    public float[] GetRecordedTimes()
    {
        return (float[])recordedTimes.Clone();
    }

    /// <summary>
    /// Manually triggers a reaction (for testing).
    /// </summary>
    public void TriggerReaction()
    {
        if (drillActive && !reactionDetected)
        {
            RegisterReaction();
        }
    }

    #endregion
}
