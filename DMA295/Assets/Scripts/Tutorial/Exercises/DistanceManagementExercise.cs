using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Distance management training exercise.
/// Per issue #110: Player practices maintaining optimal distance from
/// an approaching NPC using the distance ring system.
/// </summary>
public class DistanceManagementExercise : TutorialExercise
{
    [Header("Distance Zones")]
    [SerializeField] private float interviewZone = 3f;
    [SerializeField] private float reactionalGap = 2f;
    [SerializeField] private float dangerZone = 1.5f;
    [SerializeField] private DistanceRingRenderer distanceRings;

    [Header("Training NPC")]
    [SerializeField] private GameObject trainingNPCPrefab;
    [SerializeField] private Transform npcSpawnPoint;
    [SerializeField] private float[] approachSpeeds = { 0.3f, 0.5f, 0.8f, 1.2f };
    [SerializeField] private int currentSpeedIndex = 0;

    [Header("Player")]
    [SerializeField] private Transform playerTransform;

    [Header("Scoring")]
    [SerializeField] private float optimalDistance = 2f;
    [SerializeField] private float distanceTolerance = 0.3f;
    [SerializeField] private float timeInOptimalZone = 0f;
    [SerializeField] private float timeInDangerZone = 0f;

    [Header("Narrator")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioClip introClip;
    [SerializeField] private AudioClip interviewZoneClip;
    [SerializeField] private AudioClip reactionalGapClip;
    [SerializeField] private AudioClip dangerZoneClip;
    [SerializeField] private AudioClip exerciseCompleteClip;

    [Header("State")]
    [SerializeField] private int roundsCompleted = 0;
    [SerializeField] private int totalRounds = 4;
    [SerializeField] private bool roundActive = false;

    private GameObject currentNPC;
    private DistanceZone lastZone = DistanceZone.Outside;

    public enum DistanceZone
    {
        Outside,
        Interview,
        Reactionary,
        Danger
    }

    // Events
    public event System.Action<DistanceZone> OnZoneChanged;
    public event System.Action<int> OnRoundCompleted;
    public event System.Action<float> OnDistanceChanged;

    // Public accessors
    public DistanceZone CurrentZone => GetCurrentZone();
    public int RoundsCompleted => roundsCompleted;
    public float TimeInOptimalZone => timeInOptimalZone;
    public float CurrentDistance => GetCurrentDistance();

    protected override void OnExerciseStart()
    {
        currentSpeedIndex = 0;
        roundsCompleted = 0;
        timeInOptimalZone = 0f;
        timeInDangerZone = 0f;

        // Get player transform
        if (PlayerController.Instance != null)
        {
            playerTransform = PlayerController.Instance.transform;
        }
        else if (Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        // Setup distance rings
        SetupDistanceRings();

        // Play intro
        PlayNarration(introClip);

        ShowInstructions(
            "DISTANCE MANAGEMENT\n\n" +
            "Maintain the REACTIONARY GAP (yellow zone).\n" +
            "Don't let the NPC enter the DANGER ZONE (red).\n\n" +
            "Use footwork to maintain distance.");

        // Start first round after intro
        float introLength = introClip != null ? introClip.length + 1f : 3f;
        StartCoroutine(StartRoundAfterDelay(introLength));
    }

    private void SetupDistanceRings()
    {
        if (distanceRings != null && playerTransform != null)
        {
            distanceRings.SetCenter(playerTransform);
            distanceRings.SetZones(interviewZone, reactionalGap, dangerZone);
            distanceRings.Activate();
        }
    }

    private IEnumerator StartRoundAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartRound();
    }

    private void StartRound()
    {
        if (roundsCompleted >= totalRounds)
        {
            CompleteExercise();
            return;
        }

        roundActive = true;

        // Spawn NPC
        if (trainingNPCPrefab != null && npcSpawnPoint != null)
        {
            if (currentNPC != null) Destroy(currentNPC);
            currentNPC = Instantiate(trainingNPCPrefab, npcSpawnPoint.position, npcSpawnPoint.rotation);
        }

        // Set speed for this round
        currentSpeedIndex = roundsCompleted;
        if (currentSpeedIndex >= approachSpeeds.Length)
        {
            currentSpeedIndex = approachSpeeds.Length - 1;
        }

        ShowInstructions($"Round {roundsCompleted + 1}/{totalRounds}\n\nNPC approaching at speed {currentSpeedIndex + 1}.");

        Debug.Log($"[DistanceManagement] Starting round {roundsCompleted + 1} at speed {approachSpeeds[currentSpeedIndex]}");
    }

    protected override void UpdateExercise()
    {
        if (!roundActive) return;

        UpdateNPCMovement();
        UpdateDistanceTracking();
        CheckZoneChanges();
    }

    private void UpdateNPCMovement()
    {
        if (currentNPC == null || playerTransform == null) return;

        Vector3 targetPos = playerTransform.position;
        targetPos.y = currentNPC.transform.position.y;

        float speed = approachSpeeds[Mathf.Min(currentSpeedIndex, approachSpeeds.Length - 1)];

        // Move toward player
        currentNPC.transform.position = Vector3.MoveTowards(
            currentNPC.transform.position,
            targetPos,
            speed * Time.deltaTime
        );

        // Face player
        currentNPC.transform.LookAt(new Vector3(targetPos.x, currentNPC.transform.position.y, targetPos.z));
    }

    private void UpdateDistanceTracking()
    {
        float distance = GetCurrentDistance();
        OnDistanceChanged?.Invoke(distance);

        // Track time in zones
        DistanceZone zone = GetZoneFromDistance(distance);

        if (zone == DistanceZone.Reactionary)
        {
            // Optimal zone
            timeInOptimalZone += Time.deltaTime;
        }
        else if (zone == DistanceZone.Danger)
        {
            // Bad - danger zone
            timeInDangerZone += Time.deltaTime;

            // End round if in danger zone too long
            if (timeInDangerZone > 3f)
            {
                EndRound(false);
            }
        }
    }

    private void CheckZoneChanges()
    {
        DistanceZone currentZone = GetCurrentZone();

        if (currentZone != lastZone)
        {
            OnZoneChanged?.Invoke(currentZone);

            // Play zone-specific audio
            switch (currentZone)
            {
                case DistanceZone.Interview:
                    PlayNarration(interviewZoneClip);
                    ShowFeedback("Interview Zone - Safe distance", Color.green, 2f);
                    break;
                case DistanceZone.Reactionary:
                    PlayNarration(reactionalGapClip);
                    ShowFeedback("Reactionary Gap - Maintain this distance", Color.yellow, 2f);
                    break;
                case DistanceZone.Danger:
                    PlayNarration(dangerZoneClip);
                    ShowFeedback("DANGER ZONE - Move back!", Color.red, 2f);
                    break;
            }

            lastZone = currentZone;
        }

        // Check for round completion (NPC reaches edge of play area or player successfully maintains distance)
        if (roundActive && timeInOptimalZone > 15f)
        {
            EndRound(true);
        }
    }

    private void EndRound(bool success)
    {
        roundActive = false;

        if (success)
        {
            float roundScore = CalculateRoundScore();
            AddScore(roundScore);
            ShowFeedback($"Round Complete! +{roundScore:F0} points", Color.green, 2f);
        }
        else
        {
            ShowFeedback("Too close! Work on maintaining distance.", Color.red, 2f);
        }

        // Cleanup NPC
        if (currentNPC != null)
        {
            Destroy(currentNPC);
        }

        roundsCompleted++;
        OnRoundCompleted?.Invoke(roundsCompleted);

        // Reset timers
        timeInOptimalZone = 0f;
        timeInDangerZone = 0f;

        // Start next round or complete
        if (roundsCompleted < totalRounds)
        {
            StartCoroutine(StartRoundAfterDelay(2f));
        }
        else
        {
            CompleteExercise();
        }
    }

    private float CalculateRoundScore()
    {
        // Score based on time in optimal zone and avoiding danger
        float optimalScore = Mathf.Clamp01(timeInOptimalZone / 15f) * 20f;
        float dangerPenalty = timeInDangerZone * 5f;
        return Mathf.Max(0f, optimalScore - dangerPenalty);
    }

    private float GetCurrentDistance()
    {
        if (currentNPC == null || playerTransform == null) return 999f;
        return Vector3.Distance(
            new Vector3(currentNPC.transform.position.x, 0, currentNPC.transform.position.z),
            new Vector3(playerTransform.position.x, 0, playerTransform.position.z)
        );
    }

    private DistanceZone GetZoneFromDistance(float distance)
    {
        if (distance <= dangerZone) return DistanceZone.Danger;
        if (distance <= reactionalGap) return DistanceZone.Reactionary;
        if (distance <= interviewZone) return DistanceZone.Interview;
        return DistanceZone.Outside;
    }

    private DistanceZone GetCurrentZone()
    {
        return GetZoneFromDistance(GetCurrentDistance());
    }

    protected override void OnExerciseComplete()
    {
        if (currentNPC != null) Destroy(currentNPC);
        if (distanceRings != null) distanceRings.Deactivate();

        PlayNarration(exerciseCompleteClip);

        ShowInstructions(
            $"Exercise Complete\n\n" +
            $"Rounds Completed: {roundsCompleted}/{totalRounds}\n" +
            $"Score: {score:F0}\n\n" +
            "Remember: Distance = Time to React");
    }

    protected override void OnExerciseReset()
    {
        if (currentNPC != null) Destroy(currentNPC);
        if (distanceRings != null) distanceRings.Deactivate();
        roundActive = false;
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
    /// Gets the zone boundaries.
    /// </summary>
    public (float interview, float reactional, float danger) GetZoneBoundaries()
    {
        return (interviewZone, reactionalGap, dangerZone);
    }

    /// <summary>
    /// Sets the NPC approach speed for testing.
    /// </summary>
    public void SetApproachSpeed(float speed)
    {
        if (currentSpeedIndex < approachSpeeds.Length)
        {
            approachSpeeds[currentSpeedIndex] = speed;
        }
    }

    /// <summary>
    /// Manually ends the current round.
    /// </summary>
    public void ForceEndRound(bool success)
    {
        if (roundActive)
        {
            EndRound(success);
        }
    }

    #endregion
}
