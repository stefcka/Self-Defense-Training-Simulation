using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// VR Debug Console - displays Debug.Log messages as floating text in VR.
/// Toggle with Left Thumbstick Click + Right Thumbstick Click simultaneously,
/// or with Left Controller Menu button.
/// </summary>
public class VRDebugConsole : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Maximum number of log lines to display")]
    public int maxLines = 15;

    [Tooltip("Distance from camera")]
    public float distanceFromCamera = 2f;

    [Tooltip("Height offset from camera")]
    public float heightOffset = -0.3f;

    [Tooltip("Console width in meters")]
    public float consoleWidth = 1.2f;

    [Tooltip("Console height in meters")]
    public float consoleHeight = 0.8f;

    [Tooltip("Font size for log content")]
    public float fontSize = 26f;  // 20% larger than original 22

    [Tooltip("Font size for header/title")]
    public float headerFontSize = 32f;  // 20% larger than original ~26

    [Tooltip("Background opacity")]
    [Range(0f, 1f)]
    public float backgroundOpacity = 0.85f;

    [Tooltip("Start visible")]
    public bool startVisible = false;

    [Header("Colors")]
    public Color logColor = Color.white;
    public Color warningColor = Color.yellow;
    public Color errorColor = Color.red;
    public Color backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.85f);

    // UI Elements
    private Canvas canvas;
    private TextMeshProUGUI logText;
    private Image backgroundImage;
    private GameObject consolePanel;

    // Log storage
    private Queue<LogEntry> logEntries = new Queue<LogEntry>();
    private bool isVisible;
    private Transform cameraTransform;

    // Toggle state
    private bool leftStickPressed = false;
    private bool rightStickPressed = false;
    private float lastToggleTime = 0f;

    // FPS tracking
    private TextMeshProUGUI headerText;
    private float fpsUpdateInterval = 0.5f;
    private float fpsAccumulator = 0f;
    private int fpsFrameCount = 0;
    private float currentFPS = 0f;
    private float lastFPSUpdate = 0f;

    // Performance diagnostics
    private float lastFrameTime = 0f;
    private int frameDropCount = 0;
    private float lastDiagnosticLog = 0f;
    private const float DIAGNOSTIC_INTERVAL = 5f;
    private const float FRAME_SPIKE_THRESHOLD = 0.025f; // 25ms = 40 FPS

    private struct LogEntry
    {
        public string message;
        public LogType type;
        public float timestamp;
    }

    void Awake()
    {
        Debug.Log("[VRDebugConsole] === AWAKE START ===");
        Debug.Log($"[VRDebugConsole] GameObject: {gameObject.name}");
        Debug.Log($"[VRDebugConsole] Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        Debug.Log($"[VRDebugConsole] Max Lines: {maxLines}");
        Debug.Log($"[VRDebugConsole] Distance From Camera: {distanceFromCamera}");
        Debug.Log($"[VRDebugConsole] Start Visible: {startVisible}");
        Debug.Log($"[VRDebugConsole] Font Size: {fontSize}");

        // Make this persist across scene loads
        DontDestroyOnLoad(gameObject);
        Debug.Log("[VRDebugConsole] DontDestroyOnLoad set");

        CreateConsoleUI();
        Debug.Log("[VRDebugConsole] Console UI created");

        isVisible = startVisible;
        consolePanel.SetActive(isVisible);
        Debug.Log($"[VRDebugConsole] Console panel active: {isVisible}");
        Debug.Log("[VRDebugConsole] === AWAKE END ===");
    }

    void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void Start()
    {
        FindCamera();
        Log("VR Debug Console initialized");
        Log("Toggle: Left Menu Button or Both Thumbstick Clicks");
    }

    void FindCamera()
    {
        // Try OVRCameraRig first (Meta XR SDK)
        var ovrRig = FindAnyObjectByType<OVRCameraRig>();
        if (ovrRig != null)
        {
            cameraTransform = ovrRig.centerEyeAnchor;
            return;
        }

        // Try Building Blocks Camera Rig
        var bbRig = GameObject.Find("[BuildingBlock] Camera Rig");
        if (bbRig != null)
        {
            // Find CenterEyeAnchor within Building Blocks hierarchy
            var centerEye = bbRig.transform.Find("TrackingSpace/CenterEyeAnchor");
            if (centerEye != null)
            {
                cameraTransform = centerEye;
                return;
            }

            // Fallback: find camera within the rig
            var cam = bbRig.GetComponentInChildren<Camera>();
            if (cam != null)
            {
                cameraTransform = cam.transform;
                return;
            }
        }

        // Try main camera
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            return;
        }

        // Fallback - find any camera
        var anyCam = FindAnyObjectByType<Camera>();
        if (anyCam != null)
        {
            cameraTransform = anyCam.transform;
        }
    }

    void CreateConsoleUI()
    {
        // Create canvas
        GameObject canvasGO = new GameObject("DebugConsoleCanvas");
        canvasGO.transform.SetParent(transform, false);
        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        // Set canvas size
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(consoleWidth * 1000f, consoleHeight * 1000f);
        canvasRect.localScale = Vector3.one * 0.001f; // Scale down to meters

        // Add canvas scaler
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        // Add graphic raycaster (optional, for interaction)
        canvasGO.AddComponent<GraphicRaycaster>();

        // Create panel
        consolePanel = new GameObject("ConsolePanel");
        consolePanel.transform.SetParent(canvasGO.transform, false);

        RectTransform panelRect = consolePanel.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // Background
        backgroundImage = consolePanel.AddComponent<Image>();
        backgroundColor.a = backgroundOpacity;
        backgroundImage.color = backgroundColor;

        // Create text container with padding
        GameObject textContainer = new GameObject("TextContainer");
        textContainer.transform.SetParent(consolePanel.transform, false);

        RectTransform textRect = textContainer.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(20, 20);
        textRect.offsetMax = new Vector2(-20, -20);

        // Create text
        logText = textContainer.AddComponent<TextMeshProUGUI>();
        logText.fontSize = fontSize;
        logText.color = logColor;
        logText.alignment = TextAlignmentOptions.TopLeft;
        logText.textWrappingMode = TextWrappingModes.Normal;
        logText.overflowMode = TextOverflowModes.Truncate;
        logText.text = "";

        // Header
        GameObject header = new GameObject("Header");
        header.transform.SetParent(consolePanel.transform, false);

        RectTransform headerRect = header.AddComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0, 1);
        headerRect.anchorMax = new Vector2(1, 1);
        headerRect.pivot = new Vector2(0.5f, 1);
        headerRect.sizeDelta = new Vector2(0, 40);
        headerRect.anchoredPosition = Vector2.zero;

        Image headerBg = header.AddComponent<Image>();
        headerBg.color = new Color(0.2f, 0.2f, 0.3f, 0.95f);

        GameObject headerTextGO = new GameObject("HeaderText");
        headerTextGO.transform.SetParent(header.transform, false);

        RectTransform headerTextRect = headerTextGO.AddComponent<RectTransform>();
        headerTextRect.anchorMin = Vector2.zero;
        headerTextRect.anchorMax = Vector2.one;
        headerTextRect.offsetMin = new Vector2(10, 0);
        headerTextRect.offsetMax = new Vector2(-10, 0);

        headerText = headerTextGO.AddComponent<TextMeshProUGUI>();
        headerText.text = $"DEBUG CONSOLE v{Application.version}  |  FPS: --";
        headerText.fontSize = headerFontSize;  // Use larger header font size
        headerText.fontStyle = FontStyles.Bold;
        headerText.color = Color.white;
        headerText.alignment = TextAlignmentOptions.MidlineLeft;
    }

    void Update()
    {
        // Find camera if not set
        if (cameraTransform == null)
        {
            FindCamera();
            if (cameraTransform == null) return;
        }

        // Check for toggle input
        CheckToggleInput();

        // Update FPS calculation
        UpdateFPS();

        // Position console in front of camera
        if (isVisible)
        {
            PositionConsole();
        }
    }

    void UpdateFPS()
    {
        float frameTime = Time.unscaledDeltaTime;
        fpsAccumulator += frameTime;
        fpsFrameCount++;

        // Detect frame spikes (potential flicker cause)
        if (frameTime > FRAME_SPIKE_THRESHOLD)
        {
            frameDropCount++;
            Debug.LogWarning($"[Perf] Frame spike: {frameTime * 1000f:F1}ms ({1f / frameTime:F0} FPS)");
        }

        if (Time.unscaledTime - lastFPSUpdate >= fpsUpdateInterval)
        {
            currentFPS = fpsFrameCount / fpsAccumulator;
            fpsAccumulator = 0f;
            fpsFrameCount = 0;
            lastFPSUpdate = Time.unscaledTime;

            // Update header text with FPS
            if (headerText != null)
            {
                string fpsColor = currentFPS >= 72f ? "#00FF00" : (currentFPS >= 60f ? "#FFFF00" : "#FF0000");
                headerText.text = $"DEBUG CONSOLE v{Application.version}  |  <color={fpsColor}>FPS: {currentFPS:F0}</color>";
            }
        }

        // Periodic diagnostic logging
        if (Time.unscaledTime - lastDiagnosticLog >= DIAGNOSTIC_INTERVAL)
        {
            LogDiagnostics();
            lastDiagnosticLog = Time.unscaledTime;
        }

        lastFrameTime = frameTime;
    }

    void LogDiagnostics()
    {
        // Count cameras
        var cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include);
        int enabledCameras = 0;
        foreach (var cam in cameras)
        {
            if (cam.enabled && cam.gameObject.activeInHierarchy)
            {
                enabledCameras++;
                // Log camera details if more than expected
                if (enabledCameras > 2)
                {
                    Debug.LogWarning($"[Perf] Extra camera: {cam.name}, depth={cam.depth}, culling={cam.cullingMask}");
                }
            }
        }

        // Check main camera settings
        if (Camera.main != null)
        {
            var cam = Camera.main;
            if (cam.nearClipPlane < 0.05f)
            {
                Debug.LogWarning($"[Perf] Camera near clip too small: {cam.nearClipPlane} (may cause z-fighting)");
            }
        }

        // Log summary
        Debug.Log($"[Perf] FPS: {currentFPS:F0}, Cameras: {enabledCameras}, FrameDrops: {frameDropCount} (last {DIAGNOSTIC_INTERVAL}s)");
        frameDropCount = 0;
    }

    void CheckToggleInput()
    {
        bool togglePressed = false;

        // Method 1: OVR Input (Meta SDK)
        if (OVRInput.GetDown(OVRInput.Button.Start)) // Left Menu button
        {
            togglePressed = true;
        }

        // Method 2: Both thumbstick clicks
        bool leftStick = OVRInput.Get(OVRInput.Button.PrimaryThumbstick);
        bool rightStick = OVRInput.Get(OVRInput.Button.SecondaryThumbstick);

        if (leftStick && rightStick && !leftStickPressed && !rightStickPressed)
        {
            togglePressed = true;
        }

        leftStickPressed = leftStick;
        rightStickPressed = rightStick;

        // Debounce
        if (togglePressed && Time.time - lastToggleTime > 0.3f)
        {
            lastToggleTime = Time.time;
            ToggleConsole();
        }
    }

    void PositionConsole()
    {
        if (canvas == null || cameraTransform == null) return;

        // Position in front of camera
        Vector3 forward = cameraTransform.forward;
        forward.y = 0; // Keep level
        forward.Normalize();

        Vector3 position = cameraTransform.position + forward * distanceFromCamera;
        position.y = cameraTransform.position.y + heightOffset;

        canvas.transform.position = position;
        canvas.transform.rotation = Quaternion.LookRotation(forward);
    }

    void HandleLog(string message, string stackTrace, LogType type)
    {
        // Truncate long messages
        if (message.Length > 200)
        {
            message = message.Substring(0, 197) + "...";
        }

        LogEntry entry = new LogEntry
        {
            message = message,
            type = type,
            timestamp = Time.time
        };

        logEntries.Enqueue(entry);

        // Remove old entries
        while (logEntries.Count > maxLines)
        {
            logEntries.Dequeue();
        }

        UpdateDisplay();
    }

    void UpdateDisplay()
    {
        if (logText == null) return;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        foreach (var entry in logEntries)
        {
            string colorHex = ColorToHex(GetColorForLogType(entry.type));
            string timeStr = entry.timestamp.ToString("F1");
            sb.AppendLine($"<color={colorHex}>[{timeStr}] {entry.message}</color>");
        }

        logText.text = sb.ToString();
    }

    Color GetColorForLogType(LogType type)
    {
        switch (type)
        {
            case LogType.Error:
            case LogType.Exception:
            case LogType.Assert:
                return errorColor;
            case LogType.Warning:
                return warningColor;
            default:
                return logColor;
        }
    }

    string ColorToHex(Color color)
    {
        return $"#{ColorUtility.ToHtmlStringRGB(color)}";
    }

    public void ToggleConsole()
    {
        isVisible = !isVisible;
        consolePanel.SetActive(isVisible);

        if (isVisible)
        {
            PositionConsole();
        }
    }

    public void Show()
    {
        isVisible = true;
        consolePanel.SetActive(true);
        PositionConsole();
    }

    public void Hide()
    {
        isVisible = false;
        consolePanel.SetActive(false);
    }

    public void Clear()
    {
        logEntries.Clear();
        UpdateDisplay();
    }

    public void Log(string message)
    {
        Debug.Log(message);
    }

    /// <summary>
    /// Auto-create debug console if it doesn't exist.
    /// Call this from any script's Awake or Start.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindAnyObjectByType<VRDebugConsole>() == null)
        {
            GameObject go = new GameObject("VRDebugConsole");
            go.AddComponent<VRDebugConsole>();
            Debug.Log("VRDebugConsole auto-created");
        }
    }
}
