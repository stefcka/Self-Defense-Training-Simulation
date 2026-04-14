using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Editor tool to generate the Main Menu scene.
/// Run from menu: StandGuard/Generate Main Menu Scene
/// </summary>
public class MainMenuSceneGenerator : EditorWindow
{
    [MenuItem("StandGuard/Generate Main Menu Scene")]
    public static void GenerateMainMenuScene()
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

        // === ENVIRONMENT (Simple VR-friendly space) ===
        CreateMenuEnvironment(environment.transform);

        // === LIGHTING ===
        CreateMenuLighting(lighting.transform);

        // === UI ELEMENTS ===
        CreateMenuUI(uiElements.transform);

        // === SYSTEMS ===
        CreateMenuSystems(systems.transform);

        // === CYBERPUNK RENDER SETTINGS ===
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.02f, 0.02f, 0.04f); // Very dark ambient
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.02f, 0.01f, 0.03f); // Dark purple fog
        RenderSettings.fogDensity = 0.02f;

        // Save the scene
        string scenePath = "Assets/Scenes/MainMenu.unity";

        // Ensure directory exists
        if (!System.IO.Directory.Exists("Assets/Scenes"))
            System.IO.Directory.CreateDirectory("Assets/Scenes");

        EditorSceneManager.SaveScene(scene, scenePath);

        Debug.Log($"Main Menu Scene generated and saved to {scenePath}");
        EditorUtility.DisplayDialog("Scene Generated",
            "Main Menu scene created!\n\n" +
            "Elements included:\n" +
            "- VR-friendly environment\n" +
            "- Main menu panels (Main, Settings, PlaySpace Warning)\n" +
            "- Navigation buttons\n" +
            "- Settings controls\n" +
            "- MainMenuManager system\n\n" +
            "Next: Add OVRCameraRig for VR support.",
            "OK");
    }

    private static void CreateMenuEnvironment(Transform parent)
    {
        // === CYBERPUNK FLOOR ===
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.parent = parent;
        floor.transform.localScale = new Vector3(5f, 1f, 5f);
        floor.transform.position = Vector3.zero;

        Material floorMat = CreateMaterial("CyberpunkFloor", new Color(0.02f, 0.02f, 0.04f));
        floor.GetComponent<Renderer>().material = floorMat;

        // === NEON GRID LINES ON FLOOR ===
        CreateNeonLine(parent, "GridLineX1", new Vector3(-5f, 0.01f, 0f), new Vector3(10f, 0.02f, 0.05f), new Color(0f, 1f, 1f)); // Cyan
        CreateNeonLine(parent, "GridLineX2", new Vector3(-5f, 0.01f, 2f), new Vector3(10f, 0.02f, 0.05f), new Color(1f, 0f, 0.8f)); // Magenta
        CreateNeonLine(parent, "GridLineX3", new Vector3(-5f, 0.01f, -2f), new Vector3(10f, 0.02f, 0.05f), new Color(0f, 1f, 1f));
        CreateNeonLine(parent, "GridLineZ1", new Vector3(0f, 0.01f, -5f), new Vector3(0.05f, 0.02f, 10f), new Color(1f, 0f, 0.8f));
        CreateNeonLine(parent, "GridLineZ2", new Vector3(2f, 0.01f, -5f), new Vector3(0.05f, 0.02f, 10f), new Color(0f, 1f, 1f));
        CreateNeonLine(parent, "GridLineZ3", new Vector3(-2f, 0.01f, -5f), new Vector3(0.05f, 0.02f, 10f), new Color(0f, 1f, 1f));

        // === CYBERPUNK BACKDROP ===
        GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backdrop.name = "Backdrop";
        backdrop.transform.parent = parent;
        backdrop.transform.localScale = new Vector3(12f, 8f, 0.2f);
        backdrop.transform.position = new Vector3(0f, 4f, 6f);

        Material backdropMat = CreateMaterial("CyberpunkBackdrop", new Color(0.01f, 0.01f, 0.02f));
        backdrop.GetComponent<Renderer>().material = backdropMat;

        // === NEON ACCENT STRIPS ON BACKDROP ===
        CreateNeonLine(parent, "BackdropNeon1", new Vector3(-5f, 2f, 5.8f), new Vector3(0.1f, 4f, 0.1f), new Color(1f, 0f, 0.8f), 2f);
        CreateNeonLine(parent, "BackdropNeon2", new Vector3(5f, 2f, 5.8f), new Vector3(0.1f, 4f, 0.1f), new Color(0f, 1f, 1f), 2f);
        CreateNeonLine(parent, "BackdropNeon3", new Vector3(0f, 7f, 5.8f), new Vector3(10f, 0.1f, 0.1f), new Color(1f, 0.5f, 0f), 1.5f); // Orange

        // === FLOATING LOGO WITH GLOW ===
        GameObject logo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        logo.name = "LogoPlaceholder";
        logo.transform.parent = parent;
        logo.transform.localScale = new Vector3(2.5f, 0.6f, 0.05f);
        logo.transform.position = new Vector3(0f, 3.2f, 2f);

        Material logoMat = CreateMaterial("CyberpunkLogo", new Color(0f, 0.8f, 1f));
        logoMat.EnableKeyword("_EMISSION");
        logoMat.SetColor("_EmissionColor", new Color(0f, 1f, 1f) * 2f);
        logo.GetComponent<Renderer>().material = logoMat;

        // === SIDE PILLARS ===
        CreateNeonPillar(parent, "LeftPillar", new Vector3(-3f, 1.5f, 3f), new Color(1f, 0f, 0.8f));
        CreateNeonPillar(parent, "RightPillar", new Vector3(3f, 1.5f, 3f), new Color(0f, 1f, 1f));

        // === FLOATING PARTICLES/DUST (represented as small cubes) ===
        for (int i = 0; i < 20; i++)
        {
            GameObject particle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            particle.name = $"FloatingParticle_{i}";
            particle.transform.parent = parent;
            particle.transform.localScale = Vector3.one * Random.Range(0.02f, 0.05f);
            particle.transform.position = new Vector3(
                Random.Range(-4f, 4f),
                Random.Range(0.5f, 4f),
                Random.Range(1f, 5f)
            );

            Color particleColor = Random.value > 0.5f ? new Color(0f, 1f, 1f) : new Color(1f, 0f, 0.8f);
            Material particleMat = CreateMaterial($"Particle_{i}", particleColor);
            particleMat.EnableKeyword("_EMISSION");
            particleMat.SetColor("_EmissionColor", particleColor * Random.Range(0.5f, 1.5f));
            particle.GetComponent<Renderer>().material = particleMat;
        }
    }

    private static void CreateNeonLine(Transform parent, string name, Vector3 position, Vector3 scale, Color color, float intensity = 3f)
    {
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = name;
        line.transform.parent = parent;
        line.transform.position = position;
        line.transform.localScale = scale;

        Material mat = CreateMaterial(name + "_Mat", color);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * intensity);
        line.GetComponent<Renderer>().material = mat;
    }

    private static void CreateNeonPillar(Transform parent, string name, Vector3 position, Color color)
    {
        GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillar.name = name;
        pillar.transform.parent = parent;
        pillar.transform.position = position;
        pillar.transform.localScale = new Vector3(0.15f, 3f, 0.15f);

        Material mat = CreateMaterial(name + "_Mat", new Color(0.02f, 0.02f, 0.03f));
        pillar.GetComponent<Renderer>().material = mat;

        // Neon strip on pillar
        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = name + "_NeonStrip";
        strip.transform.parent = parent;
        strip.transform.position = position + new Vector3(0.08f, 0f, 0f);
        strip.transform.localScale = new Vector3(0.02f, 2.8f, 0.02f);

        Material stripMat = CreateMaterial(name + "_Strip_Mat", color);
        stripMat.EnableKeyword("_EMISSION");
        stripMat.SetColor("_EmissionColor", color * 4f);
        strip.GetComponent<Renderer>().material = stripMat;
    }

    private static void CreateMenuLighting(Transform parent)
    {
        // === CYBERPUNK LIGHTING ===

        // Very dim main light (dark atmosphere)
        GameObject mainLight = new GameObject("MainLight");
        mainLight.transform.parent = parent;
        mainLight.transform.position = new Vector3(0f, 5f, 0f);
        mainLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        Light light = mainLight.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(0.2f, 0.2f, 0.3f);
        light.intensity = 0.15f;
        light.shadows = LightShadows.Soft;

        // Cyan accent light (left side)
        GameObject cyanLight = new GameObject("CyanAccentLight");
        cyanLight.transform.parent = parent;
        cyanLight.transform.position = new Vector3(-4f, 3f, 0f);
        cyanLight.transform.rotation = Quaternion.Euler(30f, 45f, 0f);

        Light cyan = cyanLight.AddComponent<Light>();
        cyan.type = LightType.Spot;
        cyan.color = new Color(0f, 1f, 1f);
        cyan.intensity = 2f;
        cyan.range = 12f;
        cyan.spotAngle = 80f;

        // Magenta accent light (right side)
        GameObject magentaLight = new GameObject("MagentaAccentLight");
        magentaLight.transform.parent = parent;
        magentaLight.transform.position = new Vector3(4f, 3f, 0f);
        magentaLight.transform.rotation = Quaternion.Euler(30f, -45f, 0f);

        Light magenta = magentaLight.AddComponent<Light>();
        magenta.type = LightType.Spot;
        magenta.color = new Color(1f, 0f, 0.8f);
        magenta.intensity = 2f;
        magenta.range = 12f;
        magenta.spotAngle = 80f;

        // UI spotlight (front)
        GameObject uiLight = new GameObject("UISpotlight");
        uiLight.transform.parent = parent;
        uiLight.transform.position = new Vector3(0f, 4f, -2f);
        uiLight.transform.rotation = Quaternion.Euler(45f, 0f, 0f);

        Light uiSpot = uiLight.AddComponent<Light>();
        uiSpot.type = LightType.Spot;
        uiSpot.color = new Color(0.8f, 0.85f, 1f);
        uiSpot.intensity = 1f;
        uiSpot.range = 8f;
        uiSpot.spotAngle = 50f;

        // Point lights for floor glow
        CreatePointLight(parent, "FloorGlow1", new Vector3(-2f, 0.5f, 2f), new Color(0f, 1f, 1f), 0.8f, 4f);
        CreatePointLight(parent, "FloorGlow2", new Vector3(2f, 0.5f, 2f), new Color(1f, 0f, 0.8f), 0.8f, 4f);
    }

    private static void CreatePointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
    {
        GameObject lightObj = new GameObject(name);
        lightObj.transform.parent = parent;
        lightObj.transform.position = position;

        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    private static void CreateMenuUI(Transform parent)
    {
        // Create World Space Canvas for VR
        GameObject canvasObj = new GameObject("MainMenuCanvas");
        canvasObj.transform.parent = parent;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 100;

        canvasObj.AddComponent<GraphicRaycaster>();

        // Position canvas in front of player
        canvasObj.transform.position = new Vector3(0f, 1.5f, 2f);
        canvasObj.transform.localScale = new Vector3(0.002f, 0.002f, 0.002f);

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800, 600);

        // === MAIN PANEL ===
        GameObject mainPanel = CreatePanel("MainPanel", canvasObj.transform, Vector2.zero, new Vector2(600, 500));

        // Title
        CreateText("TitleText", mainPanel.transform, new Vector2(0, 180), "STANDGUARD VR", 48, TextAlignmentOptions.Center);
        CreateText("SubtitleText", mainPanel.transform, new Vector2(0, 130), "Bystander Intervention Training", 24, TextAlignmentOptions.Center);

        // Main menu buttons
        CreateButton("StartScenarioButton", mainPanel.transform, new Vector2(0, 40), new Vector2(300, 50), "Start Scenario");
        CreateButton("TutorialsButton", mainPanel.transform, new Vector2(0, -20), new Vector2(300, 50), "Tutorials");
        CreateButton("SettingsButton", mainPanel.transform, new Vector2(0, -80), new Vector2(300, 50), "Settings");
        CreateButton("QuitButton", mainPanel.transform, new Vector2(0, -140), new Vector2(300, 50), "Quit");

        // === SETTINGS PANEL ===
        GameObject settingsPanel = CreatePanel("SettingsPanel", canvasObj.transform, Vector2.zero, new Vector2(600, 500));
        settingsPanel.SetActive(false);

        CreateText("SettingsTitle", settingsPanel.transform, new Vector2(0, 200), "Settings", 36, TextAlignmentOptions.Center);

        // Volume sliders
        CreateText("MasterVolumeLabel", settingsPanel.transform, new Vector2(-150, 120), "Master Volume", 18, TextAlignmentOptions.Left);
        CreateSlider("MasterVolumeSlider", settingsPanel.transform, new Vector2(100, 120), new Vector2(200, 30));

        CreateText("NarratorVolumeLabel", settingsPanel.transform, new Vector2(-150, 70), "Narrator Volume", 18, TextAlignmentOptions.Left);
        CreateSlider("NarratorVolumeSlider", settingsPanel.transform, new Vector2(100, 70), new Vector2(200, 30));

        // Toggles
        CreateText("SubtitlesLabel", settingsPanel.transform, new Vector2(-150, 20), "Subtitles", 18, TextAlignmentOptions.Left);
        CreateToggle("SubtitlesToggle", settingsPanel.transform, new Vector2(100, 20));

        CreateText("RacialContentLabel", settingsPanel.transform, new Vector2(-150, -30), "Racial Content", 18, TextAlignmentOptions.Left);
        CreateToggle("RacialContentToggle", settingsPanel.transform, new Vector2(100, -30));

        // Hand dominance dropdown
        CreateText("HandDominanceLabel", settingsPanel.transform, new Vector2(-150, -80), "Hand Dominance", 18, TextAlignmentOptions.Left);
        CreateDropdown("HandDominanceDropdown", settingsPanel.transform, new Vector2(100, -80), new Vector2(150, 30));

        // Back button
        CreateButton("BackButton", settingsPanel.transform, new Vector2(0, -180), new Vector2(200, 50), "Back");

        // === PLAY SPACE WARNING PANEL ===
        // Made taller (550) to accommodate longer text with button explanations
        GameObject warningPanel = CreatePanel("PlaySpaceWarningPanel", canvasObj.transform, Vector2.zero, new Vector2(600, 550));
        warningPanel.SetActive(false);

        // Make panel background fully opaque
        var warningPanelImage = warningPanel.GetComponent<Image>();
        if (warningPanelImage != null)
        {
            warningPanelImage.color = new Color(0.02f, 0.02f, 0.05f, 1f); // Fully opaque
        }

        CreateText("WarningTitle", warningPanel.transform, new Vector2(0, 230), "Play Space Warning", 32, TextAlignmentOptions.Center);

        // Warning text positioned in upper area with large text box for button explanations
        GameObject warningText = CreateText("WarningText", warningPanel.transform, new Vector2(0, 30),
            "Your play space is smaller than recommended.\n\nStandGuard VR requires physical movement.\nA larger space will provide the best experience.\n\n<b>Continue Anyway</b> - Start the scenario with your current play space\n<b>Dismiss</b> - Return to the main menu",
            18, TextAlignmentOptions.Center);
        RectTransform warningRect = warningText.GetComponent<RectTransform>();
        warningRect.sizeDelta = new Vector2(550, 300); // Large text area

        // Enable text overflow for TMPro
        var tmpText = warningText.GetComponent<TextMeshProUGUI>();
        if (tmpText != null)
        {
            tmpText.textWrappingMode = TextWrappingModes.Normal;
            tmpText.overflowMode = TextOverflowModes.Overflow;
        }

        // Buttons at bottom of panel (y=-220) to not overlap with text
        CreateButton("ContinueAnywayButton", warningPanel.transform, new Vector2(-100, -220), new Vector2(180, 50), "Continue Anyway");
        CreateButton("DismissWarningButton", warningPanel.transform, new Vector2(100, -220), new Vector2(180, 50), "Dismiss");
    }

    private static void CreateMenuSystems(Transform parent)
    {
        // Game Manager (if not already present in DontDestroyOnLoad)
        var gameManager = Object.FindAnyObjectByType<GameManager>();
        if (gameManager == null)
        {
            GameObject gmObj = new GameObject("GameManager");
            gmObj.transform.parent = parent;
            gmObj.AddComponent<GameManager>();
        }

        // Main Menu Manager
        GameObject menuManager = new GameObject("MainMenuManager");
        menuManager.transform.parent = parent;
        menuManager.AddComponent<MainMenuManager>();

        // Hand Tracking State (needed for VR interaction)
        var handTracking = Object.FindAnyObjectByType<HandTrackingState>();
        if (handTracking == null)
        {
            GameObject htObj = new GameObject("HandTrackingState");
            htObj.transform.parent = parent;
            htObj.AddComponent<HandTrackingState>();
        }

        // Gesture Recognizer (needed for pointing/pinching)
        var gestureRecognizer = Object.FindAnyObjectByType<GestureRecognizer>();
        if (gestureRecognizer == null)
        {
            GameObject grObj = new GameObject("GestureRecognizer");
            grObj.transform.parent = parent;
            grObj.AddComponent<GestureRecognizer>();
        }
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
        // Cyberpunk dark panel with slight transparency
        image.color = new Color(0.02f, 0.02f, 0.05f, 0.95f);

        // Add border effect via outline
        var outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 1f, 1f, 0.5f); // Cyan border
        outline.effectDistance = new Vector2(2, 2);

        return panel;
    }

    private static GameObject CreateText(string name, Transform parent, Vector2 position, string text, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.parent = parent;

        RectTransform rect = textObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(400, 50);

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
        // Cyberpunk button - dark with cyan/magenta accents
        image.color = new Color(0.05f, 0.08f, 0.12f, 1f);

        Button button = buttonObj.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.05f, 0.08f, 0.12f);
        colors.highlightedColor = new Color(0f, 0.3f, 0.35f); // Cyan tint on hover
        colors.pressedColor = new Color(0.3f, 0f, 0.25f); // Magenta tint on press
        colors.selectedColor = new Color(0f, 0.25f, 0.3f);
        button.colors = colors;

        // Cyberpunk border
        var outline = buttonObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 1f, 1f, 0.8f); // Cyan border
        outline.effectDistance = new Vector2(1, 1);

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
        tmp.fontSize = 20;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0f, 1f, 1f); // Cyan text

        return buttonObj;
    }

    private static GameObject CreateSlider(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.parent = parent;

        RectTransform rect = sliderObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        // Background
        GameObject background = new GameObject("Background");
        background.transform.parent = sliderObj.transform;
        RectTransform bgRect = background.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        Image bgImage = background.AddComponent<Image>();
        bgImage.color = new Color(0.2f, 0.2f, 0.2f);

        // Fill area
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.parent = sliderObj.transform;
        RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.sizeDelta = new Vector2(-10, 0);

        GameObject fill = new GameObject("Fill");
        fill.transform.parent = fillArea.transform;
        RectTransform fillRect = fill.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0, 1);
        fillRect.sizeDelta = Vector2.zero;
        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = new Color(0.3f, 0.5f, 0.8f);

        slider.fillRect = fillRect;

        // Add collider for VR
        BoxCollider collider = sliderObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(size.x, size.y, 10f);

        return sliderObj;
    }

    private static GameObject CreateToggle(string name, Transform parent, Vector2 position)
    {
        GameObject toggleObj = new GameObject(name);
        toggleObj.transform.parent = parent;

        RectTransform rect = toggleObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(30, 30);

        Toggle toggle = toggleObj.AddComponent<Toggle>();
        toggle.isOn = true;

        // Background
        GameObject background = new GameObject("Background");
        background.transform.parent = toggleObj.transform;
        RectTransform bgRect = background.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        Image bgImage = background.AddComponent<Image>();
        bgImage.color = new Color(0.2f, 0.2f, 0.2f);

        // Checkmark
        GameObject checkmark = new GameObject("Checkmark");
        checkmark.transform.parent = background.transform;
        RectTransform checkRect = checkmark.AddComponent<RectTransform>();
        checkRect.anchorMin = new Vector2(0.1f, 0.1f);
        checkRect.anchorMax = new Vector2(0.9f, 0.9f);
        checkRect.sizeDelta = Vector2.zero;
        Image checkImage = checkmark.AddComponent<Image>();
        checkImage.color = new Color(0.3f, 0.7f, 0.3f);

        toggle.graphic = checkImage;
        toggle.targetGraphic = bgImage;

        // Add collider for VR
        BoxCollider collider = toggleObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(30, 30, 10f);

        return toggleObj;
    }

    private static GameObject CreateDropdown(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject dropdownObj = new GameObject(name);
        dropdownObj.transform.parent = parent;

        RectTransform rect = dropdownObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = dropdownObj.AddComponent<Image>();
        image.color = new Color(0.2f, 0.2f, 0.25f);

        TMP_Dropdown dropdown = dropdownObj.AddComponent<TMP_Dropdown>();
        dropdown.options.Clear();
        dropdown.options.Add(new TMP_Dropdown.OptionData("Right"));
        dropdown.options.Add(new TMP_Dropdown.OptionData("Left"));

        // Label
        GameObject label = new GameObject("Label");
        label.transform.parent = dropdownObj.transform;
        RectTransform labelRect = label.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.sizeDelta = new Vector2(-20, 0);
        TextMeshProUGUI labelTmp = label.AddComponent<TextMeshProUGUI>();
        labelTmp.text = "Right";
        labelTmp.fontSize = 16;
        labelTmp.alignment = TextAlignmentOptions.Left;
        labelTmp.color = Color.white;

        dropdown.captionText = labelTmp;

        // Add collider for VR
        BoxCollider collider = dropdownObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(size.x, size.y, 10f);

        return dropdownObj;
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
