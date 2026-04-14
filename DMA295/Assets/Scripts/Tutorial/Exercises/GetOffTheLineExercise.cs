using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Get Off the Line lateral movement training.
/// Per issue #112: 4 phases + arcing movement with ghost trail visualization.
/// </summary>
public class GetOffTheLineExercise : TutorialExercise
{
    [Header("Movement Settings")]
    [SerializeField] private float minimumLateralDistance = 0.5f;
    [SerializeField] private float idealLateralDistance = 1f;
    [SerializeField] private float minimumArcDistance = 0.3f;
    [SerializeField] private float timeToReact = 2f;

    [Header("Phases")]
    [SerializeField] private MovementPhase currentPhase = MovementPhase.BasicLateral;
    [SerializeField] private int currentAttempt = 0;
    [SerializeField] private int attemptsPerPhase = 3;

    [Header("Ghost Trail")]
    [SerializeField] private LineRenderer ghostTrailRenderer;
    [SerializeField] private Transform idealPathStart;
    [SerializeField] private Transform idealPathEnd;
    [SerializeField] private Color ghostTrailColor = new Color(0f, 1f, 1f, 0.5f);

    [Header("Footwork Guides")]
    [SerializeField] private GameObject leftFootGuide;
    [SerializeField] private GameObject rightFootGuide;
    [SerializeField] private float footGuideSpacing = 0.3f;

    [Header("NPC/Dummy")]
    [SerializeField] private GameObject chargingDummyPrefab;
    [SerializeField] private Transform dummySpawnPoint;

    [Header("Player")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Vector3 playerStartPosition;

    [Header("Audio")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip phaseIntroClip;
    [SerializeField] private AudioClip goClip;
    [SerializeField] private AudioClip successClip;
    [SerializeField] private AudioClip needsMoreClip;

    [Header("State")]
    [SerializeField] private bool attemptActive = false;
    [SerializeField] private float attemptStartTime = 0f;
    [SerializeField] private Direction chosenDirection = Direction.None;

    private GameObject currentDummy;
    private List<Vector3> movementPath = new List<Vector3>();
    private float lastRecordTime = 0f;

    public enum MovementPhase
    {
        BasicLateral,       // Phase 1: Basic lateral step
        DirectionChoice,    // Phase 2: Choose left or right
        TimePressure,       // Phase 3: Under time pressure
        Arcing,            // Phase 4: Arc while creating distance
        Complete
    }

    public enum Direction
    {
        None,
        Left,
        Right
    }

    [System.Serializable]
    public class MovementResult
    {
        public float LateralDistance;
        public float ForwardDistance;
        public float ReactionTime;
        public Direction MovementDirection;
        public bool Success;
    }

    private List<MovementResult> phaseResults = new List<MovementResult>();

    // Events
    public event System.Action<MovementPhase> OnPhaseChanged;
    public event System.Action<MovementResult> OnAttemptCompleted;
    public event System.Action<Direction> OnDirectionChosen;

    // Public accessors
    public MovementPhase CurrentPhase => currentPhase;
    public int CurrentAttempt => currentAttempt;
    public bool IsAttemptActive => attemptActive;

    protected override void OnExerciseStart()
    {
        currentPhase = MovementPhase.BasicLateral;
        currentAttempt = 0;
        phaseResults.Clear();

        // Get player transform
        if (PlayerController.Instance != null)
        {
            playerTransform = PlayerController.Instance.transform;
        }
        else if (Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        SetupGhostTrail();
        SetupFootworkGuides();

        ShowPhaseIntro(MovementPhase.BasicLateral);
    }

    private void SetupGhostTrail()
    {
        if (ghostTrailRenderer != null)
        {
            ghostTrailRenderer.startColor = ghostTrailColor;
            ghostTrailRenderer.endColor = ghostTrailColor;
            ghostTrailRenderer.positionCount = 0;
        }
    }

    private void SetupFootworkGuides()
    {
        if (leftFootGuide != null) leftFootGuide.SetActive(false);
        if (rightFootGuide != null) rightFootGuide.SetActive(false);
    }

    private void ShowPhaseIntro(MovementPhase phase)
    {
        currentPhase = phase;
        OnPhaseChanged?.Invoke(phase);

        switch (phase)
        {
            case MovementPhase.BasicLateral:
                ShowInstructions(
                    "PHASE 1: BASIC LATERAL STEP\n\n" +
                    "Step to the side to get off the line of attack.\n" +
                    "Either direction works - just MOVE.");
                ShowIdealPath(Direction.Right);
                break;

            case MovementPhase.DirectionChoice:
                ShowInstructions(
                    "PHASE 2: DIRECTION CHOICE\n\n" +
                    "Choose your direction intentionally.\n" +
                    "Move toward cover or escape routes.");
                break;

            case MovementPhase.TimePressure:
                ShowInstructions(
                    "PHASE 3: UNDER PRESSURE\n\n" +
                    "You have less time to react.\n" +
                    "Move FAST - don't hesitate!");
                break;

            case MovementPhase.Arcing:
                ShowInstructions(
                    "PHASE 4: ARCING MOVEMENT\n\n" +
                    "Move laterally WHILE creating distance.\n" +
                    "Arc away from the threat - not just sideways.");
                ShowArcingPath();
                break;

            case MovementPhase.Complete:
                CompleteExercise();
                return;
        }

        PlayNarration(phaseIntroClip);
        StartCoroutine(StartAttemptAfterDelay(3f));
    }

    private void ShowIdealPath(Direction direction)
    {
        if (ghostTrailRenderer == null || playerTransform == null) return;

        Vector3 startPos = playerTransform.position;
        Vector3 lateralDir = direction == Direction.Right
            ? playerTransform.right
            : -playerTransform.right;

        ghostTrailRenderer.positionCount = 2;
        ghostTrailRenderer.SetPosition(0, startPos);
        ghostTrailRenderer.SetPosition(1, startPos + lateralDir * idealLateralDistance);
        ghostTrailRenderer.enabled = true;
    }

    private void ShowArcingPath()
    {
        if (ghostTrailRenderer == null || playerTransform == null) return;

        Vector3 startPos = playerTransform.position;
        Vector3 lateralDir = playerTransform.right;
        Vector3 backDir = -playerTransform.forward;

        // Create arc points
        ghostTrailRenderer.positionCount = 5;
        ghostTrailRenderer.SetPosition(0, startPos);
        ghostTrailRenderer.SetPosition(1, startPos + lateralDir * 0.3f);
        ghostTrailRenderer.SetPosition(2, startPos + lateralDir * 0.6f + backDir * 0.2f);
        ghostTrailRenderer.SetPosition(3, startPos + lateralDir * 0.8f + backDir * 0.4f);
        ghostTrailRenderer.SetPosition(4, startPos + lateralDir * idealLateralDistance + backDir * minimumArcDistance);
        ghostTrailRenderer.enabled = true;
    }

    private IEnumerator StartAttemptAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        // Random delay before GO
        yield return new WaitForSeconds(Random.Range(0.5f, 1.5f));

        StartAttempt();
    }

    private void StartAttempt()
    {
        attemptActive = true;
        attemptStartTime = Time.time;
        chosenDirection = Direction.None;
        movementPath.Clear();
        lastRecordTime = 0f;

        // Record start position
        if (playerTransform != null)
        {
            playerStartPosition = playerTransform.position;
            movementPath.Add(playerStartPosition);
        }

        // Spawn charging dummy
        SpawnChargingDummy();

        // Play GO signal
        PlayNarration(goClip);

        // Show footwork guides
        ShowFootworkGuides();

        Debug.Log($"[GetOffTheLine] Attempt started - Phase: {currentPhase}, Attempt: {currentAttempt + 1}");
    }

    private void SpawnChargingDummy()
    {
        if (chargingDummyPrefab == null || playerTransform == null) return;

        Vector3 spawnPos = dummySpawnPoint != null
            ? dummySpawnPoint.position
            : playerTransform.position + playerTransform.forward * 4f;

        if (currentDummy != null) Destroy(currentDummy);
        currentDummy = Instantiate(chargingDummyPrefab, spawnPos, Quaternion.identity);
        currentDummy.transform.LookAt(playerTransform);
    }

    private void ShowFootworkGuides()
    {
        if (playerTransform == null) return;

        if (leftFootGuide != null)
        {
            leftFootGuide.transform.position = playerTransform.position - playerTransform.right * 0.15f;
            leftFootGuide.SetActive(true);
        }

        if (rightFootGuide != null)
        {
            rightFootGuide.transform.position = playerTransform.position + playerTransform.right * 0.15f;
            rightFootGuide.SetActive(true);
        }
    }

    protected override void UpdateExercise()
    {
        if (!attemptActive) return;

        // Record movement path
        RecordMovementPath();

        // Move dummy toward original position
        UpdateDummyMovement();

        // Check for movement
        EvaluateMovement();

        // Check time limit
        float elapsed = Time.time - attemptStartTime;
        float timeLimit = currentPhase == MovementPhase.TimePressure ? timeToReact * 0.5f : timeToReact;

        if (elapsed >= timeLimit)
        {
            EndAttempt();
        }
    }

    private void RecordMovementPath()
    {
        if (playerTransform == null) return;
        if (Time.time - lastRecordTime < 0.1f) return; // Record every 0.1s

        movementPath.Add(playerTransform.position);
        lastRecordTime = Time.time;
    }

    private void UpdateDummyMovement()
    {
        if (currentDummy == null) return;

        // Dummy charges at original start position (the line of attack)
        currentDummy.transform.position = Vector3.MoveTowards(
            currentDummy.transform.position,
            playerStartPosition,
            3f * Time.deltaTime
        );
    }

    private void EvaluateMovement()
    {
        if (playerTransform == null) return;

        Vector3 movement = playerTransform.position - playerStartPosition;
        movement.y = 0;

        // Calculate lateral distance
        Vector3 forward = (currentDummy != null)
            ? (playerStartPosition - currentDummy.transform.position).normalized
            : Vector3.forward;
        forward.y = 0;
        forward.Normalize();

        Vector3 lateral = Vector3.Cross(forward, Vector3.up);
        float lateralDist = Vector3.Dot(movement, lateral);
        float forwardDist = Vector3.Dot(movement, -forward); // Negative forward = backward

        // Detect direction
        if (Mathf.Abs(lateralDist) > 0.2f && chosenDirection == Direction.None)
        {
            chosenDirection = lateralDist > 0 ? Direction.Right : Direction.Left;
            OnDirectionChosen?.Invoke(chosenDirection);
        }

        // Check if minimum lateral distance achieved
        if (Mathf.Abs(lateralDist) >= minimumLateralDistance)
        {
            // For arcing phase, also need forward movement
            if (currentPhase == MovementPhase.Arcing)
            {
                if (forwardDist >= minimumArcDistance)
                {
                    EndAttempt();
                }
            }
            else
            {
                EndAttempt();
            }
        }
    }

    private void EndAttempt()
    {
        attemptActive = false;

        // Calculate results
        var result = CalculateResult();
        phaseResults.Add(result);

        // Hide guides
        if (leftFootGuide != null) leftFootGuide.SetActive(false);
        if (rightFootGuide != null) rightFootGuide.SetActive(false);

        // Cleanup dummy
        if (currentDummy != null)
        {
            Destroy(currentDummy);
        }

        // Feedback
        if (result.Success)
        {
            PlayNarration(successClip);
            AddScore(CalculateAttemptScore(result));
            ShowFeedback($"Lateral: {result.LateralDistance:F2}m - Good!", Color.green, 2f);
        }
        else
        {
            PlayNarration(needsMoreClip);
            ShowFeedback($"Need more movement! Only {result.LateralDistance:F2}m", Color.yellow, 2f);
        }

        OnAttemptCompleted?.Invoke(result);

        // Next attempt or phase
        currentAttempt++;
        if (currentAttempt >= attemptsPerPhase)
        {
            currentAttempt = 0;
            MovementPhase nextPhase = (MovementPhase)((int)currentPhase + 1);
            StartCoroutine(TransitionToPhase(nextPhase, 2f));
        }
        else
        {
            StartCoroutine(StartAttemptAfterDelay(2f));
        }
    }

    private MovementResult CalculateResult()
    {
        Vector3 totalMovement = playerTransform.position - playerStartPosition;
        totalMovement.y = 0;

        Vector3 forward = Vector3.forward;
        if (currentDummy != null)
        {
            forward = (playerStartPosition - currentDummy.transform.position).normalized;
            forward.y = 0;
        }

        Vector3 lateral = Vector3.Cross(forward, Vector3.up);
        float lateralDist = Mathf.Abs(Vector3.Dot(totalMovement, lateral));
        float forwardDist = Vector3.Dot(totalMovement, -forward);

        float reactionTime = Time.time - attemptStartTime;

        bool success = lateralDist >= minimumLateralDistance;
        if (currentPhase == MovementPhase.Arcing)
        {
            success = success && forwardDist >= minimumArcDistance;
        }

        return new MovementResult
        {
            LateralDistance = lateralDist,
            ForwardDistance = forwardDist,
            ReactionTime = reactionTime,
            MovementDirection = chosenDirection,
            Success = success
        };
    }

    private float CalculateAttemptScore(MovementResult result)
    {
        float baseScore = 15f;

        // Bonus for more lateral distance
        float distanceBonus = Mathf.Clamp01((result.LateralDistance - minimumLateralDistance) / 0.5f) * 5f;

        // Bonus for faster reaction
        float speedBonus = Mathf.Clamp01(1f - (result.ReactionTime / timeToReact)) * 5f;

        return baseScore + distanceBonus + speedBonus;
    }

    private IEnumerator TransitionToPhase(MovementPhase phase, float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowPhaseIntro(phase);
    }

    protected override void OnExerciseComplete()
    {
        if (currentDummy != null) Destroy(currentDummy);
        if (ghostTrailRenderer != null) ghostTrailRenderer.enabled = false;

        // Calculate stats
        int successes = 0;
        float totalLateral = 0f;
        foreach (var result in phaseResults)
        {
            if (result.Success) successes++;
            totalLateral += result.LateralDistance;
        }

        float avgLateral = phaseResults.Count > 0 ? totalLateral / phaseResults.Count : 0f;

        ShowInstructions(
            $"GET OFF THE LINE COMPLETE\n\n" +
            $"Successful Attempts: {successes}/{phaseResults.Count}\n" +
            $"Average Lateral: {avgLateral:F2}m\n" +
            $"Score: {score:F0}\n\n" +
            "Getting off the line removes you from the attack path.");
    }

    protected override void OnExerciseReset()
    {
        if (currentDummy != null) Destroy(currentDummy);
        if (ghostTrailRenderer != null) ghostTrailRenderer.enabled = false;
        attemptActive = false;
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
    /// Gets all results from this exercise.
    /// </summary>
    public IReadOnlyList<MovementResult> GetResults()
    {
        return phaseResults.AsReadOnly();
    }

    /// <summary>
    /// Gets the recorded movement path for the current/last attempt.
    /// </summary>
    public IReadOnlyList<Vector3> GetMovementPath()
    {
        return movementPath.AsReadOnly();
    }

    #endregion
}
