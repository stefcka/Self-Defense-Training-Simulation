using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Evaluates the quality and timing of the player's verbal de-escalation attempts.
/// Called by ScoringSystem during debrief score computation.
///
/// Per issue #77:
/// "Score factors: phrase appropriateness for the current phase, timing (early
/// intervention scores higher), consistency (sustained de-escalation vs. mixed signals),
/// and effectiveness (did the NPC actually de-escalate)."
/// </summary>
public class DeEscalationScorer
{
    [System.Serializable]
    public class DeEscalationResult
    {
        public int TotalScore;
        public int AppropriatenessScore;
        public int TimingScore;
        public int ConsistencyScore;
        public int EffectivenessScore;

        public List<string> Feedback = new List<string>();
    }

    // Scoring weights
    private const float APPROPRIATENESS_WEIGHT = 0.30f;
    private const float TIMING_WEIGHT = 0.25f;
    private const float CONSISTENCY_WEIGHT = 0.25f;
    private const float EFFECTIVENESS_WEIGHT = 0.20f;

    // Timing thresholds (seconds)
    private const float EARLY_INTERVENTION_THRESHOLD = 30f;
    private const float GOOD_TIMING_THRESHOLD = 60f;

    // Phase appropriateness mapping
    private static readonly Dictionary<string, string[]> AppropriatePhases = new Dictionary<string, string[]>
    {
        { "Phase1_SocialViolence", new[] { "Ask", "CrisisDeEscalation" } },
        { "Phase1_Resolution", new[] { "Ask", "CrisisDeEscalation", "BystanderSupport" } },
        { "Phase2_Interview", new[] { "Tell", "QualifiedCooperation" } },
        { "Phase2_Approach", new[] { "Tell", "Escalated", "Intervention" } },
        { "Phase2_Resolution", new[] { "Escalated", "Intervention" } }
    };

    /// <summary>
    /// Computes the de-escalation score from event log data.
    /// </summary>
    public DeEscalationResult ComputeScore(IReadOnlyList<PlayerEvent> events)
    {
        var result = new DeEscalationResult();

        // Get verbal command events
        var verbalEvents = events.Where(e => e.EventType == PlayerEventType.VerbalCommand).ToList();

        if (verbalEvents.Count == 0)
        {
            result.Feedback.Add("No verbal de-escalation attempts were made.");
            result.TotalScore = 0;
            return result;
        }

        // Compute each factor
        result.AppropriatenessScore = ComputeAppropriatenessScore(verbalEvents, events);
        result.TimingScore = ComputeTimingScore(verbalEvents);
        result.ConsistencyScore = ComputeConsistencyScore(verbalEvents);
        result.EffectivenessScore = ComputeEffectivenessScore(verbalEvents, events);

        // Calculate weighted total
        result.TotalScore = Mathf.RoundToInt(
            result.AppropriatenessScore * APPROPRIATENESS_WEIGHT +
            result.TimingScore * TIMING_WEIGHT +
            result.ConsistencyScore * CONSISTENCY_WEIGHT +
            result.EffectivenessScore * EFFECTIVENESS_WEIGHT
        );

        GenerateFeedback(result, verbalEvents);

        return result;
    }

    #region Score Computation

    private int ComputeAppropriatenessScore(List<PlayerEvent> verbalEvents, IReadOnlyList<PlayerEvent> allEvents)
    {
        if (verbalEvents.Count == 0) return 0;

        int appropriateCount = 0;
        int totalCommands = verbalEvents.Count;

        foreach (var cmd in verbalEvents)
        {
            string scenarioState = GetScenarioStateAtTime(cmd.Timestamp, allEvents);
            string verbalPhase = cmd.Metadata.TryGetValue("Phase", out string p) ? p : "";

            if (IsAppropriateForState(verbalPhase, scenarioState))
            {
                appropriateCount++;
            }
        }

        return Mathf.RoundToInt((float)appropriateCount / totalCommands * 100f);
    }

    private bool IsAppropriateForState(string verbalPhase, string scenarioState)
    {
        if (string.IsNullOrEmpty(scenarioState) || string.IsNullOrEmpty(verbalPhase))
            return true; // Give benefit of doubt

        if (AppropriatePhases.TryGetValue(scenarioState, out string[] appropriatePhases))
        {
            return appropriatePhases.Contains(verbalPhase);
        }

        return true; // Unknown state - accept
    }

    private string GetScenarioStateAtTime(float timestamp, IReadOnlyList<PlayerEvent> allEvents)
    {
        string currentState = "None";

        foreach (var e in allEvents)
        {
            if (e.Timestamp > timestamp) break;

            if (e.EventType == PlayerEventType.ScenarioStateChange)
            {
                if (e.Metadata.TryGetValue("NewState", out string newState))
                {
                    currentState = newState;
                }
            }
        }

        return currentState;
    }

    private int ComputeTimingScore(List<PlayerEvent> verbalEvents)
    {
        if (verbalEvents.Count == 0) return 0;

        // Find first verbal attempt
        float firstAttemptTime = verbalEvents.Min(e => e.Timestamp);

        // Score based on how early they intervened
        if (firstAttemptTime <= EARLY_INTERVENTION_THRESHOLD)
        {
            return 100; // Excellent - early intervention
        }
        else if (firstAttemptTime <= GOOD_TIMING_THRESHOLD)
        {
            // Linear interpolation between early and good
            float t = (firstAttemptTime - EARLY_INTERVENTION_THRESHOLD) /
                     (GOOD_TIMING_THRESHOLD - EARLY_INTERVENTION_THRESHOLD);
            return Mathf.RoundToInt(Mathf.Lerp(100, 70, t));
        }
        else if (firstAttemptTime <= 120f)
        {
            // Late but present
            float t = (firstAttemptTime - GOOD_TIMING_THRESHOLD) /
                     (120f - GOOD_TIMING_THRESHOLD);
            return Mathf.RoundToInt(Mathf.Lerp(70, 40, t));
        }

        return 30; // Very late
    }

    private int ComputeConsistencyScore(List<PlayerEvent> verbalEvents)
    {
        if (verbalEvents.Count <= 1) return 50; // Single attempt - neutral

        // Analyze the progression of verbal phases
        var phases = verbalEvents
            .Select(e => e.Metadata.TryGetValue("Phase", out string p) ? p : "Unknown")
            .ToList();

        // Count escalation vs de-escalation transitions
        int properEscalation = 0;
        int improperDeEscalation = 0;
        int mixedSignals = 0;

        var phaseOrder = new Dictionary<string, int>
        {
            { "Ask", 1 },
            { "CrisisDeEscalation", 1 },
            { "QualifiedCooperation", 2 },
            { "Tell", 3 },
            { "Intervention", 3 },
            { "Escalated", 4 }
        };

        for (int i = 1; i < phases.Count; i++)
        {
            int prevLevel = phaseOrder.TryGetValue(phases[i - 1], out int p) ? p : 2;
            int currLevel = phaseOrder.TryGetValue(phases[i], out int c) ? c : 2;

            if (currLevel > prevLevel)
            {
                properEscalation++; // Good - escalating when needed
            }
            else if (currLevel < prevLevel - 1)
            {
                improperDeEscalation++; // Bad - dropping too many levels
            }

            // Check for rapid back-and-forth
            if (i >= 2)
            {
                int prevPrevLevel = phaseOrder.TryGetValue(phases[i - 2], out int pp) ? pp : 2;
                if (Mathf.Abs(currLevel - prevPrevLevel) >= 2 && Mathf.Abs(prevLevel - currLevel) >= 2)
                {
                    mixedSignals++;
                }
            }
        }

        // Calculate consistency score
        int score = 70; // Base score
        score += properEscalation * 10;
        score -= improperDeEscalation * 15;
        score -= mixedSignals * 20;

        return Mathf.Clamp(score, 0, 100);
    }

    private int ComputeEffectivenessScore(List<PlayerEvent> verbalEvents, IReadOnlyList<PlayerEvent> allEvents)
    {
        // Check if NPC actually de-escalated after player's verbal attempts
        var npcStateChanges = allEvents
            .Where(e => e.EventType == PlayerEventType.NPCStateChange)
            .ToList();

        bool npcDeEscalated = npcStateChanges.Any(e =>
            e.Metadata.TryGetValue("NewState", out string state) &&
            (state == "DeEscalated" || state == "Retreated" || state == "Calm"));

        bool npcEscalated = npcStateChanges.Any(e =>
            e.Metadata.TryGetValue("NewState", out string state) &&
            (state == "Aggressive" || state == "Attacking"));

        // Check if verbal attempts preceded de-escalation
        if (npcDeEscalated)
        {
            // Find de-escalation event
            var deEscEvent = npcStateChanges.FirstOrDefault(e =>
                e.Metadata.TryGetValue("NewState", out string state) &&
                (state == "DeEscalated" || state == "Retreated" || state == "Calm"));

            // Check if verbal attempts came before
            bool verbalBeforeDeEsc = verbalEvents.Any(v => v.Timestamp < deEscEvent.Timestamp);

            if (verbalBeforeDeEsc)
            {
                return 100; // Verbal de-escalation worked!
            }
            else
            {
                return 60; // NPC de-escalated but not due to player
            }
        }
        else if (npcEscalated)
        {
            // De-escalation didn't work
            return 30;
        }

        return 50; // Neutral outcome
    }

    #endregion

    #region Feedback Generation

    private void GenerateFeedback(DeEscalationResult result, List<PlayerEvent> verbalEvents)
    {
        // Timing feedback
        if (result.TimingScore >= 90)
        {
            result.Feedback.Add("Excellent early intervention with verbal de-escalation.");
        }
        else if (result.TimingScore >= 70)
        {
            result.Feedback.Add("Good timing on verbal intervention.");
        }
        else if (result.TimingScore >= 50)
        {
            result.Feedback.Add("Consider intervening verbally earlier in future encounters.");
        }
        else
        {
            result.Feedback.Add("Much earlier verbal intervention could have changed the outcome.");
        }

        // Appropriateness feedback
        if (result.AppropriatenessScore >= 80)
        {
            result.Feedback.Add("Verbal commands were well-matched to the situation.");
        }
        else if (result.AppropriatenessScore >= 50)
        {
            result.Feedback.Add("Some verbal commands could have been better suited to the situation.");
        }
        else
        {
            result.Feedback.Add("Review the escalation ladder - match your verbal intensity to the threat level.");
        }

        // Consistency feedback
        if (result.ConsistencyScore >= 80)
        {
            result.Feedback.Add("Maintained consistent verbal escalation pattern.");
        }
        else if (result.ConsistencyScore < 50)
        {
            result.Feedback.Add("Verbal responses were inconsistent - avoid mixed signals.");
        }

        // Effectiveness feedback
        if (result.EffectivenessScore >= 80)
        {
            result.Feedback.Add("Your verbal de-escalation was effective!");
        }
        else if (result.EffectivenessScore < 40)
        {
            result.Feedback.Add("Verbal de-escalation was not effective in this scenario. Consider other strategies.");
        }
    }

    #endregion
}
