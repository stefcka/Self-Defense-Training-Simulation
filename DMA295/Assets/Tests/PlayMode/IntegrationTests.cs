using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// Integration tests that verify multiple systems work together correctly.
    /// </summary>
    public class IntegrationTests
    {
        private GameObject managerContainer;

        [SetUp]
        public void SetUp()
        {
            // Clear existing singletons
            var existingGM = Object.FindAnyObjectByType<GameManager>();
            if (existingGM != null) Object.DestroyImmediate(existingGM.gameObject);

            var existingNPC = Object.FindAnyObjectByType<NPCManager>();
            if (existingNPC != null) Object.DestroyImmediate(existingNPC.gameObject);

            var existingSM = Object.FindAnyObjectByType<ScenarioStateMachine>();
            if (existingSM != null) Object.DestroyImmediate(existingSM.gameObject);

            // Create container for all managers
            managerContainer = new GameObject("ManagerContainer");

            // Add required managers
            managerContainer.AddComponent<GameManager>();
            managerContainer.AddComponent<NPCManager>();
            managerContainer.AddComponent<ScenarioStateMachine>();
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

        [UnityTest]
        public IEnumerator AllSingletons_AreInitialized()
        {
            yield return null;

            Assert.IsNotNull(GameManager.Instance, "GameManager should be initialized");
            Assert.IsNotNull(NPCManager.Instance, "NPCManager should be initialized");
            Assert.IsNotNull(ScenarioStateMachine.Instance, "ScenarioStateMachine should be initialized");
        }

        [UnityTest]
        public IEnumerator ScenarioStart_PublishesStateChangeEvent()
        {
            // Arrange
            var stateMachine = ScenarioStateMachine.Instance;

            ScenarioState receivedState = ScenarioState.None;
            EventBus.Subscribe<ScenarioStateChangedEvent>(e => receivedState = e.NewState);

            // Act
            stateMachine.StartScenario();
            yield return null;

            // Assert
            Assert.AreEqual(ScenarioState.Arrival, receivedState);
            Assert.AreEqual(ScenarioState.Arrival, stateMachine.CurrentState);
        }

        [UnityTest]
        public IEnumerator PauseGame_AffectsTimeScale()
        {
            // Arrange
            var gameManager = GameManager.Instance;
            Time.timeScale = 1f;

            // Act
            gameManager.PauseGame();
            yield return null;

            // Assert
            Assert.IsTrue(gameManager.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator CooperStateChange_PublishesEventWithCorrectData()
        {
            // Arrange
            CooperState receivedOld = CooperState.White;
            CooperState receivedNew = CooperState.White;

            EventBus.Subscribe<CooperStateChangedEvent>(e =>
            {
                receivedOld = e.PreviousState;
                receivedNew = e.NewState;
            });

            // Act - Simulate a state change event
            EventBus.Publish(new CooperStateChangedEvent
            {
                PreviousState = CooperState.Yellow,
                NewState = CooperState.Orange
            });
            yield return null;

            // Assert
            Assert.AreEqual(CooperState.Yellow, receivedOld);
            Assert.AreEqual(CooperState.Orange, receivedNew);
        }

        [UnityTest]
        public IEnumerator VerbalCommand_PublishesEventWithPhaseAndPhrase()
        {
            // Arrange
            VerbalPhase receivedPhase = VerbalPhase.None;
            string receivedPhrase = null;

            EventBus.Subscribe<VerbalCommandIssuedEvent>(e =>
            {
                receivedPhase = e.Phase;
                receivedPhrase = e.PhraseId;
            });

            // Act
            EventBus.Publish(new VerbalCommandIssuedEvent
            {
                Phase = VerbalPhase.Tell,
                PhraseId = "step_back",
                Source = InputSource.Voice,
                Timestamp = Time.time
            });
            yield return null;

            // Assert
            Assert.AreEqual(VerbalPhase.Tell, receivedPhase);
            Assert.AreEqual("step_back", receivedPhrase);
        }

        [UnityTest]
        public IEnumerator MultipleEventsInSequence_AllProcessed()
        {
            // Arrange
            int eventCount = 0;
            EventBus.Subscribe<ScenarioStateChangedEvent>(e => eventCount++);
            EventBus.Subscribe<CooperStateChangedEvent>(e => eventCount++);
            EventBus.Subscribe<VerbalCommandIssuedEvent>(e => eventCount++);

            // Act
            EventBus.Publish(new ScenarioStateChangedEvent { NewState = ScenarioState.Arrival });
            EventBus.Publish(new CooperStateChangedEvent { NewState = CooperState.Yellow });
            EventBus.Publish(new VerbalCommandIssuedEvent { Phase = VerbalPhase.Ask });
            yield return null;

            // Assert
            Assert.AreEqual(3, eventCount);
        }

        [UnityTest]
        public IEnumerator ScenarioTransition_ToDebrief()
        {
            // Arrange
            var stateMachine = ScenarioStateMachine.Instance;

            stateMachine.StartScenario();
            yield return null;

            // Act - Transition directly to debrief (skip states that spawn NPCs without prefabs)
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;

            stateMachine.TransitionTo(ScenarioState.Debrief);
            yield return null;

            // Assert
            Assert.AreEqual(ScenarioState.Debrief, stateMachine.CurrentState);
        }
    }
}
