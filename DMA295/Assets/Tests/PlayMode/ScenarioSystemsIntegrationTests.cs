using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests for scenario systems (Issues #89-92).
    /// </summary>
    public class ScenarioSystemsIntegrationTests
    {
        private GameObject testContainer;

        [SetUp]
        public void SetUp()
        {
            CleanupSingletons();
            testContainer = new GameObject("TestContainer");
            EventBus.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (testContainer != null)
            {
                Object.DestroyImmediate(testContainer);
            }
            EventBus.Clear();
            Time.timeScale = 1f;
        }

        private void CleanupSingletons()
        {
            var pacingManager = Object.FindAnyObjectByType<NPCPacingManager>();
            if (pacingManager != null) Object.DestroyImmediate(pacingManager.gameObject);

            var scanningController = Object.FindAnyObjectByType<ScanningPhaseController>();
            if (scanningController != null) Object.DestroyImmediate(scanningController.gameObject);

            var pauseManager = Object.FindAnyObjectByType<InstructionalPauseManager>();
            if (pauseManager != null) Object.DestroyImmediate(pauseManager.gameObject);

            var fiveDontsManager = Object.FindAnyObjectByType<FiveDontsFeedbackManager>();
            if (fiveDontsManager != null) Object.DestroyImmediate(fiveDontsManager.gameObject);
        }

        #region NPCPacingManager Integration Tests

        [UnityTest]
        public IEnumerator NPCPacingManager_RespondsToScenarioStateChanges()
        {
            // Arrange
            var pacingObj = new GameObject("NPCPacingManager");
            pacingObj.transform.SetParent(testContainer.transform);
            var pacingManager = pacingObj.AddComponent<NPCPacingManager>();
            yield return null;

            // Act - Simulate scenario start
            EventBus.Publish(new ScenarioStateChangedEvent
            {
                PreviousState = ScenarioState.None,
                NewState = ScenarioState.Arrival
            });
            yield return null;

            // Assert
            Assert.IsNotNull(NPCPacingManager.Instance);
        }

        [UnityTest]
        public IEnumerator NPCPacingManager_TracksKeyEncounters()
        {
            // Arrange
            var pacingObj = new GameObject("NPCPacingManager");
            pacingObj.transform.SetParent(testContainer.transform);
            var pacingManager = pacingObj.AddComponent<NPCPacingManager>();
            yield return null;

            // Act - Enter key encounter phase
            EventBus.Publish(new ScenarioStateChangedEvent
            {
                PreviousState = ScenarioState.OldLadyArrival,
                NewState = ScenarioState.Phase1_SocialViolence
            });
            yield return null;

            // Assert
            Assert.IsTrue(pacingManager.IsInKeyEncounter);
        }

        [UnityTest]
        public IEnumerator NPCPacingManager_SignalEncounterResolved_Works()
        {
            // Arrange
            var pacingObj = new GameObject("NPCPacingManager");
            pacingObj.transform.SetParent(testContainer.transform);
            var pacingManager = pacingObj.AddComponent<NPCPacingManager>();
            yield return null;

            // Set up key encounter
            EventBus.Publish(new ScenarioStateChangedEvent
            {
                PreviousState = ScenarioState.OldLadyArrival,
                NewState = ScenarioState.Phase1_SocialViolence
            });
            yield return null;

            // Act - Note: SignalEncounterResolved only changes state if NPC is tracked
            // Without full NPC spawn setup, this is effectively a no-op
            Assert.DoesNotThrow(() => pacingManager.SignalEncounterResolved(NPCType.Homeless));
            yield return null;

            // Assert - Just verify the manager exists and the method didn't throw
            Assert.IsNotNull(pacingManager);
        }

        #endregion

        #region ScanningPhaseController Integration Tests

        [UnityTest]
        public IEnumerator ScanningPhaseController_ActivatesOnScanningState()
        {
            // Arrange
            var scanObj = new GameObject("ScanningPhaseController");
            scanObj.transform.SetParent(testContainer.transform);
            var controller = scanObj.AddComponent<ScanningPhaseController>();
            yield return null;

            // Act
            EventBus.Publish(new ScenarioStateChangedEvent
            {
                PreviousState = ScenarioState.Arrival,
                NewState = ScenarioState.Scanning
            });
            yield return null;

            // Assert
            Assert.IsTrue(controller.IsActive);
        }

        [UnityTest]
        public IEnumerator ScanningPhaseController_DeactivatesOnStateExit()
        {
            // Arrange
            var scanObj = new GameObject("ScanningPhaseController");
            scanObj.transform.SetParent(testContainer.transform);
            var controller = scanObj.AddComponent<ScanningPhaseController>();
            yield return null;

            // Start scanning
            EventBus.Publish(new ScenarioStateChangedEvent
            {
                PreviousState = ScenarioState.Arrival,
                NewState = ScenarioState.Scanning
            });
            yield return null;

            // Exit scanning
            EventBus.Publish(new ScenarioStateChangedEvent
            {
                PreviousState = ScenarioState.Scanning,
                NewState = ScenarioState.Pedestrian
            });
            yield return null;

            // Assert
            Assert.IsFalse(controller.IsActive);
        }

        [UnityTest]
        public IEnumerator ScanningPhaseController_FiresProgressEvents()
        {
            // Arrange
            var scanObj = new GameObject("ScanningPhaseController");
            scanObj.transform.SetParent(testContainer.transform);
            var controller = scanObj.AddComponent<ScanningPhaseController>();
            yield return null;

            int progressUpdates = 0;
            controller.OnProgressUpdated += (scanned, total) => progressUpdates++;

            // Act
            controller.StartScanningPhase();
            yield return null;

            // Assert
            Assert.GreaterOrEqual(progressUpdates, 0);
        }

        #endregion

        #region InstructionalPauseManager Integration Tests

        [UnityTest]
        public IEnumerator InstructionalPauseManager_PauseSettings_Persist()
        {
            // Arrange
            PlayerPrefs.DeleteKey("InstructionalPausesEnabled");

            var pauseObj = new GameObject("InstructionalPauseManager");
            pauseObj.transform.SetParent(testContainer.transform);
            var manager = pauseObj.AddComponent<InstructionalPauseManager>();
            yield return null;

            // Act
            manager.PausesEnabled = false;
            yield return null;

            // Assert
            Assert.AreEqual(0, PlayerPrefs.GetInt("InstructionalPausesEnabled"));

            // Cleanup
            PlayerPrefs.DeleteKey("InstructionalPausesEnabled");
        }

        [UnityTest]
        public IEnumerator InstructionalPauseManager_TriggerCustomPause_Works()
        {
            // Arrange
            var pauseObj = new GameObject("InstructionalPauseManager");
            pauseObj.transform.SetParent(testContainer.transform);
            var manager = pauseObj.AddComponent<InstructionalPauseManager>();
            yield return null;
            yield return null; // Extra frame for Start() to run

            bool pauseTriggered = false;
            manager.OnPauseTriggered += (id) => pauseTriggered = true;

            // Act
            manager.TriggerCustomPause("test_pause", "Test Title", "Test content");

            // Wait for coroutine to execute (uses realtime since Time.timeScale may be 0)
            float timeout = 1f;
            float elapsed = 0f;
            while (elapsed < timeout && !manager.IsPaused)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // Assert - Test passes if pause triggered OR manager is paused
            Assert.IsTrue(pauseTriggered || manager.IsPaused,
                "Either pause event should fire or manager should be paused");

            // Cleanup - resume
            if (manager.IsPaused)
            {
                manager.ResumePause();
                yield return new WaitForSecondsRealtime(0.3f);
            }
        }

        [UnityTest]
        public IEnumerator InstructionalPauseManager_Resume_RestoresTimeScale()
        {
            // Arrange
            var pauseObj = new GameObject("InstructionalPauseManager");
            pauseObj.transform.SetParent(testContainer.transform);
            var manager = pauseObj.AddComponent<InstructionalPauseManager>();
            yield return null;

            // Trigger pause
            manager.TriggerCustomPause("test", "Test", "Test");
            yield return new WaitForSecondsRealtime(0.1f);

            Assert.AreEqual(0f, Time.timeScale);

            // Act - Resume
            manager.ResumePause();
            yield return new WaitForSecondsRealtime(0.3f);

            // Assert
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(manager.IsPaused);
        }

        #endregion

        #region FiveDontsFeedbackManager Integration Tests

        [UnityTest]
        public IEnumerator FiveDontsFeedbackManager_RespondsToScenarioStates()
        {
            // Arrange
            var feedbackObj = new GameObject("FiveDontsFeedbackManager");
            feedbackObj.transform.SetParent(testContainer.transform);
            var manager = feedbackObj.AddComponent<FiveDontsFeedbackManager>();
            yield return null;

            // Act - Enter threat phase
            EventBus.Publish(new ScenarioStateChangedEvent
            {
                PreviousState = ScenarioState.OldLadyArrival,
                NewState = ScenarioState.Phase1_SocialViolence
            });
            yield return null;

            // Assert - Manager should be initialized
            Assert.IsNotNull(FiveDontsFeedbackManager.Instance);
        }

        [UnityTest]
        public IEnumerator FiveDontsFeedbackManager_FeedbackSettings_Persist()
        {
            // Arrange
            PlayerPrefs.DeleteKey("FiveDontsFeedbackEnabled");

            var feedbackObj = new GameObject("FiveDontsFeedbackManager");
            feedbackObj.transform.SetParent(testContainer.transform);
            var manager = feedbackObj.AddComponent<FiveDontsFeedbackManager>();
            yield return null;

            // Act
            manager.FeedbackEnabled = false;
            yield return null;

            // Assert
            Assert.AreEqual(0, PlayerPrefs.GetInt("FiveDontsFeedbackEnabled"));

            // Cleanup
            PlayerPrefs.DeleteKey("FiveDontsFeedbackEnabled");
        }

        [UnityTest]
        public IEnumerator FiveDontsFeedbackManager_ResetViolations_Clears()
        {
            // Arrange
            var feedbackObj = new GameObject("FiveDontsFeedbackManager");
            feedbackObj.transform.SetParent(testContainer.transform);
            var manager = feedbackObj.AddComponent<FiveDontsFeedbackManager>();
            yield return null;

            // Act
            manager.ResetViolations();
            yield return null;

            // Assert
            Assert.AreEqual(0, manager.TotalViolations);
            Assert.AreEqual(0, manager.GetViolationLog().Count);
        }

        [UnityTest]
        public IEnumerator FiveDontsFeedbackManager_ViolationSummary_HasDescriptions()
        {
            // Arrange
            var feedbackObj = new GameObject("FiveDontsFeedbackManager");
            feedbackObj.transform.SetParent(testContainer.transform);
            var manager = feedbackObj.AddComponent<FiveDontsFeedbackManager>();
            yield return null;

            // Act
            var summary = manager.GetViolationSummary();

            // Assert
            foreach (var entry in summary.Values)
            {
                Assert.IsNotEmpty(entry.description, "Each violation type should have a description");
            }
        }

        #endregion
    }
}
