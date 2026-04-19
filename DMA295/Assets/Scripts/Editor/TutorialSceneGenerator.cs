using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.IO;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Editor utility to generate tutorial module scenes.
/// Creates properly configured scenes with VR setup, module components, and exercises.
/// </summary>
public class TutorialSceneGenerator : EditorWindow
{
    private static readonly string[] ModuleNames = {
        "Tutorial_Module1_Awareness",
        "Tutorial_Module2_Psychology",
        "Tutorial_Module3_Verbal",
        "Tutorial_Module4_Physical",
        "Tutorial_Module5_Mental"
    };

    private static readonly string[] ModuleDisplayNames = {
        "Situational Awareness",
        "Criminal Psychology",
        "MUC & Verbal Playlist",
        "Physical Defense",
        "Mental Preparedness"
    };

    [MenuItem("StandGuard/Generate Tutorial Scenes")]
    public static void ShowWindow()
    {
        GetWindow<TutorialSceneGenerator>("Tutorial Scene Generator");
    }

    [MenuItem("StandGuard/Fix Shaders in Current Scene (URP)")]
    public static void FixShadersInCurrentScene()
    {
        int fixedCount = 0;
        var renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);

        foreach (var renderer in renderers)
        {
            var materials = renderer.sharedMaterials;
            bool changed = false;

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && materials[i].shader != null)
                {
                    string shaderName = materials[i].shader.name;
                    if (shaderName == "Standard" || shaderName == "Hidden/InternalErrorShader")
                    {
                        Color originalColor = materials[i].color;
                        materials[i] = CreateURPMaterial(originalColor);
                        changed = true;
                        fixedCount++;
                    }
                }
            }

            if (changed)
            {
                renderer.sharedMaterials = materials;
                EditorUtility.SetDirty(renderer);
            }
        }

        if (fixedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[TutorialSceneGenerator] Fixed {fixedCount} materials to use URP Lit shader");
        }
        else
        {
            Debug.Log("[TutorialSceneGenerator] No Standard shader materials found to fix");
        }
    }

    [MenuItem("StandGuard/Fix All Issues in Current Scene")]
    public static void FixAllIssuesInCurrentScene()
    {
        Debug.Log("[TutorialSceneGenerator] Fixing all issues in current scene...");
        FixShadersInCurrentScene();
        FixInputSystemInCurrentScene();
        FixTrackingOriginInCurrentScene();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[TutorialSceneGenerator] All fixes applied to current scene. Remember to save!");
    }

    [MenuItem("StandGuard/Fix All Issues in All Tutorial Scenes")]
    public static void FixAllIssuesInAllTutorialScenes()
    {
        string currentScenePath = SceneManager.GetActiveScene().path;
        int totalFixed = 0;

        foreach (string sceneName in ModuleNames)
        {
            string scenePath = $"Assets/Scenes/{sceneName}.unity";
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[TutorialSceneGenerator] Scene not found: {scenePath}");
                continue;
            }

            EditorSceneManager.OpenScene(scenePath);
            FixShadersInCurrentScene();
            FixInputSystemInCurrentScene();
            FixTrackingOriginInCurrentScene();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            totalFixed++;
        }

        // Return to original scene
        if (!string.IsNullOrEmpty(currentScenePath) && File.Exists(currentScenePath))
        {
            EditorSceneManager.OpenScene(currentScenePath);
        }

        Debug.Log($"[TutorialSceneGenerator] Fixed all issues in {totalFixed} tutorial scenes");
    }

    private static void FixTrackingOriginInCurrentScene()
    {
        var ovrManager = Object.FindAnyObjectByType<OVRManager>();
        if (ovrManager != null && ovrManager.trackingOriginType != OVRManager.TrackingOrigin.FloorLevel)
        {
            ovrManager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
            EditorUtility.SetDirty(ovrManager);
            Debug.Log("[TutorialSceneGenerator] Set tracking origin to FloorLevel");
        }
    }

    [MenuItem("StandGuard/Fix Shaders in All Tutorial Scenes (URP)")]
    public static void FixShadersInAllTutorialScenes()
    {
        string currentScenePath = SceneManager.GetActiveScene().path;
        int totalFixed = 0;

        foreach (string sceneName in ModuleNames)
        {
            string scenePath = $"Assets/Scenes/{sceneName}.unity";
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[TutorialSceneGenerator] Scene not found: {scenePath}");
                continue;
            }

            EditorSceneManager.OpenScene(scenePath);
            FixShadersInCurrentScene();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            totalFixed++;
        }

        // Return to original scene
        if (!string.IsNullOrEmpty(currentScenePath) && File.Exists(currentScenePath))
        {
            EditorSceneManager.OpenScene(currentScenePath);
        }

        Debug.Log($"[TutorialSceneGenerator] Fixed shaders in {totalFixed} tutorial scenes");
    }

    /// <summary>
    /// Creates a material using URP Lit shader with the specified color.
    /// Falls back to Standard shader if URP is not available.
    /// </summary>
    private static Material CreateURPMaterial(Color color)
    {
        // Try URP Lit shader first
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            // Try alternative URP shader names
            urpLit = Shader.Find("Shader Graphs/Lit");
        }
        if (urpLit == null)
        {
            // Fallback to Standard (Built-in RP)
            urpLit = Shader.Find("Standard");
            Debug.LogWarning("[TutorialSceneGenerator] URP Lit shader not found, using Standard shader");
        }

        Material mat = new Material(urpLit);
        mat.SetColor("_BaseColor", color); // URP uses _BaseColor instead of _Color
        mat.color = color; // Also set legacy color for compatibility
        return mat;
    }

    [MenuItem("StandGuard/Fix Input System in Current Scene")]
    public static void FixInputSystemInCurrentScene()
    {
        // Find EventSystem with StandaloneInputModule and replace with InputSystemUIInputModule
        var eventSystem = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (eventSystem == null)
        {
            Debug.LogWarning("[TutorialSceneGenerator] No EventSystem found in scene");
            return;
        }

        var standaloneModule = eventSystem.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        if (standaloneModule != null)
        {
#if ENABLE_INPUT_SYSTEM
            Object.DestroyImmediate(standaloneModule);
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[TutorialSceneGenerator] Replaced StandaloneInputModule with InputSystemUIInputModule");
#else
            Debug.Log("[TutorialSceneGenerator] Input System package not enabled - no changes needed");
#endif
        }
        else
        {
            Debug.Log("[TutorialSceneGenerator] No StandaloneInputModule found - scene may already be fixed");
        }
    }

    [MenuItem("StandGuard/Generate All Tutorial Scenes (Auto)")]
    public static void GenerateAllScenes()
    {
        if (!EditorUtility.DisplayDialog("Generate Tutorial Scenes",
            "This will create 5 tutorial module scenes. Existing scenes with the same names will be overwritten.\n\nProceed?",
            "Generate", "Cancel"))
        {
            return;
        }

        for (int i = 0; i < 5; i++)
        {
            GenerateModuleScene(i);
        }

        AddScenesToBuildSettings();

        EditorUtility.DisplayDialog("Complete",
            "Generated 5 tutorial module scenes and added them to Build Settings.",
            "OK");
    }

    private void OnGUI()
    {
        GUILayout.Label("Tutorial Scene Generator", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "This tool generates tutorial module scenes with proper VR setup, " +
            "module components, exercises, and UI.", MessageType.Info);

        EditorGUILayout.Space();

        GUILayout.Label("Generate Individual Scenes:", EditorStyles.boldLabel);
        for (int i = 0; i < 5; i++)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"Module {i + 1}: {ModuleDisplayNames[i]}");
            if (GUILayout.Button("Generate", GUILayout.Width(80)))
            {
                GenerateModuleScene(i);
            }
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Generate All Scenes", GUILayout.Height(30)))
        {
            GenerateAllScenes();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Add Scenes to Build Settings"))
        {
            AddScenesToBuildSettings();
        }
    }

    private static void GenerateModuleScene(int moduleIndex)
    {
        string sceneName = ModuleNames[moduleIndex];
        string scenePath = $"Assets/Scenes/{sceneName}.unity";

        // Create new scene
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Create scene content
        CreateDirectionalLight();
        CreateFloor();
        CreateVRRig();
        CreateModuleContent(moduleIndex);
        CreateEventSystem();

        // Save scene
        EditorSceneManager.SaveScene(newScene, scenePath);

        Debug.Log($"[TutorialSceneGenerator] Created scene: {scenePath}");
    }

    private static void CreateDirectionalLight()
    {
        GameObject lightObj = new GameObject("Directional Light");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.95f, 0.85f);
        light.intensity = 1f;
        light.shadows = LightShadows.Soft;

        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        lightObj.transform.position = new Vector3(0, 3, 0);
    }

    private static void CreateFloor()
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(2, 1, 2);

        // Create a simple material using URP Lit shader
        var renderer = floor.GetComponent<MeshRenderer>();
        Material floorMat = CreateURPMaterial(new Color(0.2f, 0.2f, 0.25f));
        renderer.sharedMaterial = floorMat;
    }

    private static void CreateVRRig()
    {
        // Try to find OVRCameraRig prefab
        string[] guids = AssetDatabase.FindAssets("OVRCameraRig t:Prefab");
        GameObject rigPrefab = null;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("OVRCameraRig.prefab") && !path.Contains("Interaction"))
            {
                rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                break;
            }
        }

        if (rigPrefab != null)
        {
            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.transform.position = Vector3.zero;

            // Ensure OVRManager exists and is set to FloorLevel tracking
            var ovrManager = rig.GetComponent<OVRManager>();
            if (ovrManager == null)
            {
                ovrManager = rig.AddComponent<OVRManager>();
            }
            ovrManager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;

            Debug.Log("[TutorialSceneGenerator] Added OVRCameraRig with FloorLevel tracking");
        }
        else
        {
            // Create fallback camera
            GameObject cameraObj = new GameObject("Main Camera");
            cameraObj.tag = "MainCamera";
            cameraObj.AddComponent<Camera>();
            cameraObj.AddComponent<AudioListener>();
            cameraObj.transform.position = new Vector3(0, 1.6f, 0);
            Debug.LogWarning("[TutorialSceneGenerator] OVRCameraRig prefab not found - created fallback camera");
        }

        // Create HandPointerUI
        GameObject pointerObj = new GameObject("HandPointerUI");
        pointerObj.AddComponent<HandPointerUI>();
    }

    private static void CreateModuleContent(int moduleIndex)
    {
        // Create TutorialSceneSetup
        GameObject setupObj = new GameObject("TutorialSceneSetup");
        var setup = setupObj.AddComponent<TutorialSceneSetup>();

        // Set module index via SerializedObject
        SerializedObject serializedSetup = new SerializedObject(setup);
        serializedSetup.FindProperty("moduleIndex").intValue = moduleIndex;
        serializedSetup.ApplyModifiedPropertiesWithoutUndo();

        // Create module parent
        GameObject moduleObj = new GameObject($"Module{moduleIndex + 1}_{ModuleDisplayNames[moduleIndex].Replace(" ", "_")}");

        // Create module component and exercises based on index
        switch (moduleIndex)
        {
            case 0:
                CreateModule1Content(moduleObj);
                break;
            case 1:
                CreateModule2Content(moduleObj);
                break;
            case 2:
                CreateModule3Content(moduleObj);
                break;
            case 3:
                CreateModule4Content(moduleObj);
                break;
            case 4:
                CreateModule5Content(moduleObj);
                break;
        }

        // Create world-space UI canvas
        CreateModuleUI(moduleIndex);

        // Create CooperIndicator (needed for Module 1 especially)
        CreateCooperIndicator();
    }

    private static void CreateModule1Content(GameObject parent)
    {
        var module = parent.AddComponent<Module1SituationalAwareness>();

        // Create exercises
        var cooperExercise = CreateExerciseObject<CooperColorCodeExercise>(parent, "CooperColorCodeExercise",
            "Cooper Color Code",
            "Learn the 5 awareness states: White (unaware), Yellow (relaxed alert), Orange (specific alert), Red (fight/flight), Black (breakdown).");

        var oodaExercise = CreateExerciseObject<OODALoopExercise>(parent, "OODALoopExercise",
            "OODA Loop",
            "Practice the Observe-Orient-Decide-Act decision cycle.");

        var leftOfBangExercise = CreateExerciseObject<LeftOfBangExercise>(parent, "LeftOfBangExercise",
            "Left of Bang",
            "Recognize pre-incident indicators before violence occurs.");

        // Wire up references
        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("cooperExercise").objectReferenceValue = cooperExercise;
        serializedModule.FindProperty("oodaExercise").objectReferenceValue = oodaExercise;
        serializedModule.FindProperty("leftOfBangExercise").objectReferenceValue = leftOfBangExercise;
        serializedModule.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateModule2Content(GameObject parent)
    {
        var module = parent.AddComponent<Module2CriminalPsychology>();

        var capExercise = CreateExerciseObject<CAPPresentationExercise>(parent, "CAPPresentationExercise",
            "CAP Presentation", "Learn Criminal Attack Patterns.");

        var fiveStagesExercise = CreateExerciseObject<FiveStagesTimelineExercise>(parent, "FiveStagesTimelineExercise",
            "Five Stages of Violent Crime", "Intent, Interview, Positioning, Attack, Reaction.");

        var ruleOfThreeExercise = CreateExerciseObject<RuleOfThreeExercise>(parent, "RuleOfThreeExercise",
            "Rule of Three", "Multiple warning signs compound danger.");

        var deBeckerExercise = CreateExerciseObject<DeBeckerSignalsExercise>(parent, "DeBeckerSignalsExercise",
            "De Becker Signals", "The 7 signals from The Gift of Fear.");

        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("capExercise").objectReferenceValue = capExercise;
        serializedModule.FindProperty("fiveStagesExercise").objectReferenceValue = fiveStagesExercise;
        serializedModule.FindProperty("ruleOfThreeExercise").objectReferenceValue = ruleOfThreeExercise;
        serializedModule.FindProperty("deBeckerExercise").objectReferenceValue = deBeckerExercise;
        serializedModule.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateModule3Content(GameObject parent)
    {
        var module = parent.AddComponent<Module3VerbalPhysical>();

        var fenceExercise = CreateExerciseObject<FencePositionExercise>(parent, "FencePositionExercise",
            "The Fence Position", "Non-aggressive ready stance.");

        var distanceExercise = CreateExerciseObject<DistanceManagementExercise>(parent, "DistanceManagementExercise",
            "Distance Management", "Maintain safe spacing.");

        var tuellerExercise = CreateExerciseObject<TuellerDrillExercise>(parent, "TuellerDrillExercise",
            "Tueller Drill", "The 21-foot rule and reaction time.");

        var getOffLineExercise = CreateExerciseObject<GetOffTheLineExercise>(parent, "GetOffTheLineExercise",
            "Get Off the Line", "Lateral movement to avoid attacks.");

        var verbalPlaylistExercise = CreateExerciseObject<VerbalPlaylistExercise>(parent, "VerbalPlaylistExercise",
            "Verbal Playlist", "De-escalation phrases.");

        var volumeExercise = CreateExerciseObject<VolumeWithoutAngerExercise>(parent, "VolumeWithoutAngerExercise",
            "Volume Without Anger", "Project authority without escalating.");

        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("fenceExercise").objectReferenceValue = fenceExercise;
        serializedModule.FindProperty("distanceExercise").objectReferenceValue = distanceExercise;
        serializedModule.FindProperty("tuellerExercise").objectReferenceValue = tuellerExercise;
        serializedModule.FindProperty("getOffLineExercise").objectReferenceValue = getOffLineExercise;
        serializedModule.FindProperty("verbalPlaylistExercise").objectReferenceValue = verbalPlaylistExercise;
        serializedModule.FindProperty("volumeExercise").objectReferenceValue = volumeExercise;
        serializedModule.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateModule4Content(GameObject parent)
    {
        var module = parent.AddComponent<Module4PhysicalDefense>();

        var palmStrikeExercise = CreateExerciseObject<PalmStrikeExercise>(parent, "PalmStrikeExercise",
            "Palm Strike", "Proper palm strike technique.");

        // Create training dummy placeholder
        GameObject dummyObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        dummyObj.name = "TrainingDummy";
        dummyObj.transform.SetParent(parent.transform);
        dummyObj.transform.localPosition = new Vector3(0, 1, 2);

        // Add TrainingDummy component if it exists
        var dummyComponent = dummyObj.AddComponent<TrainingDummy>();

        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("palmStrikeExercise").objectReferenceValue = palmStrikeExercise;
        serializedModule.FindProperty("trainingDummy").objectReferenceValue = dummyComponent;
        serializedModule.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateModule5Content(GameObject parent)
    {
        var module = parent.AddComponent<Module5MentalPreparedness>();

        // Create guided visualization using GenericTutorialExercise
        var visualizationExercise = CreateExerciseObject<GenericTutorialExercise>(parent, "GuidedVisualizationExercise",
            "Guided Visualization", "Practice mental rehearsal of threat response scenarios.");

        var stressExercise = CreateExerciseObject<StressInoculationDrillExercise>(parent, "StressInoculationExercise",
            "Stress Inoculation", "Build resilience under controlled stress.");

        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("guidedVisualizationExercise").objectReferenceValue = visualizationExercise;
        serializedModule.FindProperty("stressInoculationExercise").objectReferenceValue = stressExercise;
        serializedModule.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T CreateExerciseObject<T>(GameObject parent, string name, string exerciseName, string instructions) where T : TutorialExercise
    {
        GameObject exerciseObj = new GameObject(name);
        exerciseObj.transform.SetParent(parent.transform);
        exerciseObj.transform.localPosition = Vector3.zero;

        T exercise = exerciseObj.AddComponent<T>();

        // Set exercise properties
        SerializedObject serializedExercise = new SerializedObject(exercise);
        var nameProp = serializedExercise.FindProperty("exerciseName");
        if (nameProp != null) nameProp.stringValue = exerciseName;

        var instructionsProp = serializedExercise.FindProperty("instructions");
        if (instructionsProp != null) instructionsProp.stringValue = instructions;

        serializedExercise.ApplyModifiedPropertiesWithoutUndo();

        return exercise;
    }

    private static void CreateModuleUI(int moduleIndex)
    {
        // Create world-space canvas
        GameObject canvasObj = new GameObject("ModuleCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // Position canvas
        canvasObj.transform.position = new Vector3(0, 1.5f, 3f);
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1000, 600);
        canvasObj.transform.localScale = Vector3.one * 0.002f;

        // Create title panel
        CreateUIPanel(canvasObj.transform, "TitlePanel",
            new Vector2(800, 80), new Vector2(0, 200),
            $"Module {moduleIndex + 1}: {ModuleDisplayNames[moduleIndex]}", 36);

        // Create instruction panel
        CreateUIPanel(canvasObj.transform, "InstructionPanel",
            new Vector2(800, 200), Vector2.zero,
            "Follow the exercise instructions.\nUse controllers to interact.", 24);

        // Create exit button
        CreateUIButton(canvasObj.transform, "ExitButton",
            new Vector2(250, 60), new Vector2(0, -200),
            "Return to Hub");
    }

    private static void CreateUIPanel(Transform parent, string name, Vector2 size, Vector2 position, string text, int fontSize)
    {
        GameObject panelObj = new GameObject(name);
        panelObj.transform.SetParent(parent);

        RectTransform rect = panelObj.AddComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        UnityEngine.UI.Image image = panelObj.AddComponent<UnityEngine.UI.Image>();
        image.color = new Color(0.1f, 0.1f, 0.15f, 0.9f);

        // Create text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(panelObj.transform);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10, 10);
        textRect.offsetMax = new Vector2(-10, -10);
        textRect.localScale = Vector3.one;
        textRect.localRotation = Quaternion.identity;

        TMPro.TextMeshProUGUI tmp = textObj.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
    }

    private static void CreateUIButton(Transform parent, string name, Vector2 size, Vector2 position, string text)
    {
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.SetParent(parent);

        RectTransform rect = buttonObj.AddComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        UnityEngine.UI.Image image = buttonObj.AddComponent<UnityEngine.UI.Image>();
        image.color = new Color(0.2f, 0.4f, 0.8f, 1f);

        UnityEngine.UI.Button button = buttonObj.AddComponent<UnityEngine.UI.Button>();

        // Create text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        textRect.localScale = Vector3.one;
        textRect.localRotation = Quaternion.identity;

        TMPro.TextMeshProUGUI tmp = textObj.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 24;
        tmp.color = Color.white;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;

        // Add ReturnToHub functionality
        buttonObj.AddComponent<ReturnToHubButton>();
    }

    private static void CreateCooperIndicator()
    {
        if (Object.FindAnyObjectByType<CooperIndicator>() == null)
        {
            GameObject indicatorObj = new GameObject("CooperIndicator");
            indicatorObj.AddComponent<CooperIndicator>();
        }
    }

    private static void CreateEventSystem()
    {
        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();

            // Use InputSystemUIInputModule for new Input System compatibility
            // This avoids "You are trying to read Input using UnityEngine.Input class" errors
#if ENABLE_INPUT_SYSTEM
            eventSystemObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
        }
    }

    private static void AddScenesToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        foreach (string sceneName in ModuleNames)
        {
            string scenePath = $"Assets/Scenes/{sceneName}.unity";

            // Check if scene exists
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[TutorialSceneGenerator] Scene not found: {scenePath}");
                continue;
            }

            // Check if already in build settings
            bool alreadyAdded = false;
            foreach (var scene in scenes)
            {
                if (scene.path == scenePath)
                {
                    alreadyAdded = true;
                    scene.enabled = true;
                    break;
                }
            }

            if (!alreadyAdded)
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                Debug.Log($"[TutorialSceneGenerator] Added to build settings: {scenePath}");
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[TutorialSceneGenerator] Build settings updated");
    }
}

// ReturnToHubButton is defined in Assets/Scripts/UI/ReturnToHubButton.cs
