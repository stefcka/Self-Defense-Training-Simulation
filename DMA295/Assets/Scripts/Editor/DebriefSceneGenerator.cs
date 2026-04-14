using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Editor tool to generate the Debrief scene.
/// Run from menu: StandGuard/Generate Debrief Scene
/// </summary>
public class DebriefSceneGenerator : EditorWindow
{
    [MenuItem("StandGuard/Generate Debrief Scene")]
    public static void GenerateDebriefScene()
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
        GameObject uiElements = new GameObject("UI");
        GameObject systems = new GameObject("Systems");

        // === ENVIRONMENT ===
        CreateDebriefEnvironment(environment.transform);

        // === LIGHTING ===
        CreateDebriefLighting(lighting.transform);

        // === UI ELEMENTS ===
        CreateDebriefUI(uiElements.transform);

        // === SYSTEMS ===
        CreateDebriefSystems(systems.transform);

        // === RENDER SETTINGS ===
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.15f, 0.15f, 0.2f);
        RenderSettings.fog = false;

        // Save the scene
        string scenePath = "Assets/Scenes/Debrief.unity";

        if (!System.IO.Directory.Exists("Assets/Scenes"))
            System.IO.Directory.CreateDirectory("Assets/Scenes");

        EditorSceneManager.SaveScene(scene, scenePath);

        Debug.Log($"Debrief Scene generated and saved to {scenePath}");
        EditorUtility.DisplayDialog("Scene Generated",
            "Debrief scene created!\n\n" +
            "Elements included:\n" +
            "- VR-friendly environment\n" +
            "- Overview panel (score, tier, strategy)\n" +
            "- Category breakdown panel\n" +
            "- Timeline panel\n" +
            "- Comparison panel\n" +
            "- Navigation buttons\n" +
            "- DebriefManager system\n\n" +
            "Next: Add OVRCameraRig for VR support.",
            "OK");
    }

    private static void CreateDebriefEnvironment(Transform parent)
    {
        // Floor
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.parent = parent;
        floor.transform.localScale = new Vector3(3f, 1f, 3f);
        floor.transform.position = Vector3.zero;

        Material floorMat = CreateMaterial("DebriefFloor", new Color(0.08f, 0.08f, 0.1f));
        floor.GetComponent<Renderer>().material = floorMat;

        // Curved backdrop
        GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backdrop.name = "Backdrop";
        backdrop.transform.parent = parent;
        backdrop.transform.localScale = new Vector3(12f, 7f, 0.2f);
        backdrop.transform.position = new Vector3(0f, 3.5f, 6f);

        Material backdropMat = CreateMaterial("DebriefBackdrop", new Color(0.03f, 0.03f, 0.05f));
        backdrop.GetComponent<Renderer>().material = backdropMat;

        // Side panels for immersion
        for (int i = 0; i < 2; i++)
        {
            float xPos = (i == 0) ? -5f : 5f;
            float yRot = (i == 0) ? 30f : -30f;

            GameObject sidePanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sidePanel.name = $"SidePanel{i}";
            sidePanel.transform.parent = parent;
            sidePanel.transform.localScale = new Vector3(4f, 5f, 0.1f);
            sidePanel.transform.position = new Vector3(xPos, 2.5f, 4f);
            sidePanel.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
            sidePanel.GetComponent<Renderer>().material = backdropMat;
        }
    }

    private static void CreateDebriefLighting(Transform parent)
    {
        // Main ambient light
        GameObject mainLight = new GameObject("MainLight");
        mainLight.transform.parent = parent;
        mainLight.transform.position = new Vector3(0f, 5f, 0f);
        mainLight.transform.rotation = Quaternion.Euler(50f, 0f, 0f);

        Light light = mainLight.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(0.7f, 0.75f, 1f);
        light.intensity = 0.4f;
        light.shadows = LightShadows.Soft;

        // Accent lights on panels
        float[] xPositions = { -2f, 0f, 2f };
        foreach (float xPos in xPositions)
        {
            GameObject accentLight = new GameObject($"AccentLight_{xPos}");
            accentLight.transform.parent = parent;
            accentLight.transform.position = new Vector3(xPos, 3f, 0f);
            accentLight.transform.rotation = Quaternion.Euler(30f, 0f, 0f);

            Light accent = accentLight.AddComponent<Light>();
            accent.type = LightType.Spot;
            accent.color = new Color(0.5f, 0.6f, 1f);
            accent.intensity = 1f;
            accent.range = 6f;
            accent.spotAngle = 50f;
        }
    }

    private static void CreateDebriefUI(Transform parent)
    {
        // Create World Space Canvas for VR
        GameObject canvasObj = new GameObject("DebriefCanvas");
        canvasObj.transform.parent = parent;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 100;

        canvasObj.AddComponent<GraphicRaycaster>();

        // Position canvas in front of player
        canvasObj.transform.position = new Vector3(0f, 1.5f, 2.5f);
        canvasObj.transform.localScale = new Vector3(0.002f, 0.002f, 0.002f);

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1200, 800);

        // === NAVIGATION BAR ===
        GameObject navBar = CreatePanel("NavigationBar", canvasObj.transform, new Vector2(0, 350), new Vector2(1100, 60));

        CreateButton("OverviewButton", navBar.transform, new Vector2(-400, 0), new Vector2(150, 45), "Overview");
        CreateButton("CategoryButton", navBar.transform, new Vector2(-200, 0), new Vector2(150, 45), "Categories");
        CreateButton("TimelineButton", navBar.transform, new Vector2(0, 0), new Vector2(150, 45), "Timeline");
        CreateButton("ComparisonButton", navBar.transform, new Vector2(200, 0), new Vector2(150, 45), "Comparison");

        // === OVERVIEW PANEL ===
        GameObject overviewPanel = CreatePanel("OverviewPanel", canvasObj.transform, new Vector2(0, -20), new Vector2(1000, 550));

        CreateText("OverviewTitle", overviewPanel.transform, new Vector2(0, 230), "Performance Overview", 36, TextAlignmentOptions.Center);

        // Score display
        GameObject scoreContainer = CreatePanel("ScoreContainer", overviewPanel.transform, new Vector2(0, 100), new Vector2(250, 200));
        CreateText("TotalScoreLabel", scoreContainer.transform, new Vector2(0, 60), "TOTAL SCORE", 18, TextAlignmentOptions.Center);
        CreateText("TotalScoreText", scoreContainer.transform, new Vector2(0, 0), "85", 72, TextAlignmentOptions.Center);
        CreateText("TierText", scoreContainer.transform, new Vector2(0, -60), "Proficient", 24, TextAlignmentOptions.Center);

        // Strategy display
        CreateText("PrimaryStrategyText", overviewPanel.transform, new Vector2(0, -50), "Primary Approach: Direct Intervention", 20, TextAlignmentOptions.Center);
        CreateText("SupplementaryStrategiesText", overviewPanel.transform, new Vector2(0, -90), "Supplemented by: Distract, Document", 16, TextAlignmentOptions.Center);

        // Quick stats
        CreateText("QuickStatsLabel", overviewPanel.transform, new Vector2(0, -150), "Quick Stats", 20, TextAlignmentOptions.Center);
        CreateText("DurationStat", overviewPanel.transform, new Vector2(-200, -190), "Duration: 4:32", 16, TextAlignmentOptions.Center);
        CreateText("VerbaltCommandsStat", overviewPanel.transform, new Vector2(0, -190), "Verbal Commands: 7", 16, TextAlignmentOptions.Center);
        CreateText("PhysicalStat", overviewPanel.transform, new Vector2(200, -190), "Physical Response: No", 16, TextAlignmentOptions.Center);

        // === CATEGORY PANEL ===
        GameObject categoryPanel = CreatePanel("CategoryPanel", canvasObj.transform, new Vector2(0, -20), new Vector2(1000, 550));
        categoryPanel.SetActive(false);

        CreateText("CategoryTitle", categoryPanel.transform, new Vector2(0, 230), "Category Breakdown", 36, TextAlignmentOptions.Center);

        // Category container (scrollable in full implementation)
        GameObject categoryContainer = new GameObject("CategoryContainer");
        categoryContainer.transform.parent = categoryPanel.transform;
        RectTransform containerRect = categoryContainer.AddComponent<RectTransform>();
        containerRect.anchoredPosition = new Vector2(0, -20);
        containerRect.sizeDelta = new Vector2(900, 400);

        // Sample categories
        string[] categories = {
            "Situational Awareness",
            "Violence Classification",
            "5D Strategy & Verbal",
            "Distance Management",
            "Verbal/De-Escalation",
            "Post-Incident Response",
            "Physical Technique"
        };

        for (int i = 0; i < categories.Length; i++)
        {
            float yPos = 150 - (i * 55);
            CreateCategoryRow(categoryContainer.transform, categories[i], yPos);
        }

        // === TIMELINE PANEL ===
        GameObject timelinePanel = CreatePanel("TimelinePanel", canvasObj.transform, new Vector2(0, -20), new Vector2(1000, 550));
        timelinePanel.SetActive(false);

        CreateText("TimelineTitle", timelinePanel.transform, new Vector2(0, 230), "Event Timeline", 36, TextAlignmentOptions.Center);

        // Timeline container
        GameObject timelineContainer = new GameObject("TimelineContainer");
        timelineContainer.transform.parent = timelinePanel.transform;
        RectTransform tlContainerRect = timelineContainer.AddComponent<RectTransform>();
        tlContainerRect.anchoredPosition = new Vector2(0, -20);
        tlContainerRect.sizeDelta = new Vector2(900, 400);

        // Timeline visualization placeholder
        GameObject timelineVis = CreatePanel("TimelineVisualization", timelineContainer.transform, Vector2.zero, new Vector2(850, 350));
        CreateText("TimelinePlaceholder", timelineVis.transform, Vector2.zero, "Timeline events will appear here\nwhen you complete a scenario", 18, TextAlignmentOptions.Center);

        // === COMPARISON PANEL ===
        GameObject comparisonPanel = CreatePanel("ComparisonPanel", canvasObj.transform, new Vector2(0, -20), new Vector2(1000, 550));
        comparisonPanel.SetActive(false);

        CreateText("ComparisonTitle", comparisonPanel.transform, new Vector2(0, 230), "Session Comparison", 36, TextAlignmentOptions.Center);
        CreateText("ComparisonPlaceholder", comparisonPanel.transform, Vector2.zero, "Compare your performance across sessions\n\n(Coming in future update)", 20, TextAlignmentOptions.Center);

        // === ACTION BUTTONS ===
        GameObject actionBar = CreatePanel("ActionBar", canvasObj.transform, new Vector2(0, -350), new Vector2(500, 70));
        CreateButton("ReplayButton", actionBar.transform, new Vector2(-100, 0), new Vector2(180, 50), "Play Again");
        CreateButton("ReturnToMenuButton", actionBar.transform, new Vector2(100, 0), new Vector2(180, 50), "Main Menu");
    }

    private static void CreateCategoryRow(Transform parent, string categoryName, float yPos)
    {
        GameObject row = CreatePanel($"Row_{categoryName.Replace(" ", "")}", parent, new Vector2(0, yPos), new Vector2(850, 50));

        // Category name
        CreateText("NameText", row.transform, new Vector2(-300, 0), categoryName, 18, TextAlignmentOptions.Left);

        // Score bar background
        GameObject barBg = new GameObject("ScoreBarBg");
        barBg.transform.parent = row.transform;
        RectTransform bgRect = barBg.AddComponent<RectTransform>();
        bgRect.anchoredPosition = new Vector2(50, 0);
        bgRect.sizeDelta = new Vector2(300, 20);
        Image bgImage = barBg.AddComponent<Image>();
        bgImage.color = new Color(0.15f, 0.15f, 0.2f);

        // Score bar fill (placeholder)
        GameObject barFill = new GameObject("ScoreBarFill");
        barFill.transform.parent = barBg.transform;
        RectTransform fillRect = barFill.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0.75f, 1f); // 75% fill for demo
        fillRect.sizeDelta = Vector2.zero;
        fillRect.anchoredPosition = Vector2.zero;
        Image fillImage = barFill.AddComponent<Image>();
        fillImage.color = new Color(0.3f, 0.6f, 0.3f);

        // Score text
        CreateText("ScoreText", row.transform, new Vector2(250, 0), "75/100", 16, TextAlignmentOptions.Left);

        // Tier indicator
        CreateText("TierText", row.transform, new Vector2(350, 0), "Developing", 14, TextAlignmentOptions.Left);
    }

    private static void CreateDebriefSystems(Transform parent)
    {
        // Debrief Manager
        GameObject debriefManager = new GameObject("DebriefManager");
        debriefManager.transform.parent = parent;
        debriefManager.AddComponent<DebriefManager>();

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

        // Note: ScoringSystem and EventLogger should persist from scenario scene
        // via GameManager's DontDestroyOnLoad
    }

    #region UI Creation Helpers

    private static GameObject CreatePanel(string name, Transform parent, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject panel = new GameObject(name);
        panel.transform.parent = parent;

        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = panel.AddComponent<Image>();
        image.color = new Color(0.08f, 0.08f, 0.12f, 0.95f);

        return panel;
    }

    private static GameObject CreateText(string name, Transform parent, Vector2 position, string text, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.parent = parent;

        RectTransform rect = textObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(500, 50);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = Color.white;

        return textObj;
    }

    private static GameObject CreateButton(string name, Transform parent, Vector2 position, Vector2 size, string label)
    {
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.parent = parent;

        RectTransform rect = buttonObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = buttonObj.AddComponent<Image>();
        image.color = new Color(0.2f, 0.25f, 0.4f, 1f);

        Button button = buttonObj.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.2f, 0.25f, 0.4f);
        colors.highlightedColor = new Color(0.3f, 0.35f, 0.5f);
        colors.pressedColor = new Color(0.15f, 0.2f, 0.35f);
        button.colors = colors;

        // Add box collider for VR raycasting
        BoxCollider collider = buttonObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(size.x, size.y, 10f);

        // Label
        GameObject labelObj = new GameObject("Label");
        labelObj.transform.parent = buttonObj.transform;

        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.sizeDelta = size;

        TextMeshProUGUI tmp = labelObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return buttonObj;
    }

    #endregion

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
