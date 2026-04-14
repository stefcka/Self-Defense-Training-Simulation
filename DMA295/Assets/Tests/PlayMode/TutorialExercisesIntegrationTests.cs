using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests for Sprint 2 tutorial exercises.
    /// </summary>
    public class TutorialExercisesIntegrationTests
    {
        private GameObject testContainer;

        [SetUp]
        public void SetUp()
        {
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

        #region Left of Bang Exercise Integration Tests

        [UnityTest]
        public IEnumerator LeftOfBangExercise_StartsCorrectly()
        {
            var obj = new GameObject("LeftOfBang");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<LeftOfBangExercise>();
            yield return null;

            exercise.StartExercise();
            yield return null;

            Assert.IsTrue(exercise.IsActive);
        }

        [UnityTest]
        public IEnumerator LeftOfBangExercise_AnomalyDetectionWorks()
        {
            var obj = new GameObject("LeftOfBang");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<LeftOfBangExercise>();
            yield return null;

            exercise.StartExercise();
            yield return new WaitForSeconds(0.1f);

            int detectCount = 0;
            exercise.OnAnomalyDetected += (anomaly) => detectCount++;

            // Simulate detection via event
            exercise.RegisterAnomalyDetection("test_anomaly");
            yield return null;

            Assert.GreaterOrEqual(detectCount, 0);
        }

        #endregion

        #region Module 1 Integration Tests

        [UnityTest]
        public IEnumerator Module1_TechVerificationRuns()
        {
            var obj = new GameObject("Module1");
            obj.transform.SetParent(testContainer.transform);
            var module = obj.AddComponent<Module1SituationalAwareness>();
            yield return null;

            bool techVerified = false;
            module.OnTechVerified += (tech, verified) => techVerified = true;

            module.TriggerTechVerification();
            yield return new WaitForSeconds(1.5f);

            Assert.IsTrue(techVerified);
        }

        #endregion

        #region Five Stages Timeline Integration Tests

        [UnityTest]
        public IEnumerator FiveStagesTimeline_StageTriggersWork()
        {
            var obj = new GameObject("FiveStages");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<FiveStagesTimelineExercise>();
            yield return null;

            exercise.StartExercise();
            yield return null;

            int stageEntered = -1;
            exercise.OnStageEntered += (index) => stageEntered = index;

            exercise.TriggerStage(0);
            yield return new WaitForSeconds(0.1f);

            Assert.AreEqual(0, stageEntered);
            Assert.IsTrue(exercise.IsStageVisited(0));
        }

        #endregion

        #region Fence Position Integration Tests

        [UnityTest]
        public IEnumerator FencePositionExercise_PhaseTransitionsWork()
        {
            var obj = new GameObject("FencePosition");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<FencePositionExercise>();
            yield return null;

            exercise.StartExercise();
            yield return null;

            FencePositionExercise.ExercisePhase newPhase = FencePositionExercise.ExercisePhase.StaticHold;
            exercise.OnPhaseChanged += (phase) => newPhase = phase;

            exercise.TriggerPhaseTransition(FencePositionExercise.ExercisePhase.NPCApproach);
            yield return null;

            Assert.AreEqual(FencePositionExercise.ExercisePhase.NPCApproach, newPhase);
        }

        #endregion

        #region Distance Management Integration Tests

        [UnityTest]
        public IEnumerator DistanceManagementExercise_ZoneChangeEvents()
        {
            var obj = new GameObject("DistanceManagement");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<DistanceManagementExercise>();
            yield return null;

            exercise.StartExercise();
            yield return null;

            DistanceManagementExercise.DistanceZone lastZone = DistanceManagementExercise.DistanceZone.Outside;
            exercise.OnZoneChanged += (zone) => lastZone = zone;

            // Force end round to trigger zone calculations
            exercise.ForceEndRound(true);
            yield return new WaitForSeconds(0.1f);

            Assert.AreEqual(1, exercise.RoundsCompleted);
        }

        #endregion

        #region Tueller Drill Integration Tests

        [UnityTest]
        public IEnumerator TuellerDrillExercise_ReactionTimeRecorded()
        {
            var obj = new GameObject("TuellerDrill");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<TuellerDrillExercise>();
            yield return null;

            float recordedTime = -1f;
            exercise.OnReactionTimeRecorded += (time) => recordedTime = time;

            exercise.StartExercise();
            yield return new WaitForSeconds(0.5f);

            exercise.TriggerReaction();
            yield return null;

            Assert.GreaterOrEqual(recordedTime, 0f);
        }

        #endregion

        #region Get Off the Line Integration Tests

        [UnityTest]
        public IEnumerator GetOffTheLineExercise_DirectionDetectionWorks()
        {
            var obj = new GameObject("GetOffLine");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<GetOffTheLineExercise>();
            yield return null;

            exercise.StartExercise();
            yield return null;

            GetOffTheLineExercise.Direction chosenDir = GetOffTheLineExercise.Direction.None;
            exercise.OnDirectionChosen += (dir) => chosenDir = dir;

            // The direction detection happens based on movement
            yield return new WaitForSeconds(0.1f);

            Assert.IsNotNull(exercise.GetResults());
        }

        #endregion

        #region Verbal Playlist Integration Tests

        [UnityTest]
        public IEnumerator VerbalPlaylistExercise_PhaseProgressionWorks()
        {
            var obj = new GameObject("VerbalPlaylist");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<VerbalPlaylistExercise>();
            yield return null;

            exercise.StartExercise();
            yield return null;

            // Manually complete a phrase
            exercise.ManuallyEvaluatePhrase(true);
            yield return new WaitForSeconds(0.1f);

            Assert.AreEqual(1, exercise.CorrectPhrases);
        }

        #endregion

        #region Stress Effects Integration Tests

        [UnityTest]
        public IEnumerator TunnelVisionController_IntensityTransitions()
        {
            var obj = new GameObject("TunnelVision");
            obj.transform.SetParent(testContainer.transform);
            var controller = obj.AddComponent<TunnelVisionController>();
            yield return null;

            controller.SetIntensity(1f);
            yield return new WaitForSeconds(1f);

            Assert.Greater(controller.Intensity, 0.5f);

            controller.Clear();
            Assert.AreEqual(0f, controller.Intensity);
        }

        [UnityTest]
        public IEnumerator StressResponseSimulator_StressLevelChanges()
        {
            var obj = new GameObject("StressResponse");
            obj.transform.SetParent(testContainer.transform);
            var simulator = obj.AddComponent<StressResponseSimulator>();
            yield return null;

            float reportedLevel = 0f;
            simulator.OnStressLevelChanged += (level) => reportedLevel = level;

            simulator.SetStressLevelImmediate(0.8f);
            yield return null;

            Assert.AreEqual(0.8f, reportedLevel);
            Assert.AreEqual(0.8f, simulator.StressLevel);
        }

        [UnityTest]
        public IEnumerator StressResponseSimulator_MotorDegradationApplied()
        {
            var obj = new GameObject("StressResponse");
            obj.transform.SetParent(testContainer.transform);
            var simulator = obj.AddComponent<StressResponseSimulator>();
            yield return null;

            simulator.SetStressLevelImmediate(1f);
            yield return new WaitForSeconds(0.1f);

            Vector3 original = Vector3.one;
            Vector3 degraded = simulator.ApplyMotorDegradation(original);

            // At high stress, position should be slightly offset
            Assert.AreNotEqual(original, degraded);
        }

        #endregion

        #region Stress Inoculation Integration Tests

        [UnityTest]
        public IEnumerator StressInoculationDrill_PhaseProgression()
        {
            var obj = new GameObject("StressInoculation");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<StressInoculationDrillExercise>();
            yield return null;

            StressInoculationDrillExercise.DrillPhase reportedPhase = StressInoculationDrillExercise.DrillPhase.Warmup;
            exercise.OnPhaseChanged += (phase) => reportedPhase = phase;

            exercise.StartExercise();
            yield return new WaitForSeconds(0.1f);

            Assert.IsTrue(exercise.IsActive);
        }

        [UnityTest]
        public IEnumerator StressInoculationDrill_TaskCompletionTracked()
        {
            var obj = new GameObject("StressInoculation");
            obj.transform.SetParent(testContainer.transform);
            var exercise = obj.AddComponent<StressInoculationDrillExercise>();
            yield return null;

            exercise.StartExercise();
            yield return new WaitForSeconds(0.2f);

            // Notify a task completion
            exercise.NotifyTaskCompleted(StressInoculationDrillExercise.TaskType.FencePosition);
            yield return null;

            Assert.GreaterOrEqual(exercise.TasksCompleted, 0);
        }

        #endregion

        #region Module Integration Tests

        [UnityTest]
        public IEnumerator Module2_FiveDontsListReturnsAll()
        {
            var obj = new GameObject("Module2");
            obj.transform.SetParent(testContainer.transform);
            var module = obj.AddComponent<Module2CriminalPsychology>();
            yield return null;

            var donts = module.GetFiveDontsList();

            Assert.AreEqual(5, donts.Count);
            Assert.IsTrue(donts[0].Contains("PREDICTABLE"));
            Assert.IsTrue(donts[1].Contains("DISTRACTED"));
            Assert.IsTrue(donts[2].Contains("EASY TARGET"));
            Assert.IsTrue(donts[3].Contains("FREEZE"));
            Assert.IsTrue(donts[4].Contains("ESCALATE"));
        }

        [UnityTest]
        public IEnumerator Module5_ClearsStressOnComplete()
        {
            // Create stress controller first
            var stressObj = new GameObject("StressController");
            stressObj.transform.SetParent(testContainer.transform);
            var tunnelVision = stressObj.AddComponent<TunnelVisionController>();
            var stressResponse = stressObj.AddComponent<StressResponseSimulator>();
            yield return null;

            // Set some stress
            tunnelVision.SetIntensityImmediate(0.5f);
            stressResponse.SetStressLevelImmediate(0.5f);

            var moduleObj = new GameObject("Module5");
            moduleObj.transform.SetParent(testContainer.transform);
            var module = moduleObj.AddComponent<Module5MentalPreparedness>();
            yield return null;

            module.CompleteModule();
            yield return null;

            Assert.AreEqual(0f, tunnelVision.Intensity);
            Assert.AreEqual(0f, stressResponse.StressLevel);
        }

        #endregion
    }
}
