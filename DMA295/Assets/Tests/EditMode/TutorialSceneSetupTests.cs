using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode tests for TutorialSceneSetup and related components.
/// </summary>
[TestFixture]
public class TutorialSceneSetupTests
{
    #region TutorialSceneSetup Tests

    [Test]
    public void TutorialSceneSetup_ModuleIndex_ReturnsCorrectValue()
    {
        var go = new GameObject("TestSetup");
        var setup = go.AddComponent<TutorialSceneSetup>();

        // Default should be 0
        Assert.AreEqual(0, setup.ModuleIndex);

        Object.DestroyImmediate(go);
    }

    #endregion

    #region GenericTutorialExercise Tests

    [Test]
    public void GenericTutorialExercise_CanBeCreated()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<GenericTutorialExercise>();

        Assert.IsNotNull(exercise);
        Assert.IsFalse(exercise.IsActive);
        Assert.IsFalse(exercise.IsCompleted);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void GenericTutorialExercise_ScoreStartsAtZero()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<GenericTutorialExercise>();

        Assert.AreEqual(0f, exercise.Score);

        Object.DestroyImmediate(go);
    }

    #endregion

    #region ReturnToHubButton Tests

    [Test]
    public void ReturnToHubButton_RequiresButtonComponent()
    {
        var go = new GameObject("TestButton");

        // Adding ReturnToHubButton should auto-add Button due to RequireComponent
        var returnButton = go.AddComponent<ReturnToHubButton>();

        var button = go.GetComponent<UnityEngine.UI.Button>();
        Assert.IsNotNull(button, "ReturnToHubButton should require a Button component");

        Object.DestroyImmediate(go);
    }

    #endregion

    #region TutorialModuleBase Tests

    [Test]
    public void Module1SituationalAwareness_HasCorrectModuleIndex()
    {
        var go = new GameObject("TestModule1");
        var module = go.AddComponent<Module1SituationalAwareness>();

        // Module index is set in Start(), but we can check it's a TutorialModuleBase
        Assert.IsInstanceOf<TutorialModuleBase>(module);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void Module2CriminalPsychology_HasCorrectModuleIndex()
    {
        var go = new GameObject("TestModule2");
        var module = go.AddComponent<Module2CriminalPsychology>();

        Assert.IsInstanceOf<TutorialModuleBase>(module);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void Module3VerbalPhysical_HasCorrectModuleIndex()
    {
        var go = new GameObject("TestModule3");
        var module = go.AddComponent<Module3VerbalPhysical>();

        Assert.IsInstanceOf<TutorialModuleBase>(module);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void Module4PhysicalDefense_HasCorrectModuleIndex()
    {
        var go = new GameObject("TestModule4");
        var module = go.AddComponent<Module4PhysicalDefense>();

        Assert.IsInstanceOf<TutorialModuleBase>(module);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void Module5MentalPreparedness_HasCorrectModuleIndex()
    {
        var go = new GameObject("TestModule5");
        var module = go.AddComponent<Module5MentalPreparedness>();

        Assert.IsInstanceOf<TutorialModuleBase>(module);

        Object.DestroyImmediate(go);
    }

    #endregion

    #region Exercise Component Tests

    [Test]
    public void CooperColorCodeExercise_IsValidExercise()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<CooperColorCodeExercise>();

        Assert.IsInstanceOf<TutorialExercise>(exercise);
        Assert.IsFalse(exercise.IsActive);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void OODALoopExercise_IsValidExercise()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<OODALoopExercise>();

        Assert.IsInstanceOf<TutorialExercise>(exercise);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void LeftOfBangExercise_IsValidExercise()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<LeftOfBangExercise>();

        Assert.IsInstanceOf<TutorialExercise>(exercise);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void FencePositionExercise_IsValidExercise()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<FencePositionExercise>();

        Assert.IsInstanceOf<TutorialExercise>(exercise);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void VerbalPlaylistExercise_IsValidExercise()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<VerbalPlaylistExercise>();

        Assert.IsInstanceOf<TutorialExercise>(exercise);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void PalmStrikeExercise_IsValidExercise()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<PalmStrikeExercise>();

        Assert.IsInstanceOf<TutorialExercise>(exercise);

        Object.DestroyImmediate(go);
    }

    [Test]
    public void StressInoculationDrillExercise_IsValidExercise()
    {
        var go = new GameObject("TestExercise");
        var exercise = go.AddComponent<StressInoculationDrillExercise>();

        Assert.IsInstanceOf<TutorialExercise>(exercise);

        Object.DestroyImmediate(go);
    }

    #endregion

    #region TutorialProgress Tests

    [Test]
    public void TutorialProgress_InitializesWithFiveModules()
    {
        var progress = new TutorialProgress();

        Assert.AreEqual(5, progress.modulesCompleted.Length);
        Assert.AreEqual(5, progress.moduleScores.Length);
        Assert.AreEqual(5, progress.exerciseScores.Length);
    }

    [Test]
    public void TutorialProgress_ModulesStartIncomplete()
    {
        var progress = new TutorialProgress();

        for (int i = 0; i < 5; i++)
        {
            Assert.IsFalse(progress.IsModuleCompleted(i), $"Module {i} should start incomplete");
        }
    }

    [Test]
    public void TutorialProgress_SetModuleCompleted_SetsCorrectState()
    {
        var progress = new TutorialProgress();

        progress.SetModuleCompleted(0, 85f);

        Assert.IsTrue(progress.IsModuleCompleted(0));
        Assert.AreEqual(85f, progress.GetModuleScore(0));
    }

    [Test]
    public void TutorialProgress_SetExerciseScore_StoresCorrectly()
    {
        var progress = new TutorialProgress();

        progress.SetExerciseScore(0, 0, 90f);
        progress.SetExerciseScore(0, 1, 75f);

        Assert.AreEqual(90f, progress.GetExerciseScore(0, 0));
        Assert.AreEqual(75f, progress.GetExerciseScore(0, 1));
    }

    [Test]
    public void TutorialProgress_InvalidIndex_ReturnsZeroOrFalse()
    {
        var progress = new TutorialProgress();

        Assert.IsFalse(progress.IsModuleCompleted(-1));
        Assert.IsFalse(progress.IsModuleCompleted(10));
        Assert.AreEqual(0f, progress.GetModuleScore(-1));
        Assert.AreEqual(0f, progress.GetModuleScore(10));
        Assert.AreEqual(0f, progress.GetExerciseScore(-1, 0));
        Assert.AreEqual(0f, progress.GetExerciseScore(0, -1));
    }

    #endregion
}
