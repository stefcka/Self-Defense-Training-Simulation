using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for scenario systems (Issues #89-92).
    /// Covers NPC timing, scanning phase, instructional pauses, and Five Don'ts feedback.
    /// </summary>
    public class ScenarioSystemsTests
    {
        #region NPCTimingConfig Tests

        [Test]
        public void NPCTimingConfig_GetWalkSpeed_ReturnsPositiveValues()
        {
            var config = ScriptableObject.CreateInstance<NPCTimingConfig>();

            Assert.Greater(config.GetWalkSpeed(NPCType.Pedestrian), 0f);
            Assert.Greater(config.GetWalkSpeed(NPCType.OldLady), 0f);
            Assert.Greater(config.GetWalkSpeed(NPCType.Homeless), 0f);
            Assert.Greater(config.GetWalkSpeed(NPCType.Criminal), 0f);

            Object.DestroyImmediate(config);
        }

        [Test]
        public void NPCTimingConfig_OldLady_SlowerThanPedestrian()
        {
            var config = ScriptableObject.CreateInstance<NPCTimingConfig>();

            float pedestrianSpeed = config.GetWalkSpeed(NPCType.Pedestrian);
            float oldLadySpeed = config.GetWalkSpeed(NPCType.OldLady);

            Assert.Less(oldLadySpeed, pedestrianSpeed, "Old lady should walk slower than pedestrian");

            Object.DestroyImmediate(config);
        }

        [Test]
        public void NPCTimingConfig_Criminal_SpeedsVaryByState()
        {
            var config = ScriptableObject.CreateInstance<NPCTimingConfig>();

            float observeSpeed = config.GetWalkSpeed(NPCType.Criminal, NPCMovementState.Observing);
            float aggressiveSpeed = config.GetWalkSpeed(NPCType.Criminal, NPCMovementState.Aggressive);
            float fleeSpeed = config.GetWalkSpeed(NPCType.Criminal, NPCMovementState.Fleeing);

            Assert.Less(observeSpeed, aggressiveSpeed, "Observing should be slower than aggressive");
            Assert.Greater(fleeSpeed, observeSpeed, "Fleeing should be faster than observing");

            Object.DestroyImmediate(config);
        }

        [Test]
        public void NPCTimingConfig_GetSpawnDelay_ReturnsOrderedValues()
        {
            var config = ScriptableObject.CreateInstance<NPCTimingConfig>();

            float pedestrianDelay = config.GetSpawnDelay(NPCType.Pedestrian);
            float oldLadyDelay = config.GetSpawnDelay(NPCType.OldLady);
            float homelessDelay = config.GetSpawnDelay(NPCType.Homeless);
            float criminalDelay = config.GetSpawnDelay(NPCType.Criminal);

            Assert.Less(pedestrianDelay, oldLadyDelay, "Pedestrian should spawn before old lady");
            Assert.Less(oldLadyDelay, homelessDelay, "Old lady should spawn before homeless");
            Assert.Less(homelessDelay, criminalDelay, "Homeless should spawn before criminal");

            Object.DestroyImmediate(config);
        }

        #endregion

        #region NPCPacingManager Tests

        [Test]
        public void NPCPacingManager_CreatesInstance()
        {
            var obj = new GameObject("NPCPacingManager");
            var manager = obj.AddComponent<NPCPacingManager>();

            Assert.IsNotNull(NPCPacingManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void NPCPacingManager_IsInKeyEncounter_DefaultsFalse()
        {
            var obj = new GameObject("NPCPacingManager");
            var manager = obj.AddComponent<NPCPacingManager>();

            Assert.IsFalse(manager.IsInKeyEncounter);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void NPCPacingManager_ScenarioElapsedTime_DefaultsZero()
        {
            var obj = new GameObject("NPCPacingManager");
            var manager = obj.AddComponent<NPCPacingManager>();

            Assert.AreEqual(0f, manager.ScenarioElapsedTime);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region ScanningPhaseController Tests

        [Test]
        public void ScanningPhaseController_CreatesInstance()
        {
            var obj = new GameObject("ScanningPhaseController");
            var controller = obj.AddComponent<ScanningPhaseController>();

            Assert.IsNotNull(ScanningPhaseController.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void ScanningPhaseController_IsActive_DefaultsFalse()
        {
            var obj = new GameObject("ScanningPhaseController");
            var controller = obj.AddComponent<ScanningPhaseController>();

            Assert.IsFalse(controller.IsActive);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void ScanningPhaseController_ObjectsScanned_DefaultsZero()
        {
            var obj = new GameObject("ScanningPhaseController");
            var controller = obj.AddComponent<ScanningPhaseController>();

            Assert.AreEqual(0, controller.ObjectsScanned);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void ScanningPhaseController_CalculateAwarenessScore_ReturnsValidRange()
        {
            var obj = new GameObject("ScanningPhaseController");
            var controller = obj.AddComponent<ScanningPhaseController>();

            float score = controller.CalculateAwarenessScore();

            Assert.GreaterOrEqual(score, 0f);
            Assert.LessOrEqual(score, 100f);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void ScanningPhaseController_GetScannedObjectLabels_ReturnsEmptyInitially()
        {
            var obj = new GameObject("ScanningPhaseController");
            var controller = obj.AddComponent<ScanningPhaseController>();

            var labels = controller.GetScannedObjectLabels();

            Assert.IsNotNull(labels);
            Assert.AreEqual(0, labels.Count);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region InstructionalPauseManager Tests

        [Test]
        public void InstructionalPauseManager_CreatesInstance()
        {
            var obj = new GameObject("InstructionalPauseManager");
            var manager = obj.AddComponent<InstructionalPauseManager>();

            Assert.IsNotNull(InstructionalPauseManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void InstructionalPauseManager_IsPaused_DefaultsFalse()
        {
            var obj = new GameObject("InstructionalPauseManager");
            var manager = obj.AddComponent<InstructionalPauseManager>();

            Assert.IsFalse(manager.IsPaused);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void InstructionalPauseManager_PausesEnabled_DefaultsTrue()
        {
            PlayerPrefs.DeleteKey("InstructionalPausesEnabled");

            var obj = new GameObject("InstructionalPauseManager");
            var manager = obj.AddComponent<InstructionalPauseManager>();

            Assert.IsTrue(manager.PausesEnabled);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void InstructionalPauseManager_ResetTriggeredPauses_DoesNotThrow()
        {
            var obj = new GameObject("InstructionalPauseManager");
            var manager = obj.AddComponent<InstructionalPauseManager>();

            Assert.DoesNotThrow(() => manager.ResetTriggeredPauses());

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region FiveDontsFeedbackManager Tests

        [Test]
        public void FiveDontsFeedbackManager_CreatesInstance()
        {
            var obj = new GameObject("FiveDontsFeedbackManager");
            var manager = obj.AddComponent<FiveDontsFeedbackManager>();

            Assert.IsNotNull(FiveDontsFeedbackManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void FiveDontsFeedbackManager_TotalViolations_DefaultsZero()
        {
            var obj = new GameObject("FiveDontsFeedbackManager");
            var manager = obj.AddComponent<FiveDontsFeedbackManager>();

            Assert.AreEqual(0, manager.TotalViolations);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void FiveDontsFeedbackManager_GetViolationCount_ReturnsZeroInitially()
        {
            var obj = new GameObject("FiveDontsFeedbackManager");
            var manager = obj.AddComponent<FiveDontsFeedbackManager>();

            Assert.AreEqual(0, manager.GetViolationCount(FiveDontsFeedbackManager.DontType.DontBePredictable));
            Assert.AreEqual(0, manager.GetViolationCount(FiveDontsFeedbackManager.DontType.DontBeDistracted));
            Assert.AreEqual(0, manager.GetViolationCount(FiveDontsFeedbackManager.DontType.DontBeAnEasyTarget));
            Assert.AreEqual(0, manager.GetViolationCount(FiveDontsFeedbackManager.DontType.DontFreeze));
            Assert.AreEqual(0, manager.GetViolationCount(FiveDontsFeedbackManager.DontType.DontEscalateUnnecessarily));

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void FiveDontsFeedbackManager_GetViolationLog_ReturnsEmptyInitially()
        {
            var obj = new GameObject("FiveDontsFeedbackManager");
            var manager = obj.AddComponent<FiveDontsFeedbackManager>();

            var log = manager.GetViolationLog();

            Assert.IsNotNull(log);
            Assert.AreEqual(0, log.Count);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void FiveDontsFeedbackManager_GetViolationSummary_HasAllDontTypes()
        {
            var obj = new GameObject("FiveDontsFeedbackManager");
            var manager = obj.AddComponent<FiveDontsFeedbackManager>();

            var summary = manager.GetViolationSummary();

            Assert.IsTrue(summary.ContainsKey(FiveDontsFeedbackManager.DontType.DontBePredictable));
            Assert.IsTrue(summary.ContainsKey(FiveDontsFeedbackManager.DontType.DontBeDistracted));
            Assert.IsTrue(summary.ContainsKey(FiveDontsFeedbackManager.DontType.DontBeAnEasyTarget));
            Assert.IsTrue(summary.ContainsKey(FiveDontsFeedbackManager.DontType.DontFreeze));
            Assert.IsTrue(summary.ContainsKey(FiveDontsFeedbackManager.DontType.DontEscalateUnnecessarily));

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void FiveDontsFeedbackManager_ResetViolations_ClearsAllCounts()
        {
            var obj = new GameObject("FiveDontsFeedbackManager");
            var manager = obj.AddComponent<FiveDontsFeedbackManager>();

            manager.ResetViolations();

            Assert.AreEqual(0, manager.TotalViolations);
            Assert.AreEqual(0, manager.GetViolationLog().Count);

            Object.DestroyImmediate(obj);
        }

        #endregion
    }
}
