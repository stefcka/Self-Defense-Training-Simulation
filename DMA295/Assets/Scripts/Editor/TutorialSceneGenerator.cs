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
        FixUICollidersInCurrentScene();
        FixCanvasPositionInCurrentScene();
        FixExerciseReferencesInCurrentScene();
        FixExerciseListInCurrentScene();
        FixLocomotionInCurrentScene();
        FixReturnToHubButtonsInCurrentScene();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[TutorialSceneGenerator] All fixes applied to current scene. Remember to save!");
    }

    [MenuItem("StandGuard/Fix Locomotion in Current Scene")]
    public static void FixLocomotionInCurrentScene()
    {
        // Check if DevLocomotion exists
        var devLoco = Object.FindAnyObjectByType<DevLocomotion>();
        if (devLoco == null)
        {
            GameObject locoObj = new GameObject("DevLocomotion");
            locoObj.AddComponent<DevLocomotion>();
            Debug.Log("[TutorialSceneGenerator] Added DevLocomotion for thumbstick movement");
        }
        else
        {
            Debug.Log("[TutorialSceneGenerator] DevLocomotion already exists");
        }
    }

    [MenuItem("StandGuard/Fix Return To Hub Buttons in Current Scene")]
    public static void FixReturnToHubButtonsInCurrentScene()
    {
        var returnButtons = Object.FindObjectsByType<ReturnToHubButton>(FindObjectsInactive.Include);
        int fixedCount = 0;

        foreach (var returnButton in returnButtons)
        {
            var button = returnButton.GetComponent<UnityEngine.UI.Button>();
            if (button != null)
            {
                // Ensure button is interactable
                if (!button.interactable)
                {
                    button.interactable = true;
                    EditorUtility.SetDirty(button);
                    fixedCount++;
                }

                // Ensure collider exists and is properly sized
                var collider = returnButton.GetComponent<BoxCollider>();
                if (collider == null)
                {
                    var rect = returnButton.GetComponent<RectTransform>();
                    if (rect != null)
                    {
                        collider = returnButton.gameObject.AddComponent<BoxCollider>();
                        collider.size = new Vector3(rect.sizeDelta.x, rect.sizeDelta.y, 10f);
                        collider.center = Vector3.zero;
                        EditorUtility.SetDirty(returnButton.gameObject);
                        fixedCount++;
                    }
                }
            }
        }

        Debug.Log($"[TutorialSceneGenerator] Fixed {fixedCount} Return to Hub button issues");
    }

    [MenuItem("StandGuard/Fix UI Colliders in Current Scene")]
    public static void FixUICollidersInCurrentScene()
    {
        int fixedCount = 0;
        var buttons = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include);

        foreach (var button in buttons)
        {
            // Skip if already has a collider
            if (button.GetComponent<Collider>() != null) continue;

            // Add BoxCollider for HandPointerUI raycast detection
            RectTransform rect = button.GetComponent<RectTransform>();
            if (rect != null)
            {
                BoxCollider collider = button.gameObject.AddComponent<BoxCollider>();
                collider.size = new Vector3(rect.sizeDelta.x, rect.sizeDelta.y, 10f);
                collider.center = Vector3.zero;
                EditorUtility.SetDirty(button.gameObject);
                fixedCount++;
            }
        }

        if (fixedCount > 0)
        {
            Debug.Log($"[TutorialSceneGenerator] Added colliders to {fixedCount} buttons for VR interaction");
        }
        else
        {
            Debug.Log("[TutorialSceneGenerator] All buttons already have colliders");
        }
    }

    [MenuItem("StandGuard/Fix Canvas Position in Current Scene")]
    public static void FixCanvasPositionInCurrentScene()
    {
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        int fixedCount = 0;

        foreach (var canvas in canvases)
        {
            if (canvas.renderMode != RenderMode.WorldSpace) continue;

            // Check if canvas is too close to player spawn (z < 4)
            if (canvas.transform.position.z < 4f)
            {
                Vector3 newPos = canvas.transform.position;
                newPos.z = 5f; // Move to comfortable viewing distance
                newPos.y = 1.4f; // Slightly lower for better viewing
                canvas.transform.position = newPos;
                EditorUtility.SetDirty(canvas.gameObject);
                fixedCount++;
                Debug.Log($"[TutorialSceneGenerator] Moved canvas {canvas.name} to z={newPos.z}");
            }
        }

        if (fixedCount > 0)
        {
            Debug.Log($"[TutorialSceneGenerator] Repositioned {fixedCount} canvases");
        }
    }

    [MenuItem("StandGuard/Fix Exercise List in Current Scene")]
    public static void FixExerciseListInCurrentScene()
    {
        // Find the module
        var module = Object.FindAnyObjectByType<TutorialModuleBase>();
        if (module == null)
        {
            Debug.LogWarning("[TutorialSceneGenerator] No TutorialModuleBase found in scene");
            return;
        }

        // Find all exercises that are children of the module
        var exercises = module.GetComponentsInChildren<TutorialExercise>(true);
        if (exercises.Length == 0)
        {
            Debug.LogWarning("[TutorialSceneGenerator] No TutorialExercise components found under module");
            return;
        }

        SerializedObject serializedModule = new SerializedObject(module);
        var exercisesProp = serializedModule.FindProperty("exercises");

        // Check if list already populated
        if (exercisesProp.arraySize == exercises.Length)
        {
            bool allSet = true;
            for (int i = 0; i < exercises.Length; i++)
            {
                if (exercisesProp.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    allSet = false;
                    break;
                }
            }
            if (allSet)
            {
                Debug.Log($"[TutorialSceneGenerator] Exercises list already populated with {exercises.Length} exercises");
                return;
            }
        }

        // Populate the exercises list
        exercisesProp.arraySize = exercises.Length;
        for (int i = 0; i < exercises.Length; i++)
        {
            exercisesProp.GetArrayElementAtIndex(i).objectReferenceValue = exercises[i];
        }

        serializedModule.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(module);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log($"[TutorialSceneGenerator] Populated exercises list with {exercises.Length} exercises for {module.GetType().Name}");
    }

    [MenuItem("StandGuard/Fix Exercise List in All Tutorial Scenes")]
    public static void FixExerciseListInAllTutorialScenes()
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

            Debug.Log($"[TutorialSceneGenerator] Fixing exercise list in: {sceneName}");
            EditorSceneManager.OpenScene(scenePath);
            FixExerciseListInCurrentScene();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            totalFixed++;
        }

        // Return to original scene
        if (!string.IsNullOrEmpty(currentScenePath) && File.Exists(currentScenePath))
        {
            EditorSceneManager.OpenScene(currentScenePath);
        }

        Debug.Log($"[TutorialSceneGenerator] Fixed exercise lists in {totalFixed} tutorial scenes");
    }

    [MenuItem("StandGuard/Fix Exercise References in Current Scene")]
    public static void FixExerciseReferencesInCurrentScene()
    {
        // Find the canvas
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[TutorialSceneGenerator] No Canvas found in scene");
            return;
        }

        Transform canvasTransform = canvas.transform;

        // Find or create UI elements
        GameObject instructionPanel = canvasTransform.Find("InstructionPanel")?.gameObject;
        TMPro.TextMeshProUGUI instructionText = instructionPanel?.GetComponentInChildren<TMPro.TextMeshProUGUI>();

        Transform exerciseUI = canvasTransform.Find("ExerciseUI");

        // Create ExerciseUI if it doesn't exist
        if (exerciseUI == null)
        {
            CreateExerciseUIElements(canvasTransform);
            exerciseUI = canvasTransform.Find("ExerciseUI");
        }

        TMPro.TextMeshProUGUI timerText = exerciseUI?.Find("TimerText")?.GetComponent<TMPro.TextMeshProUGUI>();
        TMPro.TextMeshProUGUI scoreText = exerciseUI?.Find("ScoreText")?.GetComponent<TMPro.TextMeshProUGUI>();

        // Find all exercises and wire up their UI references
        var exercises = Object.FindObjectsByType<TutorialExercise>(FindObjectsInactive.Include);
        int fixedCount = 0;

        foreach (var exercise in exercises)
        {
            SerializedObject serializedExercise = new SerializedObject(exercise);
            bool changed = false;

            // Wire up instruction panel
            var panelProp = serializedExercise.FindProperty("instructionPanel");
            if (panelProp != null && panelProp.objectReferenceValue == null && instructionPanel != null)
            {
                panelProp.objectReferenceValue = instructionPanel;
                changed = true;
            }

            // Wire up instruction text
            var textProp = serializedExercise.FindProperty("instructionText");
            if (textProp != null && textProp.objectReferenceValue == null && instructionText != null)
            {
                textProp.objectReferenceValue = instructionText;
                changed = true;
            }

            // Wire up timer text
            var timerProp = serializedExercise.FindProperty("timerText");
            if (timerProp != null && timerProp.objectReferenceValue == null && timerText != null)
            {
                timerProp.objectReferenceValue = timerText;
                changed = true;
            }

            // Wire up score text
            var scoreProp = serializedExercise.FindProperty("scoreText");
            if (scoreProp != null && scoreProp.objectReferenceValue == null && scoreText != null)
            {
                scoreProp.objectReferenceValue = scoreText;
                changed = true;
            }

            // Add AudioSource if exercise needs narrator audio but doesn't have it
            var narratorProp = serializedExercise.FindProperty("narratorAudio");
            if (narratorProp != null && narratorProp.objectReferenceValue == null)
            {
                AudioSource audioSource = exercise.GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = exercise.gameObject.AddComponent<AudioSource>();
                    audioSource.playOnAwake = false;
                    audioSource.spatialBlend = 0f;
                }
                narratorProp.objectReferenceValue = audioSource;
                changed = true;
            }

            if (changed)
            {
                serializedExercise.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(exercise);
                fixedCount++;
            }
        }

        Debug.Log($"[TutorialSceneGenerator] Fixed references for {fixedCount} exercises");
    }

    private static void CreateExerciseUIElements(Transform canvasTransform)
    {
        GameObject exerciseUIObj = new GameObject("ExerciseUI");
        exerciseUIObj.transform.SetParent(canvasTransform);

        RectTransform rect = exerciseUIObj.AddComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(0, -80);
        rect.sizeDelta = new Vector2(800, 100);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        // Timer text
        GameObject timerObj = new GameObject("TimerText");
        timerObj.transform.SetParent(exerciseUIObj.transform);
        RectTransform timerRect = timerObj.AddComponent<RectTransform>();
        timerRect.anchoredPosition = new Vector2(-300, 0);
        timerRect.sizeDelta = new Vector2(150, 40);
        timerRect.localScale = Vector3.one;
        timerRect.localRotation = Quaternion.identity;

        TMPro.TextMeshProUGUI timerTMP = timerObj.AddComponent<TMPro.TextMeshProUGUI>();
        timerTMP.text = "0:00";
        timerTMP.fontSize = 24;
        timerTMP.color = Color.white;
        timerTMP.alignment = TMPro.TextAlignmentOptions.Center;

        // Score text
        GameObject scoreObj = new GameObject("ScoreText");
        scoreObj.transform.SetParent(exerciseUIObj.transform);
        RectTransform scoreRect = scoreObj.AddComponent<RectTransform>();
        scoreRect.anchoredPosition = new Vector2(300, 0);
        scoreRect.sizeDelta = new Vector2(150, 40);
        scoreRect.localScale = Vector3.one;
        scoreRect.localRotation = Quaternion.identity;

        TMPro.TextMeshProUGUI scoreTMP = scoreObj.AddComponent<TMPro.TextMeshProUGUI>();
        scoreTMP.text = "Score: 0";
        scoreTMP.fontSize = 24;
        scoreTMP.color = Color.white;
        scoreTMP.alignment = TMPro.TextAlignmentOptions.Center;

        Debug.Log("[TutorialSceneGenerator] Created ExerciseUI elements");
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

            Debug.Log($"[TutorialSceneGenerator] Fixing scene: {sceneName}");
            EditorSceneManager.OpenScene(scenePath);

            // Apply all fixes
            FixShadersInCurrentScene();
            FixInputSystemInCurrentScene();
            FixTrackingOriginInCurrentScene();
            FixUICollidersInCurrentScene();
            FixCanvasPositionInCurrentScene();
            FixExerciseReferencesInCurrentScene();
            FixExerciseListInCurrentScene();
            FixLocomotionInCurrentScene();
            FixReturnToHubButtonsInCurrentScene();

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

    [MenuItem("StandGuard/Regenerate All Tutorial Scenes (Fix All Issues)")]
    public static void RegenerateAllScenes()
    {
        if (!EditorUtility.DisplayDialog("Regenerate Tutorial Scenes",
            "This will REGENERATE all 5 tutorial module scenes with proper UI, colliders, and references.\n\n" +
            "Existing scenes will be overwritten. This is the most thorough fix.\n\nProceed?",
            "Regenerate", "Cancel"))
        {
            return;
        }

        for (int i = 0; i < 5; i++)
        {
            GenerateModuleScene(i);
        }

        AddScenesToBuildSettings();

        EditorUtility.DisplayDialog("Complete",
            "Regenerated 5 tutorial module scenes with:\n" +
            "- Canvas at proper distance (z=5)\n" +
            "- Buttons with colliders for VR interaction\n" +
            "- Exercise UI references wired up\n" +
            "- AudioSource components for narration\n" +
            "- URP materials\n" +
            "- Input System compatibility\n" +
            "- FloorLevel tracking origin",
            "OK");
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
        // Skip dialog in batch mode
        if (!Application.isBatchMode)
        {
            if (!EditorUtility.DisplayDialog("Generate Tutorial Scenes",
                "This will create 5 tutorial module scenes. Existing scenes with the same names will be overwritten.\n\nProceed?",
                "Generate", "Cancel"))
            {
                return;
            }
        }

        GenerateAllScenesInternal();

        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog("Complete",
                "Generated 5 tutorial module scenes and added them to Build Settings.",
                "OK");
        }
    }

    /// <summary>
    /// Internal method for generating all scenes without dialogs.
    /// Can be called from batch mode.
    /// </summary>
    public static void GenerateAllScenesInternal()
    {
        for (int i = 0; i < 5; i++)
        {
            GenerateModuleScene(i);
        }

        AddScenesToBuildSettings();

        Debug.Log("[TutorialSceneGenerator] Generated 5 tutorial module scenes and added them to Build Settings.");
    }

    /// <summary>
    /// Validates Module 2 scene has all required components.
    /// Can be called from command line with -executeMethod TutorialSceneGenerator.ValidateModule2Scene
    /// </summary>
    public static void ValidateModule2Scene()
    {
        string scenePath = "Assets/Scenes/Tutorial_Module2_Psychology.unity";
        if (!File.Exists(scenePath))
        {
            Debug.LogError($"[Validation] Scene not found: {scenePath}");
            return;
        }

        EditorSceneManager.OpenScene(scenePath);
        Debug.Log($"[Validation] Opened scene: {scenePath}");

        // Check for module
        var module = Object.FindAnyObjectByType<Module2CriminalPsychology>();
        if (module == null)
        {
            Debug.LogError("[Validation] FAILED: No Module2CriminalPsychology found");
        }
        else
        {
            Debug.Log("[Validation] PASS: Module2CriminalPsychology found");

            // Check exercises list via SerializedObject
            SerializedObject serializedModule = new SerializedObject(module);
            var exercisesProp = serializedModule.FindProperty("exercises");
            int exerciseCount = exercisesProp != null ? exercisesProp.arraySize : 0;

            if (exerciseCount == 4)
            {
                Debug.Log($"[Validation] PASS: Exercises list has {exerciseCount} exercises");

                // Check each exercise
                for (int i = 0; i < exerciseCount; i++)
                {
                    var exerciseRef = exercisesProp.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (exerciseRef != null)
                    {
                        Debug.Log($"[Validation] PASS: Exercise {i}: {exerciseRef.name}");
                    }
                    else
                    {
                        Debug.LogError($"[Validation] FAILED: Exercise {i} is null");
                    }
                }
            }
            else
            {
                Debug.LogError($"[Validation] FAILED: Exercises list has {exerciseCount} exercises, expected 4");
            }
        }

        // Check for canvas
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            Debug.Log("[Validation] PASS: Canvas found");

            // Check for navigation buttons
            var nextButton = canvas.transform.Find("NextButton");
            var prevButton = canvas.transform.Find("PrevButton");
            var exitButton = canvas.transform.Find("ExitButton");

            Debug.Log($"[Validation] NextButton: {(nextButton != null ? "PASS" : "FAILED")}");
            Debug.Log($"[Validation] PrevButton: {(prevButton != null ? "PASS" : "FAILED")}");
            Debug.Log($"[Validation] ExitButton: {(exitButton != null ? "PASS" : "FAILED")}");

            // Check for instruction panel
            var instructionPanel = canvas.transform.Find("InstructionPanel");
            Debug.Log($"[Validation] InstructionPanel: {(instructionPanel != null ? "PASS" : "FAILED")}");
        }
        else
        {
            Debug.LogError("[Validation] FAILED: No Canvas found");
        }

        // Check for VR rig
        var ovrRig = Object.FindAnyObjectByType<OVRCameraRig>();
        Debug.Log($"[Validation] OVRCameraRig: {(ovrRig != null ? "PASS" : "FAILED")}");

        // Check for HandPointerUI
        var handPointer = Object.FindAnyObjectByType<HandPointerUI>();
        Debug.Log($"[Validation] HandPointerUI: {(handPointer != null ? "PASS" : "FAILED")}");

        // Check for DevLocomotion
        var devLoco = Object.FindAnyObjectByType<DevLocomotion>();
        Debug.Log($"[Validation] DevLocomotion: {(devLoco != null ? "PASS" : "FAILED")}");

        Debug.Log("[Validation] Module 2 validation complete");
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

        // Wire up exercise UI references after everything is created
        WireUpExerciseUIReferences(moduleIndex);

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
            rig.transform.position = new Vector3(0, 0, -2.5f); // Move back 2.5m from origin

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

        // Create HandPointerUI for UI interaction
        GameObject pointerObj = new GameObject("HandPointerUI");
        pointerObj.AddComponent<HandPointerUI>();

        // Create DevLocomotion for thumbstick movement
        GameObject locoObj = new GameObject("DevLocomotion");
        locoObj.AddComponent<DevLocomotion>();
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

        // Wire up module-specific references
        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("cooperExercise").objectReferenceValue = cooperExercise;
        serializedModule.FindProperty("oodaExercise").objectReferenceValue = oodaExercise;
        serializedModule.FindProperty("leftOfBangExercise").objectReferenceValue = leftOfBangExercise;

        // CRITICAL: Also populate the base class exercises list for StartCurrentExercise() to work
        var exercisesProp = serializedModule.FindProperty("exercises");
        exercisesProp.arraySize = 3;
        exercisesProp.GetArrayElementAtIndex(0).objectReferenceValue = cooperExercise;
        exercisesProp.GetArrayElementAtIndex(1).objectReferenceValue = oodaExercise;
        exercisesProp.GetArrayElementAtIndex(2).objectReferenceValue = leftOfBangExercise;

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

        // Wire up module-specific references
        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("capExercise").objectReferenceValue = capExercise;
        serializedModule.FindProperty("fiveStagesExercise").objectReferenceValue = fiveStagesExercise;
        serializedModule.FindProperty("ruleOfThreeExercise").objectReferenceValue = ruleOfThreeExercise;
        serializedModule.FindProperty("deBeckerExercise").objectReferenceValue = deBeckerExercise;

        // CRITICAL: Also populate the base class exercises list for StartCurrentExercise() to work
        var exercisesProp = serializedModule.FindProperty("exercises");
        exercisesProp.arraySize = 4;
        exercisesProp.GetArrayElementAtIndex(0).objectReferenceValue = capExercise;
        exercisesProp.GetArrayElementAtIndex(1).objectReferenceValue = fiveStagesExercise;
        exercisesProp.GetArrayElementAtIndex(2).objectReferenceValue = ruleOfThreeExercise;
        exercisesProp.GetArrayElementAtIndex(3).objectReferenceValue = deBeckerExercise;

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

        // Wire up module-specific references
        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("fenceExercise").objectReferenceValue = fenceExercise;
        serializedModule.FindProperty("distanceExercise").objectReferenceValue = distanceExercise;
        serializedModule.FindProperty("tuellerExercise").objectReferenceValue = tuellerExercise;
        serializedModule.FindProperty("getOffLineExercise").objectReferenceValue = getOffLineExercise;
        serializedModule.FindProperty("verbalPlaylistExercise").objectReferenceValue = verbalPlaylistExercise;
        serializedModule.FindProperty("volumeExercise").objectReferenceValue = volumeExercise;

        // CRITICAL: Also populate the base class exercises list for StartCurrentExercise() to work
        var exercisesProp = serializedModule.FindProperty("exercises");
        exercisesProp.arraySize = 6;
        exercisesProp.GetArrayElementAtIndex(0).objectReferenceValue = fenceExercise;
        exercisesProp.GetArrayElementAtIndex(1).objectReferenceValue = distanceExercise;
        exercisesProp.GetArrayElementAtIndex(2).objectReferenceValue = tuellerExercise;
        exercisesProp.GetArrayElementAtIndex(3).objectReferenceValue = getOffLineExercise;
        exercisesProp.GetArrayElementAtIndex(4).objectReferenceValue = verbalPlaylistExercise;
        exercisesProp.GetArrayElementAtIndex(5).objectReferenceValue = volumeExercise;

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

        // Wire up module-specific references
        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("palmStrikeExercise").objectReferenceValue = palmStrikeExercise;
        serializedModule.FindProperty("trainingDummy").objectReferenceValue = dummyComponent;

        // CRITICAL: Also populate the base class exercises list for StartCurrentExercise() to work
        var exercisesProp = serializedModule.FindProperty("exercises");
        exercisesProp.arraySize = 1;
        exercisesProp.GetArrayElementAtIndex(0).objectReferenceValue = palmStrikeExercise;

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

        // Wire up module-specific references
        SerializedObject serializedModule = new SerializedObject(module);
        serializedModule.FindProperty("guidedVisualizationExercise").objectReferenceValue = visualizationExercise;
        serializedModule.FindProperty("stressInoculationExercise").objectReferenceValue = stressExercise;

        // CRITICAL: Also populate the base class exercises list for StartCurrentExercise() to work
        var exercisesProp = serializedModule.FindProperty("exercises");
        exercisesProp.arraySize = 2;
        exercisesProp.GetArrayElementAtIndex(0).objectReferenceValue = visualizationExercise;
        exercisesProp.GetArrayElementAtIndex(1).objectReferenceValue = stressExercise;

        serializedModule.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T CreateExerciseObject<T>(GameObject parent, string name, string exerciseName, string instructions) where T : TutorialExercise
    {
        GameObject exerciseObj = new GameObject(name);
        exerciseObj.transform.SetParent(parent.transform);
        exerciseObj.transform.localPosition = Vector3.zero;

        T exercise = exerciseObj.AddComponent<T>();

        // Add AudioSource for narrator audio (most exercises need this)
        AudioSource narratorAudio = exerciseObj.AddComponent<AudioSource>();
        narratorAudio.playOnAwake = false;
        narratorAudio.spatialBlend = 0f; // 2D audio for narration

        // Set exercise properties
        SerializedObject serializedExercise = new SerializedObject(exercise);
        var nameProp = serializedExercise.FindProperty("exerciseName");
        if (nameProp != null) nameProp.stringValue = exerciseName;

        var instructionsProp = serializedExercise.FindProperty("instructions");
        if (instructionsProp != null) instructionsProp.stringValue = instructions;

        // Wire up narrator audio if the exercise has it
        var narratorAudioProp = serializedExercise.FindProperty("narratorAudio");
        if (narratorAudioProp != null)
        {
            narratorAudioProp.objectReferenceValue = narratorAudio;
        }

        serializedExercise.ApplyModifiedPropertiesWithoutUndo();

        return exercise;
    }

    /// <summary>
    /// Wires up UI references for all exercises and the module in the scene after the canvas is created.
    /// </summary>
    private static void WireUpExerciseUIReferences(int moduleIndex)
    {
        // Find the canvas
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        // Find UI elements
        Transform canvasTransform = canvas.transform;
        GameObject instructionPanel = canvasTransform.Find("InstructionPanel")?.gameObject;
        TMPro.TextMeshProUGUI instructionText = instructionPanel?.GetComponentInChildren<TMPro.TextMeshProUGUI>();

        Transform exerciseUI = canvasTransform.Find("ExerciseUI");
        TMPro.TextMeshProUGUI timerText = exerciseUI?.Find("TimerText")?.GetComponent<TMPro.TextMeshProUGUI>();
        TMPro.TextMeshProUGUI scoreText = exerciseUI?.Find("ScoreText")?.GetComponent<TMPro.TextMeshProUGUI>();

        // Find navigation buttons
        var nextButton = canvasTransform.Find("NextButton")?.GetComponent<UnityEngine.UI.Button>();
        var prevButton = canvasTransform.Find("PrevButton")?.GetComponent<UnityEngine.UI.Button>();
        var exitButton = canvasTransform.Find("ExitButton")?.GetComponent<UnityEngine.UI.Button>();

        // Find and wire up the module's UI references
        var module = Object.FindAnyObjectByType<TutorialModuleBase>();
        if (module != null)
        {
            SerializedObject serializedModule = new SerializedObject(module);

            var moduleUIProp = serializedModule.FindProperty("moduleUI");
            if (moduleUIProp != null)
                moduleUIProp.objectReferenceValue = canvasTransform.gameObject;

            var titleProp = serializedModule.FindProperty("moduleTitle");
            var titleText = canvasTransform.Find("TitlePanel")?.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (titleProp != null && titleText != null)
                titleProp.objectReferenceValue = titleText;

            var progressProp = serializedModule.FindProperty("progressText");
            if (progressProp != null && timerText != null)
                progressProp.objectReferenceValue = timerText;

            var nextProp = serializedModule.FindProperty("nextButton");
            if (nextProp != null && nextButton != null)
                nextProp.objectReferenceValue = nextButton;

            var prevProp = serializedModule.FindProperty("prevButton");
            if (prevProp != null && prevButton != null)
                prevProp.objectReferenceValue = prevButton;

            var exitProp = serializedModule.FindProperty("exitButton");
            if (exitProp != null && exitButton != null)
                exitProp.objectReferenceValue = exitButton;

            serializedModule.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(module);
            Debug.Log($"[TutorialSceneGenerator] Wired up module UI references");
        }

        // Find all exercises and wire up their UI references
        var exercises = Object.FindObjectsByType<TutorialExercise>(FindObjectsInactive.Include);
        foreach (var exercise in exercises)
        {
            SerializedObject serializedExercise = new SerializedObject(exercise);

            var panelProp = serializedExercise.FindProperty("instructionPanel");
            if (panelProp != null && instructionPanel != null)
            {
                panelProp.objectReferenceValue = instructionPanel;
            }

            var textProp = serializedExercise.FindProperty("instructionText");
            if (textProp != null && instructionText != null)
            {
                textProp.objectReferenceValue = instructionText;
            }

            var timerProp = serializedExercise.FindProperty("timerText");
            if (timerProp != null && timerText != null)
            {
                timerProp.objectReferenceValue = timerText;
            }

            var scoreProp = serializedExercise.FindProperty("scoreText");
            if (scoreProp != null && scoreText != null)
            {
                scoreProp.objectReferenceValue = scoreText;
            }

            serializedExercise.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(exercise);
        }

        Debug.Log($"[TutorialSceneGenerator] Wired up UI references for {exercises.Length} exercises");
    }

    private static void CreateModuleUI(int moduleIndex)
    {
        // Create world-space canvas - positioned further from player spawn
        GameObject canvasObj = new GameObject("ModuleCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // Position canvas further away (z=5 instead of z=3) and slightly lower
        canvasObj.transform.position = new Vector3(0, 1.4f, 5f);
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1000, 600);
        canvasObj.transform.localScale = Vector3.one * 0.002f;

        // Create title panel
        CreateUIPanel(canvasObj.transform, "TitlePanel",
            new Vector2(800, 80), new Vector2(0, 200),
            $"Module {moduleIndex + 1}: {ModuleDisplayNames[moduleIndex]}", 36);

        // Create instruction panel - this will be referenced by exercises
        var instructionPanel = CreateUIPanel(canvasObj.transform, "InstructionPanel",
            new Vector2(800, 200), Vector2.zero,
            "Follow the exercise instructions.\nUse controllers to interact.", 24);

        // Create exercise-specific UI panels (initially hidden)
        CreateExerciseUIPanel(canvasObj.transform, moduleIndex);

        // Create navigation buttons row
        // Previous button
        CreateNavigationButton(canvasObj.transform, "PrevButton",
            new Vector2(150, 50), new Vector2(-200, -150),
            "← Previous", NavigationButtonType.Previous);

        // Next button
        CreateNavigationButton(canvasObj.transform, "NextButton",
            new Vector2(150, 50), new Vector2(200, -150),
            "Next →", NavigationButtonType.Next);

        // Create exit button with collider for HandPointerUI raycast detection
        CreateUIButton(canvasObj.transform, "ExitButton",
            new Vector2(250, 60), new Vector2(0, -220),
            "Return to Hub");
    }

    private enum NavigationButtonType { Previous, Next }

    private static void CreateNavigationButton(Transform parent, string name, Vector2 size, Vector2 position, string text, NavigationButtonType buttonType)
    {
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.SetParent(parent);

        RectTransform rect = buttonObj.AddComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        UnityEngine.UI.Image image = buttonObj.AddComponent<UnityEngine.UI.Image>();
        image.color = buttonType == NavigationButtonType.Next
            ? new Color(0.2f, 0.6f, 0.3f, 1f)  // Green for Next
            : new Color(0.4f, 0.4f, 0.5f, 1f); // Gray for Previous

        UnityEngine.UI.Button button = buttonObj.AddComponent<UnityEngine.UI.Button>();

        // Add BoxCollider for HandPointerUI raycast detection
        BoxCollider collider = buttonObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(size.x, size.y, 10f);
        collider.center = Vector3.zero;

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
        tmp.fontSize = 20;
        tmp.color = Color.white;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;

        // Add navigation handler component
        var navHandler = buttonObj.AddComponent<ModuleNavigationButton>();
        navHandler.SetButtonType(buttonType == NavigationButtonType.Next);
    }

    private static void CreateExerciseUIPanel(Transform canvasTransform, int moduleIndex)
    {
        // Create a panel for exercise-specific UI elements
        GameObject exerciseUIObj = new GameObject("ExerciseUI");
        exerciseUIObj.transform.SetParent(canvasTransform);

        RectTransform rect = exerciseUIObj.AddComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(0, -80);
        rect.sizeDelta = new Vector2(800, 100);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        // Timer text
        GameObject timerObj = new GameObject("TimerText");
        timerObj.transform.SetParent(exerciseUIObj.transform);
        RectTransform timerRect = timerObj.AddComponent<RectTransform>();
        timerRect.anchoredPosition = new Vector2(-300, 0);
        timerRect.sizeDelta = new Vector2(150, 40);
        timerRect.localScale = Vector3.one;
        timerRect.localRotation = Quaternion.identity;

        TMPro.TextMeshProUGUI timerTMP = timerObj.AddComponent<TMPro.TextMeshProUGUI>();
        timerTMP.text = "0:00";
        timerTMP.fontSize = 24;
        timerTMP.color = Color.white;
        timerTMP.alignment = TMPro.TextAlignmentOptions.Center;

        // Score text
        GameObject scoreObj = new GameObject("ScoreText");
        scoreObj.transform.SetParent(exerciseUIObj.transform);
        RectTransform scoreRect = scoreObj.AddComponent<RectTransform>();
        scoreRect.anchoredPosition = new Vector2(300, 0);
        scoreRect.sizeDelta = new Vector2(150, 40);
        scoreRect.localScale = Vector3.one;
        scoreRect.localRotation = Quaternion.identity;

        TMPro.TextMeshProUGUI scoreTMP = scoreObj.AddComponent<TMPro.TextMeshProUGUI>();
        scoreTMP.text = "Score: 0";
        scoreTMP.fontSize = 24;
        scoreTMP.color = Color.white;
        scoreTMP.alignment = TMPro.TextAlignmentOptions.Center;
    }

    private static GameObject CreateUIPanel(Transform parent, string name, Vector2 size, Vector2 position, string text, int fontSize)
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

        return panelObj;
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

        // Add BoxCollider for HandPointerUI raycast detection
        // Size needs to account for world-space canvas scale (0.002)
        BoxCollider collider = buttonObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(size.x, size.y, 10f); // Thin box for UI
        collider.center = Vector3.zero;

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
