using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Analyzes player movement at critical moments to classify intent.
/// Determines whether player attempted to flee, stood ground, or froze.
///
/// Per issue #78:
/// "Implement the Chase/Stay Detector that determines whether the player attempted
/// to flee (moved toward exits), stood their ground (maintained position), or froze
/// (no movement during a threat). Uses the Event Logger position data and movement
/// thresholds."
/// </summary>
public class ChaseStayDetector
{
    [System.Serializable]
    public class ChaseStayResult
    {
        public MovementClassification OverallTendency;
        public List<CriticalMomentAnalysis> CriticalMoments = new List<CriticalMomentAnalysis>();
        public float TotalDistanceMoved;
        public int ChaseCount;
        public int StayCount;
        public int FreezeCount;
    }

    [System.Serializable]
    public class CriticalMomentAnalysis
    {
        public string MomentType;
        public float Timestamp;
        public MovementClassification Classification;
        public float DistanceMoved;
        public Vector3 MovementDirection;
        public bool MovedTowardExit;
        public string Details;
    }

    public enum MovementClassification
    {
        Chase,      // Moved away from threat / toward exits
        Stay,       // Maintained position
        Freeze,     // No movement at all during threat
        Advance     // Moved toward threat (rare)
    }

    // Movement thresholds
    private const float FREEZE_THRESHOLD = 0.1f;     // < 10cm = freeze
    private const float STAY_THRESHOLD = 0.5f;       // < 50cm = stay
    private const float CHASE_THRESHOLD = 1.0f;      // > 1m toward exit = chase
    private const float HEAD_ROTATION_FREEZE = 5f;   // < 5 degrees rotation = freeze

    // Critical moment detection
    private static readonly string[] CRITICAL_STATE_CHANGES = new[]
    {
        "Phase2_Approach",
        "Phase2_Resolution",
        "Attacking",
        "Aggressive"
    };

    // Exit positions (would be configured per scene)
    private List<Vector3> exitPositions = new List<Vector3>();

    public ChaseStayDetector()
    {
        // Default exit positions for bus stop scene
        // These would ideally be configured from scene data
        exitPositions.Add(new Vector3(10, 0, 0));   // Street exit
        exitPositions.Add(new Vector3(-10, 0, 0)); // Opposite direction
        exitPositions.Add(new Vector3(0, 0, 10));  // Behind bus stop
    }

    /// <summary>
    /// Sets exit positions for the current scene.
    /// </summary>
    public void SetExitPositions(List<Vector3> exits)
    {
        exitPositions = exits ?? new List<Vector3>();
    }

    /// <summary>
    /// Analyzes player movement at critical moments throughout the scenario.
    /// </summary>
    public ChaseStayResult Analyze(IReadOnlyList<PlayerEvent> events)
    {
        var result = new ChaseStayResult();

        // Find critical moments from events
        var criticalMoments = FindCriticalMoments(events);

        // Analyze movement during each critical moment
        foreach (var moment in criticalMoments)
        {
            var analysis = AnalyzeMomentMovement(moment, events);
            if (analysis != null)
            {
                result.CriticalMoments.Add(analysis);

                // Count classifications
                switch (analysis.Classification)
                {
                    case MovementClassification.Chase:
                        result.ChaseCount++;
                        break;
                    case MovementClassification.Stay:
                        result.StayCount++;
                        break;
                    case MovementClassification.Freeze:
                        result.FreezeCount++;
                        break;
                }

                result.TotalDistanceMoved += analysis.DistanceMoved;
            }
        }

        // Determine overall tendency
        result.OverallTendency = DetermineOverallTendency(result);

        return result;
    }

    #region Critical Moment Detection

    private List<CriticalMomentInfo> FindCriticalMoments(IReadOnlyList<PlayerEvent> events)
    {
        var moments = new List<CriticalMomentInfo>();

        // Find scenario state changes that indicate critical moments
        foreach (var e in events)
        {
            if (e.EventType == PlayerEventType.ScenarioStateChange)
            {
                if (e.Metadata.TryGetValue("NewState", out string newState))
                {
                    if (CRITICAL_STATE_CHANGES.Contains(newState))
                    {
                        moments.Add(new CriticalMomentInfo
                        {
                            MomentType = $"StateChange_{newState}",
                            StartTime = e.Timestamp,
                            EndTime = e.Timestamp + 5f // Analyze 5 second window
                        });
                    }
                }
            }

            // NPC aggressive behavior
            if (e.EventType == PlayerEventType.NPCStateChange)
            {
                if (e.Metadata.TryGetValue("NewState", out string npcState))
                {
                    if (npcState == "Aggressive" || npcState == "Attacking" || npcState == "Approaching")
                    {
                        moments.Add(new CriticalMomentInfo
                        {
                            MomentType = $"NPCThreat_{npcState}",
                            StartTime = e.Timestamp,
                            EndTime = e.Timestamp + 3f
                        });
                    }
                }
            }

            // Physical confrontation
            if (e.EventType == PlayerEventType.StrikeDetected)
            {
                moments.Add(new CriticalMomentInfo
                {
                    MomentType = "PhysicalConfrontation",
                    StartTime = e.Timestamp - 1f, // Include lead-up
                    EndTime = e.Timestamp + 2f
                });
            }
        }

        return moments;
    }

    private struct CriticalMomentInfo
    {
        public string MomentType;
        public float StartTime;
        public float EndTime;
    }

    #endregion

    #region Movement Analysis

    private CriticalMomentAnalysis AnalyzeMomentMovement(CriticalMomentInfo moment, IReadOnlyList<PlayerEvent> events)
    {
        // Get position events during this time window
        var positionData = GetPositionsDuringWindow(events, moment.StartTime, moment.EndTime);

        if (positionData.Count < 2)
        {
            // Not enough data - try to infer from other events
            return AnalyzeFromOtherEvents(moment, events);
        }

        // Calculate movement
        Vector3 startPos = positionData.First().Position;
        Vector3 endPos = positionData.Last().Position;
        float distance = Vector3.Distance(
            new Vector3(startPos.x, 0, startPos.z),
            new Vector3(endPos.x, 0, endPos.z)
        );

        Vector3 movementDir = (endPos - startPos).normalized;
        movementDir.y = 0;

        // Check head rotation for freeze detection
        float headRotationChange = CalculateHeadRotationChange(positionData);

        // Classify
        MovementClassification classification;
        string details;
        bool movedTowardExit = false;

        if (distance < FREEZE_THRESHOLD && headRotationChange < HEAD_ROTATION_FREEZE)
        {
            classification = MovementClassification.Freeze;
            details = "No significant movement during threat.";
        }
        else if (distance < STAY_THRESHOLD)
        {
            classification = MovementClassification.Stay;
            details = "Maintained position during threat.";
        }
        else
        {
            // Check if movement was toward an exit
            movedTowardExit = IsMovementTowardExit(startPos, movementDir);

            if (movedTowardExit)
            {
                classification = MovementClassification.Chase;
                details = "Moved toward exit/away from threat.";
            }
            else
            {
                // Moved but not toward exit - could be advancing or repositioning
                classification = MovementClassification.Stay;
                details = "Repositioned during threat.";
            }
        }

        return new CriticalMomentAnalysis
        {
            MomentType = moment.MomentType,
            Timestamp = moment.StartTime,
            Classification = classification,
            DistanceMoved = distance,
            MovementDirection = movementDir,
            MovedTowardExit = movedTowardExit,
            Details = details
        };
    }

    private List<PlayerEvent> GetPositionsDuringWindow(IReadOnlyList<PlayerEvent> events, float startTime, float endTime)
    {
        return events
            .Where(e => e.Timestamp >= startTime && e.Timestamp <= endTime)
            .Where(e => e.Position != Vector3.zero)
            .ToList();
    }

    private float CalculateHeadRotationChange(List<PlayerEvent> positionData)
    {
        if (positionData.Count < 2) return 0f;

        float totalRotation = 0f;

        for (int i = 1; i < positionData.Count; i++)
        {
            Quaternion prev = positionData[i - 1].HeadOrientation;
            Quaternion curr = positionData[i].HeadOrientation;

            totalRotation += Quaternion.Angle(prev, curr);
        }

        return totalRotation;
    }

    private bool IsMovementTowardExit(Vector3 startPos, Vector3 movementDir)
    {
        if (exitPositions.Count == 0) return false;

        foreach (var exitPos in exitPositions)
        {
            Vector3 toExit = (exitPos - startPos).normalized;
            toExit.y = 0;

            float dot = Vector3.Dot(movementDir, toExit);
            if (dot > 0.5f) // Moving generally toward exit
            {
                return true;
            }
        }

        return false;
    }

    private CriticalMomentAnalysis AnalyzeFromOtherEvents(CriticalMomentInfo moment, IReadOnlyList<PlayerEvent> events)
    {
        // Fallback analysis when position data is sparse
        // Look for dodges, verbal commands, etc.

        var eventsInWindow = events
            .Where(e => e.Timestamp >= moment.StartTime && e.Timestamp <= moment.EndTime)
            .ToList();

        bool hadDodge = eventsInWindow.Any(e => e.EventType == PlayerEventType.DodgeDetected);
        bool hadVerbal = eventsInWindow.Any(e => e.EventType == PlayerEventType.VerbalCommand);

        MovementClassification classification;
        string details;

        if (hadDodge)
        {
            classification = MovementClassification.Stay;
            details = "Dodged during threat (active defense).";
        }
        else if (hadVerbal)
        {
            classification = MovementClassification.Stay;
            details = "Used verbal commands during threat.";
        }
        else
        {
            classification = MovementClassification.Freeze;
            details = "No detected response during threat.";
        }

        return new CriticalMomentAnalysis
        {
            MomentType = moment.MomentType,
            Timestamp = moment.StartTime,
            Classification = classification,
            DistanceMoved = 0f,
            MovementDirection = Vector3.zero,
            MovedTowardExit = false,
            Details = details
        };
    }

    #endregion

    #region Overall Tendency

    private MovementClassification DetermineOverallTendency(ChaseStayResult result)
    {
        if (result.CriticalMoments.Count == 0)
        {
            return MovementClassification.Stay; // Default
        }

        // Majority wins
        int max = Mathf.Max(result.ChaseCount, result.StayCount, result.FreezeCount);

        if (max == result.FreezeCount && result.FreezeCount > 0)
        {
            return MovementClassification.Freeze;
        }
        else if (max == result.ChaseCount && result.ChaseCount > 0)
        {
            return MovementClassification.Chase;
        }

        return MovementClassification.Stay;
    }

    #endregion

    #region Feedback

    /// <summary>
    /// Generates feedback text based on the analysis.
    /// </summary>
    public List<string> GenerateFeedback(ChaseStayResult result)
    {
        var feedback = new List<string>();

        switch (result.OverallTendency)
        {
            case MovementClassification.Chase:
                feedback.Add("Your primary response was to move away from the threat.");
                feedback.Add("Creating distance can be a valid safety strategy, but be mindful of leaving others behind.");
                break;

            case MovementClassification.Stay:
                feedback.Add("You maintained your position during critical moments.");
                feedback.Add("Standing your ground shows confidence and can deter aggressors.");
                break;

            case MovementClassification.Freeze:
                feedback.Add("You showed limited movement during threat moments.");
                feedback.Add("Freezing is a natural response. Practice can help you respond more actively.");
                break;
        }

        // Specific moment feedback
        foreach (var moment in result.CriticalMoments)
        {
            if (moment.Classification == MovementClassification.Freeze &&
                moment.MomentType.Contains("Attack"))
            {
                feedback.Add($"At {moment.Timestamp:F1}s: Movement response during physical threat was limited.");
            }
        }

        return feedback;
    }

    #endregion
}
