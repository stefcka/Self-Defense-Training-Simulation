using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Evaluates player performance across seven categories.
///
/// Per TDD Section 6.1:
/// "The scoring system evaluates the player's performance across seven categories,
/// each with a configurable weight. Scores are not computed during gameplay;
/// the system accumulates raw event data through the Event Logger, and final
/// scores are computed retroactively in the Debrief scene."
/// </summary>
public class ScoringSystem : MonoBehaviour
{
    public static ScoringSystem Instance { get; private set; }

    [Header("Category Weights")]
    [SerializeField] private float situationalAwarenessWeight = 0.15f;
    [SerializeField] private float violenceClassificationWeight = 0.15f;
    [SerializeField] private float strategyAndVerbalWeight = 0.20f;
    [SerializeField] private float distanceManagementWeight = 0.15f;
    [SerializeField] private float verbalDeEscalationWeight = 0.15f;
    [SerializeField] private float postIncidentWeight = 0.10f;
    [SerializeField] private float physicalTechniqueWeight = 0.10f;

    [Header("Tier Thresholds")]
    [SerializeField] private int tier3Threshold = 80; // Proficient
    [SerializeField] private int tier2Threshold = 40; // Developing

    [Header("Results")]
    [SerializeField] private List<ScoreCategory> categories = new List<ScoreCategory>();
    [SerializeField] private int totalScore = 0;
    [SerializeField] private string primaryStrategy = "";
    [SerializeField] private List<string> supplementaryStrategies = new List<string>();

    // Retroactive path classifier
    private RetroactivePathClassifier pathClassifier = new RetroactivePathClassifier();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeCategories();
    }

    private void InitializeCategories()
    {
        categories.Clear();

        categories.Add(new ScoreCategory("Situational Awareness", situationalAwarenessWeight));
        categories.Add(new ScoreCategory("Violence Classification", violenceClassificationWeight));
        categories.Add(new ScoreCategory("5D Strategy & Verbal", strategyAndVerbalWeight));
        categories.Add(new ScoreCategory("Distance Management", distanceManagementWeight));
        categories.Add(new ScoreCategory("Verbal/De-Escalation", verbalDeEscalationWeight));
        categories.Add(new ScoreCategory("Post-Incident Response", postIncidentWeight));
        categories.Add(new ScoreCategory("Physical Technique", physicalTechniqueWeight));
    }

    /// <summary>
    /// Computes all scores from the event log.
    /// Call this in the Debrief scene.
    /// </summary>
    public void ComputeScores()
    {
        if (EventLogger.Instance == null)
        {
            Debug.LogError("[ScoringSystem] No EventLogger found");
            return;
        }

        var events = EventLogger.Instance.EventLog;

        // Compute each category
        ComputeSituationalAwareness(events);
        ComputeViolenceClassification(events);
        ComputeStrategyAndVerbal(events);
        ComputeDistanceManagement(events);
        ComputeVerbalDeEscalation(events);
        ComputePostIncidentResponse(events);
        ComputePhysicalTechnique(events);

        // Compute path classification
        pathClassifier.Classify(events);
        primaryStrategy = pathClassifier.PrimaryStrategy;
        supplementaryStrategies = pathClassifier.SupplementaryStrategies;

        // Calculate total weighted score
        totalScore = CalculateTotalScore();

        Debug.Log($"[ScoringSystem] Scoring complete. Total: {totalScore}");
    }

    #region Category Scoring

    private void ComputeSituationalAwareness(IReadOnlyList<PlayerEvent> events)
    {
        var category = GetCategory("Situational Awareness");
        if (category == null) return;

        int score = 0;

        // Count scanning events
        var scanEvents = events.FindAll(e => e.EventType == PlayerEventType.CooperStateChange);
        int yellowStateCount = 0;
        float totalYellowTime = 0f;

        foreach (var e in scanEvents)
        {
            if (e.Metadata.TryGetValue("NewState", out string state) && state == "Yellow")
            {
                yellowStateCount++;
            }
        }

        // Award points for scanning (up to 40)
        score += Mathf.Min(yellowStateCount * 10, 40);

        // Check for early scanning (first 15 seconds)
        var earlyScans = events.FindAll(e =>
            e.EventType == PlayerEventType.CooperStateChange &&
            e.Timestamp < 15f);

        if (earlyScans.Count > 0)
            score += 20;

        // Check for maintained awareness
        var orangeEvents = events.FindAll(e =>
            e.EventType == PlayerEventType.CooperStateChange &&
            e.Metadata.TryGetValue("NewState", out string s) && s == "Orange");

        if (orangeEvents.Count > 0)
            score += 20;

        // Check for Red state achievement
        var redEvents = events.FindAll(e =>
            e.EventType == PlayerEventType.CooperStateChange &&
            e.Metadata.TryGetValue("NewState", out string s) && s == "Red");

        if (redEvents.Count > 0)
            score += 20;

        category.RawScore = Mathf.Clamp(score, 0, 100);
        category.ComputeTier(tier3Threshold, tier2Threshold);
    }

    private void ComputeViolenceClassification(IReadOnlyList<PlayerEvent> events)
    {
        var category = GetCategory("Violence Classification");
        if (category == null) return;

        int score = 50; // Start at baseline

        // Check if player used appropriate strategies for each phase
        // Phase 1 (social violence): Distract is optimal
        // Phase 2 (predatory violence): Direct Intervention is optimal

        var verbalEvents = events.FindAll(e => e.EventType == PlayerEventType.VerbalCommand);

        bool usedDistractPhase1 = false;
        bool usedInterventionPhase2 = false;

        foreach (var e in verbalEvents)
        {
            if (e.Metadata.TryGetValue("Phase", out string phase))
            {
                if (phase == "CrisisDeEscalation" && e.Timestamp < 180f) // Before 2:00 mark
                    usedDistractPhase1 = true;

                if ((phase == "Tell" || phase == "Intervention") && e.Timestamp > 180f)
                    usedInterventionPhase2 = true;
            }
        }

        if (usedDistractPhase1)
            score += 25;

        if (usedInterventionPhase2)
            score += 25;

        category.RawScore = Mathf.Clamp(score, 0, 100);
        category.ComputeTier(tier3Threshold, tier2Threshold);
    }

    private void ComputeStrategyAndVerbal(IReadOnlyList<PlayerEvent> events)
    {
        var category = GetCategory("5D Strategy & Verbal");
        if (category == null) return;

        int score = 0;

        var verbalEvents = events.FindAll(e => e.EventType == PlayerEventType.VerbalCommand);

        // Award points for using verbal commands appropriately
        score += Mathf.Min(verbalEvents.Count * 10, 40);

        // Check for proper escalation (Ask before Tell)
        bool usedAsk = false;
        bool usedTellAfterAsk = false;

        foreach (var e in verbalEvents)
        {
            if (e.Metadata.TryGetValue("Phase", out string phase))
            {
                if (phase == "Ask")
                    usedAsk = true;

                if (phase == "Tell" && usedAsk)
                    usedTellAfterAsk = true;
            }
        }

        if (usedTellAfterAsk)
            score += 30;

        // Check for 5Ds usage
        // (simplified - would need more detailed tracking)
        score += 30;

        category.RawScore = Mathf.Clamp(score, 0, 100);
        category.ComputeTier(tier3Threshold, tier2Threshold);
    }

    private void ComputeDistanceManagement(IReadOnlyList<PlayerEvent> events)
    {
        var category = GetCategory("Distance Management");
        if (category == null) return;

        int score = 0;

        // Check for dodge events (up to 25 points)
        var dodgeEvents = events.FindAll(e => e.EventType == PlayerEventType.DodgeDetected);
        score += Mathf.Min(dodgeEvents.Count * 10, 25);

        // Analyze fence quality during Phase 2 (up to 50 points)
        var fenceEvents = events.FindAll(e => e.EventType == PlayerEventType.FenceStateChange);
        var phase2Events = events.FindAll(e =>
            e.EventType == PlayerEventType.ScenarioStateChange &&
            e.Metadata.TryGetValue("NewState", out string state) &&
            (state.Contains("Phase2") || state.Contains("Interview") || state.Contains("Escalation")));

        if (phase2Events.Count > 0)
        {
            float phase2Start = phase2Events[0].Timestamp;

            // Count fence states during Phase 2
            int goodFenceCount = 0;
            int partialFenceCount = 0;
            int absentFenceCount = 0;

            foreach (var e in fenceEvents)
            {
                if (e.Timestamp >= phase2Start)
                {
                    if (e.Metadata.TryGetValue("NewQuality", out string quality))
                    {
                        if (quality == "Good") goodFenceCount++;
                        else if (quality == "Partial") partialFenceCount++;
                        else absentFenceCount++;
                    }
                }
            }

            int totalFenceChanges = goodFenceCount + partialFenceCount + absentFenceCount;
            if (totalFenceChanges > 0)
            {
                // Award points based on fence quality ratio
                float goodRatio = (float)goodFenceCount / totalFenceChanges;
                float partialRatio = (float)partialFenceCount / totalFenceChanges;

                score += Mathf.RoundToInt(goodRatio * 40);      // Up to 40 for good fence
                score += Mathf.RoundToInt(partialRatio * 10);   // Up to 10 for partial
            }
            else
            {
                // No fence changes during Phase 2 - check if fence was already up
                var lastFenceBeforePhase2 = fenceEvents.FindLast(e => e.Timestamp < phase2Start);
                if (lastFenceBeforePhase2.Metadata != null &&
                    lastFenceBeforePhase2.Metadata.TryGetValue("NewQuality", out string q) &&
                    q == "Good")
                {
                    score += 30; // Maintained good fence throughout
                }
            }
        }

        // Bonus: Had fence up when criminal first approached (up to 25 points)
        PlayerEvent? criminalApproachEvent = null;
        foreach (var e in events)
        {
            if (e.EventType == PlayerEventType.NPCStateChange &&
                e.Metadata.TryGetValue("NPCId", out string npcId) && npcId.Contains("Criminal") &&
                e.Metadata.TryGetValue("NewState", out string npcState) && npcState.Contains("Approach"))
            {
                criminalApproachEvent = e;
                break;
            }
        }

        if (criminalApproachEvent.HasValue && criminalApproachEvent.Value.Timestamp > 0)
        {
            // Find fence state at that moment
            var fenceAtApproach = fenceEvents.FindLast(e => e.Timestamp <= criminalApproachEvent.Value.Timestamp);
            if (fenceAtApproach.Metadata != null &&
                fenceAtApproach.Metadata.TryGetValue("NewQuality", out string fenceQuality))
            {
                if (fenceQuality == "Good") score += 25;
                else if (fenceQuality == "Partial") score += 15;
            }
        }

        category.RawScore = Mathf.Clamp(score, 0, 100);
        category.ComputeTier(tier3Threshold, tier2Threshold);
    }

    private void ComputeVerbalDeEscalation(IReadOnlyList<PlayerEvent> events)
    {
        var category = GetCategory("Verbal/De-Escalation");
        if (category == null) return;

        int score = 50;

        var verbalEvents = events.FindAll(e => e.EventType == PlayerEventType.VerbalCommand);

        // Check for de-escalation commands in Phase 1
        foreach (var e in verbalEvents)
        {
            if (e.Metadata.TryGetValue("Phase", out string phase) &&
                phase == "CrisisDeEscalation")
            {
                score += 10;
            }
        }

        category.RawScore = Mathf.Clamp(score, 0, 100);
        category.ComputeTier(tier3Threshold, tier2Threshold);
    }

    private void ComputePostIncidentResponse(IReadOnlyList<PlayerEvent> events)
    {
        var category = GetCategory("Post-Incident Response");
        if (category == null) return;

        int score = 0;

        // Check for support interactions
        var supportEvents = events.FindAll(e =>
            e.EventType == PlayerEventType.NPCInteraction &&
            e.Metadata.TryGetValue("InteractionType", out string type) &&
            type.StartsWith("SupportStep"));

        score += supportEvents.Count * 15;

        // Check for staying (not chasing)
        var chaseEvents = events.FindAll(e =>
            e.EventType == PlayerEventType.NPCInteraction &&
            e.Metadata.TryGetValue("InteractionType", out string type) &&
            type == "Chase");

        if (chaseEvents.Count == 0)
            score += 30;

        category.RawScore = Mathf.Clamp(score, 0, 100);
        category.ComputeTier(tier3Threshold, tier2Threshold);
    }

    private void ComputePhysicalTechnique(IReadOnlyList<PlayerEvent> events)
    {
        var category = GetCategory("Physical Technique");
        if (category == null) return;

        // Only scored if physical confrontation occurred
        var strikeEvents = events.FindAll(e => e.EventType == PlayerEventType.StrikeDetected);

        if (strikeEvents.Count == 0)
        {
            category.RawScore = -1; // N/A
            category.Tier = 0;
            return;
        }

        int score = 50;

        foreach (var e in strikeEvents)
        {
            if (e.Metadata.TryGetValue("TargetZone", out string zone))
            {
                // Award points for correct targets
                if (zone == "Nose" || zone == "Chin" || zone == "Throat")
                    score += 15;
            }
        }

        category.RawScore = Mathf.Clamp(score, 0, 100);
        category.ComputeTier(tier3Threshold, tier2Threshold);
    }

    #endregion

    private ScoreCategory GetCategory(string name)
    {
        return categories.Find(c => c.Name == name);
    }

    private int CalculateTotalScore()
    {
        float weightedSum = 0f;
        float totalWeight = 0f;

        foreach (var category in categories)
        {
            if (category.RawScore >= 0) // Skip N/A categories
            {
                weightedSum += category.RawScore * category.Weight;
                totalWeight += category.Weight;
            }
        }

        if (totalWeight > 0)
            return Mathf.RoundToInt(weightedSum / totalWeight);

        return 0;
    }

    #region Public Access

    public List<ScoreCategory> GetAllCategories() => categories;
    public int GetTotalScore() => totalScore;
    public string GetPrimaryStrategy() => primaryStrategy;
    public List<string> GetSupplementaryStrategies() => supplementaryStrategies;

    public int GetOverallTier()
    {
        if (totalScore >= tier3Threshold) return 3;
        if (totalScore >= tier2Threshold) return 2;
        return 1;
    }

    public string GetTierName(int tier)
    {
        return tier switch
        {
            3 => "Proficient",
            2 => "Developing",
            _ => "Needs Practice"
        };
    }

    #endregion
}

/// <summary>
/// A single scoring category.
/// </summary>
[System.Serializable]
public class ScoreCategory
{
    public string Name;
    public float Weight;
    public int RawScore;
    public int Tier; // 1-3

    public ScoreCategory(string name, float weight)
    {
        Name = name;
        Weight = weight;
        RawScore = 0;
        Tier = 1;
    }

    public void ComputeTier(int tier3Threshold, int tier2Threshold)
    {
        if (RawScore >= tier3Threshold)
            Tier = 3;
        else if (RawScore >= tier2Threshold)
            Tier = 2;
        else
            Tier = 1;
    }
}

/// <summary>
/// Analyzes events to determine which 5D strategy the player used.
/// </summary>
public class RetroactivePathClassifier
{
    public string PrimaryStrategy { get; private set; }
    public List<string> SupplementaryStrategies { get; private set; } = new List<string>();

    private Dictionary<string, int> strategyCounts = new Dictionary<string, int>
    {
        { "Distract", 0 },
        { "Delegate", 0 },
        { "Document", 0 },
        { "Delay", 0 },
        { "Direct", 0 }
    };

    public void Classify(IReadOnlyList<PlayerEvent> events)
    {
        // Reset counts
        foreach (var key in new List<string>(strategyCounts.Keys))
        {
            strategyCounts[key] = 0;
        }

        foreach (var e in events)
        {
            if (e.EventType == PlayerEventType.VerbalCommand)
            {
                if (e.Metadata.TryGetValue("Phase", out string phase))
                {
                    switch (phase)
                    {
                        case "CrisisDeEscalation":
                            strategyCounts["Distract"]++;
                            break;
                        case "Tell":
                        case "Escalated":
                        case "Intervention":
                            strategyCounts["Direct"]++;
                            break;
                    }
                }
            }
            else if (e.EventType == PlayerEventType.GestureDetected)
            {
                if (e.Metadata.TryGetValue("Gesture", out string gesture))
                {
                    if (gesture == "PhonePinch")
                    {
                        strategyCounts["Delegate"]++;
                        strategyCounts["Document"]++;
                    }
                }
            }
        }

        // Find primary (highest count)
        int maxCount = 0;
        PrimaryStrategy = "Delay"; // Default if no actions

        foreach (var kvp in strategyCounts)
        {
            if (kvp.Value > maxCount)
            {
                maxCount = kvp.Value;
                PrimaryStrategy = kvp.Key;
            }
        }

        // Find supplementary (>20% of primary)
        SupplementaryStrategies.Clear();
        float threshold = maxCount * 0.2f;

        foreach (var kvp in strategyCounts)
        {
            if (kvp.Key != PrimaryStrategy && kvp.Value >= threshold)
            {
                SupplementaryStrategies.Add(kvp.Key);
            }
        }
    }
}
