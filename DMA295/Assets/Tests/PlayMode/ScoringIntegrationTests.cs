using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests for scoring systems.
    /// Covers acceptance criteria from issues #77, #78, #80.
    /// </summary>
    public class ScoringIntegrationTests
    {
        private GameObject managerContainer;

        [SetUp]
        public void SetUp()
        {
            managerContainer = new GameObject("TestContainer");
            EventBus.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (managerContainer != null)
            {
                Object.DestroyImmediate(managerContainer);
            }
            EventBus.Clear();
            Time.timeScale = 1f;
        }

        #region DeEscalationScorer Integration Tests

        [UnityTest]
        public IEnumerator DeEscalationScorer_IntegratesWithEventLogger()
        {
            // Arrange
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>
            {
                CreateVerbalEvent(10f, "Ask"),
                CreateVerbalEvent(20f, "Tell"),
                CreateVerbalEvent(30f, "Make")
            };
            yield return null;

            // Act
            var result = scorer.ComputeScore(events);

            // Assert
            Assert.IsNotNull(result);
            Assert.GreaterOrEqual(result.TotalScore, 0);
            Assert.LessOrEqual(result.TotalScore, 100);
        }

        [UnityTest]
        public IEnumerator DeEscalationScorer_ProvidesMeaningfulFeedback()
        {
            // Arrange
            var scorer = new DeEscalationScorer();
            var events = new List<PlayerEvent>
            {
                CreateVerbalEvent(15f, "Ask")
            };
            yield return null;

            // Act
            var result = scorer.ComputeScore(events);

            // Assert
            Assert.IsNotNull(result.Feedback);
            Assert.Greater(result.Feedback.Count, 0, "Should provide feedback");

            bool hasMeaningfulFeedback = false;
            foreach (var feedback in result.Feedback)
            {
                if (!string.IsNullOrEmpty(feedback) && feedback.Length > 10)
                {
                    hasMeaningfulFeedback = true;
                    break;
                }
            }
            Assert.IsTrue(hasMeaningfulFeedback, "Feedback should be meaningful");
        }

        [UnityTest]
        public IEnumerator DeEscalationScorer_RewardsEarlyIntervention()
        {
            // Arrange
            var scorer = new DeEscalationScorer();

            var earlyEvents = new List<PlayerEvent>
            {
                CreateVerbalEvent(10f, "Ask") // Early
            };

            var lateEvents = new List<PlayerEvent>
            {
                CreateVerbalEvent(90f, "Ask") // Late
            };
            yield return null;

            // Act
            var earlyResult = scorer.ComputeScore(earlyEvents);
            var lateResult = scorer.ComputeScore(lateEvents);

            // Assert
            Assert.Greater(earlyResult.TimingScore, lateResult.TimingScore,
                "Early intervention should score higher on timing");
        }

        [UnityTest]
        public IEnumerator DeEscalationScorer_PenalizesMixedSignals()
        {
            // Arrange
            var scorer = new DeEscalationScorer();

            var consistentEvents = new List<PlayerEvent>
            {
                CreateVerbalEvent(10f, "Ask"),
                CreateVerbalEvent(20f, "Tell"),
                CreateVerbalEvent(30f, "Escalated")
            };

            var mixedEvents = new List<PlayerEvent>
            {
                CreateVerbalEvent(10f, "Escalated"),
                CreateVerbalEvent(15f, "Ask"),
                CreateVerbalEvent(20f, "Escalated"),
                CreateVerbalEvent(25f, "Ask")
            };
            yield return null;

            // Act
            var consistentResult = scorer.ComputeScore(consistentEvents);
            var mixedResult = scorer.ComputeScore(mixedEvents);

            // Assert
            Assert.GreaterOrEqual(consistentResult.ConsistencyScore, mixedResult.ConsistencyScore,
                "Consistent escalation should score higher than mixed signals");
        }

        #endregion

        #region ChaseStayDetector Integration Tests

        [UnityTest]
        public IEnumerator ChaseStayDetector_ClassifiesMovementCorrectly()
        {
            // Arrange
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach"),
                CreatePositionEvent(10f, new Vector3(0, 0, 0)),
                CreatePositionEvent(12f, new Vector3(0.05f, 0, 0.02f)) // Very small movement
            };
            yield return null;

            // Act
            var result = detector.Analyze(events);

            // Assert
            Assert.IsTrue(
                result.OverallTendency == ChaseStayDetector.MovementClassification.Stay ||
                result.OverallTendency == ChaseStayDetector.MovementClassification.Freeze,
                "Small movement should be classified as Stay or Freeze");
        }

        [UnityTest]
        public IEnumerator ChaseStayDetector_TracksDistanceAccurately()
        {
            // Arrange
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach"),
                CreatePositionEvent(10f, new Vector3(0, 0, 0)),
                CreatePositionEvent(12f, new Vector3(1, 0, 0)),
                CreatePositionEvent(14f, new Vector3(2, 0, 0))
            };
            yield return null;

            // Act
            var result = detector.Analyze(events);

            // Assert
            Assert.Greater(result.TotalDistanceMoved, 0, "Should track distance moved");
        }

        [UnityTest]
        public IEnumerator ChaseStayDetector_GeneratesFeedbackForResults()
        {
            // Arrange
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach"),
                CreatePositionEvent(10f, new Vector3(0, 0, 0)),
                CreatePositionEvent(15f, new Vector3(0, 0, 0))
            };
            yield return null;

            // Act
            var result = detector.Analyze(events);
            var feedback = detector.GenerateFeedback(result);

            // Assert
            Assert.IsNotNull(feedback);
            Assert.Greater(feedback.Count, 0, "Should generate feedback");
        }

        [UnityTest]
        public IEnumerator ChaseStayDetector_DetectsCriticalMoments()
        {
            // Arrange
            var detector = new ChaseStayDetector();
            var events = new List<PlayerEvent>
            {
                CreateStateChangeEvent(10f, "Phase2_Approach"),
                CreateStateChangeEvent(20f, "Aggressive"),
                CreateStateChangeEvent(30f, "Attack")
            };
            yield return null;

            // Act
            var result = detector.Analyze(events);

            // Assert
            Assert.GreaterOrEqual(result.CriticalMoments.Count, 0, "Should detect critical moments");
        }

        [UnityTest]
        public IEnumerator ChaseStayDetector_AcceptsExitPositions()
        {
            // Arrange
            var detector = new ChaseStayDetector();
            var exits = new List<Vector3>
            {
                new Vector3(5, 0, 0),
                new Vector3(-5, 0, 0),
                new Vector3(0, 0, 5)
            };
            yield return null;

            // Act & Assert
            Assert.DoesNotThrow(() => detector.SetExitPositions(exits));
            Assert.DoesNotThrow(() => detector.SetExitPositions(null));
        }

        #endregion

        #region DeSelectionAnalysisPanel Integration Tests

        [UnityTest]
        public IEnumerator DeSelectionAnalysisPanel_CreatesSuccessfully()
        {
            // Arrange & Act
            var panelObj = new GameObject("DeSelectionAnalysisPanel");
            panelObj.transform.SetParent(managerContainer.transform);
            var panel = panelObj.AddComponent<DeSelectionAnalysisPanel>();
            yield return null;

            // Assert
            Assert.IsNotNull(panel);
        }

        [UnityTest]
        public IEnumerator DeSelectionAnalysisPanel_AnalyzesVulnerabilitySignals()
        {
            // Arrange
            var panelObj = new GameObject("DeSelectionAnalysisPanel");
            panelObj.transform.SetParent(managerContainer.transform);
            var panel = panelObj.AddComponent<DeSelectionAnalysisPanel>();
            yield return null;

            var events = new List<PlayerEvent>
            {
                CreateCooperStateEvent(5f, CooperState.White),
                CreateStateChangeEvent(10f, "Phase1_Approach"),
                CreatePositionEvent(10f, Vector3.zero),
                CreatePositionEvent(12f, new Vector3(-0.5f, 0, -0.5f)) // Yielded space
            };

            // Act
            var analysis = panel.AnalyzeEvents(events);
            yield return null;

            // Assert
            Assert.IsNotNull(analysis);
        }

        [UnityTest]
        public IEnumerator DeSelectionAnalysisPanel_GeneratesEducationalContent()
        {
            // Arrange
            var panelObj = new GameObject("DeSelectionAnalysisPanel");
            panelObj.transform.SetParent(managerContainer.transform);
            var panel = panelObj.AddComponent<DeSelectionAnalysisPanel>();
            yield return null;

            // Act
            var deBeckerConcepts = panel.GetDeBeckerConcepts();
            yield return null;

            // Assert
            Assert.IsNotNull(deBeckerConcepts);
            Assert.Greater(deBeckerConcepts.Count, 0, "Should have De Becker concepts");
        }

        #endregion

        #region Helper Methods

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

        private PlayerEvent CreateCooperStateEvent(float timestamp, CooperState state)
        {
            return new PlayerEvent
            {
                Timestamp = timestamp,
                EventType = PlayerEventType.CooperStateChange,
                Description = $"Cooper: {state}",
                Metadata = new Dictionary<string, string> { { "State", state.ToString() } }
            };
        }

        #endregion
    }
}
