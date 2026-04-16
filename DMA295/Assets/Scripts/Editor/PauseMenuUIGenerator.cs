using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

/// <summary>
/// Editor utility to generate PauseMenu UI hierarchy in the scene.
/// Run via menu: Tools > StandGuard > Generate Pause Menu UI
/// </summary>
public class PauseMenuUIGenerator : EditorWindow
{
    [MenuItem("Tools/StandGuard/Generate Pause Menu UI")]
    public static void GeneratePauseMenuUI()
    {
        // Find or create PauseMenu object
        PauseMenu pauseMenu = Object.FindAnyObjectByType<PauseMenu>();
        if (pauseMenu == null)
        {
            GameObject pauseMenuObj = new GameObject("PauseMenu");
            pauseMenu = pauseMenuObj.AddComponent<PauseMenu>();
            Undo.RegisterCreatedObjectUndo(pauseMenuObj, "Create PauseMenu");
        }

        // Check if UI already exists
        Canvas existingCanvas = pauseMenu.GetComponentInChildren<Canvas>();
        if (existingCanvas != null)
        {
            if (!EditorUtility.DisplayDialog("UI Already Exists",
                "PauseMenu already has a Canvas. Do you want to replace it?",
                "Replace", "Cancel"))
            {
                return;
            }
            Undo.DestroyObjectImmediate(existingCanvas.gameObject);
        }

        // Create the UI hierarchy
        GameObject canvasObj = CreatePauseMenuCanvas(pauseMenu.transform);

        // Wire up references via SerializedObject
        SerializedObject so = new SerializedObject(pauseMenu);

        so.FindProperty("pauseMenuCanvas").objectReferenceValue = canvasObj.GetComponent<Canvas>();
        so.FindProperty("menuPanel").objectReferenceValue = canvasObj.transform.Find("MenuPanel").gameObject;
        so.FindProperty("settingsPanel").objectReferenceValue = canvasObj.transform.Find("SettingsPanel").gameObject;
        so.FindProperty("progressRing").objectReferenceValue = pauseMenu.transform.Find("ProgressRing/RingImage").GetComponent<Image>();

        // Menu buttons
        Transform menuPanel = canvasObj.transform.Find("MenuPanel");
        so.FindProperty("resumeButton").objectReferenceValue = menuPanel.Find("ResumeButton").GetComponent<Button>();
        so.FindProperty("restartButton").objectReferenceValue = menuPanel.Find("RestartButton").GetComponent<Button>();
        so.FindProperty("tutorialsButton").objectReferenceValue = menuPanel.Find("TutorialsButton").GetComponent<Button>();
        so.FindProperty("settingsButton").objectReferenceValue = menuPanel.Find("SettingsButton").GetComponent<Button>();
        so.FindProperty("quitButton").objectReferenceValue = menuPanel.Find("QuitButton").GetComponent<Button>();

        // Settings panel components
        Transform settingsPanel = canvasObj.transform.Find("SettingsPanel");
        so.FindProperty("masterVolumeSlider").objectReferenceValue = settingsPanel.Find("MasterVolumeSlider").GetComponent<Slider>();
        so.FindProperty("narratorVolumeSlider").objectReferenceValue = settingsPanel.Find("NarratorVolumeSlider").GetComponent<Slider>();
        so.FindProperty("subtitlesToggle").objectReferenceValue = settingsPanel.Find("SubtitlesToggle").GetComponent<Toggle>();
        so.FindProperty("racialContentToggle").objectReferenceValue = settingsPanel.Find("RacialContentToggle").GetComponent<Toggle>();

        so.ApplyModifiedProperties();

        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Selection.activeGameObject = canvasObj;

        Debug.Log("[PauseMenuUIGenerator] Pause Menu UI generated and wired up successfully!");
        EditorUtility.DisplayDialog("Success", "Pause Menu UI has been generated.\n\nThe UI is now visible in the Hierarchy.\nYou can customize colors, sizes, and positions in the Inspector.", "OK");
    }

    private static GameObject CreatePauseMenuCanvas(Transform parent)
    {
        // Create canvas
        GameObject canvasObj = new GameObject("PauseMenuCanvas");
        canvasObj.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create PauseMenu Canvas");

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 100f;

        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(500, 400);
        canvasRect.localScale = Vector3.one * 0.002f;
        canvasRect.localPosition = new Vector3(0, 1.5f, 2f);

        // Create Menu Panel
        GameObject menuPanel = CreatePanel(canvasObj.transform, "MenuPanel", new Color(0.1f, 0.1f, 0.15f, 0.95f));

        // Title
        CreateText(menuPanel.transform, "TitleText", "PAUSED", 32, FontStyles.Bold,
            new Vector2(0, 0.85f), new Vector2(1, 0.98f));

        // Buttons
        float buttonY = 0.72f;
        float buttonHeight = 0.11f;
        float buttonSpacing = 0.02f;

        CreateButton(menuPanel.transform, "ResumeButton", "Resume",
            new Vector2(0.15f, buttonY - buttonHeight), new Vector2(0.85f, buttonY),
            new Color(0.2f, 0.6f, 0.2f));
        buttonY -= buttonHeight + buttonSpacing;

        CreateButton(menuPanel.transform, "RestartButton", "Restart Scenario",
            new Vector2(0.15f, buttonY - buttonHeight), new Vector2(0.85f, buttonY),
            new Color(0.5f, 0.5f, 0.2f));
        buttonY -= buttonHeight + buttonSpacing;

        CreateButton(menuPanel.transform, "TutorialsButton", "Tutorials",
            new Vector2(0.15f, buttonY - buttonHeight), new Vector2(0.85f, buttonY),
            new Color(0.3f, 0.4f, 0.6f));
        buttonY -= buttonHeight + buttonSpacing;

        CreateButton(menuPanel.transform, "SettingsButton", "Settings",
            new Vector2(0.15f, buttonY - buttonHeight), new Vector2(0.85f, buttonY),
            new Color(0.4f, 0.4f, 0.4f));
        buttonY -= buttonHeight + buttonSpacing;

        CreateButton(menuPanel.transform, "QuitButton", "Return to Menu",
            new Vector2(0.15f, buttonY - buttonHeight), new Vector2(0.85f, buttonY),
            new Color(0.6f, 0.2f, 0.2f));

        // Create Settings Panel (initially inactive)
        GameObject settingsPanel = CreatePanel(canvasObj.transform, "SettingsPanel", new Color(0.1f, 0.1f, 0.15f, 0.95f));
        settingsPanel.SetActive(false);

        CreateText(settingsPanel.transform, "SettingsTitleText", "SETTINGS", 28, FontStyles.Bold,
            new Vector2(0, 0.85f), new Vector2(1, 0.98f));

        // Master Volume
        CreateText(settingsPanel.transform, "MasterVolumeLabel", "Master Volume", 18, FontStyles.Normal,
            new Vector2(0.08f, 0.68f), new Vector2(0.45f, 0.76f));
        CreateSlider(settingsPanel.transform, "MasterVolumeSlider",
            new Vector2(0.5f, 0.68f), new Vector2(0.92f, 0.76f));

        // Narrator Volume
        CreateText(settingsPanel.transform, "NarratorVolumeLabel", "Narrator Volume", 18, FontStyles.Normal,
            new Vector2(0.08f, 0.54f), new Vector2(0.45f, 0.62f));
        CreateSlider(settingsPanel.transform, "NarratorVolumeSlider",
            new Vector2(0.5f, 0.54f), new Vector2(0.92f, 0.62f));

        // Subtitles Toggle
        CreateText(settingsPanel.transform, "SubtitlesLabel", "Subtitles", 18, FontStyles.Normal,
            new Vector2(0.08f, 0.40f), new Vector2(0.45f, 0.48f));
        CreateToggle(settingsPanel.transform, "SubtitlesToggle",
            new Vector2(0.5f, 0.40f), new Vector2(0.62f, 0.48f));

        // Racial Content Toggle
        CreateText(settingsPanel.transform, "RacialContentLabel", "Racial Content", 18, FontStyles.Normal,
            new Vector2(0.08f, 0.26f), new Vector2(0.45f, 0.34f));
        CreateToggle(settingsPanel.transform, "RacialContentToggle",
            new Vector2(0.5f, 0.26f), new Vector2(0.62f, 0.34f));

        // Back Button
        CreateButton(settingsPanel.transform, "BackButton", "Back",
            new Vector2(0.3f, 0.06f), new Vector2(0.7f, 0.18f),
            new Color(0.4f, 0.4f, 0.4f));

        // Create Progress Ring (separate from canvas)
        CreateProgressRing(parent);

        // Initially hide the canvas
        canvasObj.SetActive(false);

        return canvasObj;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color bgColor)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);

        Image image = panel.AddComponent<Image>();
        image.color = bgColor;

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return panel;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, int fontSize,
        FontStyles style, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return tmp;
    }

    private static Button CreateButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Color bgColor)
    {
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.SetParent(parent, false);

        Image image = buttonObj.AddComponent<Image>();
        image.color = bgColor;

        Button button = buttonObj.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = bgColor * 1.2f;
        colors.pressedColor = bgColor * 0.8f;
        colors.selectedColor = bgColor * 1.1f;
        button.colors = colors;

        RectTransform rect = buttonObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Add BoxCollider for VR interaction
        BoxCollider collider = buttonObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(rect.rect.width > 0 ? rect.rect.width : 100, rect.rect.height > 0 ? rect.rect.height : 30, 10f);

        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 20;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return button;
    }

    private static Slider CreateSlider(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.SetParent(parent, false);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        RectTransform rect = sliderObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.2f, 0.2f, 0.2f);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0, 0.35f);
        bgRect.anchorMax = new Vector2(1, 0.65f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Fill Area
        GameObject fillAreaObj = new GameObject("Fill Area");
        fillAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillAreaObj.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0, 0.35f);
        fillAreaRect.anchorMax = new Vector2(1, 0.65f);
        fillAreaRect.offsetMin = new Vector2(5, 0);
        fillAreaRect.offsetMax = new Vector2(-5, 0);

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillAreaObj.transform, false);
        Image fillImage = fillObj.AddComponent<Image>();
        fillImage.color = new Color(0.3f, 0.6f, 0.9f);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        slider.fillRect = fillRect;

        // Handle Area
        GameObject handleAreaObj = new GameObject("Handle Slide Area");
        handleAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform handleAreaRect = handleAreaObj.AddComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(10, 0);
        handleAreaRect.offsetMax = new Vector2(-10, 0);

        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(handleAreaObj.transform, false);
        Image handleImage = handleObj.AddComponent<Image>();
        handleImage.color = Color.white;
        RectTransform handleRect = handleObj.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(20, 0);
        handleRect.anchorMin = new Vector2(0, 0);
        handleRect.anchorMax = new Vector2(0, 1);

        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;

        return slider;
    }

    private static Toggle CreateToggle(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject toggleObj = new GameObject(name);
        toggleObj.transform.SetParent(parent, false);

        Toggle toggle = toggleObj.AddComponent<Toggle>();

        RectTransform rect = toggleObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(toggleObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.25f, 0.25f, 0.25f);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Checkmark
        GameObject checkObj = new GameObject("Checkmark");
        checkObj.transform.SetParent(bgObj.transform, false);
        Image checkImage = checkObj.AddComponent<Image>();
        checkImage.color = new Color(0.3f, 0.8f, 0.3f);
        RectTransform checkRect = checkObj.GetComponent<RectTransform>();
        checkRect.anchorMin = new Vector2(0.15f, 0.15f);
        checkRect.anchorMax = new Vector2(0.85f, 0.85f);
        checkRect.offsetMin = Vector2.zero;
        checkRect.offsetMax = Vector2.zero;

        toggle.targetGraphic = bgImage;
        toggle.graphic = checkImage;
        toggle.isOn = true;

        // Add collider for VR interaction
        BoxCollider collider = toggleObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(30, 30, 10f);

        return toggle;
    }

    private static void CreateProgressRing(Transform parent)
    {
        GameObject ringCanvasObj = new GameObject("ProgressRing");
        ringCanvasObj.transform.SetParent(parent, false);

        Canvas ringCanvas = ringCanvasObj.AddComponent<Canvas>();
        ringCanvas.renderMode = RenderMode.WorldSpace;

        RectTransform ringCanvasRect = ringCanvasObj.GetComponent<RectTransform>();
        ringCanvasRect.sizeDelta = new Vector2(100, 100);
        ringCanvasRect.localScale = Vector3.one * 0.001f;
        ringCanvasRect.localPosition = Vector3.zero;

        GameObject imageObj = new GameObject("RingImage");
        imageObj.transform.SetParent(ringCanvasObj.transform, false);

        Image ringImage = imageObj.AddComponent<Image>();
        ringImage.color = new Color(0.3f, 0.8f, 0.3f, 0.8f);
        ringImage.type = Image.Type.Filled;
        ringImage.fillMethod = Image.FillMethod.Radial360;
        ringImage.fillOrigin = (int)Image.Origin360.Top;
        ringImage.fillClockwise = true;
        ringImage.fillAmount = 0f;

        RectTransform imgRect = imageObj.GetComponent<RectTransform>();
        imgRect.anchorMin = Vector2.zero;
        imgRect.anchorMax = Vector2.one;
        imgRect.offsetMin = Vector2.zero;
        imgRect.offsetMax = Vector2.zero;

        ringCanvasObj.SetActive(false);
    }
}
