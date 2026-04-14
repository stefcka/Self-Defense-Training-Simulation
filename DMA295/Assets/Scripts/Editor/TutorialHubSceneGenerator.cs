using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Editor tool to generate the Tutorial Hub scene.
/// Creates the training room environment with 5 color-coded doors.
/// </summary>
public class TutorialHubSceneGenerator : EditorWindow
{
    [MenuItem("StandGuard/Generate Tutorial Hub Scene")]
    public static void GenerateTutorialHubScene()
    {
        // Create new scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Remove default directional light
        var defaultLight = GameObject.Find("Directional Light");
        if (defaultLight != null)
            DestroyImmediate(defaultLight);

        // Create parent containers
        GameObject environment = new GameObject("Environment");
        GameObject lighting = new GameObject("Lighting");
        GameObject doors = new GameObject("Doors");
        GameObject ui = new GameObject("UI");
        GameObject systems = new GameObject("Systems");

        // === ENVIRONMENT ===
        CreateTrainingRoom(environment.transform);

        // === LIGHTING ===
        CreateLighting(lighting.transform);

        // === DOORS ===
        CreateModuleDoors(doors.transform);

        // === UI ===
        CreateHubUI(ui.transform);

        // === SYSTEMS ===
        CreateHubSystems(systems.transform);

        // === RENDER SETTINGS ===
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.15f, 0.15f, 0.18f);
        RenderSettings.fog = false;

        // Save the scene
        string scenePath = "Assets/Scenes/TutorialHub.unity";

        if (!System.IO.Directory.Exists("Assets/Scenes"))
            System.IO.Directory.CreateDirectory("Assets/Scenes");

        EditorSceneManager.SaveScene(scene, scenePath);

        Debug.Log($"Tutorial Hub scene generated and saved to {scenePath}");
        EditorUtility.DisplayDialog("Scene Generated",
            "Tutorial Hub scene created!\n\n" +
            "Elements included:\n" +
            "- Training room environment\n" +
            "- 5 color-coded module doors\n" +
            "- Floor border markers\n" +
            "- Welcome UI\n" +
            "- TutorialManager system\n\n" +
            "Next: Add OVRCameraRig for VR support.",
            "OK");
    }

    private static void CreateTrainingRoom(Transform parent)
    {
        // Floor
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.parent = parent;
        floor.transform.localScale = new Vector3(2f, 1f, 2f);
        floor.transform.position = Vector3.zero;

        Material floorMat = CreateMaterial("TrainingFloor", new Color(0.12f, 0.12f, 0.15f));
        floor.GetComponent<Renderer>().material = floorMat;

        // Floor markings (circle in center)
        GameObject floorCircle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floorCircle.name = "FloorMarking";
        floorCircle.transform.parent = parent;
        floorCircle.transform.localScale = new Vector3(4f, 0.01f, 4f);
        floorCircle.transform.position = new Vector3(0f, 0.01f, 0f);

        Material circleMat = CreateMaterial("FloorMarking", new Color(0.2f, 0.25f, 0.3f));
        floorCircle.GetComponent<Renderer>().material = circleMat;
        DestroyImmediate(floorCircle.GetComponent<Collider>());

        // Walls (curved backdrop)
        CreateCurvedWall(parent, "BackWall", new Vector3(0f, 2.5f, 8f), 16f, 5f, 0f);
        CreateCurvedWall(parent, "LeftWall", new Vector3(-8f, 2.5f, 0f), 16f, 5f, 90f);
        CreateCurvedWall(parent, "RightWall", new Vector3(8f, 2.5f, 0f), 16f, 5f, -90f);

        // Ceiling
        GameObject ceiling = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ceiling.name = "Ceiling";
        ceiling.transform.parent = parent;
        ceiling.transform.localScale = new Vector3(2f, 1f, 2f);
        ceiling.transform.position = new Vector3(0f, 5f, 0f);
        ceiling.transform.rotation = Quaternion.Euler(180f, 0f, 0f);

        Material ceilingMat = CreateMaterial("Ceiling", new Color(0.08f, 0.08f, 0.1f));
        ceiling.GetComponent<Renderer>().material = ceilingMat;

        // Player spawn point
        GameObject playerSpawn = new GameObject("PlayerSpawn");
        playerSpawn.transform.parent = parent;
        playerSpawn.transform.position = new Vector3(0f, 0f, -2f);
    }

    private static void CreateCurvedWall(Transform parent, string name, Vector3 position, float width, float height, float yRotation)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.parent = parent;
        wall.transform.localScale = new Vector3(width, height, 0.2f);
        wall.transform.position = position;
        wall.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);

        Material wallMat = CreateMaterial(name, new Color(0.05f, 0.05f, 0.07f));
        wall.GetComponent<Renderer>().material = wallMat;
    }

    private static void CreateLighting(Transform parent)
    {
        // Main overhead light
        GameObject mainLight = new GameObject("MainLight");
        mainLight.transform.parent = parent;
        mainLight.transform.position = new Vector3(0f, 4.5f, 0f);
        mainLight.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        Light light = mainLight.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color(0.9f, 0.95f, 1f);
        light.intensity = 2f;
        light.range = 10f;
        light.spotAngle = 120f;
        light.shadows = LightShadows.Soft;

        // Accent lights for each door
        Color[] doorColors = {
            new Color(1f, 0.9f, 0.2f),      // Yellow
            new Color(0.2f, 0.5f, 1f),      // Blue
            new Color(0.2f, 0.8f, 0.3f),    // Green
            new Color(1f, 0.3f, 0.2f),      // Red
            new Color(0.7f, 0.3f, 1f)       // Purple
        };

        float[] doorAngles = { -60f, -30f, 0f, 30f, 60f };

        for (int i = 0; i < 5; i++)
        {
            float angle = doorAngles[i] * Mathf.Deg2Rad;
            float x = Mathf.Sin(angle) * 6f;
            float z = Mathf.Cos(angle) * 6f + 2f;

            GameObject doorLight = new GameObject($"DoorLight_{i + 1}");
            doorLight.transform.parent = parent;
            doorLight.transform.position = new Vector3(x, 3f, z);
            doorLight.transform.rotation = Quaternion.Euler(45f, 180f + doorAngles[i], 0f);

            Light dLight = doorLight.AddComponent<Light>();
            dLight.type = LightType.Spot;
            dLight.color = doorColors[i];
            dLight.intensity = 1.5f;
            dLight.range = 5f;
            dLight.spotAngle = 45f;
        }
    }

    private static void CreateModuleDoors(Transform parent)
    {
        string[] moduleNames = {
            "Situational Awareness",
            "Criminal Psychology",
            "MUC & Verbal",
            "Physical Defense",
            "Mental Preparedness"
        };

        Color[] doorColors = {
            new Color(1f, 0.9f, 0.2f),      // Yellow
            new Color(0.2f, 0.5f, 1f),      // Blue
            new Color(0.2f, 0.8f, 0.3f),    // Green
            new Color(1f, 0.3f, 0.2f),      // Red
            new Color(0.7f, 0.3f, 1f)       // Purple
        };

        float[] doorAngles = { -60f, -30f, 0f, 30f, 60f };
        float doorDistance = 6f;

        for (int i = 0; i < 5; i++)
        {
            float angle = doorAngles[i] * Mathf.Deg2Rad;
            float x = Mathf.Sin(angle) * doorDistance;
            float z = Mathf.Cos(angle) * doorDistance + 2f;

            CreateDoor(parent, i, moduleNames[i], doorColors[i],
                new Vector3(x, 0f, z),
                Quaternion.Euler(0f, 180f + doorAngles[i], 0f));
        }
    }

    private static void CreateDoor(Transform parent, int moduleIndex, string moduleName, Color color, Vector3 position, Quaternion rotation)
    {
        GameObject doorRoot = new GameObject($"Door_{moduleIndex + 1}_{moduleName.Replace(" ", "")}");
        doorRoot.transform.parent = parent;
        doorRoot.transform.position = position;
        doorRoot.transform.rotation = rotation;

        // Door frame
        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = "Frame";
        frame.transform.parent = doorRoot.transform;
        frame.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        frame.transform.localScale = new Vector3(1.3f, 2.5f, 0.15f);

        Material frameMat = CreateMaterial($"DoorFrame_{moduleIndex}", color * 0.5f);
        frame.GetComponent<Renderer>().material = frameMat;

        // Door panel
        GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "DoorPanel";
        door.transform.parent = doorRoot.transform;
        door.transform.localPosition = new Vector3(0f, 1.2f, 0.05f);
        door.transform.localScale = new Vector3(1.1f, 2.2f, 0.1f);

        Material doorMat = CreateMaterial($"DoorPanel_{moduleIndex}", color);
        doorMat.EnableKeyword("_EMISSION");
        doorMat.SetColor("_EmissionColor", color * 0.3f);
        door.GetComponent<Renderer>().material = doorMat;

        // Module number
        GameObject numberObj = new GameObject("ModuleNumber");
        numberObj.transform.parent = doorRoot.transform;
        numberObj.transform.localPosition = new Vector3(0f, 2f, 0.12f);

        TextMesh numberText = numberObj.AddComponent<TextMesh>();
        numberText.text = (moduleIndex + 1).ToString();
        numberText.fontSize = 80;
        numberText.characterSize = 0.05f;
        numberText.anchor = TextAnchor.MiddleCenter;
        numberText.alignment = TextAlignment.Center;
        numberText.color = Color.white;

        // Module name plate
        GameObject namePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        namePlate.name = "NamePlate";
        namePlate.transform.parent = doorRoot.transform;
        namePlate.transform.localPosition = new Vector3(0f, 0.3f, 0.12f);
        namePlate.transform.localScale = new Vector3(1f, 0.25f, 0.02f);

        Material plateMat = CreateMaterial($"NamePlate_{moduleIndex}", new Color(0.1f, 0.1f, 0.12f));
        namePlate.GetComponent<Renderer>().material = plateMat;

        // Module name text
        GameObject nameObj = new GameObject("ModuleName");
        nameObj.transform.parent = doorRoot.transform;
        nameObj.transform.localPosition = new Vector3(0f, 0.3f, 0.14f);

        TextMesh nameText = nameObj.AddComponent<TextMesh>();
        nameText.text = moduleName;
        nameText.fontSize = 40;
        nameText.characterSize = 0.02f;
        nameText.anchor = TextAnchor.MiddleCenter;
        nameText.alignment = TextAlignment.Center;
        nameText.color = Color.white;

        // Status text
        GameObject statusObj = new GameObject("StatusText");
        statusObj.transform.parent = doorRoot.transform;
        statusObj.transform.localPosition = new Vector3(0f, 1.2f, 0.12f);

        TextMesh statusText = statusObj.AddComponent<TextMesh>();
        statusText.text = moduleIndex == 0 ? "Look to Enter" : "LOCKED";
        statusText.fontSize = 30;
        statusText.characterSize = 0.02f;
        statusText.anchor = TextAnchor.MiddleCenter;
        statusText.alignment = TextAlignment.Center;
        statusText.color = moduleIndex == 0 ? Color.white : Color.red;

        // Add TutorialDoor component
        TutorialDoor doorComponent = doorRoot.AddComponent<TutorialDoor>();

        // Set serialized fields via SerializedObject
        SerializedObject so = new SerializedObject(doorComponent);
        so.FindProperty("moduleIndex").intValue = moduleIndex;
        so.FindProperty("moduleName").stringValue = moduleName;
        so.FindProperty("doorRenderer").objectReferenceValue = door.GetComponent<Renderer>();
        so.FindProperty("frameRenderer").objectReferenceValue = frame.GetComponent<Renderer>();
        so.FindProperty("moduleColor").colorValue = color;
        so.ApplyModifiedProperties();

        // Add collider for interaction
        BoxCollider collider = doorRoot.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 1.25f, 0f);
        collider.size = new Vector3(1.5f, 2.5f, 0.5f);
    }

    private static void CreateHubUI(Transform parent)
    {
        // Welcome panel (world space canvas)
        GameObject canvasObj = new GameObject("WelcomeCanvas");
        canvasObj.transform.parent = parent;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 100;

        canvasObj.AddComponent<GraphicRaycaster>();

        // Position above player
        canvasObj.transform.position = new Vector3(0f, 3f, 3f);
        canvasObj.transform.rotation = Quaternion.Euler(15f, 180f, 0f);
        canvasObj.transform.localScale = new Vector3(0.003f, 0.003f, 0.003f);

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800, 300);

        // Welcome panel background
        GameObject panel = new GameObject("WelcomePanel");
        panel.transform.parent = canvasObj.transform;

        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(700, 250);

        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.15f, 0.9f);

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.parent = panel.transform;

        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 60);
        titleRect.sizeDelta = new Vector2(600, 60);

        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "STANDGUARD TRAINING";
        titleText.fontSize = 42;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;

        // Instructions
        GameObject instrObj = new GameObject("Instructions");
        instrObj.transform.parent = panel.transform;

        RectTransform instrRect = instrObj.AddComponent<RectTransform>();
        instrRect.anchoredPosition = new Vector2(0, -20);
        instrRect.sizeDelta = new Vector2(600, 100);

        TextMeshProUGUI instrText = instrObj.AddComponent<TextMeshProUGUI>();
        instrText.text = "Complete Modules 1 and 3 to unlock the main scenario.\nApproach a door and look at it to enter.";
        instrText.fontSize = 20;
        instrText.alignment = TextAlignmentOptions.Center;
        instrText.color = new Color(0.8f, 0.8f, 0.85f);
    }

    private static void CreateHubSystems(Transform parent)
    {
        // Tutorial Manager
        GameObject tutorialManager = new GameObject("TutorialManager");
        tutorialManager.transform.parent = parent;
        tutorialManager.AddComponent<TutorialManager>();

        // Hand Tracking State
        var handTracking = Object.FindAnyObjectByType<HandTrackingState>();
        if (handTracking == null)
        {
            GameObject htObj = new GameObject("HandTrackingState");
            htObj.transform.parent = parent;
            htObj.AddComponent<HandTrackingState>();
        }

        // Gesture Recognizer
        var gestureRecognizer = Object.FindAnyObjectByType<GestureRecognizer>();
        if (gestureRecognizer == null)
        {
            GameObject grObj = new GameObject("GestureRecognizer");
            grObj.transform.parent = parent;
            grObj.AddComponent<GestureRecognizer>();
        }

        // Cooper State Tracker (for awareness exercises)
        var cooperTracker = Object.FindAnyObjectByType<CooperStateTracker>();
        if (cooperTracker == null)
        {
            GameObject ctObj = new GameObject("CooperStateTracker");
            ctObj.transform.parent = parent;
            ctObj.AddComponent<CooperStateTracker>();
        }
    }

    private static Material CreateMaterial(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.name = name;
        mat.color = color;

        string matPath = $"Assets/Art/Materials/{name}.mat";

        if (!System.IO.Directory.Exists("Assets/Art/Materials"))
            System.IO.Directory.CreateDirectory("Assets/Art/Materials");

        AssetDatabase.CreateAsset(mat, matPath);
        return mat;
    }
}
