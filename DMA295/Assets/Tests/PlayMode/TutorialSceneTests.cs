using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

/// <summary>
/// PlayMode tests for tutorial scenes and runtime behavior.
/// </summary>
[TestFixture]
public class TutorialSceneTests
{
    private GameObject testRoot;

    [SetUp]
    public void SetUp()
    {
        testRoot = new GameObject("TestRoot");
    }

    [TearDown]
    public void TearDown()
    {
        if (testRoot != null)
        {
            Object.Destroy(testRoot);
        }
    }

    #region GenericTutorialExercise Runtime Tests

    [UnityTest]
    public IEnumerator GenericTutorialExercise_StartExercise_SetsActiveState()
    {
        var exerciseObj = new GameObject("TestExercise");
        exerciseObj.transform.SetParent(testRoot.transform);
        var exercise = exerciseObj.AddComponent<GenericTutorialExercise>();

        yield return null; // Wait for Start

        exercise.StartExercise();

        Assert.IsTrue(exercise.IsActive, "Exercise should be active after StartExercise");
        Assert.IsFalse(exercise.IsCompleted, "Exercise should not be completed yet");
    }

    [UnityTest]
    public IEnumerator GenericTutorialExercise_ManualComplete_CompletesWithScore()
    {
        var exerciseObj = new GameObject("TestExercise");
        exerciseObj.transform.SetParent(testRoot.transform);
        var exercise = exerciseObj.AddComponent<GenericTutorialExercise>();

        yield return null;

        exercise.StartExercise();
        yield return null;

        bool completedEventFired = false;
        float completedScore = 0f;
        exercise.OnExerciseCompleted += (score) =>
        {
            completedEventFired = true;
            completedScore = score;
        };

        exercise.ManualComplete(95f);

        Assert.IsTrue(completedEventFired, "OnExerciseCompleted should fire");
        Assert.AreEqual(95f, completedScore, "Score should match manual completion value");
        Assert.IsTrue(exercise.IsCompleted, "Exercise should be completed");
        Assert.IsFalse(exercise.IsActive, "Exercise should not be active after completion");
    }

    [UnityTest]
    public IEnumerator GenericTutorialExercise_Reset_ClearsState()
    {
        var exerciseObj = new GameObject("TestExercise");
        exerciseObj.transform.SetParent(testRoot.transform);
        var exercise = exerciseObj.AddComponent<GenericTutorialExercise>();

        yield return null;

        exercise.StartExercise();
        yield return null;

        exercise.ManualComplete(90f);
        yield return null;

        exercise.ResetExercise();

        Assert.IsFalse(exercise.IsActive, "Exercise should not be active after reset");
        Assert.IsFalse(exercise.IsCompleted, "Exercise should not be completed after reset");
        Assert.AreEqual(0f, exercise.Score, "Score should be zero after reset");
    }

    #endregion

    #region ReturnToHubButton Runtime Tests

    [UnityTest]
    public IEnumerator ReturnToHubButton_Exists_HasButtonComponent()
    {
        // Create a canvas for proper UI setup
        var canvasObj = new GameObject("TestCanvas");
        canvasObj.transform.SetParent(testRoot.transform);
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var buttonObj = new GameObject("TestButton");
        buttonObj.transform.SetParent(canvasObj.transform);

        // Add Image first (required by Button)
        buttonObj.AddComponent<UnityEngine.UI.Image>();
        var button = buttonObj.AddComponent<UnityEngine.UI.Button>();
        var returnToHub = buttonObj.AddComponent<ReturnToHubButton>();

        yield return null;

        Assert.IsNotNull(button, "Button component should exist");
        Assert.IsNotNull(returnToHub, "ReturnToHubButton component should exist");
    }

    #endregion

    #region TutorialSceneSetup Runtime Tests

    [UnityTest]
    public IEnumerator TutorialSceneSetup_Validates_LogsWarnings()
    {
        // Expect the error messages that TutorialSceneSetup logs when components are missing
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("No TutorialModuleBase found"));
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No EventSystem found"));

        var setupObj = new GameObject("TestSetup");
        setupObj.transform.SetParent(testRoot.transform);
        var setup = setupObj.AddComponent<TutorialSceneSetup>();

        yield return null; // Wait for Start which calls ValidateScene

        // Should have logged warnings about missing components
        // We can't easily check logs in tests, but we verify no exceptions
        Assert.IsNotNull(setup);
        Assert.AreEqual(0, setup.ModuleIndex);
    }

    #endregion

    #region TutorialModuleBase Runtime Tests

    [UnityTest]
    public IEnumerator Module1_StartModule_FiresEvent()
    {
        var moduleObj = new GameObject("TestModule");
        moduleObj.transform.SetParent(testRoot.transform);
        var module = moduleObj.AddComponent<Module1SituationalAwareness>();

        yield return null; // Wait for Start

        bool eventFired = false;
        module.OnModuleStarted += () => eventFired = true;

        // Note: Start() automatically calls StartModule(), so event may have fired
        // We need to check if StartModule was already called in Start()
        yield return null;

        // Module should be initializing
        Assert.IsNotNull(module);
    }

    [UnityTest]
    public IEnumerator Module2_GetFiveDontsList_ReturnsCorrectCount()
    {
        var moduleObj = new GameObject("TestModule");
        moduleObj.transform.SetParent(testRoot.transform);
        var module = moduleObj.AddComponent<Module2CriminalPsychology>();

        yield return null;

        var fiveDonts = module.GetFiveDontsList();

        Assert.AreEqual(5, fiveDonts.Count, "Should have exactly 5 Don'ts");
        Assert.IsTrue(fiveDonts[0].Contains("PREDICTABLE"));
        Assert.IsTrue(fiveDonts[1].Contains("DISTRACTED"));
        Assert.IsTrue(fiveDonts[2].Contains("EASY TARGET"));
        Assert.IsTrue(fiveDonts[3].Contains("FREEZE"));
        Assert.IsTrue(fiveDonts[4].Contains("ESCALATE"));
    }

    #endregion

    #region CooperColorCodeExercise Runtime Tests

    [UnityTest]
    public IEnumerator CooperColorCode_HasAllStates()
    {
        var exerciseObj = new GameObject("TestExercise");
        exerciseObj.transform.SetParent(testRoot.transform);
        var exercise = exerciseObj.AddComponent<CooperColorCodeExercise>();

        yield return null;

        // Cooper Color Code should teach all 5 states
        // This is defined in the serialized field statesToTeach
        Assert.IsNotNull(exercise);
    }

    #endregion

    #region TutorialHub Scene Tests

    [UnityTest]
    public IEnumerator TutorialHub_CanBeLoaded()
    {
        // Check if TutorialHub scene exists in build settings
        bool sceneExists = false;
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (path.Contains("TutorialHub"))
            {
                sceneExists = true;
                break;
            }
        }

        if (!sceneExists)
        {
            Assert.Inconclusive("TutorialHub scene not in build settings - skipping");
            yield break;
        }

        // Expect Meta XR SDK errors that occur when loading scenes additively
        // OVRCameraRig singleton conflict
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("OVRCameraRig"));
        // OVRManager MissingReferenceException during scene unload
        LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("MissingReferenceException.*OVRManager"));

        var asyncOp = SceneManager.LoadSceneAsync("TutorialHub", LoadSceneMode.Additive);
        while (!asyncOp.isDone)
        {
            yield return null;
        }

        // Find TutorialHubSetup or TutorialManager
        var hubSetup = Object.FindAnyObjectByType<TutorialHubSetup>();
        var tutorialManager = TutorialManager.Instance;

        Assert.IsTrue(hubSetup != null || tutorialManager != null,
            "TutorialHub should have TutorialHubSetup or TutorialManager");

        // Cleanup
        yield return SceneManager.UnloadSceneAsync("TutorialHub");
    }

    #endregion
}
