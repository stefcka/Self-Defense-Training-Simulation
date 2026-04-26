using UnityEngine;
using UnityEditor;

/// <summary>
/// Quick access menu items for StandGuard VR development.
/// </summary>
public class StandGuardMenuItems
{
    [MenuItem("StandGuard/Open Scene/Bus Stop Scenario")]
    public static void OpenBusStopScene()
    {
        OpenSceneIfExists("Assets/Scenes/BusStopScenario.unity", "BusStopScenario",
            "Use StandGuard > Generate Bus Stop Scene first.");
    }

    [MenuItem("StandGuard/Open Scene/Main Menu")]
    public static void OpenMainMenuScene()
    {
        OpenSceneIfExists("Assets/Scenes/MainMenu.unity", "MainMenu",
            "Use StandGuard > Generate Main Menu Scene first.");
    }

    [MenuItem("StandGuard/Open Scene/Debrief")]
    public static void OpenDebriefScene()
    {
        OpenSceneIfExists("Assets/Scenes/Debrief.unity", "Debrief",
            "Use StandGuard > Generate Debrief Scene first.");
    }

    [MenuItem("StandGuard/Open Scene/Tutorial Hub")]
    public static void OpenTutorialHubScene()
    {
        OpenSceneIfExists("Assets/Scenes/TutorialHub.unity", "TutorialHub",
            "Use StandGuard > Generate Tutorial Hub Scene first.");
    }

    private static void OpenSceneIfExists(string scenePath, string sceneName, string helpMessage)
    {
        if (System.IO.File.Exists(scenePath))
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);
        }
        else
        {
            EditorUtility.DisplayDialog("Scene Not Found",
                $"{sceneName}.unity not found.\n\n{helpMessage}",
                "OK");
        }
    }

    [MenuItem("StandGuard/Quick Setup (Scene + VR)", priority = 0)]
    public static void QuickSetup()
    {
        // Generate scene
        BusStopSceneGenerator.GenerateBusStopScene();

        // Setup VR
        VRSceneSetup.SetupVR();

        // Add hand tracking state
        VRSceneSetup.AddHandTrackingState();

        Debug.Log("StandGuard Quick Setup complete!");
    }

    [MenuItem("StandGuard/Documentation/Open TDD (if available)")]
    public static void OpenTDD()
    {
        string tddPath = @"C:\VR Projects\DMA295\Documents\StandGuard_VR_Technical_Design_Document.docx";
        if (System.IO.File.Exists(tddPath))
        {
            System.Diagnostics.Process.Start(tddPath);
        }
        else
        {
            EditorUtility.DisplayDialog("File Not Found",
                "Technical Design Document not found at expected path.",
                "OK");
        }
    }

    [MenuItem("StandGuard/Documentation/Open GDD (if available)")]
    public static void OpenGDD()
    {
        string gddPath = @"C:\VR Projects\DMA295\Documents\StandGuard_VR_Game_Design_Document_v9.docx";
        if (System.IO.File.Exists(gddPath))
        {
            System.Diagnostics.Process.Start(gddPath);
        }
        else
        {
            EditorUtility.DisplayDialog("File Not Found",
                "Game Design Document not found at expected path.",
                "OK");
        }
    }

    [MenuItem("StandGuard/GitHub Issues")]
    public static void OpenGitHubIssues()
    {
        Application.OpenURL("https://github.com/wendellj/DMA295/issues");
    }

    [MenuItem("StandGuard/Add Missing Audio Managers")]
    public static void AddMissingAudioManagers()
    {
        int added = 0;

        // Add Environmental Audio Manager if missing
        var envAudio = Object.FindAnyObjectByType<EnvironmentalAudioManager>();
        if (envAudio == null)
        {
            GameObject obj = new GameObject("EnvironmentalAudioManager");
            obj.AddComponent<EnvironmentalAudioManager>();
            Debug.Log("Added EnvironmentalAudioManager to scene");
            added++;
        }

        // Add Instructional Pause Manager if missing
        var pauseMgr = Object.FindAnyObjectByType<InstructionalPauseManager>();
        if (pauseMgr == null)
        {
            GameObject obj = new GameObject("InstructionalPauseManager");
            obj.AddComponent<InstructionalPauseManager>();
            Debug.Log("Added InstructionalPauseManager to scene");
            added++;
        }

        // Add Audio Priority Manager if missing
        var audioPriority = Object.FindAnyObjectByType<AudioPriorityManager>();
        if (audioPriority == null)
        {
            GameObject obj = new GameObject("AudioPriorityManager");
            obj.AddComponent<AudioPriorityManager>();
            Debug.Log("Added AudioPriorityManager to scene");
            added++;
        }

        if (added > 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Audio Managers Added",
                $"Added {added} missing audio manager(s) to the scene.\n\n" +
                "Don't forget to save the scene!",
                "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Already Present",
                "All audio managers are already in the scene.",
                "OK");
        }
    }

    [MenuItem("StandGuard/Generate All Scenes", priority = -2)]
    public static void GenerateAllScenes()
    {
        bool proceed = EditorUtility.DisplayDialog("Generate All Scenes",
            "This will generate/regenerate all StandGuard VR scenes:\n\n" +
            "- MainMenu.unity\n" +
            "- BusStopScenario.unity\n" +
            "- Debrief.unity\n" +
            "- TutorialHub.unity\n\n" +
            "Existing scenes will be overwritten.",
            "Generate", "Cancel");

        if (!proceed) return;

        // Generate Main Menu
        MainMenuSceneGenerator.GenerateMainMenuScene();

        // Generate Bus Stop Scenario with full setup
        VRSceneSetup.FullSceneSetup();

        // Generate Debrief
        DebriefSceneGenerator.GenerateDebriefScene();

        // Generate Tutorial Hub
        TutorialHubSceneGenerator.GenerateTutorialHubScene();

        // Add scenes to build settings
        AddScenesToBuildSettings();

        EditorUtility.DisplayDialog("All Scenes Generated",
            "All StandGuard VR scenes have been generated:\n\n" +
            "- Assets/Scenes/MainMenu.unity\n" +
            "- Assets/Scenes/BusStopScenario.unity\n" +
            "- Assets/Scenes/Debrief.unity\n" +
            "- Assets/Scenes/TutorialHub.unity\n\n" +
            "Scenes have been added to Build Settings.",
            "OK");
    }

    [MenuItem("StandGuard/Add Scenes to Build Settings")]
    public static void AddScenesToBuildSettings()
    {
        string[] scenePaths = {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/BusStopScenario.unity",
            "Assets/Scenes/Debrief.unity"
        };

        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();

        foreach (string path in scenePaths)
        {
            if (System.IO.File.Exists(path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
                Debug.Log($"Added to build settings: {path}");
            }
            else
            {
                Debug.LogWarning($"Scene not found, skipping: {path}");
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Build settings updated with StandGuard scenes.");
    }

    [MenuItem("StandGuard/Validate Project Setup")]
    public static void ValidateProjectSetup()
    {
        System.Text.StringBuilder report = new System.Text.StringBuilder();
        report.AppendLine("=== StandGuard VR Project Validation ===\n");

        // Check scenes
        report.AppendLine("SCENES:");
        CheckFile(report, "Assets/Scenes/MainMenu.unity", "Main Menu Scene");
        CheckFile(report, "Assets/Scenes/BusStopScenario.unity", "Bus Stop Scenario Scene");
        CheckFile(report, "Assets/Scenes/Debrief.unity", "Debrief Scene");

        // Check core scripts
        report.AppendLine("\nCORE SYSTEMS:");
        CheckScript(report, "GameManager");
        CheckScript(report, "EventBus");
        CheckScript(report, "EventLogger");
        CheckScript(report, "ScenarioStateMachine");
        CheckScript(report, "ScoringSystem");

        // Check player scripts
        report.AppendLine("\nPLAYER SYSTEMS:");
        CheckScript(report, "HandTrackingState");
        CheckScript(report, "FencePositionDetector");
        CheckScript(report, "GestureRecognizer");
        CheckScript(report, "CooperStateTracker");
        CheckScript(report, "DodgeDetector");
        CheckScript(report, "StrikeDetector");

        // Check NPC scripts
        report.AppendLine("\nNPC SYSTEMS:");
        CheckScript(report, "NPCBase");
        CheckScript(report, "NPCManager");
        CheckScript(report, "CriminalNPC");
        CheckScript(report, "OldLadyNPC");
        CheckScript(report, "HomelessNPC");
        CheckScript(report, "PedestrianNPC");
        CheckScript(report, "BusDriverNPC");

        // Check UI scripts
        report.AppendLine("\nUI SYSTEMS:");
        CheckScript(report, "MainMenuManager");
        CheckScript(report, "PauseMenu");
        CheckScript(report, "DebriefManager");
        CheckScript(report, "CountdownTimerUI");
        CheckScript(report, "CooperIndicator");
        CheckScript(report, "DistanceRingRenderer");
        CheckScript(report, "VerbalPlaylistPanelManager");

        // Check audio
        report.AppendLine("\nAUDIO:");
        CheckScript(report, "AudioPriorityManager");

        Debug.Log(report.ToString());
        EditorUtility.DisplayDialog("Validation Complete",
            "Project validation complete.\n\nSee Console for detailed report.",
            "OK");
    }

    private static void CheckFile(System.Text.StringBuilder report, string path, string name)
    {
        if (System.IO.File.Exists(path))
            report.AppendLine($"  [OK] {name}");
        else
            report.AppendLine($"  [MISSING] {name}");
    }

    private static void CheckScript(System.Text.StringBuilder report, string scriptName)
    {
        string[] guids = AssetDatabase.FindAssets($"t:MonoScript {scriptName}");
        if (guids.Length > 0)
            report.AppendLine($"  [OK] {scriptName}");
        else
            report.AppendLine($"  [MISSING] {scriptName}");
    }
}
