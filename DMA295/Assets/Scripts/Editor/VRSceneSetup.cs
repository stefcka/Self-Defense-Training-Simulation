using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor tool to set up VR components in a scene.
/// Run from menu: StandGuard/Setup VR in Current Scene
/// </summary>
public class VRSceneSetup : EditorWindow
{
    [MenuItem("StandGuard/Setup VR in Current Scene")]
    public static void SetupVR()
    {
        // Find OVRCameraRig prefab
        string[] guids = AssetDatabase.FindAssets("OVRCameraRig t:Prefab");

        if (guids.Length == 0)
        {
            EditorUtility.DisplayDialog("Error",
                "Could not find OVRCameraRig prefab.\n\n" +
                "Make sure the Meta XR SDK is properly installed.",
                "OK");
            return;
        }

        // Check if OVRCameraRig already exists in scene
        var existingRig = Object.FindAnyObjectByType<OVRCameraRig>();
        if (existingRig != null)
        {
            EditorUtility.DisplayDialog("VR Already Setup",
                "OVRCameraRig already exists in this scene.",
                "OK");
            Selection.activeGameObject = existingRig.gameObject;
            return;
        }

        // Remove default Main Camera if it exists
        var mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
        if (mainCamera != null && mainCamera.GetComponent<OVRCameraRig>() == null)
        {
            DestroyImmediate(mainCamera);
        }

        // Instantiate OVRCameraRig
        string prefabPath = AssetDatabase.GUIDToAssetPath(guids[0]);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        GameObject cameraRig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        cameraRig.name = "OVRCameraRig";

        // Position at player spawn if it exists
        var playerSpawn = GameObject.Find("PlayerSpawn");
        if (playerSpawn != null)
        {
            cameraRig.transform.position = playerSpawn.transform.position;
        }
        else
        {
            cameraRig.transform.position = new Vector3(0f, 0f, -2f);
        }

        // Configure OVRManager for hand tracking
        var ovrManager = cameraRig.GetComponent<OVRManager>();
        if (ovrManager != null)
        {
            // These settings match the TDD requirements
            // Note: Some properties may need to be set via serialized property depending on SDK version
            Debug.Log("OVRManager found. Configure hand tracking settings in the Inspector:\n" +
                      "- Hand Tracking Support: Hands Only\n" +
                      "- Hand Tracking Frequency: HIGH");
        }

        // Add OVRHand components if not present
        SetupHandTracking(cameraRig);

        // Mark scene dirty
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Selection.activeGameObject = cameraRig;

        EditorUtility.DisplayDialog("VR Setup Complete",
            "OVRCameraRig added to scene.\n\n" +
            "Configure in Inspector:\n" +
            "1. OVRManager > Hand Tracking Support = Hands Only\n" +
            "2. OVRManager > Hand Tracking Frequency = HIGH\n\n" +
            "Hand tracking components have been added.",
            "OK");
    }

    private static void SetupHandTracking(GameObject cameraRig)
    {
        // Find or create hand anchors
        Transform leftHandAnchor = cameraRig.transform.Find("TrackingSpace/LeftHandAnchor");
        Transform rightHandAnchor = cameraRig.transform.Find("TrackingSpace/RightHandAnchor");

        if (leftHandAnchor != null)
        {
            EnsureHandComponents(leftHandAnchor.gameObject, OVRPlugin.Hand.HandLeft);
        }

        if (rightHandAnchor != null)
        {
            EnsureHandComponents(rightHandAnchor.gameObject, OVRPlugin.Hand.HandRight);
        }
    }

    private static void EnsureHandComponents(GameObject handAnchor, OVRPlugin.Hand handType)
    {
        // Check for OVRHand
        var ovrHand = handAnchor.GetComponent<OVRHand>();
        if (ovrHand == null)
        {
            ovrHand = handAnchor.AddComponent<OVRHand>();
        }

        // Check for OVRSkeleton
        var ovrSkeleton = handAnchor.GetComponent<OVRSkeleton>();
        if (ovrSkeleton == null)
        {
            ovrSkeleton = handAnchor.AddComponent<OVRSkeleton>();
        }

        // Check for OVRMesh (for hand visualization)
        var ovrMesh = handAnchor.GetComponent<OVRMesh>();
        if (ovrMesh == null)
        {
            ovrMesh = handAnchor.AddComponent<OVRMesh>();
        }

        // Check for OVRMeshRenderer
        var ovrMeshRenderer = handAnchor.GetComponent<OVRMeshRenderer>();
        if (ovrMeshRenderer == null)
        {
            ovrMeshRenderer = handAnchor.AddComponent<OVRMeshRenderer>();
        }

        // Check for SkinnedMeshRenderer (required by OVRMeshRenderer)
        var skinnedMeshRenderer = handAnchor.GetComponent<SkinnedMeshRenderer>();
        if (skinnedMeshRenderer == null)
        {
            skinnedMeshRenderer = handAnchor.AddComponent<SkinnedMeshRenderer>();
        }
    }

    [MenuItem("StandGuard/Add Hand Tracking State")]
    public static void AddHandTrackingState()
    {
        // Create HandTrackingState object that caches hand data per frame
        var existing = Object.FindAnyObjectByType<HandTrackingState>();
        if (existing != null)
        {
            EditorUtility.DisplayDialog("Already Exists",
                "HandTrackingState already exists in scene.",
                "OK");
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        GameObject handTrackingState = new GameObject("HandTrackingState");
        handTrackingState.AddComponent<HandTrackingState>();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = handTrackingState;

        EditorUtility.DisplayDialog("Hand Tracking State Added",
            "HandTrackingState component added.\n\n" +
            "This caches per-frame hand tracking data for use by:\n" +
            "- Fence Position Detector\n" +
            "- Strike Detector\n" +
            "- Gesture Recognizer\n" +
            "- Dodge Detector",
            "OK");
    }

    [MenuItem("StandGuard/Setup Core Systems")]
    public static void SetupCoreSystems()
    {
        // Create or find GameManager
        var gameManager = Object.FindAnyObjectByType<GameManager>();
        if (gameManager == null)
        {
            GameObject gmObj = new GameObject("GameManager");
            gameManager = gmObj.AddComponent<GameManager>();
            Debug.Log("Created GameManager");
        }

        // Add EventLogger as child of GameManager
        var eventLogger = Object.FindAnyObjectByType<EventLogger>();
        if (eventLogger == null)
        {
            GameObject loggerObj = new GameObject("EventLogger");
            loggerObj.transform.SetParent(gameManager.transform);
            eventLogger = loggerObj.AddComponent<EventLogger>();
            Debug.Log("Created EventLogger");
        }

        // Add ScoringSystem as child of GameManager
        var scoringSystem = Object.FindAnyObjectByType<ScoringSystem>();
        if (scoringSystem == null)
        {
            GameObject scoringObj = new GameObject("ScoringSystem");
            scoringObj.transform.SetParent(gameManager.transform);
            scoringSystem = scoringObj.AddComponent<ScoringSystem>();
            Debug.Log("Created ScoringSystem");
        }

        // Create Player Systems container
        GameObject playerSystems = GameObject.Find("PlayerSystems");
        if (playerSystems == null)
        {
            playerSystems = new GameObject("PlayerSystems");
        }

        // Add player detection systems
        if (playerSystems.GetComponent<FencePositionDetector>() == null)
            playerSystems.AddComponent<FencePositionDetector>();

        if (playerSystems.GetComponent<GestureRecognizer>() == null)
            playerSystems.AddComponent<GestureRecognizer>();

        if (playerSystems.GetComponent<CooperStateTracker>() == null)
            playerSystems.AddComponent<CooperStateTracker>();

        if (playerSystems.GetComponent<DodgeDetector>() == null)
            playerSystems.AddComponent<DodgeDetector>();

        if (playerSystems.GetComponent<StrikeDetector>() == null)
            playerSystems.AddComponent<StrikeDetector>();

        // Create NPC Manager
        var npcManager = Object.FindAnyObjectByType<NPCManager>();
        if (npcManager == null)
        {
            GameObject npcMgrObj = new GameObject("NPCManager");
            npcManager = npcMgrObj.AddComponent<NPCManager>();
            Debug.Log("Created NPCManager");
        }

        // Create Scenario State Machine
        var scenarioSM = Object.FindAnyObjectByType<ScenarioStateMachine>();
        if (scenarioSM == null)
        {
            GameObject smObj = new GameObject("ScenarioStateMachine");
            scenarioSM = smObj.AddComponent<ScenarioStateMachine>();
            Debug.Log("Created ScenarioStateMachine");
        }

        // Create Audio Priority Manager
        var audioPriorityManager = Object.FindAnyObjectByType<AudioPriorityManager>();
        if (audioPriorityManager == null)
        {
            GameObject audioObj = new GameObject("AudioPriorityManager");
            audioPriorityManager = audioObj.AddComponent<AudioPriorityManager>();
            Debug.Log("Created AudioPriorityManager");
        }

        // Create Environmental Audio Manager
        var envAudioManager = Object.FindAnyObjectByType<EnvironmentalAudioManager>();
        if (envAudioManager == null)
        {
            GameObject envAudioObj = new GameObject("EnvironmentalAudioManager");
            envAudioManager = envAudioObj.AddComponent<EnvironmentalAudioManager>();
            Debug.Log("Created EnvironmentalAudioManager");
        }

        // Create Instructional Pause Manager
        var pauseManager = Object.FindAnyObjectByType<InstructionalPauseManager>();
        if (pauseManager == null)
        {
            GameObject pauseObj = new GameObject("InstructionalPauseManager");
            pauseManager = pauseObj.AddComponent<InstructionalPauseManager>();
            Debug.Log("Created InstructionalPauseManager");
        }

        // Create Session Logger (Discord webhook reporting)
        var sessionLogger = Object.FindAnyObjectByType<SessionLogger>();
        if (sessionLogger == null)
        {
            GameObject sessionObj = new GameObject("SessionLogger");
            sessionLogger = sessionObj.AddComponent<SessionLogger>();
            Debug.Log("Created SessionLogger (Discord webhook)");
        }

        // Create Player Spawn Manager (moves camera rig to spawn point at runtime)
        var spawnManager = Object.FindAnyObjectByType<PlayerSpawnManager>();
        if (spawnManager == null)
        {
            GameObject spawnObj = new GameObject("PlayerSpawnManager");
            spawnManager = spawnObj.AddComponent<PlayerSpawnManager>();
            Debug.Log("Created PlayerSpawnManager");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("Core Systems Setup",
            "Core systems added to scene:\n\n" +
            "- GameManager (with EventLogger, ScoringSystem)\n" +
            "- PlayerSystems:\n" +
            "  - FencePositionDetector\n" +
            "  - GestureRecognizer\n" +
            "  - CooperStateTracker\n" +
            "  - DodgeDetector\n" +
            "  - StrikeDetector\n" +
            "- NPCManager\n" +
            "- ScenarioStateMachine\n" +
            "- AudioPriorityManager\n" +
            "- EnvironmentalAudioManager\n" +
            "- InstructionalPauseManager\n" +
            "- SessionLogger (Discord reports)\n" +
            "- PlayerSpawnManager (runtime spawn positioning)",
            "OK");
    }

    [MenuItem("StandGuard/Setup UI Systems")]
    public static void SetupUISystems()
    {
        // Create UI Systems container
        GameObject uiSystems = GameObject.Find("UISystems");
        if (uiSystems == null)
        {
            uiSystems = new GameObject("UISystems");
        }

        // Add Cooper Border Renderer
        var cooperBorder = Object.FindAnyObjectByType<CooperIndicator>();
        if (cooperBorder == null)
        {
            GameObject borderObj = new GameObject("CooperIndicator");
            borderObj.transform.SetParent(uiSystems.transform);
            cooperBorder = borderObj.AddComponent<CooperIndicator>();
            Debug.Log("Created CooperIndicator");
        }

        // Add Verbal Playlist Panel Manager
        var verbalPanel = Object.FindAnyObjectByType<VerbalPlaylistPanelManager>();
        if (verbalPanel == null)
        {
            GameObject panelObj = new GameObject("VerbalPlaylistPanelManager");
            panelObj.transform.SetParent(uiSystems.transform);
            verbalPanel = panelObj.AddComponent<VerbalPlaylistPanelManager>();
            Debug.Log("Created VerbalPlaylistPanelManager");
        }

        // Setup Countdown Timer on bus stop sign
        var countdownTimer = Object.FindAnyObjectByType<CountdownTimerUI>();
        if (countdownTimer == null)
        {
            // Find the countdown display in the scene
            GameObject countdownDisplay = GameObject.Find("CountdownDisplay");
            if (countdownDisplay != null)
            {
                countdownTimer = countdownDisplay.AddComponent<CountdownTimerUI>();
                Debug.Log("Added CountdownTimerUI to CountdownDisplay");
            }
            else
            {
                // Create standalone if no display found
                GameObject timerObj = new GameObject("CountdownTimerUI");
                timerObj.transform.SetParent(uiSystems.transform);
                countdownTimer = timerObj.AddComponent<CountdownTimerUI>();
                Debug.Log("Created standalone CountdownTimerUI");
            }
        }

        // Add InstructionPanel
        var instructionPanel = Object.FindAnyObjectByType<InstructionPanel>();
        if (instructionPanel == null)
        {
            GameObject panelObj = new GameObject("InstructionPanel");
            panelObj.transform.SetParent(uiSystems.transform);
            instructionPanel = panelObj.AddComponent<InstructionPanel>();
            Debug.Log("Created InstructionPanel");
        }

        // Add ScanningHighlightManager
        var scanningHighlight = Object.FindAnyObjectByType<ScanningHighlightManager>();
        if (scanningHighlight == null)
        {
            GameObject scanObj = new GameObject("ScanningHighlightManager");
            scanObj.transform.SetParent(uiSystems.transform);
            scanningHighlight = scanObj.AddComponent<ScanningHighlightManager>();
            Debug.Log("Created ScanningHighlightManager");
        }

        // Add HeadsUpDisplay
        var hud = Object.FindAnyObjectByType<HeadsUpDisplay>();
        if (hud == null)
        {
            GameObject hudObj = new GameObject("HeadsUpDisplay");
            hudObj.transform.SetParent(uiSystems.transform);
            hud = hudObj.AddComponent<HeadsUpDisplay>();
            Debug.Log("Created HeadsUpDisplay");
        }

        // Add Distance Ring Renderers to NPCs
        SetupDistanceRingsOnNPCs();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("UI Systems Setup",
            "UI systems added to scene:\n\n" +
            "- CooperIndicator (screen border effect)\n" +
            "- VerbalPlaylistPanelManager (phrase panels)\n" +
            "- CountdownTimerUI (5-minute countdown)\n" +
            "- DistanceRingRenderer (singleton for all NPCs)\n" +
            "- InstructionPanel (state instructions)\n" +
            "- ScanningHighlightManager (gaze scanning)\n" +
            "- HeadsUpDisplay (HUD messages)",
            "OK");
    }

    private static void SetupDistanceRingsOnNPCs()
    {
        // DistanceRingRenderer is a singleton that manages rings for ALL NPCs
        // It should be on its own GameObject, NOT on individual NPCs

        // Check if DistanceRingRenderer already exists
        var existing = Object.FindAnyObjectByType<DistanceRingRenderer>();
        if (existing != null)
        {
            Debug.Log($"DistanceRingRenderer already exists on {existing.gameObject.name}");
            return;
        }

        // Create dedicated GameObject for DistanceRingRenderer
        GameObject ringRenderer = new GameObject("DistanceRingRenderer");
        ringRenderer.AddComponent<DistanceRingRenderer>();

        // Parent to GameManager if it exists, otherwise leave at root
        var gameManager = Object.FindAnyObjectByType<GameManager>();
        if (gameManager != null)
        {
            ringRenderer.transform.SetParent(gameManager.transform);
        }

        Debug.Log("Created DistanceRingRenderer singleton GameObject");
    }

    [MenuItem("StandGuard/Attach NPC Scripts")]
    public static void AttachNPCScripts()
    {
        int attached = 0;

        // Criminal NPC
        GameObject criminal = GameObject.Find("Criminal") ?? GameObject.Find("Criminal_Placeholder");
        if (criminal != null && criminal.GetComponent<CriminalNPC>() == null)
        {
            criminal.AddComponent<CriminalNPC>();
            attached++;
            Debug.Log("Attached CriminalNPC script");
        }

        // Old Lady NPC
        GameObject oldLady = GameObject.Find("OldLady") ?? GameObject.Find("OldLady_Placeholder");
        if (oldLady != null && oldLady.GetComponent<OldLadyNPC>() == null)
        {
            oldLady.AddComponent<OldLadyNPC>();
            attached++;
            Debug.Log("Attached OldLadyNPC script");
        }

        // Homeless NPC
        GameObject homeless = GameObject.Find("Homeless") ?? GameObject.Find("Homeless_Placeholder");
        if (homeless != null && homeless.GetComponent<HomelessNPC>() == null)
        {
            homeless.AddComponent<HomelessNPC>();
            attached++;
            Debug.Log("Attached HomelessNPC script");
        }

        // Pedestrian NPC
        GameObject pedestrian = GameObject.Find("Pedestrian") ?? GameObject.Find("Pedestrian_Placeholder");
        if (pedestrian != null && pedestrian.GetComponent<PedestrianNPC>() == null)
        {
            pedestrian.AddComponent<PedestrianNPC>();
            attached++;
            Debug.Log("Attached PedestrianNPC script");
        }

        // Bus Driver NPC
        GameObject busDriver = GameObject.Find("BusDriver") ?? GameObject.Find("BusDriver_Placeholder");
        if (busDriver != null && busDriver.GetComponent<BusDriverNPC>() == null)
        {
            busDriver.AddComponent<BusDriverNPC>();
            attached++;
            Debug.Log("Attached BusDriverNPC script");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("NPC Scripts Attached",
            $"Attached {attached} NPC scripts:\n\n" +
            "- CriminalNPC (behavior tree)\n" +
            "- OldLadyNPC (state machine)\n" +
            "- HomelessNPC (state machine)\n" +
            "- PedestrianNPC (state machine)\n" +
            "- BusDriverNPC (state machine)",
            "OK");
    }

    [MenuItem("StandGuard/Full Scene Setup", priority = -1)]
    public static void FullSceneSetup()
    {
        // Generate scene
        BusStopSceneGenerator.GenerateBusStopScene();

        // Setup VR
        SetupVR();

        // Add hand tracking state
        AddHandTrackingState();

        // Setup core systems
        SetupCoreSystems();

        // Setup UI systems
        SetupUISystems();

        // Attach NPC scripts
        AttachNPCScripts();

        Debug.Log("Full scene setup complete!");
    }

    [MenuItem("StandGuard/Setup NavMesh")]
    public static void SetupNavMesh()
    {
        // Check if AI Navigation package is installed by looking for NavMeshSurface type
        System.Type navMeshSurfaceType = System.Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");

        if (navMeshSurfaceType == null)
        {
            // Package not installed - guide user to install it
            bool install = EditorUtility.DisplayDialog("AI Navigation Package Required",
                "Unity 6 requires the AI Navigation package for NavMesh.\n\n" +
                "To install:\n" +
                "1. Open Window > Package Manager\n" +
                "2. Click '+' > Add package by name\n" +
                "3. Enter: com.unity.ai.navigation\n" +
                "4. Click Add\n\n" +
                "Then run this menu item again.",
                "Open Package Manager", "Cancel");

            if (install)
            {
                UnityEditor.PackageManager.UI.Window.Open("");
            }
            return;
        }

        // Package is installed - create NavMeshSurface
        GameObject navMeshObj = GameObject.Find("NavMesh");
        if (navMeshObj == null)
        {
            navMeshObj = new GameObject("NavMesh");
        }

        // Add NavMeshSurface component if not present
        var existingSurface = navMeshObj.GetComponent(navMeshSurfaceType);
        if (existingSurface == null)
        {
            existingSurface = navMeshObj.AddComponent(navMeshSurfaceType);
        }

        // Call BuildNavMesh via reflection
        var buildMethod = navMeshSurfaceType.GetMethod("BuildNavMesh");
        if (buildMethod != null)
        {
            buildMethod.Invoke(existingSurface, null);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = navMeshObj;

        EditorUtility.DisplayDialog("NavMesh Created",
            "NavMeshSurface has been created and baked.\n\n" +
            "NPCs with NavMeshAgent can now navigate the scene.\n\n" +
            "To rebake after scene changes, select the NavMesh object and click 'Bake' in the Inspector.",
            "OK");
    }
}
