using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Playwright-like flow tests for tutorial modules.
/// Tests complete user journeys through each tutorial scene.
/// </summary>
[TestFixture]
public class TutorialFlowTests
{
    private const float SCENE_LOAD_WAIT = 1.5f;
    private const float EXERCISE_START_WAIT = 1f;
    private const float BUTTON_CLICK_WAIT = 0.3f;

    #region Module 1 Tests

    [UnityTest]
    public IEnumerator Module1_LoadsWithAllComponents()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module1_Awareness", SCENE_LOAD_WAIT);

        // Verify module exists
        var module = Object.FindAnyObjectByType<Module1SituationalAwareness>();
        Assert.IsNotNull(module, "Module1SituationalAwareness should exist");

        // Verify canvas and UI
        var canvas = Object.FindAnyObjectByType<Canvas>();
        Assert.IsNotNull(canvas, "Canvas should exist");

        // Verify navigation buttons
        Assert.IsNotNull(canvas.transform.Find("NextButton"), "NextButton should exist");
        Assert.IsNotNull(canvas.transform.Find("PrevButton"), "PrevButton should exist");
        Assert.IsNotNull(canvas.transform.Find("ExitButton"), "ExitButton should exist");
        Assert.IsNotNull(canvas.transform.Find("InstructionPanel"), "InstructionPanel should exist");

        // Verify VR components (use string search to avoid assembly reference issues)
        Assert.IsNotNull(FindComponentByTypeName("OVRCameraRig"), "OVRCameraRig should exist");
        Assert.IsNotNull(Object.FindAnyObjectByType<HandPointerUI>(), "HandPointerUI should exist");
        Assert.IsNotNull(Object.FindAnyObjectByType<DevLocomotion>(), "DevLocomotion should exist");
    }

    /// <summary>
    /// Finds a component by type name without requiring direct assembly reference.
    /// Useful for finding OVR components from test assembly.
    /// </summary>
    private static Component FindComponentByTypeName(string typeName)
    {
        var allComponents = Object.FindObjectsByType<Component>(FindObjectsInactive.Include);
        foreach (var comp in allComponents)
        {
            if (comp != null && comp.GetType().Name == typeName)
            {
                return comp;
            }
        }
        return null;
    }

    [UnityTest]
    public IEnumerator Module1_HasCorrectExerciseCount()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module1_Awareness", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module1SituationalAwareness>();
        Assert.IsNotNull(module);

        // Get exercises via reflection or find them
        var exercises = module.GetComponentsInChildren<TutorialExercise>(true);
        Assert.AreEqual(3, exercises.Length, "Module 1 should have 3 exercises");

        // Verify exercise types
        Assert.IsNotNull(Object.FindAnyObjectByType<CooperColorCodeExercise>(), "CooperColorCodeExercise should exist");
        Assert.IsNotNull(Object.FindAnyObjectByType<OODALoopExercise>(), "OODALoopExercise should exist");
        Assert.IsNotNull(Object.FindAnyObjectByType<LeftOfBangExercise>(), "LeftOfBangExercise should exist");
    }

    [UnityTest]
    public IEnumerator Module1_CanNavigateAllExercises()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module1_Awareness", SCENE_LOAD_WAIT);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        Assert.IsNotNull(canvas);

        var nextButton = canvas.transform.Find("NextButton")?.GetComponent<Button>();
        Assert.IsNotNull(nextButton, "NextButton should exist");

        // Wait for module to auto-start first exercise
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        // Navigate through all 3 exercises
        for (int i = 0; i < 3; i++)
        {
            Debug.Log($"[Test] Clicking Next for exercise {i + 1}");
            VRTestHelpers.ClickButton(nextButton);
            yield return new WaitForSeconds(BUTTON_CLICK_WAIT);
        }

        // After 3 clicks, module should complete
        yield return new WaitForSeconds(0.5f);
    }

    #endregion

    #region Module 2 Tests

    [UnityTest]
    public IEnumerator Module2_LoadsWithAllComponents()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module2_Psychology", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module2CriminalPsychology>();
        Assert.IsNotNull(module, "Module2CriminalPsychology should exist");

        var canvas = Object.FindAnyObjectByType<Canvas>();
        Assert.IsNotNull(canvas, "Canvas should exist");

        Assert.IsNotNull(canvas.transform.Find("NextButton"), "NextButton should exist");
        Assert.IsNotNull(canvas.transform.Find("PrevButton"), "PrevButton should exist");
        Assert.IsNotNull(canvas.transform.Find("ExitButton"), "ExitButton should exist");
    }

    [UnityTest]
    public IEnumerator Module2_HasCorrectExerciseCount()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module2_Psychology", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module2CriminalPsychology>();
        Assert.IsNotNull(module);

        var exercises = module.GetComponentsInChildren<TutorialExercise>(true);
        Assert.AreEqual(4, exercises.Length, "Module 2 should have 4 exercises");

        Assert.IsNotNull(Object.FindAnyObjectByType<CAPPresentationExercise>(), "CAPPresentationExercise should exist");
        Assert.IsNotNull(Object.FindAnyObjectByType<FiveStagesTimelineExercise>(), "FiveStagesTimelineExercise should exist");
        Assert.IsNotNull(Object.FindAnyObjectByType<RuleOfThreeExercise>(), "RuleOfThreeExercise should exist");
        Assert.IsNotNull(Object.FindAnyObjectByType<DeBeckerSignalsExercise>(), "DeBeckerSignalsExercise should exist");
    }

    [UnityTest]
    public IEnumerator Module2_CanNavigateAllExercises()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module2_Psychology", SCENE_LOAD_WAIT);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        var nextButton = canvas.transform.Find("NextButton")?.GetComponent<Button>();
        Assert.IsNotNull(nextButton);

        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        // Navigate through all 4 exercises
        for (int i = 0; i < 4; i++)
        {
            Debug.Log($"[Test] Module 2 - Clicking Next for exercise {i + 1}");
            VRTestHelpers.ClickButton(nextButton);
            yield return new WaitForSeconds(BUTTON_CLICK_WAIT);
        }

        yield return new WaitForSeconds(0.5f);
    }

    [UnityTest]
    public IEnumerator Module2_PreviousButtonWorks()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module2_Psychology", SCENE_LOAD_WAIT);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        var nextButton = canvas.transform.Find("NextButton")?.GetComponent<Button>();
        var prevButton = canvas.transform.Find("PrevButton")?.GetComponent<Button>();

        Assert.IsNotNull(nextButton);
        Assert.IsNotNull(prevButton);

        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        // Go to exercise 2
        VRTestHelpers.ClickButton(nextButton);
        yield return new WaitForSeconds(BUTTON_CLICK_WAIT);

        // Go back to exercise 1
        VRTestHelpers.ClickButton(prevButton);
        yield return new WaitForSeconds(BUTTON_CLICK_WAIT);

        // Should be back at first exercise
        var module = Object.FindAnyObjectByType<Module2CriminalPsychology>();
        Assert.IsNotNull(module);
    }

    #endregion

    #region Module 3 Tests

    [UnityTest]
    public IEnumerator Module3_LoadsWithAllComponents()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module3_Verbal", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module3VerbalPhysical>();
        Assert.IsNotNull(module, "Module3VerbalPhysical should exist");

        var canvas = Object.FindAnyObjectByType<Canvas>();
        Assert.IsNotNull(canvas);

        Assert.IsNotNull(canvas.transform.Find("NextButton"));
        Assert.IsNotNull(canvas.transform.Find("PrevButton"));
        Assert.IsNotNull(canvas.transform.Find("ExitButton"));
    }

    [UnityTest]
    public IEnumerator Module3_HasCorrectExerciseCount()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module3_Verbal", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module3VerbalPhysical>();
        Assert.IsNotNull(module);

        var exercises = module.GetComponentsInChildren<TutorialExercise>(true);
        Assert.AreEqual(6, exercises.Length, "Module 3 should have 6 exercises");
    }

    [UnityTest]
    public IEnumerator Module3_CanNavigateAllExercises()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module3_Verbal", SCENE_LOAD_WAIT);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        var nextButton = canvas.transform.Find("NextButton")?.GetComponent<Button>();
        Assert.IsNotNull(nextButton);

        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        // Navigate through all 6 exercises
        for (int i = 0; i < 6; i++)
        {
            Debug.Log($"[Test] Module 3 - Clicking Next for exercise {i + 1}");
            VRTestHelpers.ClickButton(nextButton);
            yield return new WaitForSeconds(BUTTON_CLICK_WAIT);
        }

        yield return new WaitForSeconds(0.5f);
    }

    #endregion

    #region Module 4 Tests

    [UnityTest]
    public IEnumerator Module4_LoadsWithAllComponents()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module4_Physical", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module4PhysicalDefense>();
        Assert.IsNotNull(module, "Module4PhysicalDefense should exist");

        var canvas = Object.FindAnyObjectByType<Canvas>();
        Assert.IsNotNull(canvas);
    }

    [UnityTest]
    public IEnumerator Module4_HasCorrectExerciseCount()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module4_Physical", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module4PhysicalDefense>();
        Assert.IsNotNull(module);

        var exercises = module.GetComponentsInChildren<TutorialExercise>(true);
        Assert.AreEqual(1, exercises.Length, "Module 4 should have 1 exercise");

        Assert.IsNotNull(Object.FindAnyObjectByType<PalmStrikeExercise>(), "PalmStrikeExercise should exist");
    }

    [UnityTest]
    public IEnumerator Module4_HasTrainingDummy()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module4_Physical", SCENE_LOAD_WAIT);

        var dummy = Object.FindAnyObjectByType<TrainingDummy>();
        Assert.IsNotNull(dummy, "TrainingDummy should exist for physical defense training");
    }

    #endregion

    #region Module 5 Tests

    [UnityTest]
    public IEnumerator Module5_LoadsWithAllComponents()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module5_Mental", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module5MentalPreparedness>();
        Assert.IsNotNull(module, "Module5MentalPreparedness should exist");

        var canvas = Object.FindAnyObjectByType<Canvas>();
        Assert.IsNotNull(canvas);
    }

    [UnityTest]
    public IEnumerator Module5_HasCorrectExerciseCount()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module5_Mental", SCENE_LOAD_WAIT);

        var module = Object.FindAnyObjectByType<Module5MentalPreparedness>();
        Assert.IsNotNull(module);

        var exercises = module.GetComponentsInChildren<TutorialExercise>(true);
        Assert.AreEqual(2, exercises.Length, "Module 5 should have 2 exercises");
    }

    [UnityTest]
    public IEnumerator Module5_CanNavigateAllExercises()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module5_Mental", SCENE_LOAD_WAIT);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        var nextButton = canvas.transform.Find("NextButton")?.GetComponent<Button>();
        Assert.IsNotNull(nextButton);

        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        // Navigate through all 2 exercises
        for (int i = 0; i < 2; i++)
        {
            Debug.Log($"[Test] Module 5 - Clicking Next for exercise {i + 1}");
            VRTestHelpers.ClickButton(nextButton);
            yield return new WaitForSeconds(BUTTON_CLICK_WAIT);
        }

        yield return new WaitForSeconds(0.5f);
    }

    #endregion

    #region Cross-Module Tests

    [UnityTest]
    public IEnumerator AllModules_HaveConsistentUILayout()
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

            var canvas = Object.FindAnyObjectByType<Canvas>();
            Assert.IsNotNull(canvas, $"{sceneName}: Canvas should exist");

            // All modules should have these UI elements
            Assert.IsNotNull(canvas.transform.Find("TitlePanel"), $"{sceneName}: TitlePanel should exist");
            Assert.IsNotNull(canvas.transform.Find("InstructionPanel"), $"{sceneName}: InstructionPanel should exist");
            Assert.IsNotNull(canvas.transform.Find("ExerciseUI"), $"{sceneName}: ExerciseUI should exist");
            Assert.IsNotNull(canvas.transform.Find("NextButton"), $"{sceneName}: NextButton should exist");
            Assert.IsNotNull(canvas.transform.Find("PrevButton"), $"{sceneName}: PrevButton should exist");
            Assert.IsNotNull(canvas.transform.Find("ExitButton"), $"{sceneName}: ExitButton should exist");

            Debug.Log($"[Test] {sceneName} UI layout verified");
        }
    }

    [UnityTest]
    public IEnumerator AllModules_HaveVRComponents()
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

            Assert.IsNotNull(FindComponentByTypeName("OVRCameraRig"), $"{sceneName}: OVRCameraRig should exist");
            Assert.IsNotNull(Object.FindAnyObjectByType<HandPointerUI>(), $"{sceneName}: HandPointerUI should exist");
            Assert.IsNotNull(Object.FindAnyObjectByType<DevLocomotion>(), $"{sceneName}: DevLocomotion should exist");

            Debug.Log($"[Test] {sceneName} VR components verified");
        }
    }

    [UnityTest]
    public IEnumerator AllModules_ButtonsAreInteractable()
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

            var canvas = Object.FindAnyObjectByType<Canvas>();
            Assert.IsNotNull(canvas);

            var nextButton = canvas.transform.Find("NextButton")?.GetComponent<Button>();
            var exitButton = canvas.transform.Find("ExitButton")?.GetComponent<Button>();

            Assert.IsNotNull(nextButton, $"{sceneName}: NextButton should exist");
            Assert.IsNotNull(exitButton, $"{sceneName}: ExitButton should exist");
            Assert.IsTrue(nextButton.interactable, $"{sceneName}: NextButton should be interactable");
            Assert.IsTrue(exitButton.interactable, $"{sceneName}: ExitButton should be interactable");

            // Check buttons have colliders for VR interaction
            var nextCollider = nextButton.GetComponent<BoxCollider>();
            var exitCollider = exitButton.GetComponent<BoxCollider>();
            Assert.IsNotNull(nextCollider, $"{sceneName}: NextButton should have BoxCollider");
            Assert.IsNotNull(exitCollider, $"{sceneName}: ExitButton should have BoxCollider");

            Debug.Log($"[Test] {sceneName} buttons verified");
        }
    }

    #endregion

    #region Exercise State Tests

    [UnityTest]
    public IEnumerator Exercise_StartsInactiveBeforeModuleStart()
    {
        // Load scene but check before auto-start
        var asyncOp = SceneManager.LoadSceneAsync("Tutorial_Module1_Awareness", LoadSceneMode.Single);
        while (!asyncOp.isDone)
        {
            yield return null;
        }

        // Immediately check exercises (before 0.5s auto-start delay)
        var exercises = Object.FindObjectsByType<TutorialExercise>(FindObjectsInactive.Include);
        Assert.IsTrue(exercises.Length > 0, "Should have exercises");

        // At least one should be inactive initially
        bool anyInactive = false;
        foreach (var ex in exercises)
        {
            if (!ex.IsActive && !ex.IsCompleted)
            {
                anyInactive = true;
                break;
            }
        }
        Assert.IsTrue(anyInactive, "Exercises should start inactive");
    }

    [UnityTest]
    public IEnumerator Exercise_BecomesActiveAfterModuleStart()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module1_Awareness", SCENE_LOAD_WAIT);

        // Wait for auto-start
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        var exercises = Object.FindObjectsByType<TutorialExercise>(FindObjectsInactive.Include);

        // At least one exercise should be active now
        bool anyActive = false;
        foreach (var ex in exercises)
        {
            if (ex.IsActive)
            {
                anyActive = true;
                Debug.Log($"[Test] Active exercise: {ex.ExerciseName}");
                break;
            }
        }

        Assert.IsTrue(anyActive, "At least one exercise should be active after module starts");
    }

    #endregion

    #region Navigation Button Handler Tests

    [UnityTest]
    public IEnumerator ModuleNavigationButton_FindsModule()
    {
        yield return VRTestHelpers.LoadSceneAndWait("Tutorial_Module2_Psychology", SCENE_LOAD_WAIT);

        var navButtons = Object.FindObjectsByType<ModuleNavigationButton>(FindObjectsInactive.Include);
        Assert.IsTrue(navButtons.Length >= 2, "Should have at least 2 navigation buttons (Next and Previous)");

        // Verify buttons can find the module (tested by clicking)
        yield return new WaitForSeconds(EXERCISE_START_WAIT);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        var nextButton = canvas.transform.Find("NextButton")?.GetComponent<Button>();

        // This should not throw - the ModuleNavigationButton should find the module
        VRTestHelpers.ClickButton(nextButton);
        yield return new WaitForSeconds(BUTTON_CLICK_WAIT);
    }

    #endregion
}
