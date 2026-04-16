using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Side-by-side comparison panels for the debrief scene.
/// Shows what the player did vs recommended responses with letter grades.
///
/// Per issue #65:
/// "Implement side-by-side comparison panels for the debrief that show:
/// what the player did vs. recommended responses, scored categories with
/// letter grades (A-F), and specific moments where different choices would
/// have changed the outcome."
/// </summary>
public class DebriefComparisonPanels : MonoBehaviour
{
    public static DebriefComparisonPanels Instance { get; private set; }

    [Header("Panel Settings")]
    [SerializeField] private float panelWidth = 400f;
    [SerializeField] private float panelHeight = 600f;
    [SerializeField] private float panelSpacing = 50f;

    [Header("Colors")]
    [SerializeField] private Color gradeAColor = new Color(0.2f, 0.8f, 0.2f);   // Green
    [SerializeField] private Color gradeBColor = new Color(0.5f, 0.8f, 0.2f);   // Yellow-Green
    [SerializeField] private Color gradeCColor = new Color(0.9f, 0.8f, 0.2f);   // Yellow
    [SerializeField] private Color gradeDColor = new Color(0.9f, 0.5f, 0.2f);   // Orange
    [SerializeField] private Color gradeFColor = new Color(0.9f, 0.2f, 0.2f);   // Red

    [Header("UI References")]
    [SerializeField] private RectTransform leftPanel;   // "What You Did"
    [SerializeField] private RectTransform rightPanel;  // "Recommended Response"
    [SerializeField] private GameObject categoryRowPrefab;
    [SerializeField] private GameObject decisionPointPrefab;

    // Generated UI elements
    private List<GameObject> categoryRows = new List<GameObject>();
    private List<GameObject> decisionPointElements = new List<GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        CreatePanels();
        PopulateComparison();
    }

    #region Panel Creation

    private void CreatePanels()
    {
        if (leftPanel != null) return;

        // Create left panel - "What You Did"
        leftPanel = CreatePanel("LeftPanel", -panelSpacing / 2 - panelWidth / 2, "What You Did");

        // Create right panel - "Recommended Response"
        rightPanel = CreatePanel("RightPanel", panelSpacing / 2 + panelWidth / 2, "Recommended Response");
    }

    private RectTransform CreatePanel(string name, float xOffset, string title)
    {
        GameObject panelObj = new GameObject(name);
        panelObj.transform.SetParent(transform, false);

        var rect = panelObj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(panelWidth, panelHeight);
        rect.anchoredPosition = new Vector2(xOffset, 0);

        // Background
        var bg = panelObj.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.1f, 0.15f, 0.9f);

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(panelObj.transform, false);

        var titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = title;
        titleText.fontSize = 32;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;

        var titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(panelWidth - 20, 50);
        titleRect.anchoredPosition = new Vector2(0, panelHeight / 2 - 40);

        // Content container
        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(panelObj.transform, false);

        var contentRect = contentObj.AddComponent<RectTransform>();
        contentRect.sizeDelta = new Vector2(panelWidth - 20, panelHeight - 100);
        contentRect.anchoredPosition = new Vector2(0, -30);

        // Vertical layout
        var layout = contentObj.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        return rect;
    }

    #endregion

    #region Comparison Population

    /// <summary>
    /// Populates comparison panels with scoring data.
    /// </summary>
    public void PopulateComparison()
    {
        ClearComparison();

        if (ScoringSystem.Instance == null)
        {
            Debug.LogWarning("[DebriefComparison] No ScoringSystem available.");
            return;
        }

        var categories = ScoringSystem.Instance.GetAllCategories();

        foreach (var category in categories)
        {
            if (category.RawScore >= 0) // Skip N/A categories
            {
                CreateCategoryRow(category);
            }
        }

        // Add decision points
        CreateDecisionPoints();
    }

    private void CreateCategoryRow(ScoreCategory category)
    {
        // Left panel row - player's performance
        var leftRow = CreateCategoryRowElement(leftPanel, category.Name, category.RawScore, true);
        categoryRows.Add(leftRow);

        // Right panel row - recommended (always show as 100)
        var rightRow = CreateCategoryRowElement(rightPanel, category.Name, 100, false);
        categoryRows.Add(rightRow);
    }

    private GameObject CreateCategoryRowElement(RectTransform parent, string name, int score, bool showGrade)
    {
        // Find content container
        Transform content = parent.Find("Content");
        if (content == null) content = parent;

        GameObject rowObj;
        if (categoryRowPrefab != null)
        {
            rowObj = Instantiate(categoryRowPrefab, content);
        }
        else
        {
            rowObj = new GameObject(name + "Row");
            rowObj.transform.SetParent(content, false);

            var rect = rowObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(panelWidth - 40, 60);

            // Background
            var bg = rowObj.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.15f, 0.2f);

            // Layout
            var layout = rowObj.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(10, 10, 5, 5);
            layout.childAlignment = TextAnchor.MiddleLeft;

            // Category name
            GameObject nameObj = new GameObject("Name");
            nameObj.transform.SetParent(rowObj.transform, false);

            var nameText = nameObj.AddComponent<TextMeshProUGUI>();
            nameText.text = name;
            nameText.fontSize = 20;
            nameText.color = Color.white;

            var nameRect = nameObj.GetComponent<RectTransform>();
            nameRect.sizeDelta = new Vector2(200, 50);

            var nameLayout = nameObj.AddComponent<LayoutElement>();
            nameLayout.flexibleWidth = 1;

            // Score/Grade
            GameObject gradeObj = new GameObject("Grade");
            gradeObj.transform.SetParent(rowObj.transform, false);

            var gradeText = gradeObj.AddComponent<TextMeshProUGUI>();

            if (showGrade)
            {
                string grade = ScoreToGrade(score);
                gradeText.text = grade;
                gradeText.color = GradeToColor(grade);
            }
            else
            {
                gradeText.text = "A";
                gradeText.color = gradeAColor;
            }

            gradeText.fontSize = 28;
            gradeText.fontStyle = FontStyles.Bold;
            gradeText.alignment = TextAlignmentOptions.Right;

            var gradeRect = gradeObj.GetComponent<RectTransform>();
            gradeRect.sizeDelta = new Vector2(50, 50);

            var gradeLayout = gradeObj.AddComponent<LayoutElement>();
            gradeLayout.minWidth = 50;
        }

        return rowObj;
    }

    private void CreateDecisionPoints()
    {
        if (EventLogger.Instance == null) return;

        var events = EventLogger.Instance.EventLog;

        // Find critical decision points
        var criticalEvents = events.FindAll(e =>
            e.EventType == PlayerEventType.ScenarioStateChange ||
            e.EventType == PlayerEventType.NPCStateChange);

        // Show first few important decision points
        int shown = 0;
        int maxToShow = 3;

        foreach (var e in criticalEvents)
        {
            if (shown >= maxToShow) break;

            // Check if this was a key moment
            if (e.Metadata.TryGetValue("NewState", out string state))
            {
                if (state == "Phase2_Approach" || state == "Phase2_Resolution" || state == "Aggressive")
                {
                    CreateDecisionPointElement(e);
                    shown++;
                }
            }
        }
    }

    private void CreateDecisionPointElement(PlayerEvent e)
    {
        Transform content = leftPanel.Find("Content");
        if (content == null) return;

        GameObject dpObj = new GameObject("DecisionPoint");
        dpObj.transform.SetParent(content, false);

        var rect = dpObj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(panelWidth - 40, 80);

        var bg = dpObj.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.15f, 0.2f);

        // Time label
        GameObject timeObj = new GameObject("Time");
        timeObj.transform.SetParent(dpObj.transform, false);

        var timeText = timeObj.AddComponent<TextMeshProUGUI>();
        int minutes = Mathf.FloorToInt(e.Timestamp / 60f);
        int seconds = Mathf.FloorToInt(e.Timestamp % 60f);
        timeText.text = $"At {minutes}:{seconds:00}";
        timeText.fontSize = 16;
        timeText.color = Color.gray;

        var timeRect = timeObj.GetComponent<RectTransform>();
        timeRect.sizeDelta = new Vector2(panelWidth - 60, 20);
        timeRect.anchoredPosition = new Vector2(0, 25);

        // Description
        GameObject descObj = new GameObject("Description");
        descObj.transform.SetParent(dpObj.transform, false);

        var descText = descObj.AddComponent<TextMeshProUGUI>();
        descText.text = GenerateAlternativeText(e);
        descText.fontSize = 18;
        descText.color = Color.white;
        descText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var descRect = descObj.GetComponent<RectTransform>();
        descRect.sizeDelta = new Vector2(panelWidth - 60, 50);
        descRect.anchoredPosition = new Vector2(0, -10);

        decisionPointElements.Add(dpObj);
    }

    private string GenerateAlternativeText(PlayerEvent e)
    {
        if (e.Metadata.TryGetValue("NewState", out string state))
        {
            return state switch
            {
                "Phase2_Approach" => "If you had established stronger verbal boundaries earlier, the approach might have been deterred.",
                "Phase2_Resolution" => "An earlier phone call to 911 could have provided backup sooner.",
                "Aggressive" => "Maintaining Cooper Orange state with clear fence positioning may have prevented escalation.",
                _ => $"Alternative response available at this moment."
            };
        }

        return "Consider how different actions might have changed this moment.";
    }

    private void ClearComparison()
    {
        foreach (var row in categoryRows)
        {
            if (row != null) Destroy(row);
        }
        categoryRows.Clear();

        foreach (var dp in decisionPointElements)
        {
            if (dp != null) Destroy(dp);
        }
        decisionPointElements.Clear();
    }

    #endregion

    #region Grade Helpers

    private string ScoreToGrade(int score)
    {
        if (score >= 90) return "A";
        if (score >= 80) return "B";
        if (score >= 70) return "C";
        if (score >= 60) return "D";
        return "F";
    }

    private Color GradeToColor(string grade)
    {
        return grade switch
        {
            "A" => gradeAColor,
            "B" => gradeBColor,
            "C" => gradeCColor,
            "D" => gradeDColor,
            _ => gradeFColor
        };
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Refreshes the comparison display.
    /// </summary>
    public void Refresh()
    {
        PopulateComparison();
    }

    /// <summary>
    /// Highlights a specific category.
    /// </summary>
    public void HighlightCategory(string categoryName)
    {
        foreach (var row in categoryRows)
        {
            var nameText = row.GetComponentInChildren<TextMeshProUGUI>();
            if (nameText != null && nameText.text == categoryName)
            {
                var bg = row.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = new Color(0.3f, 0.3f, 0.4f);
                }
            }
        }
    }

    #endregion
}
