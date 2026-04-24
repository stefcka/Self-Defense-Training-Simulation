using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using System;
using System.Collections;

/// <summary>
/// Singleton orchestrator for StandGuard VR.
/// Owns the Scenario State Machine and coordinates scene lifecycle.
/// Persists across scene loads via DontDestroyOnLoad.
///
/// Per TDD Section 1.2:
/// "The singleton orchestrator. Owns the Scenario State Machine and coordinates
/// scene lifecycle. On scene load, it initializes all subsystems, subscribes to
/// state transitions, and manages the global pause/resume flow."
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene Names")]
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private string tutorialHubScene = "TutorialHub";
    [SerializeField] private string busStopScene = "BusStopScenario";
    [SerializeField] private string debriefScene = "Debrief";

    [Header("State")]
    [SerializeField] private bool isPaused = false;
    [SerializeField] private bool isLoading = false;

    [Header("Debug")]
    [SerializeField] private bool enableDebugFeatures = true;

    // Events
    public event Action OnGamePaused;
    public event Action OnGameResumed;
    public event Action<string> OnSceneLoadStarted;
    public event Action<string> OnSceneLoadCompleted;

    // Current game state
    public bool IsPaused => isPaused;
    public bool IsLoading => isLoading;
    public string CurrentSceneName => SceneManager.GetActiveScene().name;

    // References to core systems (populated on scene load)
    public ScenarioStateMachine ScenarioStateMachine { get; private set; }
    public EventLogger EventLogger { get; private set; }

    private void Awake()
    {
        // Singleton pattern with DontDestroyOnLoad
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Ensure we're a root object before DontDestroyOnLoad
        if (transform.parent != null)
        {
            transform.SetParent(null);
        }
        DontDestroyOnLoad(gameObject);

        // Subscribe to scene events
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void Start()
    {
        // Configure VR tracking
        ConfigureVRTracking();

        // Initialize core systems that live on this GameObject
        InitializeCoreServices();
    }

    /// <summary>
    /// Configures VR tracking settings for proper height and position tracking.
    /// </summary>
    private void ConfigureVRTracking()
    {
        // Start coroutine to configure tracking with retry
        StartCoroutine(ConfigureVRTrackingCoroutine());
    }

    private IEnumerator ConfigureVRTrackingCoroutine()
    {
        // Wait for XR to be fully initialized
        yield return WaitForXRInitialization();

        // Try multiple times in case OVRManager isn't ready yet
        int maxAttempts = 10;
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (OVRManager.instance != null)
            {
                // Wait an additional frame for OVRManager's own initialization
                yield return null;

                bool configSuccess = false;
                try
                {
                    // Set tracking origin to Floor Level so user height is accurate
                    OVRManager.TrackingOrigin currentOrigin = OVRManager.instance.trackingOriginType;
                    if (currentOrigin != OVRManager.TrackingOrigin.FloorLevel)
                    {
                        OVRManager.instance.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
                        Debug.Log($"[GameManager] Set tracking origin to FloorLevel (was: {currentOrigin}) on attempt {attempt + 1}");
                    }
                    else
                    {
                        Debug.Log($"[GameManager] Tracking origin already FloorLevel on attempt {attempt + 1}");
                    }

                    // Enable hand tracking support (hands + controllers simultaneously)
                    OVRManager.instance.isInsightPassthroughEnabled = false;

                    // Try to set hand tracking support via reflection (property may vary by SDK version)
                    var handTrackingProp = typeof(OVRManager).GetProperty("HandTrackingSupport");
                    if (handTrackingProp != null)
                    {
                        // HandTrackingSupport enum: 0=ControllersOnly, 1=HandsOnly, 2=ControllersAndHands
                        handTrackingProp.SetValue(OVRManager.instance, 2); // ControllersAndHands
                        Debug.Log("[GameManager] Set HandTrackingSupport to ControllersAndHands");
                    }
                    else
                    {
                        Debug.Log("[GameManager] HandTrackingSupport property not found - may need manual configuration");
                    }

                    // Also try to recenter
                    #if UNITY_ANDROID && !UNITY_EDITOR
                    if (OVRManager.display != null)
                    {
                        OVRManager.display.RecenterPose();
                        Debug.Log("[GameManager] Recentered tracking pose");
                    }
                    #endif

                    configSuccess = true;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[GameManager] Error configuring VR tracking (attempt {attempt + 1}): {e.Message}");
                }

                if (configSuccess)
                {
                    yield break; // Success, exit coroutine
                }

                // Failed - wait and retry
                yield return new WaitForSeconds(0.2f);
                continue;
            }

            Debug.Log($"[GameManager] OVRManager.instance is null, attempt {attempt + 1}/{maxAttempts}");
            yield return new WaitForSeconds(0.1f);
        }

        Debug.LogWarning("[GameManager] Failed to configure VR tracking - OVRManager not found after multiple attempts");
    }

    /// <summary>
    /// Waits for the XR subsystems to be fully initialized before proceeding.
    /// This prevents "Call to StopSubsystems without an initialized manager" errors.
    /// </summary>
    private IEnumerator WaitForXRInitialization()
    {
        // Wait at least 2 frames for Unity's XR initialization
        yield return null;
        yield return null;

        #if UNITY_ANDROID && !UNITY_EDITOR
        // Wait for XR General Settings to be ready
        var xrSettings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
        if (xrSettings != null)
        {
            int waitAttempts = 0;
            int maxWaitAttempts = 30; // 3 seconds max wait

            while (waitAttempts < maxWaitAttempts)
            {
                var manager = xrSettings.Manager;
                if (manager != null && manager.isInitializationComplete)
                {
                    Debug.Log("[GameManager] XR initialization complete");
                    // Wait one more frame after initialization is complete
                    yield return null;
                    break;
                }

                waitAttempts++;
                yield return new WaitForSeconds(0.1f);
            }

            if (waitAttempts >= maxWaitAttempts)
            {
                Debug.LogWarning("[GameManager] XR initialization timed out, proceeding anyway");
            }
        }
        else
        {
            // No XR settings, wait a bit for potential late initialization
            yield return new WaitForSeconds(0.5f);
        }
        #else
        // In editor, just wait a moment
        yield return new WaitForSeconds(0.1f);
        #endif
    }

    private void InitializeCoreServices()
    {
        // Ensure EventLogger exists
        EventLogger = GetComponentInChildren<EventLogger>();
        if (EventLogger == null)
        {
            GameObject loggerObj = new GameObject("EventLogger");
            loggerObj.transform.SetParent(transform);
            EventLogger = loggerObj.AddComponent<EventLogger>();
        }

        // Add NPC audio loader (must be before NPCs initialize)
        if (GetComponentInChildren<NPCAudioLoader>() == null)
        {
            GameObject audioLoaderObj = new GameObject("NPCAudioLoader");
            audioLoaderObj.transform.SetParent(transform);
            audioLoaderObj.AddComponent<NPCAudioLoader>();
            Debug.Log("[GameManager] Added NPCAudioLoader for NPC audio.");
        }

        // Add development locomotion (persists across scenes)
        if (GetComponentInChildren<DevLocomotion>() == null)
        {
            GameObject locoObj = new GameObject("DevLocomotion");
            locoObj.transform.SetParent(transform);
            locoObj.AddComponent<DevLocomotion>();
            Debug.Log("[GameManager] Added DevLocomotion for development.");
        }

        // Add hand pointer for UI interaction
        if (GetComponentInChildren<HandPointerUI>() == null)
        {
            GameObject pointerObj = new GameObject("HandPointerUI");
            pointerObj.transform.SetParent(transform);
            pointerObj.AddComponent<HandPointerUI>();
            Debug.Log("[GameManager] Added HandPointerUI for hand interaction.");
        }

        // Add hand/controller visualizer
        if (FindAnyObjectByType<HandControllerVisualizer>() == null)
        {
            GameObject vizObj = new GameObject("HandControllerVisualizer");
            vizObj.transform.SetParent(transform);
            vizObj.AddComponent<HandControllerVisualizer>();
            Debug.Log("[GameManager] Added HandControllerVisualizer.");
        }
        else
        {
            Debug.Log("[GameManager] HandControllerVisualizer already exists in scene.");
        }

        // Add guardian boundary visualizer
        if (FindAnyObjectByType<GuardianBoundaryVisualizer>() == null)
        {
            GameObject guardianObj = new GameObject("GuardianBoundaryVisualizer");
            guardianObj.AddComponent<GuardianBoundaryVisualizer>();
            Debug.Log("[GameManager] Added GuardianBoundaryVisualizer.");
        }

        // Add voice input manager for verbal commands
        if (VoiceInputManager.Instance == null)
        {
            GameObject voiceObj = new GameObject("VoiceInputManager");
            voiceObj.transform.SetParent(transform);
            var voiceManager = voiceObj.AddComponent<VoiceInputManager>();
            Debug.Log("[GameManager] Added VoiceInputManager for voice commands.");
        }

        Debug.Log("[GameManager] Core services initialized.");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"[GameManager] Scene loaded: {scene.name}");

        isLoading = false;

        // Reconfigure VR tracking for the new scene
        ConfigureVRTracking();

        // Find scene-specific systems
        ScenarioStateMachine = FindAnyObjectByType<ScenarioStateMachine>();

        // Setup UI colliders for hand tracking interaction
        UIColliderSetup.SetupAllCanvases();

        // Run button tests in MainMenu scene (Editor only)
#if UNITY_EDITOR
        if (scene.name == "MainMenu" && enableDebugFeatures)
        {
            RunMainMenuTests();
        }
#endif

        // Notify listeners
        OnSceneLoadCompleted?.Invoke(scene.name);

        // Publish event
        EventBus.Publish(new SceneLoadedEvent { SceneName = scene.name });
    }

#if UNITY_EDITOR
    private void RunMainMenuTests()
    {
        var tester = FindAnyObjectByType<MainMenuButtonTests>();
        if (tester == null)
        {
            // Create test runner
            GameObject testObj = new GameObject("MainMenuButtonTests");
            tester = testObj.AddComponent<MainMenuButtonTests>();
        }
        tester.RunTests();
    }
#endif

    private void OnSceneUnloaded(Scene scene)
    {
        Debug.Log($"[GameManager] Scene unloaded: {scene.name}");
    }

    #region Scene Loading

    /// <summary>
    /// Loads a scene asynchronously with optional loading screen.
    /// </summary>
    public void LoadScene(string sceneName)
    {
        if (isLoading)
        {
            Debug.LogWarning("[GameManager] Already loading a scene.");
            return;
        }

        StartCoroutine(LoadSceneAsync(sceneName));
    }

    private IEnumerator LoadSceneAsync(string sceneName)
    {
        isLoading = true;
        OnSceneLoadStarted?.Invoke(sceneName);
        EventBus.Publish(new SceneLoadStartedEvent { SceneName = sceneName });

        // Resume time in case we were paused
        if (isPaused)
        {
            ResumeGame();
        }

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;

        // Wait until load is nearly complete
        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }

        // Activate the scene
        asyncLoad.allowSceneActivation = true;

        // Wait for activation
        while (!asyncLoad.isDone)
        {
            yield return null;
        }
    }

    /// <summary>
    /// Loads a scene additively (for tutorial modules).
    /// </summary>
    public void LoadSceneAdditive(string sceneName)
    {
        StartCoroutine(LoadSceneAdditiveAsync(sceneName));
    }

    private IEnumerator LoadSceneAdditiveAsync(string sceneName)
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);

        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        Debug.Log($"[GameManager] Additive scene loaded: {sceneName}");
    }

    /// <summary>
    /// Unloads an additively loaded scene.
    /// </summary>
    public void UnloadScene(string sceneName)
    {
        SceneManager.UnloadSceneAsync(sceneName);
    }

    // Convenience methods for common scene transitions
    public void LoadMainMenu() => LoadScene(mainMenuScene);
    public void LoadTutorialHub() => LoadScene(tutorialHubScene);
    public void LoadBusStopScenario() => LoadScene(busStopScene);
    public void LoadDebrief() => LoadScene(debriefScene);

    #endregion

    #region Pause/Resume

    /// <summary>
    /// Pauses the game. Sets Time.timeScale to 0.
    /// </summary>
    public void PauseGame()
    {
        if (isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        OnGamePaused?.Invoke();
        EventBus.Publish(new GamePausedEvent());

        Debug.Log("[GameManager] Game paused.");
    }

    /// <summary>
    /// Resumes the game. Sets Time.timeScale to 1.
    /// </summary>
    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        OnGameResumed?.Invoke();
        EventBus.Publish(new GameResumedEvent());

        Debug.Log("[GameManager] Game resumed.");
    }

    /// <summary>
    /// Toggles pause state.
    /// </summary>
    public void TogglePause()
    {
        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    #endregion

    #region Application Lifecycle

    /// <summary>
    /// Quits the application.
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("[GameManager] Quitting game.");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_ANDROID
        // On Quest/Android, use the Android activity finish method for cleaner exit
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                currentActivity.Call("finishAndRemoveTask");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[GameManager] Android quit failed: {e.Message}, falling back to Application.Quit");
            Application.Quit();
        }
#else
        Application.Quit();
#endif
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        // Handle Quest headset removal
        if (pauseStatus && !isPaused)
        {
            PauseGame();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // Handle Quest headset put back on
        // Note: Don't auto-resume, let user do it via pause menu
    }

    #endregion
}

// Events for EventBus
public struct SceneLoadStartedEvent
{
    public string SceneName;
}

public struct SceneLoadedEvent
{
    public string SceneName;
}

public struct GamePausedEvent { }
public struct GameResumedEvent { }
