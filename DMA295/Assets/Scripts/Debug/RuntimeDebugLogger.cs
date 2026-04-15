using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

/// <summary>
/// Centralized debug logging that runs at startup to track app flow.
/// Logs scene loads, key system initialization, and state changes.
/// </summary>
[Preserve]
public class RuntimeDebugLogger : MonoBehaviour
{
    private static RuntimeDebugLogger _instance;
    private static bool _initialized = false;

    [Preserve]
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void OnBeforeSceneLoad()
    {
        Debug.Log("========================================");
        Debug.Log("[RuntimeDebug] APP STARTING - BeforeSceneLoad");
        Debug.Log($"[RuntimeDebug] Time: {System.DateTime.Now}");
        Debug.Log("========================================");
    }

    [Preserve]
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnAfterSceneLoad()
    {
        Debug.Log($"[RuntimeDebug] AfterSceneLoad - Active scene: {SceneManager.GetActiveScene().name}");

        if (!_initialized)
        {
            // Create persistent logger
            var go = new GameObject("[RuntimeDebugLogger]");
            _instance = go.AddComponent<RuntimeDebugLogger>();
            DontDestroyOnLoad(go);
            _initialized = true;
            Debug.Log("[RuntimeDebug] RuntimeDebugLogger created and set to persist");
        }
    }

    private void Awake()
    {
        Debug.Log("[RuntimeDebug] RuntimeDebugLogger.Awake()");

        // Subscribe to scene events
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;

        // Subscribe to app lifecycle
        Application.focusChanged += OnFocusChanged;
        Application.lowMemory += OnLowMemory;
    }

    private void Start()
    {
        Debug.Log("[RuntimeDebug] RuntimeDebugLogger.Start()");
        LogSystemStatus();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        Application.focusChanged -= OnFocusChanged;
        Application.lowMemory -= OnLowMemory;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"[RuntimeDebug] ====== SCENE LOADED: {scene.name} (mode: {mode}) ======");
        LogSceneObjects(scene);
    }

    private void OnSceneUnloaded(Scene scene)
    {
        Debug.Log($"[RuntimeDebug] Scene unloaded: {scene.name}");
    }

    private void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        Debug.Log($"[RuntimeDebug] Active scene changed: {oldScene.name} -> {newScene.name}");
    }

    private void OnFocusChanged(bool hasFocus)
    {
        Debug.Log($"[RuntimeDebug] App focus changed: {hasFocus}");
    }

    private void OnLowMemory()
    {
        Debug.LogWarning("[RuntimeDebug] LOW MEMORY WARNING!");
    }

    private void LogSystemStatus()
    {
        Debug.Log("[RuntimeDebug] === SYSTEM STATUS ===");
        Debug.Log($"[RuntimeDebug] Platform: {Application.platform}");
        Debug.Log($"[RuntimeDebug] SystemMemory: {SystemInfo.systemMemorySize}MB");
        Debug.Log($"[RuntimeDebug] GraphicsDevice: {SystemInfo.graphicsDeviceName}");
        Debug.Log($"[RuntimeDebug] XR Enabled: {UnityEngine.XR.XRSettings.enabled}");
        Debug.Log($"[RuntimeDebug] XR Device: {UnityEngine.XR.XRSettings.loadedDeviceName}");
    }

    private void LogSceneObjects(Scene scene)
    {
        Debug.Log($"[RuntimeDebug] Scene '{scene.name}' root objects:");
        var roots = scene.GetRootGameObjects();
        foreach (var root in roots)
        {
            Debug.Log($"[RuntimeDebug]   - {root.name}");
        }

        // Check for key managers
        var mainMenu = FindAnyObjectByType<MainMenuManager>();
        var scenarioMachine = FindAnyObjectByType<ScenarioStateMachine>();
        var npcManager = FindAnyObjectByType<NPCManager>();

        Debug.Log($"[RuntimeDebug] MainMenuManager: {(mainMenu != null ? "Found" : "Not Found")}");
        Debug.Log($"[RuntimeDebug] ScenarioStateMachine: {(scenarioMachine != null ? "Found" : "Not Found")}");
        Debug.Log($"[RuntimeDebug] NPCManager: {(npcManager != null ? "Found" : "Not Found")}");

        // Check for FirstGazeAudioTrigger
        var gazeTriggers = FindObjectsByType<FirstGazeAudioTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Debug.Log($"[RuntimeDebug] FirstGazeAudioTrigger count: {gazeTriggers.Length}");
        foreach (var trigger in gazeTriggers)
        {
            Debug.Log($"[RuntimeDebug]   - {trigger.gameObject.name} (active: {trigger.gameObject.activeInHierarchy})");
        }
    }

    private void Update()
    {
        // Log scenario state changes periodically
        if (ScenarioStateMachine.Instance != null)
        {
            var state = ScenarioStateMachine.Instance.CurrentState;
            if (_lastLoggedState != state)
            {
                Debug.Log($"[RuntimeDebug] ScenarioState changed: {_lastLoggedState} -> {state}");
                _lastLoggedState = state;
            }
        }
    }

    private ScenarioState _lastLoggedState = ScenarioState.None;
}
