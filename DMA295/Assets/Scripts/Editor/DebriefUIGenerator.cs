using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

/// <summary>
/// Editor utility to generate DebriefManager UI hierarchy in the scene.
/// Run via menu: Tools > StandGuard > Generate Debrief UI
/// </summary>
public class DebriefUIGenerator : EditorWindow
{
    [MenuItem("Tools/StandGuard/Generate Debrief UI")]
    public static void GenerateDebriefUI()
    {
        // Find or create DebriefManager object
        DebriefManager debriefManager = Object.FindAnyObjectByType<DebriefManager>();
        if (debriefManager == null)
        {
            GameObject debriefObj = new GameObject("DebriefManager");
            debriefManager = debriefObj.AddComponent<DebriefManager>();
            Undo.RegisterCreatedObjectUndo(debriefObj, "Create DebriefManager");
        }

        // Check if UI already exists
        Canvas existingCanvas = debriefManager.GetComponentInChildren<Canvas>();
        if (existingCanvas != null)
        {
            if (!EditorUtility.DisplayDialog("UI Already Exists",
                "DebriefManager already has a Canvas. Do you want to replace it?",
                "Replace", "Cancel"))
            {
                return;
            }
            Undo.DestroyObjectImmediate(existingCanvas.gameObject);
        }

        // Create the UI hierarchy
        GameObject canvasObj = CreateDebriefCanvas(debriefManager.transform);

        // Wire up references via SerializedObject
        SerializedObject so = new SerializedObject(debriefManager);

        // Panels
        so.FindProperty("overviewPanel").objectReferenceValue = canvasObj.transform.Find("OverviewPanel").gameObject;
        so.FindProperty("categoryPanel").objectReferenceValue = canvasObj.transform.Find("CategoryPanel").gameObject;
        so.FindProperty("timelinePanel").objectReferenceValue = canvasObj.transform.Find("TimelinePanel").gameObject;
        so.FindProperty("comparisonPanel").objectReferenceValue = canvasObj.transform.Find("ComparisonPanel").gameObject;

        // Overview text elements
        Transform overviewPanel = canvasObj.transform.Find("OverviewPanel");
        so.FindProperty("totalScoreText").objectReferenceValue = overviewPanel.Find("TotalScoreText").GetComponent<TextMeshProUGUI>();
        so.FindProperty("tierText").objectReferenceValue = overviewPanel.Find("TierText").GetComponent<TextMeshProUGUI>();
        so.FindProperty("primaryStrategyText").objectReferenceValue = overviewPanel.Find("PrimaryStrategyText").GetComponent<TextMeshProUGUI>();
        so.FindProperty("supplementaryStrategiesText").objectReferenceValue = overviewPanel.Find("SupplementaryStrategiesText").GetComponent<TextMeshProUGUI>();

        // Category container
        Transform categoryPanel = canvasObj.transform.Find("CategoryPanel");
        so.FindProperty("categoryContainer").objectReferenceValue = categoryPanel.Find("CategoryContainer");

        // Timeline container
        Transform timelinePanel = canvasObj.transform.Find("TimelinePanel");
        so.FindProperty("timelineContainer").objectReferenceValue = timelinePanel.Find("TimelineContainer");

        // Navigation buttons
        Transform navBar = canvasObj.transform.Find("NavigationBar");
        so.FindProperty("overviewButton").objectReferenceValue = navBar.Find("OverviewButton").GetComponent<Button>();
        so.FindProperty("categoryButton").objectReferenceValue = navBar.Find("CategoriesButton").GetComponent<Button>();
        so.FindProperty("timelineButton").objectReferenceValue = navBar.Find("TimelineButton").GetComponent<Button>();
        so.FindProperty("comparisonButton").objectReferenceValue = navBar.Find("ComparisonButton").GetComponent<Button>();

        // Bottom buttons
        Transform bottomBar = canvasObj.transform.Find("BottomBar");
        so.FindProperty("returnToMenuButton").objectReferenceValue = bottomBar.Find("ReturnToMenuButton").GetComponent<Button>();
        so.FindProperty("replayButton").objectReferenceValue = bottomBar.Find("ReplayButton").GetComponent<Button>();

        so.ApplyModifiedProperties();

        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Selection.activeGameObject = canvasObj;

        Debug.Log("[DebriefUIGenerator] Debrief UI generated and wired up successfully!");
        EditorUtility.DisplayDialog("Success", "Debrief UI has been generated.\n\nThe UI is now visible in the Hierarchy.\nYou can customize colors, sizes, and positions in the Inspector.", "OK");
    }

    private static GameObject CreateDebriefCanvas(Transform parent)
    {
        // Create canvas
        GameObject canvasObj = new GameObject("DebriefCanvas");
        canvasObj.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Debrief Canvas");

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 100f;

        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(900, 650);
        canvasRect.localScale = Vector3.one * 0.002f;
        canvasRect.localPosition = new Vector3(0, 1.5f, 2f);

        // Main Background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0.05f, 0.08f, 0.12f, 0.98f);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Title
        CreateText(canvasObj.transform, "TitleText", "SCENARIO DEBRIEF", 38, FontStyles.Bold,
            new Vector2(0.1f, 0.9f), new Vector2(0.9f, 0.98f), Color.white);

        // Navigation Bar
        GameObject navBar = new GameObject("NavigationBar");
        navBar.transform.SetParent(canvasObj.transform, false);
        RectTransform navRect = navBar.AddComponent<RectTransform>();
        navRect.anchorMin = new Vector2(0.02f, 0.8f);
        navRect.anchorMax = new Vector2(0.98f, 0.88f);
        navRect.offsetMin = Vector2.zero;
        navRect.offsetMax = Vector2.zero;

        // Nav buttons
        CreateNavButton(navBar.transform, "OverviewButton", "Overview", 0, new Color(0.25f, 0.45f, 0.65f));
        CreateNavButton(navBar.transform, "CategoriesButton", "Categories", 1, new Color(0.35f, 0.45f, 0.55f));
        CreateNavButton(navBar.transform, "TimelineButton", "Timeline", 2, new Color(0.35f, 0.45f, 0.55f));
        CreateNavButton(navBar.transform, "ComparisonButton", "Comparison", 3, new Color(0.35f, 0.45f, 0.55f));

        // Content Area Background
        GameObject contentBg = new GameObject("ContentBackground");
        contentBg.transform.SetParent(canvasObj.transform, false);
        Image contentBgImage = contentBg.AddComponent<Image>();
        contentBgImage.color = new Color(0.08f, 0.1f, 0.14f, 0.95f);
        RectTransform contentBgRect = contentBg.GetComponent<RectTransform>();
        contentBgRect.anchorMin = new Vector2(0.02f, 0.12f);
        contentBgRect.anchorMax = new Vector2(0.98f, 0.78f);
        contentBgRect.offsetMin = Vector2.zero;
        contentBgRect.offsetMax = Vector2.zero;

        // Create Panels
        CreateOverviewPanel(canvasObj.transform);
        CreateCategoryPanel(canvasObj.transform);
        CreateTimelinePanel(canvasObj.transform);
        CreateComparisonPanel(canvasObj.transform);

        // Bottom Bar
        GameObject bottomBar = new GameObject("BottomBar");
        bottomBar.transform.SetParent(canvasObj.transform, false);
        RectTransform bottomRect = bottomBar.AddComponent<RectTransform>();
        bottomRect.anchorMin = new Vector2(0.02f, 0.02f);
        bottomRect.anchorMax = new Vector2(0.98f, 0.1f);
        bottomRect.offsetMin = Vector2.zero;
        bottomRect.offsetMax = Vector2.zero;

        CreateButton(bottomBar.transform, "ReturnToMenuButton", "Return to Menu",
            new Vector2(0.02f, 0.1f), new Vector2(0.35f, 0.9f),
            new Color(0.55f, 0.3f, 0.3f));

        CreateButton(bottomBar.transform, "ReplayButton", "Replay Scenario",
            new Vector2(0.65f, 0.1f), new Vector2(0.98f, 0.9f),
            new Color(0.3f, 0.55f, 0.3f));

        return canvasObj;
    }

    private static void CreateOverviewPanel(Transform parent)
    {
        GameObject panel = CreatePanel(parent, "OverviewPanel", new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.76f));

        // Large score display
        CreateText(panel.transform, "TotalScoreText", "85", 80, FontStyles.Bold,
            new Vector2(0.35f, 0.5f), new Vector2(0.65f, 0.9f), new Color(0.4f, 0.85f, 0.4f));

        CreateText(panel.transform, "ScoreLabel", "TOTAL SCORE", 20, FontStyles.Normal,
            new Vector2(0.35f, 0.42f), new Vector2(0.65f, 0.5f), new Color(0.7f, 0.7f, 0.7f));

        // Tier display
        GameObject tierContainer = new GameObject("TierContainer");
        tierContainer.transform.SetParent(panel.transform, false);
        Image tierBg = tierContainer.AddComponent<Image>();
        tierBg.color = new Color(0.15f, 0.18f, 0.22f, 0.9f);
        RectTransform tierRect = tierContainer.GetComponent<RectTransform>();
        tierRect.anchorMin = new Vector2(0.05f, 0.1f);
        tierRect.anchorMax = new Vector2(0.45f, 0.38f);
        tierRect.offsetMin = Vector2.zero;
        tierRect.offsetMax = Vector2.zero;

        CreateText(tierContainer.transform, "TierLabel", "Performance Tier", 16, FontStyles.Normal,
            new Vector2(0.05f, 0.7f), new Vector2(0.95f, 0.9f), new Color(0.6f, 0.6f, 0.6f));

        CreateText(panel.transform, "TierText", "COMPETENT", 28, FontStyles.Bold,
            new Vector2(0.05f, 0.15f), new Vector2(0.45f, 0.3f), new Color(0.9f, 0.8f, 0.3f));

        // Strategy display
        GameObject strategyContainer = new GameObject("StrategyContainer");
        strategyContainer.transform.SetParent(panel.transform, false);
        Image strategyBg = strategyContainer.AddComponent<Image>();
        strategyBg.color = new Color(0.15f, 0.18f, 0.22f, 0.9f);
        RectTransform strategyRect = strategyContainer.GetComponent<RectTransform>();
        strategyRect.anchorMin = new Vector2(0.55f, 0.1f);
        strategyRect.anchorMax = new Vector2(0.95f, 0.38f);
        strategyRect.offsetMin = Vector2.zero;
        strategyRect.offsetMax = Vector2.zero;

        CreateText(strategyContainer.transform, "StrategyLabel", "Primary Strategy", 16, FontStyles.Normal,
            new Vector2(0.05f, 0.7f), new Vector2(0.95f, 0.9f), new Color(0.6f, 0.6f, 0.6f));

        CreateText(panel.transform, "PrimaryStrategyText", "De-Escalation", 22, FontStyles.Bold,
            new Vector2(0.55f, 0.2f), new Vector2(0.95f, 0.32f), Color.white);

        CreateText(panel.transform, "SupplementaryStrategiesText", "with Delegate, Disengage", 16, FontStyles.Italic,
            new Vector2(0.55f, 0.12f), new Vector2(0.95f, 0.2f), new Color(0.6f, 0.7f, 0.6f));
    }

    private static void CreateCategoryPanel(Transform parent)
    {
        GameObject panel = CreatePanel(parent, "CategoryPanel", new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.76f));
        panel.SetActive(false);

        CreateText(panel.transform, "CategoryTitle", "Score Categories", 24, FontStyles.Bold,
            new Vector2(0.02f, 0.88f), new Vector2(0.5f, 0.98f), Color.white);

        // Container for category items (will be populated at runtime)
        GameObject container = new GameObject("CategoryContainer");
        container.transform.SetParent(panel.transform, false);
        RectTransform containerRect = container.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.02f, 0.02f);
        containerRect.anchorMax = new Vector2(0.98f, 0.85f);
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        // Add a vertical layout group for category items
        VerticalLayoutGroup layout = container.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8;
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // Add sample category rows for preview
        CreateSampleCategoryRow(container.transform, "Situational Awareness", "78", "B+");
        CreateSampleCategoryRow(container.transform, "Verbal De-Escalation", "92", "A");
        CreateSampleCategoryRow(container.transform, "Boundary Setting", "65", "C+");
        CreateSampleCategoryRow(container.transform, "Physical Response", "N/A", "-");
        CreateSampleCategoryRow(container.transform, "Post-Incident", "88", "B+");
    }

    private static void CreateSampleCategoryRow(Transform parent, string category, string score, string grade)
    {
        GameObject row = new GameObject(category.Replace(" ", "") + "Row");
        row.transform.SetParent(parent, false);

        Image rowBg = row.AddComponent<Image>();
        rowBg.color = new Color(0.12f, 0.14f, 0.18f, 0.8f);

        LayoutElement layoutElement = row.AddComponent<LayoutElement>();
        layoutElement.minHeight = 45;
        layoutElement.preferredHeight = 45;

        HorizontalLayoutGroup rowLayout = row.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 10;
        rowLayout.padding = new RectOffset(15, 15, 8, 8);
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = false;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = true;

        // Category name
        GameObject nameObj = new GameObject("CategoryName");
        nameObj.transform.SetParent(row.transform, false);
        TextMeshProUGUI nameTmp = nameObj.AddComponent<TextMeshProUGUI>();
        nameTmp.text = category;
        nameTmp.fontSize = 18;
        nameTmp.color = Color.white;
        LayoutElement nameLayout = nameObj.AddComponent<LayoutElement>();
        nameLayout.preferredWidth = 250;

        // Score
        GameObject scoreObj = new GameObject("Score");
        scoreObj.transform.SetParent(row.transform, false);
        TextMeshProUGUI scoreTmp = scoreObj.AddComponent<TextMeshProUGUI>();
        scoreTmp.text = score;
        scoreTmp.fontSize = 18;
        scoreTmp.alignment = TextAlignmentOptions.Center;
        scoreTmp.color = new Color(0.7f, 0.85f, 0.7f);
        LayoutElement scoreLayout = scoreObj.AddComponent<LayoutElement>();
        scoreLayout.preferredWidth = 80;

        // Grade
        GameObject gradeObj = new GameObject("Grade");
        gradeObj.transform.SetParent(row.transform, false);
        TextMeshProUGUI gradeTmp = gradeObj.AddComponent<TextMeshProUGUI>();
        gradeTmp.text = grade;
        gradeTmp.fontSize = 22;
        gradeTmp.fontStyle = FontStyles.Bold;
        gradeTmp.alignment = TextAlignmentOptions.Center;
        gradeTmp.color = GetGradeColor(grade);
        LayoutElement gradeLayout = gradeObj.AddComponent<LayoutElement>();
        gradeLayout.preferredWidth = 60;
    }

    private static Color GetGradeColor(string grade)
    {
        if (grade.StartsWith("A")) return new Color(0.3f, 0.85f, 0.3f);
        if (grade.StartsWith("B")) return new Color(0.7f, 0.85f, 0.3f);
        if (grade.StartsWith("C")) return new Color(0.85f, 0.7f, 0.3f);
        if (grade.StartsWith("D")) return new Color(0.85f, 0.5f, 0.3f);
        if (grade.StartsWith("F")) return new Color(0.85f, 0.3f, 0.3f);
        return new Color(0.5f, 0.5f, 0.5f);
    }

    private static void CreateTimelinePanel(Transform parent)
    {
        GameObject panel = CreatePanel(parent, "TimelinePanel", new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.76f));
        panel.SetActive(false);

        CreateText(panel.transform, "TimelineTitle", "Event Timeline", 24, FontStyles.Bold,
            new Vector2(0.02f, 0.88f), new Vector2(0.5f, 0.98f), Color.white);

        // Timeline container
        GameObject container = new GameObject("TimelineContainer");
        container.transform.SetParent(panel.transform, false);
        RectTransform containerRect = container.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.02f, 0.02f);
        containerRect.anchorMax = new Vector2(0.98f, 0.85f);
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        // Timeline background bar
        GameObject timelineBar = new GameObject("TimelineBar");
        timelineBar.transform.SetParent(container.transform, false);
        Image barImage = timelineBar.AddComponent<Image>();
        barImage.color = new Color(0.2f, 0.25f, 0.3f);
        RectTransform barRect = timelineBar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.05f, 0.45f);
        barRect.anchorMax = new Vector2(0.95f, 0.55f);
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;

        // Time labels
        CreateText(container.transform, "StartTime", "0:00", 14, FontStyles.Normal,
            new Vector2(0.02f, 0.3f), new Vector2(0.1f, 0.4f), new Color(0.6f, 0.6f, 0.6f));

        CreateText(container.transform, "EndTime", "5:00", 14, FontStyles.Normal,
            new Vector2(0.9f, 0.3f), new Vector2(0.98f, 0.4f), new Color(0.6f, 0.6f, 0.6f));

        CreateText(container.transform, "InstructionText", "Timeline events will appear here after scenario completion", 16, FontStyles.Italic,
            new Vector2(0.1f, 0.6f), new Vector2(0.9f, 0.75f), new Color(0.5f, 0.5f, 0.5f));
    }

    private static void CreateComparisonPanel(Transform parent)
    {
        GameObject panel = CreatePanel(parent, "ComparisonPanel", new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.76f));
        panel.SetActive(false);

        CreateText(panel.transform, "ComparisonTitle", "Response Comparison", 24, FontStyles.Bold,
            new Vector2(0.02f, 0.88f), new Vector2(0.5f, 0.98f), Color.white);

        // Left panel - What You Did
        GameObject leftPanel = new GameObject("YourResponsePanel");
        leftPanel.transform.SetParent(panel.transform, false);
        Image leftBg = leftPanel.AddComponent<Image>();
        leftBg.color = new Color(0.12f, 0.14f, 0.18f, 0.9f);
        RectTransform leftRect = leftPanel.GetComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0.02f, 0.02f);
        leftRect.anchorMax = new Vector2(0.48f, 0.85f);
        leftRect.offsetMin = Vector2.zero;
        leftRect.offsetMax = Vector2.zero;

        CreateText(leftPanel.transform, "YourResponseTitle", "What You Did", 20, FontStyles.Bold,
            new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f), new Color(0.7f, 0.8f, 0.9f));

        CreateText(leftPanel.transform, "YourResponseContent", "Your actions during the scenario will be listed here.", 14, FontStyles.Normal,
            new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.85f), new Color(0.8f, 0.8f, 0.8f));

        // Right panel - Recommended
        GameObject rightPanel = new GameObject("RecommendedPanel");
        rightPanel.transform.SetParent(panel.transform, false);
        Image rightBg = rightPanel.AddComponent<Image>();
        rightBg.color = new Color(0.12f, 0.16f, 0.14f, 0.9f);
        RectTransform rightRect = rightPanel.GetComponent<RectTransform>();
        rightRect.anchorMin = new Vector2(0.52f, 0.02f);
        rightRect.anchorMax = new Vector2(0.98f, 0.85f);
        rightRect.offsetMin = Vector2.zero;
        rightRect.offsetMax = Vector2.zero;

        CreateText(rightPanel.transform, "RecommendedTitle", "Recommended Response", 20, FontStyles.Bold,
            new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f), new Color(0.7f, 0.9f, 0.7f));

        CreateText(rightPanel.transform, "RecommendedContent", "Optimal responses for each scenario phase will be shown here.", 14, FontStyles.Normal,
            new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.85f), new Color(0.8f, 0.8f, 0.8f));
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return panel;
    }

    private static void CreateNavButton(Transform parent, string name, string label, int index, Color bgColor)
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
        float width = 0.23f;
        float spacing = 0.02f;
        float startX = index * (width + spacing);
        rect.anchorMin = new Vector2(startX, 0);
        rect.anchorMax = new Vector2(startX + width, 1);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Add collider
        BoxCollider collider = buttonObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(100, 40, 10f);

        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, int fontSize,
        FontStyles style, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;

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

        // Add collider
        BoxCollider collider = buttonObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(150, 40, 10f);

        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return button;
    }
}
