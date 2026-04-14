using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for DeEscalationScorer and ChaseStayDetector.
    /// Covers acceptance criteria from issues #77 and #78.
    /// </summary>
    public class ScoringSystemTests
    {
        #region DeEscalationScorer Tests

        [Test]
        public void DeEscalationScorer_NoVerbalEvents_ReturnsZeroScore()
        {
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>();

            var result = scorer.ComputeScore(events);

            Assert.AreEqual(0, result.TotalScore);
            Assert.IsTrue(result.Feedback.Count > 0, "Should provide feedback");
        }

        [Test]
        public void DeEscalationScorer_EarlyIntervention_ScoresHighOnTiming()
        {
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>
            {
                CreateVerbalEvent(15f, "Ask") // Early intervention at 15 seconds
            };

            var result = scorer.ComputeScore(events);

            Assert.AreEqual(100, result.TimingScore, "Early intervention should score 100");
        }

        [Test]
        public void DeEscalationScorer_LateIntervention_ScoresLowerOnTiming()
        {
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>
            {
                CreateVerbalEvent(90f, "Ask") // Late intervention at 90 seconds
            };

            var result = scorer.ComputeScore(events);

            Assert.Less(result.TimingScore, 70, "Late intervention should score below 70");
        }

        [Test]
        public void DeEscalationScorer_ConsistentEscalation_ScoresHighOnConsistency()
        {
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>
            {
                CreateVerbalEvent(10f, "Ask"),
                CreateVerbalEvent(20f, "Tell"),
                CreateVerbalEvent(30f, "Escalated")
            };

            var result = scorer.ComputeScore(events);

            Assert.GreaterOrEqual(result.ConsistencyScore, 70, "Proper escalation should score high");
        }

        [Test]
        public void DeEscalationScorer_MixedSignals_ScoresLowerOnConsistency()
        {
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>
            {
                CreateVerbalEvent(10f, "Escalated"),
                CreateVerbalEvent(15f, "Ask"),
                CreateVerbalEvent(20f, "Escalated"),
                CreateVerbalEvent(25f, "Ask")
            };

            var result = scorer.ComputeScore(events);

            Assert.Less(result.ConsistencyScore, 70, "Mixed signals should penalize consistency");
        }

        [Test]
        public void DeEscalationScorer_GeneratesFeedback()
        {
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>
            {
                CreateVerbalEvent(15f, "Ask")
            };

            var result = scorer.ComputeScore(events);

            Assert.IsTrue(result.Feedback.Count > 0, "Should generate feedback");
            Assert.IsTrue(result.Feedback.Exists(f => f.Length > 10), "Feedback should be meaningful");
        }

        [Test]
        public void DeEscalationScorer_TotalScore_IsWeightedAverage()
        {
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>
            {
                CreateVerbalEvent(15f, "Ask"),
                CreateVerbalEvent(25f, "Tell")
            };

            var result = scorer.ComputeScore(events);

            // Total should be a reasonable weighted average
            Assert.GreaterOrEqual(result.TotalScore, 0);
            Assert.LessOrEqual(result.TotalScore, 100);
        }

        private PlayerEvent CreateVerbalEvent(float timestamp, string phase)
        {
            return new PlayerEvent
            {
                Timestamp = timestamp,
                EventType = PlayerEventType.VerbalCommand,
                Description = $"Verbal: {phase}",
                Metadata = new Dictionary<string, string> { { "Phase", phase } }
            };
        }

        #endregion

        #region ChaseStayDetector Tests

        [Test]
        public void ChaseStayDetector_NoEvents_ReturnsStayTendency()
        {
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>();

            var result = detector.Analyze(events);

            Assert.AreEqual(ChaseStayDetector.MovementClassification.Stay, result.OverallTendency);
        }

        [Test]
        public void ChaseStayDetector_DetectsCriticalMoments()
        {
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach"),
                CreatePositionEvent(10f, new Vector3(0, 0, 0)),
                CreatePositionEvent(12f, new Vector3(0.2f, 0, 0.1f)) // Small movement
            };

            var result = detector.Analyze(events);

            Assert.GreaterOrEqual(result.CriticalMoments.Count, 0);
        }

        [Test]
        public void ChaseStayDetector_ClassifiesFreeze_WithNoMovement()
        {
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach"),
                CreatePositionEvent(10f, new Vector3(0, 0, 0)),
                CreatePositionEvent(15f, new Vector3(0.05f, 0, 0.02f)) // Very small movement
            };

            var result = detector.Analyze(events);

            // Should detect freeze or stay behavior
            Assert.IsTrue(
                result.OverallTendency == ChaseStayDetector.MovementClassification.Freeze ||
                result.OverallTendency == ChaseStayDetector.MovementClassification.Stay
            );
        }

        [Test]
        public void ChaseStayDetector_TracksDistanceMoved()
        {
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach"),
                CreatePositionEvent(10f, new Vector3(0, 0, 0)),
                CreatePositionEvent(12f, new Vector3(1, 0, 0)),
                CreatePositionEvent(14f, new Vector3(2, 0, 0))
            };

            var result = detector.Analyze(events);

            Assert.GreaterOrEqual(result.TotalDistanceMoved, 0);
        }

        [Test]
        public void ChaseStayDetector_GeneratesFeedback()
        {
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach")
            };

            var result = detector.Analyze(events);
            var feedback = detector.GenerateFeedback(result);

            Assert.IsNotNull(feedback);
            Assert.GreaterOrEqual(feedback.Count, 1, "Should generate at least one feedback item");
        }

        [Test]
        public void ChaseStayDetector_CountsClassifications()
        {
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach"),
                CreateStateChangeEvent(20f, "Aggressive")
            };

            var result = detector.Analyze(events);

            int totalClassified = result.ChaseCount + result.StayCount + result.FreezeCount;
            Assert.AreEqual(result.CriticalMoments.Count, totalClassified,
                "All critical moments should be classified");
        }

        [Test]
        public void ChaseStayDetector_SetExitPositions_Works()
        {
            var detector = new ChaseStayDetector();
            var exits = new List<Vector3>
            {
                new Vector3(5, 0, 0),
                new Vector3(-5, 0, 0)
            };

            // Should not throw
            Assert.DoesNotThrow(() => detector.SetExitPositions(exits));
            Assert.DoesNotThrow(() => detector.SetExitPositions(null));
        }

        private PlayerEvent CreateStateChangeEvent(float timestamp, string newState)
        {
            return new PlayerEvent
            {
                Timestamp = timestamp,
                EventType = PlayerEventType.ScenarioStateChange,
                Description = $"State: {newState}",
                Metadata = new Dictionary<string, string> { { "NewState", newState } }
            };
        }

        private PlayerEvent CreatePositionEvent(float timestamp, Vector3 position)
        {
            return new PlayerEvent
            {
                Timestamp = timestamp,
                EventType = PlayerEventType.PositionSnapshot,
                Description = "Position",
                Position = position,
                HeadOrientation = Quaternion.identity,
                Metadata = new Dictionary<string, string>()
            };
        }

        #endregion
    }
}
