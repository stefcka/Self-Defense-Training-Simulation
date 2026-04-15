using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Comprehensive test runner that verifies button functionality and VR setup across all scenes.
/// Attach to GameManager or use [RuntimeInitializeOnLoadMethod] for automatic testing.
/// </summary>
public class AllScenesTestRunner : MonoBehaviour
{
    public static AllScenesTestRunner Instance { get; private set; }

    [Header("Test Configuration")]
    [SerializeField] private bool runOnSceneLoad = true;
    [SerializeField] private bool logDetailedResults = true;

    // Test results storage
    private Dictionary<string, SceneTestResults> allResults = new Dictionary<string, SceneTestResults>();

    private class SceneTestResults
    {
        public string sceneName;
        public int passCount;
        public int failCount;
        public List<string> details = new List<string>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (runOnSceneLoad)
        {
            StartCoroutine(RunSceneTests(scene.name));
        }
    }

    /// <summary>
    /// Run tests for the current scene.
    /// </summary>
    public void RunCurrentSceneTests()
    {
        StartCoroutine(RunSceneTests(SceneManager.GetActiveScene().name));
    }

    private IEnumerator RunSceneTests(string sceneName)
    {
        // Wait for scene to fully initialize
        yield return new WaitForSeconds(0.5f);

        var results = new SceneTestResults { sceneName = sceneName };

        Debug.Log($"========== TESTING SCENE: {sceneName} ==========");

        // Common tests for all scenes
        TestVRTracking(results);
        TestHandPointerUI(results);
        TestAllButtonsInScene(results);
        TestAllCollidersInScene(results);

        // Scene-specific tests
        switch (sceneName)
        {
            case "MainMenu":
                TestMainMenuSpecific(results);
                break;
            case "BusStopScenario":
                TestBusStopSpecific(results);
                break;
            case "TutorialHub":
                TestTutorialHubSpecific(results);
                break;
            case "Debrief":
                TestDebriefSpecific(results);
                break;
        }

        // Store results
        allResults[sceneName] = results;

        // Print summary
        Debug.Log($"========== {sceneName} TEST SUMMARY ==========");
        Debug.Log($"PASSED: {results.passCount}");
        Debug.Log($"FAILED: {results.failCount}");
        Debug.Log($"TOTAL:  {results.passCount + results.failCount}");

        if (logDetailedResults)
        {
            foreach (var detail in results.details)
            {
                Debug.Log(detail);
            }
        }

        Debug.Log("==============================================");
    }

    #region Common Tests

    private void TestVRTracking(SceneTestResults results)
    {
        if (OVRManager.instance != null)
        {
            var origin = OVRManager.instance.trackingOriginType;
            if (origin == OVRManager.TrackingOrigin.FloorLevel)
            {
                Pass(results, "VR tracking origin is FloorLevel");
            }
            else
            {
                Fail(results, $"VR tracking origin is {origin}, expected FloorLevel");
            }
        }
        else
        {
            // Not a failure in editor
            results.details.Add("[INFO] OVRManager.instance is null (expected in Editor)");
        }
    }

    private void TestHandPointerUI(SceneTestResults results)
    {
        var handPointer = FindAnyObjectByType<HandPointerUI>();
        if (handPointer != null)
        {
            Pass(results, "HandPointerUI found and active");

            // Check if it has line renderers for both controllers
            var lineRenderers = handPointer.GetComponentsInChildren<LineRenderer>(true);
            if (lineRenderers.Length >= 2)
            {
                Pass(results, $"HandPointerUI has {lineRenderers.Length} line renderers (dual pointer support)");
            }
            else
            {
                Fail(results, $"HandPointerUI only has {lineRenderers.Length} line renderers, expected 2 for dual pointer");
            }
        }
        else
        {
            Fail(results, "HandPointerUI NOT FOUND - button clicks won't work");
        }
    }

    private void TestAllButtonsInScene(SceneTestResults results)
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int totalButtons = 0;
        int buttonsWithColliders = 0;
        int interactableButtons = 0;

        foreach (var canvas in canvases)
        {
            var buttons = canvas.GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                totalButtons++;

                // Check collider
                var collider = button.GetComponent<BoxCollider>();
                if (collider != null)
                {
                    buttonsWithColliders++;

                    // Verify collider size matches button size
                    var rect = button.GetComponent<RectTransform>();
                    if (rect != null)
                    {
                        Vector2 buttonSize = rect.rect.size;
                        if (Mathf.Abs(collider.size.x - buttonSize.x) > 1f ||
                            Mathf.Abs(collider.size.y - buttonSize.y) > 1f)
                        {
                            results.details.Add($"[WARN] Button '{button.name}' collider size mismatch: collider={collider.size}, button={buttonSize}");
                        }
                    }
                }

                // Check interactable
                if (button.interactable)
                {
                    interactableButtons++;
                }

                if (logDetailedResults)
                {
                    results.details.Add($"[BUTTON] {button.name}: collider={collider != null}, interactable={button.interactable}, active={button.gameObject.activeInHierarchy}");
                }
            }
        }

        if (totalButtons > 0)
        {
            if (buttonsWithColliders == totalButtons)
            {
                Pass(results, $"All {totalButtons} buttons have colliders");
            }
            else
            {
                Fail(results, $"Only {buttonsWithColliders}/{totalButtons} buttons have colliders");
            }

            if (interactableButtons == totalButtons)
            {
                Pass(results, $"All {totalButtons} buttons are interactable");
            }
            else
            {
                results.details.Add($"[INFO] {interactableButtons}/{totalButtons} buttons are interactable (some may be intentionally disabled)");
            }
        }
        else
        {
            results.details.Add("[INFO] No buttons found in scene");
        }
    }

    private void TestAllCollidersInScene(SceneTestResults results)
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var canvas in canvases)
        {
            // Check for overlapping colliders that might block clicks
            var colliders = canvas.GetComponentsInChildren<BoxCollider>(true);

            // Group colliders by parent panel
            var panelColliders = new Dictionary<string, List<BoxCollider>>();
            foreach (var col in colliders)
            {
                // Find parent panel
                var parentPanel = col.transform.parent;
                while (parentPanel != null && parentPanel.GetComponent<Image>() == null)
                {
                    parentPanel = parentPanel.parent;
                }

                string panelName = parentPanel != null ? parentPanel.name : "Root";
                if (!panelColliders.ContainsKey(panelName))
                {
                    panelColliders[panelName] = new List<BoxCollider>();
                }
                panelColliders[panelName].Add(col);
            }

            // Check each panel
            foreach (var kvp in panelColliders)
            {
                var cols = kvp.Value;
                // Check if inactive panel has enabled colliders (would block clicks)
                foreach (var col in cols)
                {
                    if (!col.gameObject.activeInHierarchy && col.enabled)
                    {
                        results.details.Add($"[WARN] Inactive object '{col.gameObject.name}' has enabled collider - may block clicks");
                    }
                }
            }
        }
    }

    #endregion

    #region Scene-Specific Tests

    private void TestMainMenuSpecific(SceneTestResults results)
    {
        // Test MainMenuManager
        var manager = FindAnyObjectByType<MainMenuManager>();
        if (manager != null)
        {
            Pass(results, "MainMenuManager found");

            // Check panels
            var panels = new[] { "MainPanel", "SettingsPanel", "PlaySpaceWarningPanel" };
            foreach (var panelName in panels)
            {
                if (FindPanelInCanvas(panelName) != null)
                {
                    Pass(results, $"Panel '{panelName}' found");
                }
                else
                {
                    Fail(results, $"Panel '{panelName}' NOT FOUND");
                }
            }

            // Check expected buttons
            var expectedButtons = new[] {
                "StartScenarioButton", "TutorialsButton", "SettingsButton", "QuitButton",
                "BackButton", "ContinueAnywayButton", "DismissWarningButton"
            };

            foreach (var btnName in expectedButtons)
            {
                if (FindButtonInCanvas(btnName) != null)
                {
                    Pass(results, $"Button '{btnName}' found");
                }
                else
                {
                    Fail(results, $"Button '{btnName}' NOT FOUND");
                }
            }
        }
        else
        {
            Fail(results, "MainMenuManager NOT FOUND");
        }
    }

    private void TestBusStopSpecific(SceneTestResults results)
    {
        // Test scenario systems
        var scenarioSM = FindAnyObjectByType<ScenarioStateMachine>();
        if (scenarioSM != null)
        {
            Pass(results, "ScenarioStateMachine found");
        }
        else
        {
            Fail(results, "ScenarioStateMachine NOT FOUND");
        }

        var npcManager = FindAnyObjectByType<NPCManager>();
        if (npcManager != null)
        {
            Pass(results, "NPCManager found");
        }
        else
        {
            Fail(results, "NPCManager NOT FOUND");
        }

        // Check for pause menu
        var pauseMenu = FindAnyObjectByType<PauseMenu>();
        if (pauseMenu != null)
        {
            Pass(results, "PauseMenu found");
        }
        else
        {
            results.details.Add("[INFO] PauseMenu not found (may be created at runtime)");
        }
    }

    private void TestTutorialHubSpecific(SceneTestResults results)
    {
        // Add tutorial-specific tests
        results.details.Add("[INFO] TutorialHub-specific tests not yet implemented");
    }

    private void TestDebriefSpecific(SceneTestResults results)
    {
        // Add debrief-specific tests
        results.details.Add("[INFO] Debrief-specific tests not yet implemented");
    }

    #endregion

    #region Helper Methods

    private Button FindButtonInCanvas(string name)
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            var buttons = canvas.GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                if (btn.gameObject.name == name)
                {
                    return btn;
                }
            }
        }
        return null;
    }

    private GameObject FindPanelInCanvas(string name)
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            var transforms = canvas.GetComponentsInChildren<Transform>(true);
            foreach (var t in transforms)
            {
                if (t.gameObject.name == name)
                {
                    return t.gameObject;
                }
            }
        }
        return null;
    }

    private void Pass(SceneTestResults results, string message)
    {
        results.passCount++;
        results.details.Add($"<color=green>[PASS]</color> {message}");
        Debug.Log($"<color=green>[PASS]</color> {message}");
    }

    private void Fail(SceneTestResults results, string message)
    {
        results.failCount++;
        results.details.Add($"<color=red>[FAIL]</color> {message}");
        // Use LogWarning instead of LogError to avoid breaking PlayMode tests
        // that use LogAssert.NoUnexpectedReceived()
        Debug.LogWarning($"[FAIL] {message}");
    }

    #endregion

    #region Summary

    /// <summary>
    /// Print summary of all test results across all scenes tested.
    /// </summary>
    public void PrintAllResults()
    {
        Debug.Log("========== ALL SCENES TEST SUMMARY ==========");

        int totalPass = 0;
        int totalFail = 0;

        foreach (var kvp in allResults)
        {
            var results = kvp.Value;
            totalPass += results.passCount;
            totalFail += results.failCount;
            Debug.Log($"{results.sceneName}: {results.passCount} passed, {results.failCount} failed");
        }

        Debug.Log("----------------------------------------------");
        Debug.Log($"TOTAL PASSED: {totalPass}");
        Debug.Log($"TOTAL FAILED: {totalFail}");
        Debug.Log($"TOTAL TESTS:  {totalPass + totalFail}");

        float coverage = totalPass + totalFail > 0 ? (float)totalPass / (totalPass + totalFail) * 100 : 0;
        Debug.Log($"PASS RATE:    {coverage:F1}%");
        Debug.Log("==============================================");
    }

    #endregion

    /// <summary>
    /// Auto-create test runner on load.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        // Don't auto-create during batch mode (includes test runner)
        if (Application.isBatchMode)
        {
            return;
        }

        // Don't auto-create if DISABLE_SCENE_TEST_RUNNER is defined
        #if DISABLE_SCENE_TEST_RUNNER
        return;
        #endif

        // Auto-create for manual testing in Editor play mode only
        // Skip if already exists or if we detect we're in a test context
        if (FindAnyObjectByType<AllScenesTestRunner>() == null)
        {
            // Check if NUnit test context is active (PlayMode tests)
            var testAssembly = System.AppDomain.CurrentDomain.GetAssemblies();
            foreach (var asm in testAssembly)
            {
                if (asm.FullName.Contains("nunit") && asm.GetType("NUnit.Framework.TestContext") != null)
                {
                    var contextType = asm.GetType("NUnit.Framework.TestContext");
                    var currentProp = contextType?.GetProperty("CurrentContext", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    if (currentProp != null)
                    {
                        var context = currentProp.GetValue(null);
                        if (context != null)
                        {
                            // We're in a test context, don't auto-create
                            return;
                        }
                    }
                }
            }

            GameObject go = new GameObject("AllScenesTestRunner");
            go.AddComponent<AllScenesTestRunner>();
            Debug.Log("[AllScenesTestRunner] Auto-created for testing");
        }
    }
}
