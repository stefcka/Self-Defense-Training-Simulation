using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Manages the debrief scene after scenario completion.
///
/// Per TDD Section 6.4:
/// "The RetroactivePathClassifier analyzes the complete event stream to determine
/// which of the 5D strategies the player primarily employed during each phase."
/// </summary>
public class DebriefManager : MonoBehaviour
{
    public static DebriefManager Instance { get; private set; }

    [Header("UI Panels")]
    [SerializeField] private GameObject overviewPanel;
    [SerializeField] private GameObject categoryPanel;
    [SerializeField] private GameObject timelinePanel;
    [SerializeField] private GameObject comparisonPanel;

    [Header("Overview UI")]
    [SerializeField] private TextMeshProUGUI totalScoreText;
    [SerializeField] private TextMeshProUGUI tierText;
    [SerializeField] private TextMeshProUGUI primaryStrategyText;
    [SerializeField] private TextMeshProUGUI supplementaryStrategiesText;

    [Header("Category UI")]
    [SerializeField] private Transform categoryContainer;
    [SerializeField] private GameObject categoryItemPrefab;

    [Header("Timeline UI")]
    [SerializeField] private Transform timelineContainer;

    [Header("Navigation")]
    [SerializeField] private Button overviewButton;
    [SerializeField] private Button categoryButton;
    [SerializeField] private Button timelineButton;
    [SerializeField] private Button comparisonButton;
    [SerializeField] private Button returnToMenuButton;
    [SerializeField] private Button replayButton;

    [Header("State")]
    [SerializeField] private bool hasComputedScores = false;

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
        // Auto-find UI components if not assigned
        FindUIComponentsIfNeeded();

        // Setup navigation
        if (overviewButton != null) overviewButton.onClick.AddListener(ShowOverview);
        if (categoryButton != null) categoryButton.onClick.AddListener(ShowCategories);
        if (timelineButton != null) timelineButton.onClick.AddListener(ShowTimeline);
        if (comparisonButton != null) comparisonButton.onClick.AddListener(ShowComparison);
        if (returnToMenuButton != null) returnToMenuButton.onClick.AddListener(ReturnToMenu);
        if (replayButton != null) replayButton.onClick.AddListener(Replay);

        // Compute scores
        ComputeAndDisplayScores();
    }

    private void FindUIComponentsIfNeeded()
    {
        // Find panels
        if (overviewPanel == null)
            overviewPanel = FindChildByName("OverviewPanel");
        if (categoryPanel == null)
            categoryPanel = FindChildByName("CategoryPanel") ?? FindChildByName("CategoriesPanel");
        if (timelinePanel == null)
            timelinePanel = FindChildByName("TimelinePanel");
        if (comparisonPanel == null)
            comparisonPanel = FindChildByName("ComparisonPanel");

        // Find overview text components
        var allText = GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var txt in allText)
        {
            string name = txt.gameObject.name;
            if (totalScoreText == null && (name.Contains("TotalScore") || name.Contains("Score") && name.Contains("Total")))
                totalScoreText = txt;
            else if (tierText == null && name.Contains("Tier") && !name.Contains("Category"))
                tierText = txt;
            else if (primaryStrategyText == null && name.Contains("Primary") && name.Contains("Strategy"))
                primaryStrategyText = txt;
            else if (supplementaryStrategiesText == null && name.Contains("Supplementary"))
                supplementaryStrategiesText = txt;
        }

        // Find containers
        var allTransforms = GetComponentsInChildren<Transform>(true);
        foreach (var t in allTransforms)
        {
            string name = t.gameObject.name;
            if (categoryContainer == null && name.Contains("Category") && name.Contains("Container"))
                categoryContainer = t;
            else if (timelineContainer == null && name.Contains("Timeline") && name.Contains("Container"))
                timelineContainer = t;
        }

        // Find buttons
        var allButtons = GetComponentsInChildren<Button>(true);
        foreach (var btn in allButtons)
        {
            string name = btn.gameObject.name;
            if (overviewButton == null && name.Contains("Overview"))
                overviewButton = btn;
            else if (categoryButton == null && (name.Contains("Category") || name.Contains("Categories")))
                categoryButton = btn;
            else if (timelineButton == null && name.Contains("Timeline"))
                timelineButton = btn;
            else if (comparisonButton == null && name.Contains("Comparison"))
                comparisonButton = btn;
            else if (returnToMenuButton == null && (name.Contains("Menu") || name.Contains("Return") || name.Contains("Back")))
                returnToMenuButton = btn;
            else if (replayButton == null && (name.Contains("Replay") || name.Contains("Restart")))
                replayButton = btn;
        }

        // Log warning if critical elements are missing
        if (overviewPanel == null || returnToMenuButton == null)
        {
            Debug.LogWarning("[DebriefManager] UI elements not found! Run 'Tools > StandGuard > Generate Debrief UI' in the Editor to create them.");
        }

        Debug.Log($"[DebriefManager] Auto-find complete - Overview: {overviewPanel != null}, Categories: {categoryPanel != null}, " +
                  $"Timeline: {timelinePanel != null}, ReturnButton: {returnToMenuButton != null}");
    }

    private GameObject FindChildByName(string name)
    {
        var transforms = GetComponentsInChildren<Transform>(true);
        foreach (var t in transforms)
        {
            if (t.gameObject.name == name)
                return t.gameObject;
        }
        return GameObject.Find(name);
    }

    private void ComputeAndDisplayScores()
    {
        if (ScoringSystem.Instance == null)
        {
            Debug.LogError("[DebriefManager] No ScoringSystem found");
            return;
        }

        ScoringSystem.Instance.ComputeScores();
        hasComputedScores = true;

        // Display results
        DisplayOverview();
        PopulateCategories();
        GenerateTimeline();

        ShowOverview();
    }

    #region Overview

    private void DisplayOverview()
    {
        var scoring = ScoringSystem.Instance;

        if (totalScoreText != null)
            totalScoreText.text = $"{scoring.GetTotalScore()}";

        if (tierText != null)
        {
            int tier = scoring.GetOverallTier();
            string tierName = scoring.GetTierName(tier);
            tierText.text = tierName;
            tierText.color = GetTierColor(tier);
        }

        if (primaryStrategyText != null)
            primaryStrategyText.text = $"Primary Approach: {scoring.GetPrimaryStrategy()}";

        if (supplementaryStrategiesText != null)
        {
            var supplementary = scoring.GetSupplementaryStrategies();
            if (supplementary.Count > 0)
            {
                supplementaryStrategiesText.text = $"Supplemented by: {string.Join(", ", supplementary)}";
            }
            else
            {
                supplementaryStrategiesText.text = "";
            }
        }
    }

    #endregion

    #region Categories

    private void PopulateCategories()
    {
        if (categoryContainer == null) return;

        // Clear existing
        foreach (Transform child in categoryContainer)
        {
            Destroy(child.gameObject);
        }

        var categories = ScoringSystem.Instance.GetAllCategories();

        foreach (var category in categories)
        {
            CreateCategoryItem(category);
        }
    }

    private void CreateCategoryItem(ScoreCategory category)
    {
        GameObject item;

        if (categoryItemPrefab != null)
        {
            item = Instantiate(categoryItemPrefab, categoryContainer);
        }
        else
        {
            item = new GameObject(category.Name);
            item.transform.SetParent(categoryContainer, false);

            // Simple text display
            var text = item.AddComponent<TextMesh>();
            text.fontSize = 20;
        }

        // Find and populate text components
        var nameText = item.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        var scoreText = item.transform.Find("ScoreText")?.GetComponent<TextMeshProUGUI>();
        var tierText = item.transform.Find("TierText")?.GetComponent<TextMeshProUGUI>();

        if (nameText != null)
            nameText.text = category.Name;

        if (scoreText != null)
        {
            if (category.RawScore >= 0)
                scoreText.text = $"{category.RawScore}/100";
            else
                scoreText.text = "N/A";
        }

        if (tierText != null)
        {
            tierText.text = ScoringSystem.Instance.GetTierName(category.Tier);
            tierText.color = GetTierColor(category.Tier);
        }
    }

    #endregion

    #region Timeline

    private void GenerateTimeline()
    {
        if (timelineContainer == null || EventLogger.Instance == null) return;

        // Clear existing
        foreach (Transform child in timelineContainer)
        {
            Destroy(child.gameObject);
        }

        var events = EventLogger.Instance.EventLog;

        // Group events by scenario state
        ScenarioState currentState = ScenarioState.None;
        float lastTimestamp = 0f;

        foreach (var e in events)
        {
            if (e.EventType == PlayerEventType.ScenarioStateChange)
            {
                if (e.Metadata.TryGetValue("NewState", out string stateStr))
                {
                    if (System.Enum.TryParse(stateStr, out ScenarioState state))
                    {
                        CreateTimelineMarker(e.Timestamp, state.ToString(), true);
                        currentState = state;
                    }
                }
            }
            else if (e.EventType == PlayerEventType.VerbalCommand ||
                     e.EventType == PlayerEventType.GestureDetected)
            {
                CreateTimelineMarker(e.Timestamp, e.Description, false);
            }

            lastTimestamp = e.Timestamp;
        }
    }

    private void CreateTimelineMarker(float timestamp, string label, bool isStateChange)
    {
        GameObject marker = new GameObject($"Marker_{timestamp:F1}");
        marker.transform.SetParent(timelineContainer, false);

        var text = marker.AddComponent<TextMesh>();
        text.text = $"[{FormatTime(timestamp)}] {label}";
        text.fontSize = isStateChange ? 16 : 12;
        text.color = isStateChange ? Color.yellow : Color.white;

        // Position in timeline
        marker.transform.localPosition = new Vector3(0, -timestamp * 0.1f, 0);
    }

    private string FormatTime(float seconds)
    {
        int mins = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        return $"{mins}:{secs:00}";
    }

    #endregion

    #region Navigation

    public void ShowOverview()
    {
        SetPanelActive(overviewPanel);
    }

    public void ShowCategories()
    {
        SetPanelActive(categoryPanel);
    }

    public void ShowTimeline()
    {
        SetPanelActive(timelinePanel);
    }

    public void ShowComparison()
    {
        SetPanelActive(comparisonPanel);
    }

    private void SetPanelActive(GameObject activePanel)
    {
        if (overviewPanel != null) overviewPanel.SetActive(overviewPanel == activePanel);
        if (categoryPanel != null) categoryPanel.SetActive(categoryPanel == activePanel);
        if (timelinePanel != null) timelinePanel.SetActive(timelinePanel == activePanel);
        if (comparisonPanel != null) comparisonPanel.SetActive(comparisonPanel == activePanel);
    }

    public void ReturnToMenu()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadMainMenu();
        }
    }

    public void Replay()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadBusStopScenario();
        }
    }

    #endregion

    #region Helpers

    private Color GetTierColor(int tier)
    {
        return tier switch
        {
            3 => new Color(0.2f, 0.8f, 0.2f), // Green
            2 => new Color(0.9f, 0.8f, 0.2f), // Yellow
            _ => new Color(0.9f, 0.3f, 0.2f)  // Red
        };
    }

    #endregion
}

// Extension method for finding items in IReadOnlyList
public static class ListExtensions
{
    public static List<T> FindAll<T>(this IReadOnlyList<T> source, System.Predicate<T> match)
    {
        var result = new List<T>();
        foreach (var item in source)
        {
            if (match(item))
                result.Add(item);
        }
        return result;
    }
}
