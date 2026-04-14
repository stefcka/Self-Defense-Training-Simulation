using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// Play Mode tests for ScenarioStateMachine.
    /// Tests state transitions and scenario flow.
    /// </summary>
    public class ScenarioStateMachineTests
    {
        private GameObject testObject;
        private ScenarioStateMachine stateMachine;

        [SetUp]
        public void SetUp()
        {
            // Create fresh test object
            testObject = new GameObject("TestStateMachine");
            stateMachine = testObject.AddComponent<ScenarioStateMachine>();
        }

        [TearDown]
        public void TearDown()
        {
            if (testObject != null)
            {
                Object.Destroy(testObject);
            }
            EventBus.Clear();
        }

        [UnityTest]
        public IEnumerator StartScenario_SetsStateToArrival()
        {
            // Act
            stateMachine.StartScenario();
            yield return null;

            // Assert
            Assert.AreEqual(ScenarioState.Arrival, stateMachine.CurrentState);
        }

        [UnityTest]
        public IEnumerator StateChange_PublishesEvent()
        {
            // Arrange
            ScenarioState receivedState = ScenarioState.None;
            EventBus.Subscribe<ScenarioStateChangedEvent>(e => receivedState = e.NewState);

            // Act
            stateMachine.StartScenario();
            yield return null;

            // Assert
            Assert.AreEqual(ScenarioState.Arrival, receivedState);
        }

        [UnityTest]
        public IEnumerator StateElapsedTime_IncreasesOverTime()
        {
            // Arrange
            stateMachine.StartScenario();
            yield return null;

            float initialTime = stateMachine.StateElapsedTime;

            // Act
            yield return new WaitForSeconds(0.5f);

            // Assert
            Assert.Greater(stateMachine.StateElapsedTime, initialTime);
        }

        [UnityTest]
        public IEnumerator TransitionTo_ChangesState()
        {
            // Arrange
            stateMachine.StartScenario();
            yield return null;

            // Act
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;

            // Assert
            Assert.AreEqual(ScenarioState.Scanning, stateMachine.CurrentState);
        }

        [UnityTest]
        public IEnumerator TransitionTo_ResetsStateTimer()
        {
            // Arrange
            stateMachine.StartScenario();
            yield return new WaitForSeconds(0.5f);

            float timeBeforeTransition = stateMachine.StateElapsedTime;
            Assert.Greater(timeBeforeTransition, 0f);

            // Act
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;

            // Assert
            Assert.Less(stateMachine.StateElapsedTime, timeBeforeTransition);
        }

        [UnityTest]
        public IEnumerator MultipleStateChanges_TrackCorrectly()
        {
            // Arrange
            var stateHistory = new System.Collections.Generic.List<ScenarioState>();
            EventBus.Subscribe<ScenarioStateChangedEvent>(e => stateHistory.Add(e.NewState));

            // Act
            stateMachine.StartScenario();
            yield return null;

            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;

            stateMachine.TransitionTo(ScenarioState.Pedestrian);
            yield return null;

            // Assert
            Assert.AreEqual(3, stateHistory.Count);
            Assert.AreEqual(ScenarioState.Arrival, stateHistory[0]);
            Assert.AreEqual(ScenarioState.Scanning, stateHistory[1]);
            Assert.AreEqual(ScenarioState.Pedestrian, stateHistory[2]);
        }

        [UnityTest]
        public IEnumerator IsInPhase1_ReturnsCorrectValue()
        {
            // Arrange
            stateMachine.StartScenario();
            yield return null;

            // Phase 1 includes Phase1_SocialViolence and Phase1_Resolution
            stateMachine.TransitionTo(ScenarioState.Phase1_SocialViolence);
            yield return null;

            // Assert
            Assert.IsTrue(stateMachine.IsInPhase1);
            Assert.IsFalse(stateMachine.IsInPhase2);
        }

        [UnityTest]
        public IEnumerator IsInPhase2_ReturnsCorrectValue()
        {
            // Arrange
            stateMachine.StartScenario();
            yield return null;

            // Phase 2 includes Phase2_CriminalEntry
            stateMachine.TransitionTo(ScenarioState.Phase2_CriminalEntry);
            yield return null;

            // Assert
            Assert.IsFalse(stateMachine.IsInPhase1);
            Assert.IsTrue(stateMachine.IsInPhase2);
        }
    }
}
