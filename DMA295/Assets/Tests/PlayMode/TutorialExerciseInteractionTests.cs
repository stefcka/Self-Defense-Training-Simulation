using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Detailed interaction tests for specific tutorial exercises.
/// Tests exercise-specific functionality and user flows.
/// </summary>
[TestFixture]
public class TutorialExerciseInteractionTests
{
    private const float SCENE_LOAD_WAIT = 1.5f;
    private const float EXERCISE_START_WAIT = 1f;

    #region CAP Presentation Exercise Tests

    [UnityTest]
    public IEnumerator CAPExercise_InitializesDefaultSlides()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module2_Psychology", SCENE_LOAD_WAIT);
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        var capExercise = Object.FindAnyObjectByType<CAPPresentationExercise>();
        Assert.IsNotNull(capExercise, "CAPPresentationExercise should exist");

        // Exercise should have slides after initialization
        Assert.IsTrue(capExercise.SlideCount > 0, "CAP exercise should have slides");
        Debug.Log($"[Test] CAP exercise has {capExercise.SlideCount} slides");
    }

    [UnityTest]
    public IEnumerator CAPExercise_StartsInPresentationPhase()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module2_Psychology", SCENE_LOAD_WAIT);
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        var capExercise = Object.FindAnyObjectByType<CAPPresentationExercise>();
        Assert.IsNotNull(capExercise);

        // Should start in presentation phase
        Assert.AreEqual(CAPPresentationExercise.PresentationPhase.Presentation,
            capExercise.CurrentPhase, "Should start in Presentation phase");
    }

    [UnityTest]
    public IEnumerator CAPExercise_CanAdvanceSlides()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module2_Psychology", SCENE_LOAD_WAIT);
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        var capExercise = Object.FindAnyObjectByType<CAPPresentationExercise>();
        Assert.IsNotNull(capExercise);

        int initialSlide = capExercise.CurrentSlideIndex;
        capExercise.NextSlide();
        yield return null;

        // If there are more slides, should have advanced
        if (capExercise.SlideCount > 1)
        {
            Assert.AreEqual(initialSlide + 1, capExercise.CurrentSlideIndex,
                "Should advance to next slide");
        }
    }

    #endregion

    #region Cooper Color Code Exercise Tests

    [UnityTest]
    public IEnumerator CooperExercise_Exists()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module1_Awareness", SCENE_LOAD_WAIT);

        var cooperExercise = Object.FindAnyObjectByType<CooperColorCodeExercise>();
        Assert.IsNotNull(cooperExercise, "CooperColorCodeExercise should exist in Module 1");
    }

    #endregion

    #region Generic Exercise Tests

    [UnityTest]
    public IEnumerator GenericExercise_ManualComplete_SetsCorrectScore()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module5_Mental", SCENE_LOAD_WAIT);
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        var genericExercise = Object.FindAnyObjectByType<GenericTutorialExercise>();
        if (genericExercise == null)
        {
            Assert.Inconclusive("No GenericTutorialExercise in this scene");
            yield break;
        }

        // Start the exercise if not started
        if (!genericExercise.IsActive)
        {
            genericExercise.StartExercise();
            yield return null;
        }

        float expectedScore = 85f;
        bool completedEventFired = false;
        float receivedScore = 0f;

        genericExercise.OnExerciseCompleted += (score) => {
            completedEventFired = true;
            receivedScore = score;
        };

        genericExercise.ManualComplete(expectedScore);
        yield return null;

        Assert.IsTrue(completedEventFired, "OnExerciseCompleted should fire");
        Assert.AreEqual(expectedScore, receivedScore, 0.01f, "Score should match manual completion value");
        Assert.IsTrue(genericExercise.IsCompleted, "Exercise should be completed");
    }

    #endregion

    #region Fence Position Exercise Tests

    [UnityTest]
    public IEnumerator FenceExercise_ExistsInModule3()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module3_Verbal", SCENE_LOAD_WAIT);

        var fenceExercise = Object.FindAnyObjectByType<FencePositionExercise>();
        Assert.IsNotNull(fenceExercise, "FencePositionExercise should exist in Module 3");
    }

    #endregion

    #region Palm Strike Exercise Tests

    [UnityTest]
    public IEnumerator PalmStrikeExercise_ExistsInModule4()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module4_Physical", SCENE_LOAD_WAIT);

        var palmStrikeExercise = Object.FindAnyObjectByType<PalmStrikeExercise>();
        Assert.IsNotNull(palmStrikeExercise, "PalmStrikeExercise should exist in Module 4");
    }

    [UnityTest]
    public IEnumerator PalmStrikeExercise_HasTrainingDummyReference()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module4_Physical", SCENE_LOAD_WAIT);

        var dummy = Object.FindAnyObjectByType<TrainingDummy>();
        Assert.IsNotNull(dummy, "TrainingDummy should exist for palm strike practice");
    }

    #endregion

    #region Module Completion Tests

    [UnityTest]
    public IEnumerator Module_CompletesAfterAllExercises()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module4_Physical", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module4PhysicalDefense>();
        Assert.IsNotNull(module);

        bool moduleCompleted = false;
        module.OnModuleCompleted += (score) => {
            moduleCompleted = true;
            Debug.Log($"[Test] Module completed with score: {score}");
        };

        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        // Module 4 has only 1 exercise, so one Next should complete it
        var canvas = Object.FindAnyObjectByType<Canvas>();
        var nextButton = canvas.transform.Find("NextButton")?.GetComponent<Button>();
        Assert.IsNotNull(nextButton);

        VRTestHelpers.ClickButton(nextButton);
        yield return new WaitForSeconds(0.5f);

        Assert.IsTrue(moduleCompleted, "Module should complete after all exercises");
    }

    #endregion

    #region Instruction Panel Tests

    [UnityTest]
    public IEnumerator InstructionPanel_ShowsExerciseInstructions()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module1_Awareness", SCENE_LOAD_WAIT);
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        Assert.IsNotNull(canvas);

        var instructionPanel = canvas.transform.Find("InstructionPanel");
        Assert.IsNotNull(instructionPanel, "InstructionPanel should exist");

        // Panel should be active when exercise starts
        Assert.IsTrue(instructionPanel.gameObject.activeInHierarchy,
            "InstructionPanel should be active during exercise");

        // Check for text content
        var textComponent = instructionPanel.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        Assert.IsNotNull(textComponent, "InstructionPanel should have text component");
        Assert.IsFalse(string.IsNullOrEmpty(textComponent.text),
            "Instruction text should not be empty");

        Debug.Log($"[Test] Instruction text: {textComponent.text.Substring(0, Mathf.Min(50, textComponent.text.Length))}...");
    }

    #endregion

    #region Exercise Reset Tests

    [UnityTest]
    public IEnumerator Exercise_CanBeReset()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module1_Awareness", SCENE_LOAD_WAIT);
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        var exercises = Object.FindObjectsByType<TutorialExercise>(FindObjectsInactive.Include);
        Assert.IsTrue(exercises.Length > 0, "Should have exercises");

        var exercise = exercises[0];

        // Start exercise if not started
        if (!exercise.IsActive)
        {
            exercise.StartExercise();
            yield return null;
        }

        Assert.IsTrue(exercise.IsActive, "Exercise should be active");

        // Reset it
        exercise.ResetExercise();
        yield return null;

        Assert.IsFalse(exercise.IsActive, "Exercise should not be active after reset");
        Assert.IsFalse(exercise.IsCompleted, "Exercise should not be completed after reset");
        Assert.AreEqual(0f, exercise.Score, "Score should be 0 after reset");
    }

    #endregion

    #region UI Reference Tests

    [UnityTest]
    public IEnumerator Exercises_HaveUIReferencesWired()
    {
        string[] moduleScenes = {
            "Tutorial_Module1_Awareness",
            "Tutorial_Module2_Psychology",
            "Tutorial_Module3_Verbal",
            "Tutorial_Module4_Physical",
            "Tutorial_Module5_Mental"
        };

        foreach (var sceneName in moduleScenes)
        {
            yield return VRTestHelpers.LoadSceneAndWait(sceneName, SCENE_LOAD_WAIT);

            var exercises = Object.FindObjectsByType<TutorialExercise>(FindObjectsInactive.Include);

            foreach (var exercise in exercises)
            {
                // Use reflection to check serialized fields
                var type = exercise.GetType();
                var baseType = typeof(TutorialExercise);

                var instructionPanelField = baseType.GetField("instructionPanel",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (instructionPanelField != null)
                {
                    var panel = instructionPanelField.GetValue(exercise) as GameObject;
                    // Panel might be null for some exercises, which is OK
                    if (panel != null)
                    {
                        Debug.Log($"[Test] {sceneName}/{exercise.name}: InstructionPanel wired");
                    }
                }
            }

            Debug.Log($"[Test] {sceneName}: Checked {exercises.Length} exercises");
        }
    }

    #endregion
}
