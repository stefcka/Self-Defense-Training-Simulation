using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for Sprint 2 tutorial exercises (#102-121).
    /// </summary>
    public class TutorialExercisesTests
    {
        #region Left of Bang Exercise Tests

        [Test]
        public void LeftOfBangExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("LeftOfBangTest");
            var exercise = obj.AddComponent<LeftOfBangExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(LeftOfBangExercise.ExercisePhase.Intro, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void LeftOfBangExercise_AnomalyCountsDefaultToZero()
        {
            var obj = new GameObject("LeftOfBangTest");
            var exercise = obj.AddComponent<LeftOfBangExercise>();

            Assert.AreEqual(0, exercise.AnomaliesDetected);
            Assert.AreEqual(0, exercise.AnomaliesSpawned);
            Assert.AreEqual(0, exercise.AnomaliesMissed);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region CAP Presentation Tests

        [Test]
        public void CAPPresentationExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("CAPTest");
            var exercise = obj.AddComponent<CAPPresentationExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(CAPPresentationExercise.PresentationPhase.Presentation, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void CAPPresentationExercise_QuizDefaultsToZero()
        {
            var obj = new GameObject("CAPTest");
            var exercise = obj.AddComponent<CAPPresentationExercise>();

            Assert.AreEqual(0, exercise.CorrectAnswers);
            Assert.AreEqual(0, exercise.CurrentQuizIndex);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Five Stages Timeline Tests

        [Test]
        public void FiveStagesTimelineExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("FiveStagesTest");
            var exercise = obj.AddComponent<FiveStagesTimelineExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(-1, exercise.CurrentStageIndex);
            Assert.AreEqual(0, exercise.VisitedStageCount);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void FiveStagesTimelineExercise_AllStagesVisitedDefaultsFalse()
        {
            var obj = new GameObject("FiveStagesTest");
            var exercise = obj.AddComponent<FiveStagesTimelineExercise>();

            Assert.IsFalse(exercise.AllStagesVisited);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Rule of Three Tests

        [Test]
        public void RuleOfThreeExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("RuleOfThreeTest");
            var exercise = obj.AddComponent<RuleOfThreeExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(RuleOfThreeExercise.ExercisePhase.Explanation, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void RuleOfThreeExercise_IdentifiedCountStartsAtZero()
        {
            var obj = new GameObject("RuleOfThreeTest");
            var exercise = obj.AddComponent<RuleOfThreeExercise>();

            Assert.AreEqual(0, exercise.IdentifiedCount);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region De Becker Signals Tests

        [Test]
        public void DeBeckerSignalsExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("DeBeckerTest");
            var exercise = obj.AddComponent<DeBeckerSignalsExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(DeBeckerSignalsExercise.ExercisePhase.SignalDemos, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void DeBeckerSignalsExercise_HasAllSevenSignals()
        {
            var obj = new GameObject("DeBeckerTest");
            var exercise = obj.AddComponent<DeBeckerSignalsExercise>();

            Assert.GreaterOrEqual(exercise.SignalCount, 7);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Fence Position Tests

        [Test]
        public void FencePositionExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("FenceTest");
            var exercise = obj.AddComponent<FencePositionExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(FencePositionExercise.ExercisePhase.StaticHold, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void FencePositionExercise_CorrectHoldTimeStartsAtZero()
        {
            var obj = new GameObject("FenceTest");
            var exercise = obj.AddComponent<FencePositionExercise>();

            Assert.AreEqual(0f, exercise.CorrectHoldTime);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Distance Management Tests

        [Test]
        public void DistanceManagementExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("DistanceTest");
            var exercise = obj.AddComponent<DistanceManagementExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(0, exercise.RoundsCompleted);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void DistanceManagementExercise_ZoneBoundariesAreValid()
        {
            var obj = new GameObject("DistanceTest");
            var exercise = obj.AddComponent<DistanceManagementExercise>();

            var (interview, reactional, danger) = exercise.GetZoneBoundaries();

            Assert.Greater(interview, reactional);
            Assert.Greater(reactional, danger);
            Assert.Greater(danger, 0);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Tueller Drill Tests

        [Test]
        public void TuellerDrillExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("TuellerTest");
            var exercise = obj.AddComponent<TuellerDrillExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(TuellerDrillExercise.DrillPhase.Observation, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void TuellerDrillExercise_TuellerDistanceIsCorrect()
        {
            var obj = new GameObject("TuellerTest");
            var exercise = obj.AddComponent<TuellerDrillExercise>();

            // 21 feet = approximately 6.4 meters
            Assert.GreaterOrEqual(exercise.TuellerDistanceMeters, 6f);
            Assert.LessOrEqual(exercise.TuellerDistanceMeters, 7f);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void TuellerDrillExercise_ChargeTimeIs1Point5Seconds()
        {
            var obj = new GameObject("TuellerTest");
            var exercise = obj.AddComponent<TuellerDrillExercise>();

            Assert.AreEqual(1.5f, exercise.ExpectedChargeTime);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Get Off the Line Tests

        [Test]
        public void GetOffTheLineExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("GetOffLineTest");
            var exercise = obj.AddComponent<GetOffTheLineExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(GetOffTheLineExercise.MovementPhase.BasicLateral, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void GetOffTheLineExercise_IsNotActiveInitially()
        {
            var obj = new GameObject("GetOffLineTest");
            var exercise = obj.AddComponent<GetOffTheLineExercise>();

            Assert.IsFalse(exercise.IsAttemptActive);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Verbal Playlist Tests

        [Test]
        public void VerbalPlaylistExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("VerbalTest");
            var exercise = obj.AddComponent<VerbalPlaylistExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(VerbalPlaylistExercise.VerbalPhase.DeEscalation, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void VerbalPlaylistExercise_CountersStartAtZero()
        {
            var obj = new GameObject("VerbalTest");
            var exercise = obj.AddComponent<VerbalPlaylistExercise>();

            Assert.AreEqual(0, exercise.CorrectPhrases);
            Assert.AreEqual(0, exercise.IncorrectPhrases);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Volume Without Anger Tests

        [Test]
        public void VolumeWithoutAngerExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("VolumeTest");
            var exercise = obj.AddComponent<VolumeWithoutAngerExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(0, exercise.CurrentVolumeLevel);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void VolumeWithoutAngerExercise_IsNotRecordingInitially()
        {
            var obj = new GameObject("VolumeTest");
            var exercise = obj.AddComponent<VolumeWithoutAngerExercise>();

            Assert.IsFalse(exercise.IsRecording);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Training Dummy Tests

        [Test]
        public void TrainingDummy_CreatesSuccessfully()
        {
            var obj = new GameObject("DummyTest");
            var dummy = obj.AddComponent<TrainingDummy>();

            Assert.IsNotNull(dummy);
            Assert.IsFalse(dummy.IsRecovering);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Palm Strike Tests

        [Test]
        public void PalmStrikeExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("PalmStrikeTest");
            var exercise = obj.AddComponent<PalmStrikeExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(PalmStrikeExercise.StrikePhase.FormIntro, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void PalmStrikeExercise_StrikeCountStartsAtZero()
        {
            var obj = new GameObject("PalmStrikeTest");
            var exercise = obj.AddComponent<PalmStrikeExercise>();

            Assert.AreEqual(0, exercise.CurrentStrikeCount);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Stress Effect Controllers Tests

        [Test]
        public void TunnelVisionController_CreatesSuccessfully()
        {
            var obj = new GameObject("TunnelVisionTest");
            var controller = obj.AddComponent<TunnelVisionController>();

            Assert.IsNotNull(TunnelVisionController.Instance);
            Assert.AreEqual(0f, controller.Intensity);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void StressResponseSimulator_CreatesSuccessfully()
        {
            var obj = new GameObject("StressTest");
            var simulator = obj.AddComponent<StressResponseSimulator>();

            Assert.IsNotNull(StressResponseSimulator.Instance);
            Assert.AreEqual(0f, simulator.StressLevel);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Stress Inoculation Tests

        [Test]
        public void StressInoculationDrillExercise_CreatesSuccessfully()
        {
            var obj = new GameObject("StressInoculationTest");
            var exercise = obj.AddComponent<StressInoculationDrillExercise>();

            Assert.IsNotNull(exercise);
            Assert.AreEqual(StressInoculationDrillExercise.DrillPhase.Warmup, exercise.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void StressInoculationDrillExercise_TaskCountsStartAtZero()
        {
            var obj = new GameObject("StressInoculationTest");
            var exercise = obj.AddComponent<StressInoculationDrillExercise>();

            Assert.AreEqual(0, exercise.TasksCompleted);
            Assert.AreEqual(0, exercise.TasksFailed);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Module Tests

        [Test]
        public void Module1SituationalAwareness_CreatesSuccessfully()
        {
            var obj = new GameObject("Module1Test");
            var module = obj.AddComponent<Module1SituationalAwareness>();

            Assert.IsNotNull(module);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void Module2CriminalPsychology_CreatesSuccessfully()
        {
            var obj = new GameObject("Module2Test");
            var module = obj.AddComponent<Module2CriminalPsychology>();

            Assert.IsNotNull(module);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void Module3VerbalPhysical_CreatesSuccessfully()
        {
            var obj = new GameObject("Module3Test");
            var module = obj.AddComponent<Module3VerbalPhysical>();

            Assert.IsNotNull(module);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void Module4PhysicalDefense_CreatesSuccessfully()
        {
            var obj = new GameObject("Module4Test");
            var module = obj.AddComponent<Module4PhysicalDefense>();

            Assert.IsNotNull(module);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void Module5MentalPreparedness_CreatesSuccessfully()
        {
            var obj = new GameObject("Module5Test");
            var module = obj.AddComponent<Module5MentalPreparedness>();

            Assert.IsNotNull(module);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Content Warning Screen Tests

        [Test]
        public void ContentWarningScreen_CreatesSuccessfully()
        {
            var obj = new GameObject("ContentWarningTest");
            var screen = obj.AddComponent<ContentWarningScreen>();

            Assert.IsNotNull(screen);
            Assert.IsFalse(screen.IsShowing);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Fallback Panel Selector Tests

        [Test]
        public void FallbackPanelSelector_CreatesSuccessfully()
        {
            var obj = new GameObject("FallbackPanelTest");
            var selector = obj.AddComponent<FallbackPanelSelector>();

            Assert.IsNotNull(selector);
            Assert.IsFalse(selector.IsActive);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void FallbackPanelSelector_ActivateDeactivateWorks()
        {
            var obj = new GameObject("FallbackPanelTest");
            var selector = obj.AddComponent<FallbackPanelSelector>();

            Assert.IsFalse(selector.IsActive);

            selector.ActivateFallbackMode("Test");
            Assert.IsTrue(selector.IsActive);

            selector.DeactivateFallbackMode();
            Assert.IsFalse(selector.IsActive);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Feedback Sound Manager Tests

        [Test]
        public void FeedbackSoundManager_CreatesSuccessfully()
        {
            var obj = new GameObject("FeedbackSoundTest");
            var manager = obj.AddComponent<FeedbackSoundManager>();

            Assert.IsNotNull(manager);
            Assert.IsNotNull(FeedbackSoundManager.Instance);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Environmental Audio Manager Tests

        [Test]
        public void EnvironmentalAudioManager_CreatesSuccessfully()
        {
            var obj = new GameObject("EnvAudioTest");
            var manager = obj.AddComponent<EnvironmentalAudioManager>();

            Assert.IsNotNull(manager);
            Assert.IsNotNull(EnvironmentalAudioManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void EnvironmentalAudioManager_StartStopWorks()
        {
            var obj = new GameObject("EnvAudioTest");
            var manager = obj.AddComponent<EnvironmentalAudioManager>();

            Assert.IsFalse(manager.IsPlaying);

            manager.StartAmbience();
            Assert.IsTrue(manager.IsPlaying);

            manager.StopAmbience();
            Assert.IsFalse(manager.IsPlaying);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Tutorial Door Tests

        [Test]
        public void TutorialDoor_CreatesSuccessfully()
        {
            var obj = new GameObject("TutorialDoorTest");
            var door = obj.AddComponent<TutorialDoor>();

            Assert.IsNotNull(door);
            Assert.IsFalse(door.IsUnlocked);
            Assert.IsFalse(door.IsCompleted);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void TutorialDoor_SetStateWorks()
        {
            var obj = new GameObject("TutorialDoorTest");
            var door = obj.AddComponent<TutorialDoor>();

            door.SetState(true, false, 0f);
            Assert.IsTrue(door.IsUnlocked);
            Assert.IsFalse(door.IsCompleted);

            door.SetState(true, true, 85f);
            Assert.IsTrue(door.IsCompleted);
            Assert.AreEqual(85f, door.Score);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void TutorialDoor_SetModuleIndexWorks()
        {
            var obj = new GameObject("TutorialDoorTest");
            var door = obj.AddComponent<TutorialDoor>();

            door.SetModuleIndex(2);
            Assert.AreEqual(2, door.ModuleIndex);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Tutorial Hub Setup Tests

        [Test]
        public void TutorialHubSetup_CreatesSuccessfully()
        {
            var obj = new GameObject("TutorialHubSetupTest");
            var setup = obj.AddComponent<TutorialHubSetup>();

            Assert.IsNotNull(setup);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void TutorialHubSetup_CreatesDoors()
        {
            var obj = new GameObject("TutorialHubSetupTest");
            var setup = obj.AddComponent<TutorialHubSetup>();

            setup.SetupDoors();
            var doors = setup.GetDoors();

            Assert.IsNotNull(doors);
            Assert.AreEqual(5, doors.Length);

            // Verify each door has correct module index
            for (int i = 0; i < 5; i++)
            {
                Assert.IsNotNull(doors[i]);
                Assert.AreEqual(i, doors[i].ModuleIndex);
            }

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Scene Lighting Setup Tests

        [Test]
        public void SceneLightingSetup_CreatesSuccessfully()
        {
            var obj = new GameObject("SceneLightingTest");
            var lighting = obj.AddComponent<SceneLightingSetup>();

            Assert.IsNotNull(lighting);
            Assert.IsNotNull(SceneLightingSetup.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void SceneLightingSetup_TimeOfDayPresetsWork()
        {
            var obj = new GameObject("SceneLightingTest");
            var lighting = obj.AddComponent<SceneLightingSetup>();

            lighting.ApplyTimeOfDayPreset(SceneLightingSetup.TimeOfDayPreset.Morning);
            Assert.AreEqual(SceneLightingSetup.TimeOfDayPreset.Morning, lighting.CurrentPreset);

            lighting.ApplyTimeOfDayPreset(SceneLightingSetup.TimeOfDayPreset.Evening);
            Assert.AreEqual(SceneLightingSetup.TimeOfDayPreset.Evening, lighting.CurrentPreset);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Tueller Voice Commands Tests

        [Test]
        public void TuellerVoiceCommands_CreatesSuccessfully()
        {
            var obj = new GameObject("TuellerVoiceTest");
            var commands = obj.AddComponent<TuellerVoiceCommands>();

            Assert.IsNotNull(commands);
            Assert.IsNotNull(TuellerVoiceCommands.Instance);
            Assert.IsFalse(commands.IsContextActive);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void TuellerVoiceCommands_ContextActivationWorks()
        {
            var obj = new GameObject("TuellerVoiceTest");
            var commands = obj.AddComponent<TuellerVoiceCommands>();

            Assert.IsFalse(commands.IsContextActive);

            commands.ActivateContext();
            Assert.IsTrue(commands.IsContextActive);

            commands.DeactivateContext();
            Assert.IsFalse(commands.IsContextActive);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void TuellerVoiceCommands_SensitivityClamps()
        {
            var obj = new GameObject("TuellerVoiceTest");
            var commands = obj.AddComponent<TuellerVoiceCommands>();

            commands.Sensitivity = 0.5f;
            Assert.AreEqual(0.5f, commands.Sensitivity);

            commands.Sensitivity = 1.5f;
            Assert.AreEqual(1f, commands.Sensitivity);

            commands.Sensitivity = -0.5f;
            Assert.AreEqual(0f, commands.Sensitivity);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region Subtitle Manager Accessibility Tests

        [Test]
        public void SubtitleManager_CreatesSuccessfully()
        {
            var obj = new GameObject("SubtitleManagerTest");
            var manager = obj.AddComponent<SubtitleManager>();

            Assert.IsNotNull(manager);
            Assert.IsNotNull(SubtitleManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void SubtitleManager_TextSizeSettingWorks()
        {
            var obj = new GameObject("SubtitleManagerTest");
            var manager = obj.AddComponent<SubtitleManager>();

            manager.SetTextSize(0); // Small
            Assert.AreEqual(0, manager.CurrentTextSize);

            manager.SetTextSize(1); // Medium
            Assert.AreEqual(1, manager.CurrentTextSize);

            manager.SetTextSize(2); // Large
            Assert.AreEqual(2, manager.CurrentTextSize);

            // Test clamping
            manager.SetTextSize(5);
            Assert.AreEqual(2, manager.CurrentTextSize);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void SubtitleManager_ColorBlindModeWorks()
        {
            var obj = new GameObject("SubtitleManagerTest");
            var manager = obj.AddComponent<SubtitleManager>();

            Assert.IsFalse(manager.IsColorBlindModeEnabled);

            manager.SetColorBlindMode(true);
            Assert.IsTrue(manager.IsColorBlindModeEnabled);

            manager.SetColorBlindMode(false);
            Assert.IsFalse(manager.IsColorBlindModeEnabled);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void SubtitleManager_SpeakerIconsSettingWorks()
        {
            var obj = new GameObject("SubtitleManagerTest");
            var manager = obj.AddComponent<SubtitleManager>();

            manager.SetShowSpeakerIcons(true);
            Assert.IsTrue(manager.AreIconsEnabled);

            manager.SetShowSpeakerIcons(false);
            Assert.IsFalse(manager.AreIconsEnabled);

            Object.DestroyImmediate(obj);
        }

        #endregion
    }
}
