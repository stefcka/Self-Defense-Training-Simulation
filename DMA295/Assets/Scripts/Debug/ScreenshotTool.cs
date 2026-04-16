using UnityEngine;

/// <summary>
/// Press both thumbsticks + A button to capture a screenshot.
/// Screenshots are saved to the Screenshots folder in the project root.
/// </summary>
public class ScreenshotTool : MonoBehaviour
{
    private bool screenshotTakenThisPress = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindAnyObjectByType<ScreenshotTool>() == null)
        {
            var go = new GameObject("ScreenshotTool");
            go.AddComponent<ScreenshotTool>();
            DontDestroyOnLoad(go);
        }
    }

    void Update()
    {
        // Use OVRInput: Press A button to take screenshot
        if (OVRInput.GetDown(OVRInput.Button.One)) // A button
        {
            TakeScreenshot();
        }
    }

    public void TakeScreenshot()
    {
        string folder = System.IO.Path.Combine(Application.dataPath, "..", "Screenshots");
        System.IO.Directory.CreateDirectory(folder);
        string filename = $"Screenshot_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
        string path = System.IO.Path.Combine(folder, filename);
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log($"[Screenshot] Saved: {path}");
    }
}
