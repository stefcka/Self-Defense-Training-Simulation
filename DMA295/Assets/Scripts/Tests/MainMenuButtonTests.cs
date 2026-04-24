#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Runtime tests for MainMenu button functionality (Editor only).
/// Attach to any GameObject in MainMenu scene to run tests on Start.
/// Results are logged to Debug Console.
/// </summary>
public class MainMenuButtonTests : MonoBehaviour
{
    [Header("Test Settings")]
    [SerializeField] private bool runOnStart = false; // Disabled by default
    [SerializeField] private bool testClickEvents = false; // Set true to actually invoke clicks

    private List<string> testResults = new List<string>();
    private int passCount = 0;
    private int failCount = 0;

    private void Start()
    {
        if (runOnStart)
        {
            StartCoroutine(RunAllTests());
        }
    }

    /// <summary>
    /// Run all button tests. Can be called from other scripts.
    /// </summary>
    public void RunTests()
    {
        StartCoroutine(RunAllTests());
    }

    private IEnumerator RunAllTests()
    {
        // Wait for scene to fully initialize
        yield return new WaitForSeconds(0.5f);

        testResults.Clear();
        passCount = 0;
        failCount = 0;

        Debug.Log("========== MAIN MENU BUTTON TESTS ==========");

        // Test 1: Find all expected buttons
        TestButtonExists("StartScenarioButton");
        TestButtonExists("TutorialsButton");
        TestButtonExists("SettingsButton");
        TestButtonExists("QuitButton");
        TestButtonExists("BackButton");
        TestButtonExists("ContinueAnywayButton");
        TestButtonExists("DismissWarningButton");

        // Test 2: Verify all buttons have colliders
        TestButtonHasCollider("StartScenarioButton");
        TestButtonHasCollider("TutorialsButton");
        TestButtonHasCollider("SettingsButton");
        TestButtonHasCollider("QuitButton");
        TestButtonHasCollider("BackButton");
        TestButtonHasCollider("ContinueAnywayButton");
        TestButtonHasCollider("DismissWarningButton");

        // Test 3: Verify all buttons are interactable
        TestButtonInteractable("StartScenarioButton");
        TestButtonInteractable("TutorialsButton");
        TestButtonInteractable("SettingsButton");
        TestButtonInteractable("QuitButton");
        TestButtonInteractable("BackButton");
        TestButtonInteractable("ContinueAnywayButton");
        TestButtonInteractable("DismissWarningButton");

        // Test 4: Verify MainMenuManager has button references
        TestMainMenuManagerReferences();

        // Test 5: Verify panels exist
        TestPanelExists("MainPanel");
        TestPanelExists("SettingsPanel");
        TestPanelExists("PlaySpaceWarningPanel");

        // Test 6: Test VR tracking configuration
        TestVRTrackingOrigin();

        // Print summary
        Debug.Log("========== TEST SUMMARY ==========");
        Debug.Log($"PASSED: {passCount}");
        Debug.Log($"FAILED: {failCount}");
        Debug.Log($"TOTAL:  {passCount + failCount}");
        Debug.Log("==================================");

        foreach (var result in testResults)
        {
            Debug.Log(result);
        }
    }

    private Button FindButtonIncludingInactive(string name)
    {
        // Search all canvases including inactive children
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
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

    private GameObject FindGameObjectIncludingInactive(string name)
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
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

    private void TestButtonExists(string buttonName)
    {
        var button = FindButtonIncludingInactive(buttonName);
        if (button != null)
        {
            Pass($"Button '{buttonName}' exists");
        }
        else
        {
            Fail($"Button '{buttonName}' NOT FOUND");
        }
    }

    private void TestButtonHasCollider(string buttonName)
    {
        var button = FindButtonIncludingInactive(buttonName);
        if (button == null)
        {
            Fail($"Button '{buttonName}' collider test - button not found");
            return;
        }

        var collider = button.GetComponent<BoxCollider>();
        if (collider != null)
        {
            Pass($"Button '{buttonName}' has BoxCollider (size: {collider.size})");
        }
        else
        {
            Fail($"Button '{buttonName}' MISSING BoxCollider");
        }
    }

    private void TestButtonInteractable(string buttonName)
    {
        var button = FindButtonIncludingInactive(buttonName);
        if (button == null)
        {
            Fail($"Button '{buttonName}' interactable test - button not found");
            return;
        }

        if (button.interactable)
        {
            Pass($"Button '{buttonName}' is interactable");
        }
        else
        {
            Fail($"Button '{buttonName}' is NOT interactable");
        }
    }

    private void TestMainMenuManagerReferences()
    {
        var manager = FindAnyObjectByType<MainMenuManager>();
        if (manager == null)
        {
            Fail("MainMenuManager not found in scene");
            return;
        }

        Pass("MainMenuManager found");

        // Use reflection to check private fields
        var type = typeof(MainMenuManager);
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        CheckField(manager, type, flags, "startScenarioButton", "StartScenario button reference");
        CheckField(manager, type, flags, "settingsButton", "Settings button reference");
        CheckField(manager, type, flags, "quitButton", "Quit button reference");
        CheckField(manager, type, flags, "backButton", "Back button reference");
        CheckField(manager, type, flags, "continueAnywayButton", "ContinueAnyway button reference");
        CheckField(manager, type, flags, "dismissWarningButton", "Dismiss button reference");
    }

    private void CheckField(object obj, System.Type type, System.Reflection.BindingFlags flags, string fieldName, string description)
    {
        var field = type.GetField(fieldName, flags);
        if (field == null)
        {
            Fail($"{description} - field not found");
            return;
        }

        var value = field.GetValue(obj);
        if (value != null)
        {
            Pass($"{description} is set");
        }
        else
        {
            Fail($"{description} is NULL");
        }
    }

    private void TestPanelExists(string panelName)
    {
        var panel = FindGameObjectIncludingInactive(panelName);
        if (panel != null)
        {
            Pass($"Panel '{panelName}' exists (active: {panel.activeInHierarchy})");
        }
        else
        {
            Fail($"Panel '{panelName}' NOT FOUND");
        }
    }

    private void TestVRTrackingOrigin()
    {
        if (OVRManager.instance != null)
        {
            var origin = OVRManager.instance.trackingOriginType;
            if (origin == OVRManager.TrackingOrigin.FloorLevel)
            {
                Pass($"VR Tracking Origin is FloorLevel");
            }
            else
            {
                Fail($"VR Tracking Origin is {origin}, expected FloorLevel");
            }
        }
        else
        {
            // Not a failure in editor
            Debug.Log("[TEST] OVRManager.instance is null (expected in Editor)");
        }
    }

    private void Pass(string message)
    {
        passCount++;
        testResults.Add($"[PASS] {message}");
        Debug.Log($"<color=green>[PASS]</color> {message}");
    }

    private void Fail(string message)
    {
        failCount++;
        testResults.Add($"[FAIL] {message}");
        Debug.LogError($"[FAIL] {message}");
    }
}
#endif
