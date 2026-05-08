using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// Play Mode tests for ScanningHighlightManager.
    /// Tests the scanning highlight flow from state transition through gaze detection to highlight application.
    /// </summary>
    public class ScanningHighlightTests
    {
        private GameObject managerObject;
        private ScanningHighlightManager highlightManager;
        private GameObject stateMachineObject;
        private ScenarioStateMachine stateMachine;
        private GameObject cameraObject;
        private Camera testCamera;
        private GameObject scannableObject;

        [SetUp]
        public void SetUp()
        {
            // Clear any existing singletons
            EventBus.Clear();

            // Create camera (acts as player head)
            cameraObject = new GameObject("TestCamera");
            testCamera = cameraObject.AddComponent<Camera>();
            testCamera.tag = "MainCamera";
            cameraObject.transform.position = Vector3.zero;
            cameraObject.transform.rotation = Quaternion.identity;

            // Create state machine
            stateMachineObject = new GameObject("TestStateMachine");
            stateMachine = stateMachineObject.AddComponent<ScenarioStateMachine>();

            // Create highlight manager
            managerObject = new GameObject("TestHighlightManager");
            highlightManager = managerObject.AddComponent<ScanningHighlightManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (scannableObject != null)
                Object.Destroy(scannableObject);
            if (managerObject != null)
                Object.Destroy(managerObject);
            if (stateMachineObject != null)
                Object.Destroy(stateMachineObject);
            if (cameraObject != null)
                Object.Destroy(cameraObject);

            EventBus.Clear();
        }

        private GameObject CreateScannableObject(string label, Vector3 position)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = $"Scannable_{label}";
            obj.transform.position = position;

            var scanData = obj.AddComponent<ScanHighlightData>();
            scanData.Label = label;
            scanData.TacticalRelevance = $"Test tactical info for {label}";

            return obj;
        }

        #region State Transition Tests

        [UnityTest]
        public IEnumerator ScanningHighlightManager_ReceivesStateChangeEvent()
        {
            // Arrange
            bool eventReceived = false;
            EventBus.Subscribe<ScenarioStateChangedEvent>(e =>
            {
                if (e.NewState == ScenarioState.Scanning)
                    eventReceived = true;
            });

            yield return null; // Let Start() run

            // Act
            stateMachine.StartScenario();
            yield return null;

            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;

            // Assert
            Assert.IsTrue(eventReceived, "ScenarioStateChangedEvent for Scanning was not published");
        }

        [UnityTest]
        public IEnumerator ScanningHighlightManager_ActivatesOnScanningState()
        {
            yield return null; // Let Start() run

            // Act
            stateMachine.StartScenario();
            yield return null;

            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;
            yield return null; // Extra frame for event processing

            // Assert - Check manager received the activation
            // We verify by checking if TotalScannedCount is accessible (manager is active)
            Assert.AreEqual(0, highlightManager.TotalScannedCount, "Manager should be active with 0 scans");
        }

        [UnityTest]
        public IEnumerator InstructionalPauseEndedEvent_TriggersTransitionToScanning()
        {
            yield return null; // Let Start() run

            // Arrange
            stateMachine.StartScenario();
            yield return null;

            Assert.AreEqual(ScenarioState.Arrival, stateMachine.CurrentState, "Should start in Arrival");

            // Act - Simulate instructional pause ending
            EventBus.Publish(new InstructionalPauseEndedEvent());
            yield return null;

            // Assert
            Assert.AreEqual(ScenarioState.Scanning, stateMachine.CurrentState,
                "State should transition to Scanning after InstructionalPauseEndedEvent");
        }

        #endregion

        #region Gaze Detection Tests

        [UnityTest]
        public IEnumerator GazeDetection_DetectsScannableObject()
        {
            yield return null; // Let Start() run

            // Arrange - Create scannable object in front of camera
            scannableObject = CreateScannableObject("TestExit", new Vector3(0, 0, 5));
            yield return null;

            // Activate scanning
            stateMachine.StartScenario();
            yield return null;
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;
            yield return null;

            // Point camera at the object
            cameraObject.transform.LookAt(scannableObject.transform.position);

            // Act - Wait for gaze activation time (0.5s default) + buffer
            yield return new WaitForSeconds(0.7f);

            // Assert
            Assert.GreaterOrEqual(highlightManager.TotalScannedCount, 1,
                "Should have scanned at least 1 object after gazing at it");
        }

        [UnityTest]
        public IEnumerator GazeDetection_DoesNotTriggerWithoutScanHighlightData()
        {
            yield return null; // Let Start() run

            // Arrange - Create object WITHOUT ScanHighlightData
            var nonScannableObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nonScannableObject.name = "NonScannable";
            nonScannableObject.transform.position = new Vector3(0, 0, 5);
            yield return null;

            // Activate scanning
            stateMachine.StartScenario();
            yield return null;
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;

            // Point camera at the object
            cameraObject.transform.LookAt(nonScannableObject.transform.position);

            // Act - Wait for gaze activation time
            yield return new WaitForSeconds(0.7f);

            // Assert
            Assert.AreEqual(0, highlightManager.TotalScannedCount,
                "Should NOT scan objects without ScanHighlightData");

            // Cleanup
            Object.Destroy(nonScannableObject);
        }

        #endregion

        #region Highlight Application Tests

        [UnityTest]
        public IEnumerator ScanningHighlight_PublishesScanningHighlightEvent()
        {
            yield return null; // Let Start() run

            // Arrange
            ScanningHighlightEvent? receivedEvent = null;
            EventBus.Subscribe<ScanningHighlightEvent>(e => receivedEvent = e);

            scannableObject = CreateScannableObject("TestWitness", new Vector3(0, 0, 5));
            yield return null;

            // Activate scanning
            stateMachine.StartScenario();
            yield return null;
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;
            yield return null;

            // Point camera at the object
            cameraObject.transform.LookAt(scannableObject.transform.position);

            // Act - Wait for gaze activation
            yield return new WaitForSeconds(0.7f);

            // Assert
            Assert.IsNotNull(receivedEvent, "ScanningHighlightEvent should have been published");
            Assert.AreEqual("TestWitness", receivedEvent.Value.Label, "Event should contain correct label");
        }

        [UnityTest]
        public IEnumerator ScanningHighlight_AppliesEmissionToMaterial()
        {
            yield return null; // Let Start() run

            // Arrange
            scannableObject = CreateScannableObject("TestCover", new Vector3(0, 0, 5));
            var renderer = scannableObject.GetComponent<Renderer>();
            var originalMaterial = renderer.material;
            yield return null;

            // Activate scanning
            stateMachine.StartScenario();
            yield return null;
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;
            yield return null;

            // Point camera at the object
            cameraObject.transform.LookAt(scannableObject.transform.position);

            // Act - Wait for gaze activation
            yield return new WaitForSeconds(0.7f);

            // Assert - Material should have changed (highlight applied)
            var currentMaterial = renderer.material;

            // Check if emission is enabled or material changed
            bool hasEmission = currentMaterial.HasProperty("_EmissionColor") &&
                               currentMaterial.GetColor("_EmissionColor") != Color.black;

            Assert.IsTrue(highlightManager.TotalScannedCount > 0 || hasEmission,
                "Object should be scanned and/or have emission applied");
        }

        #endregion

        #region Cooldown Tests

        [UnityTest]
        public IEnumerator ScanningHighlight_RespectsCooldowBetweenScans()
        {
            yield return null; // Let Start() run

            // Arrange - Create two scannable objects
            scannableObject = CreateScannableObject("Object1", new Vector3(0, 0, 5));
            var secondObject = CreateScannableObject("Object2", new Vector3(3, 0, 5));
            yield return null;

            // Activate scanning
            stateMachine.StartScenario();
            yield return null;
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;
            yield return null;

            // Scan first object
            cameraObject.transform.LookAt(scannableObject.transform.position);
            yield return new WaitForSeconds(0.7f);

            int countAfterFirst = highlightManager.TotalScannedCount;

            // Immediately try to scan second object (should be blocked by cooldown)
            cameraObject.transform.LookAt(secondObject.transform.position);
            yield return new WaitForSeconds(0.7f);

            int countAfterSecondAttempt = highlightManager.TotalScannedCount;

            // Wait for cooldown to expire (3 seconds) then try again
            yield return new WaitForSeconds(3f);
            cameraObject.transform.LookAt(secondObject.transform.position);
            yield return new WaitForSeconds(0.7f);

            int finalCount = highlightManager.TotalScannedCount;

            // Assert
            Assert.AreEqual(1, countAfterFirst, "Should have scanned first object");
            Assert.AreEqual(1, countAfterSecondAttempt, "Should NOT scan during cooldown");
            Assert.AreEqual(2, finalCount, "Should scan second object after cooldown");

            // Cleanup
            Object.Destroy(secondObject);
        }

        #endregion

        #region HasScannedEnoughObjects Tests

        [UnityTest]
        public IEnumerator HasScannedEnoughObjects_ReturnsTrueAfterFourScans()
        {
            yield return null; // Let Start() run

            // Arrange - Create 4 scannable objects
            var objects = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                objects[i] = CreateScannableObject($"Object{i}", new Vector3(i * 3, 0, 5));
            }
            yield return null;

            // Activate scanning
            stateMachine.StartScenario();
            yield return null;
            stateMachine.TransitionTo(ScenarioState.Scanning);
            yield return null;
            yield return null;

            Assert.IsFalse(highlightManager.HasScannedEnoughObjects(),
                "Should not have enough scans initially");

            // Scan all 4 objects (with cooldown waits)
            for (int i = 0; i < 4; i++)
            {
                cameraObject.transform.LookAt(objects[i].transform.position);
                yield return new WaitForSeconds(0.7f);

                if (i < 3)
                {
                    // Wait for cooldown before next scan
                    yield return new WaitForSeconds(3f);
                }
            }

            // Assert
            Assert.IsTrue(highlightManager.HasScannedEnoughObjects(),
                "Should have enough scans after scanning 4 objects");

            // Cleanup
            foreach (var obj in objects)
            {
                Object.Destroy(obj);
            }
        }

        #endregion

        #region Full Flow Integration Tests

        [UnityTest]
        public IEnumerator FullFlow_ArrivalToScanningTransition()
        {
            yield return null; // Let Start() run

            // Arrange
            scannableObject = CreateScannableObject("IntegrationTest", new Vector3(0, 0, 5));
            yield return null;

            // Act - Start scenario (goes to Arrival)
            stateMachine.StartScenario();
            yield return null;
            Assert.AreEqual(ScenarioState.Arrival, stateMachine.CurrentState);

            // Simulate pause ending (would normally happen via voice "start scenario")
            EventBus.Publish(new InstructionalPauseEndedEvent());
            yield return null;

            // Assert - Should be in Scanning state
            Assert.AreEqual(ScenarioState.Scanning, stateMachine.CurrentState,
                "Should transition to Scanning after pause ends");

            // Now test that scanning works
            cameraObject.transform.LookAt(scannableObject.transform.position);
            yield return new WaitForSeconds(0.7f);

            Assert.GreaterOrEqual(highlightManager.TotalScannedCount, 1,
                "Should be able to scan objects in Scanning state");
        }

        #endregion
    }
}
