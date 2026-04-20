using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using NUnit.Framework;

/// <summary>
/// Helper utilities for simulating VR interactions in PlayMode tests.
/// Provides Playwright-like functionality for Unity VR testing.
/// </summary>
public static class VRTestHelpers
{
    /// <summary>
    /// Waits for a scene to fully load and stabilize.
    /// </summary>
    public static IEnumerator LoadSceneAndWait(string sceneName, float stabilizeTime = 1f)
    {
        var asyncOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        while (!asyncOp.isDone)
        {
            yield return null;
        }

        // Wait for scene to stabilize (Start methods, etc.)
        yield return new WaitForSeconds(stabilizeTime);
    }

    /// <summary>
    /// Waits for a component of type T to exist in the scene.
    /// </summary>
    public static IEnumerator WaitForComponent<T>(float timeout = 5f) where T : Component
    {
        float elapsed = 0f;
        T component = null;

        while (elapsed < timeout)
        {
            component = Object.FindAnyObjectByType<T>();
            if (component != null)
            {
                yield return component;
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Assert.Fail($"Timeout waiting for component {typeof(T).Name}");
    }

    /// <summary>
    /// Waits for a GameObject with the specified name to exist.
    /// </summary>
    public static IEnumerator WaitForGameObject(string name, float timeout = 5f)
    {
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            var obj = GameObject.Find(name);
            if (obj != null)
            {
                yield return obj;
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Assert.Fail($"Timeout waiting for GameObject '{name}'");
    }

    /// <summary>
    /// Simulates clicking a UI Button by invoking its onClick event.
    /// </summary>
    public static void ClickButton(Button button)
    {
        Assert.IsNotNull(button, "Button is null");
        Assert.IsTrue(button.interactable, $"Button '{button.name}' is not interactable");

        button.onClick.Invoke();
        Debug.Log($"[VRTestHelpers] Clicked button: {button.name}");
    }

    /// <summary>
    /// Finds and clicks a button by name within a parent transform.
    /// </summary>
    public static bool TryClickButton(Transform parent, string buttonName)
    {
        var buttonTransform = parent.Find(buttonName);
        if (buttonTransform == null)
        {
            Debug.LogWarning($"[VRTestHelpers] Button not found: {buttonName}");
            return false;
        }

        var button = buttonTransform.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogWarning($"[VRTestHelpers] No Button component on: {buttonName}");
            return false;
        }

        if (!button.interactable)
        {
            Debug.LogWarning($"[VRTestHelpers] Button not interactable: {buttonName}");
            return false;
        }

        ClickButton(button);
        return true;
    }

    /// <summary>
    /// Simulates a raycast click at a world position (like pointing a controller).
    /// </summary>
    public static IEnumerator SimulateRaycastClick(Vector3 origin, Vector3 direction, float maxDistance = 10f)
    {
        Ray ray = new Ray(origin, direction);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            // Check for Button component
            var button = hit.collider.GetComponent<Button>();
            if (button == null)
            {
                button = hit.collider.GetComponentInParent<Button>();
            }

            if (button != null && button.interactable)
            {
                ClickButton(button);
                yield return new WaitForSeconds(0.1f);
                yield break;
            }

            Debug.Log($"[VRTestHelpers] Raycast hit {hit.collider.name} but no clickable button found");
        }
        else
        {
            Debug.Log("[VRTestHelpers] Raycast did not hit anything");
        }

        yield return null;
    }

    /// <summary>
    /// Simulates pointing at a target and clicking (like VR controller interaction).
    /// </summary>
    public static IEnumerator PointAndClick(Transform target)
    {
        var camera = Camera.main;
        if (camera == null)
        {
            camera = Object.FindAnyObjectByType<Camera>();
        }

        Assert.IsNotNull(camera, "No camera found for point and click");

        Vector3 direction = (target.position - camera.transform.position).normalized;
        yield return SimulateRaycastClick(camera.transform.position, direction);
    }

    /// <summary>
    /// Simulates gazing at a target for a duration (for gaze-based interactions).
    /// </summary>
    public static IEnumerator SimulateGaze(Transform target, float duration)
    {
        var camera = Camera.main;
        if (camera == null)
        {
            camera = Object.FindAnyObjectByType<Camera>();
        }

        Assert.IsNotNull(camera, "No camera found for gaze simulation");

        float elapsed = 0f;
        Vector3 originalRotation = camera.transform.eulerAngles;

        while (elapsed < duration)
        {
            // Point camera at target
            camera.transform.LookAt(target);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Restore original rotation
        camera.transform.eulerAngles = originalRotation;
    }

    /// <summary>
    /// Gets the text content from a TextMeshProUGUI component.
    /// </summary>
    public static string GetTextContent(Transform parent, string childName)
    {
        var child = parent.Find(childName);
        if (child == null) return null;

        var tmp = child.GetComponent<TMPro.TextMeshProUGUI>();
        if (tmp != null) return tmp.text;

        var tmpInChildren = child.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (tmpInChildren != null) return tmpInChildren.text;

        return null;
    }

    /// <summary>
    /// Waits for a condition to be true with timeout.
    /// </summary>
    public static IEnumerator WaitForCondition(System.Func<bool> condition, float timeout = 5f, string description = "condition")
    {
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            if (condition())
            {
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Assert.Fail($"Timeout waiting for {description}");
    }

    /// <summary>
    /// Waits for a specific number of frames.
    /// </summary>
    public static IEnumerator WaitFrames(int frameCount)
    {
        for (int i = 0; i < frameCount; i++)
        {
            yield return null;
        }
    }

    /// <summary>
    /// Captures the current state for debugging.
    /// </summary>
    public static void LogSceneState()
    {
        Debug.Log($"[VRTestHelpers] === Scene State ===");
        Debug.Log($"[VRTestHelpers] Active Scene: {SceneManager.GetActiveScene().name}");

        var modules = Object.FindObjectsByType<TutorialModuleBase>(FindObjectsInactive.Include);
        Debug.Log($"[VRTestHelpers] TutorialModuleBase count: {modules.Length}");

        var exercises = Object.FindObjectsByType<TutorialExercise>(FindObjectsInactive.Include);
        Debug.Log($"[VRTestHelpers] TutorialExercise count: {exercises.Length}");

        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        Debug.Log($"[VRTestHelpers] Canvas count: {canvases.Length}");

        var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
        Debug.Log($"[VRTestHelpers] Button count: {buttons.Length}");
        foreach (var btn in buttons)
        {
            Debug.Log($"[VRTestHelpers]   - {btn.name} (interactable: {btn.interactable})");
        }
    }
}
