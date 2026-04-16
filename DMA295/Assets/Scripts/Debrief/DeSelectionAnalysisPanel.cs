using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Debrief panel showing how the criminal evaluated and selected the player as a target.
/// Links player behavior to De Becker target selection concepts.
///
/// Per issue #80:
/// "Display the moments where the player's behavior signaled vulnerability
/// (e.g., White Cooper state, no scanning, yielded space). Contrast with
/// what strong boundary signals would have looked like."
/// </summary>
public class DeSelectionAnalysisPanel : MonoBehaviour
{
    public static DeSelectionAnalysisPanel Instance { get; private set; }

    [Header("Panel Settings")]
    [SerializeField] private float panelWidth = 500f;
    [SerializeField] private float panelHeight = 700f;

    [Header("Colors")]
    [SerializeField] private Color vulnerabilityColor = new Color(1f, 0.5f, 0.5f);
    [SerializeField] private Color strengthColor = new Color(0.5f, 1f, 0.5f);
    [SerializeField] private Color neutralColor = new Color(0.8f, 0.8f, 0.8f);

    [Header("UI References")]
    [SerializeField] private RectTransform panelContainer;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI introText;
    [SerializeField] private RectTransform signalsContainer;
    [SerializeField] private TextMeshProUGUI conceptsText;

    // Analysis results
    private List<VulnerabilitySignal> vulnerabilitySignals = new List<VulnerabilitySignal>();

    private class VulnerabilitySignal
    {
        public float Timestamp;
        public string Description;
        public string RecommendedAction;
        public SignalType Type;
        public string DeBeckerConcept;
    }

    private enum SignalType
    {
        Vulnerability,
        Strength,
        Neutral
    }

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
        CreatePanel();
        AnalyzeAndPopulate();
    }

    #region Panel Creation

    private void CreatePanel()
    {
        if (panelContainer != null) return;

        GameObject containerObj = new GameObject("DeSelectionPanel");
        containerObj.transform.SetParent(transform, false);

        panelContainer = containerObj.AddComponent<RectTransform>();
        panelContainer.sizeDelta = new Vector2(panelWidth, panelHeight);

        // Background
        var bg = containerObj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.12f, 0.95f);

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(containerObj.transform, false);

        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "Target Selection Analysis";
        titleText.fontSize = 28;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;

        var titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(panelWidth - 20, 40);
        titleRect.anchoredPosition = new Vector2(0, panelHeight / 2 - 35);

        // Intro text
        GameObject introObj = new GameObject("Intro");
        introObj.transform.SetParent(containerObj.transform, false);

        introText = introObj.AddComponent<TextMeshProUGUI>();
        introText.text = GetIntroText();
        introText.fontSize = 18;
        introText.alignment = TextAlignmentOptions.Left;
        introText.color = neutralColor;
        introText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var introRect = introObj.GetComponent<RectTransform>();
        introRect.sizeDelta = new Vector2(panelWidth - 40, 80);
        introRect.anchoredPosition = new Vector2(0, panelHeight / 2 - 100);

        // Signals container
        GameObject signalsObj = new GameObject("Signals");
        signalsObj.transform.SetParent(containerObj.transform, false);

        signalsContainer = signalsObj.AddComponent<RectTransform>();
        signalsContainer.sizeDelta = new Vector2(panelWidth - 40, 350);
        signalsContainer.anchoredPosition = new Vector2(0, -20);

        var layout = signalsObj.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // Concepts text
        GameObject conceptsObj = new GameObject("Concepts");
        conceptsObj.transform.SetParent(containerObj.transform, false);

        conceptsText = conceptsObj.AddComponent<TextMeshProUGUI>();
        conceptsText.text = "";
        conceptsText.fontSize = 16;
        conceptsText.alignment = TextAlignmentOptions.Left;
        conceptsText.color = neutralColor;
        conceptsText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var conceptsRect = conceptsObj.GetComponent<RectTransform>();
        conceptsRect.sizeDelta = new Vector2(panelWidth - 40, 150);
        conceptsRect.anchoredPosition = new Vector2(0, -panelHeight / 2 + 100);
    }

    private string GetIntroText()
    {
        return "Criminals use Pre-Incident Indicators (PINs) to evaluate potential targets. " +
               "Your behavior during the encounter either signaled vulnerability or strength.";
    }

    #endregion

    #region Analysis

    /// <summary>
    /// Analyzes the event log and populates the panel.
    /// </summary>
    public void AnalyzeAndPopulate()
    {
        ClearSignals();
        vulnerabilitySignals.Clear();

        if (EventLogger.Instance == null)
        {
            Debug.LogWarning("[DeSelectionAnalysis] No EventLogger available.");
            return;
        }

        var events = EventLogger.Instance.EventLog;

        AnalyzeCooperStates(events);
        AnalyzeScanningBehavior(events);
        AnalyzeSpaceManagement(events);
        AnalyzeVerbalBoundaries(events);
        AnalyzeFenceQuality(events);

        // Sort by timestamp
        vulnerabilitySignals = vulnerabilitySignals.OrderBy(s => s.Timestamp).ToList();

        // Create UI elements
        foreach (var signal in vulnerabilitySignals)
        {
            CreateSignalElement(signal);
        }

        // Update concepts text
        UpdateConceptsText();

        Debug.Log($"[DeSelectionAnalysis] Found {vulnerabilitySignals.Count} signals.");
    }

    private void AnalyzeCooperStates(IReadOnlyList<PlayerEvent> events)
    {
        var cooperEvents = events.Where(e => e.EventType == PlayerEventType.CooperStateChange).ToList();

        // Check for prolonged White state
        float whiteStateDuration = 0f;
        float lastWhiteStart = 0f;

        foreach (var e in cooperEvents)
        {
            if (e.Metadata.TryGetValue("NewState", out string newState))
            {
                if (newState == "White")
                {
                    lastWhiteStart = e.Timestamp;
                }
                else if (lastWhiteStart > 0)
                {
                    whiteStateDuration += e.Timestamp - lastWhiteStart;
                    lastWhiteStart = 0;
                }
            }
        }

        if (whiteStateDuration > 30f)
        {
            vulnerabilitySignals.Add(new VulnerabilitySignal
            {
                Timestamp = 0f,
                Description = $"Remained in unaware state (White) for {whiteStateDuration:F0} seconds",
                RecommendedAction = "Maintain at least Yellow awareness in public spaces",
                Type = SignalType.Vulnerability,
                DeBeckerConcept = "Awareness as Target Selection Factor"
            });
        }

        // Check if they reached Orange/Red appropriately
        bool reachedOrange = cooperEvents.Any(e =>
            e.Metadata.TryGetValue("NewState", out string s) && (s == "Orange" || s == "Red"));

        if (reachedOrange)
        {
            vulnerabilitySignals.Add(new VulnerabilitySignal
            {
                Timestamp = cooperEvents.First(e =>
                    e.Metadata.TryGetValue("NewState", out string s) && (s == "Orange" || s == "Red")).Timestamp,
                Description = "Elevated awareness appropriately when threat was identified",
                RecommendedAction = "Excellent - maintained appropriate vigilance",
                Type = SignalType.Strength,
                DeBeckerConcept = "Awareness Escalation"
            });
        }
    }

    private void AnalyzeScanningBehavior(IReadOnlyList<PlayerEvent> events)
    {
        // Check for scanning highlights (if implemented)
        var scanEvents = events.Where(e =>
            e.EventType == PlayerEventType.Custom &&
            e.Description.Contains("Scan")).ToList();

        if (scanEvents.Count == 0)
        {
            vulnerabilitySignals.Add(new VulnerabilitySignal
            {
                Timestamp = 0f,
                Description = "No environmental scanning detected",
                RecommendedAction = "Scan environment for exits, witnesses, and obstacles",
                Type = SignalType.Vulnerability,
                DeBeckerConcept = "Environmental Awareness"
            });
        }
        else if (scanEvents.Count >= 3)
        {
            vulnerabilitySignals.Add(new VulnerabilitySignal
            {
                Timestamp = scanEvents.First().Timestamp,
                Description = "Actively scanned environment",
                RecommendedAction = "Good awareness - you identified key elements",
                Type = SignalType.Strength,
                DeBeckerConcept = "Environmental Awareness"
            });
        }
    }

    private void AnalyzeSpaceManagement(IReadOnlyList<PlayerEvent> events)
    {
        // Look for movement patterns during approach
        var positionEvents = events.Where(e => e.Position != Vector3.zero).ToList();

        if (positionEvents.Count < 2) return;

        // Simple analysis: did player yield space or maintain it?
        float totalMovement = 0f;
        for (int i = 1; i < positionEvents.Count; i++)
        {
            float dist = Vector3.Distance(
                positionEvents[i].Position,
                positionEvents[i - 1].Position);
            totalMovement += dist;
        }

        // Check for backward movement during threat
        // This is a simplified analysis
        if (totalMovement > 5f)
        {
            vulnerabilitySignals.Add(new VulnerabilitySignal
            {
                Timestamp = positionEvents.Last().Timestamp,
                Description = "Significant position change during encounter",
                RecommendedAction = "Consider whether movement was strategic or reactive",
                Type = SignalType.Neutral,
                DeBeckerConcept = "Space Control"
            });
        }
    }

    private void AnalyzeVerbalBoundaries(IReadOnlyList<PlayerEvent> events)
    {
        var verbalEvents = events.Where(e => e.EventType == PlayerEventType.VerbalCommand).ToList();

        if (verbalEvents.Count == 0)
        {
            vulnerabilitySignals.Add(new VulnerabilitySignal
            {
                Timestamp = 30f, // Estimate when verbal would have been appropriate
                Description = "No verbal boundary-setting detected",
                RecommendedAction = "Use clear verbal commands to establish boundaries",
                Type = SignalType.Vulnerability,
                DeBeckerConcept = "Verbal Boundary Signals"
            });
        }
        else
        {
            var firstVerbal = verbalEvents.First();
            string phase = firstVerbal.Metadata.TryGetValue("Phase", out string p) ? p : "Unknown";

            if (phase == "Ask" || phase == "Tell")
            {
                vulnerabilitySignals.Add(new VulnerabilitySignal
                {
                    Timestamp = firstVerbal.Timestamp,
                    Description = $"Established verbal boundary at {firstVerbal.Timestamp:F0}s",
                    RecommendedAction = "Good verbal assertiveness",
                    Type = SignalType.Strength,
                    DeBeckerConcept = "Verbal Boundary Signals"
                });
            }
        }
    }

    private void AnalyzeFenceQuality(IReadOnlyList<PlayerEvent> events)
    {
        var fenceEvents = events.Where(e => e.EventType == PlayerEventType.FenceStateChange).ToList();

        bool hadGoodFence = fenceEvents.Any(e =>
            e.Metadata.TryGetValue("NewQuality", out string q) && q == "Good");

        bool hadPartialFence = fenceEvents.Any(e =>
            e.Metadata.TryGetValue("NewQuality", out string q) && q == "Partial");

        if (hadGoodFence)
        {
            vulnerabilitySignals.Add(new VulnerabilitySignal
            {
                Timestamp = fenceEvents.First(e =>
                    e.Metadata.TryGetValue("NewQuality", out string q) && q == "Good").Timestamp,
                Description = "Established physical fence positioning",
                RecommendedAction = "Excellent physical boundary maintenance",
                Type = SignalType.Strength,
                DeBeckerConcept = "Physical Boundary Signals"
            });
        }
        else if (!hadPartialFence)
        {
            vulnerabilitySignals.Add(new VulnerabilitySignal
            {
                Timestamp = 0f,
                Description = "No fence positioning detected during threat",
                RecommendedAction = "Use hands to create physical space between you and threat",
                Type = SignalType.Vulnerability,
                DeBeckerConcept = "Physical Boundary Signals"
            });
        }
    }

    #endregion

    #region UI Population

    private void CreateSignalElement(VulnerabilitySignal signal)
    {
        GameObject signalObj = new GameObject("Signal");
        signalObj.transform.SetParent(signalsContainer, false);

        var rect = signalObj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(panelWidth - 60, 70);

        var bg = signalObj.AddComponent<Image>();
        bg.color = signal.Type switch
        {
            SignalType.Vulnerability => new Color(vulnerabilityColor.r, vulnerabilityColor.g, vulnerabilityColor.b, 0.2f),
            SignalType.Strength => new Color(strengthColor.r, strengthColor.g, strengthColor.b, 0.2f),
            _ => new Color(0.2f, 0.2f, 0.2f, 0.5f)
        };

        // Icon/indicator
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(signalObj.transform, false);

        var iconText = iconObj.AddComponent<TextMeshProUGUI>();
        iconText.text = signal.Type switch
        {
            SignalType.Vulnerability => "!",
            SignalType.Strength => "+",
            _ => "o"
        };
        iconText.fontSize = 24;
        iconText.fontStyle = FontStyles.Bold;
        iconText.alignment = TextAlignmentOptions.Center;
        iconText.color = signal.Type switch
        {
            SignalType.Vulnerability => vulnerabilityColor,
            SignalType.Strength => strengthColor,
            _ => neutralColor
        };

        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.sizeDelta = new Vector2(30, 70);
        iconRect.anchoredPosition = new Vector2(-panelWidth / 2 + 35, 0);

        // Description
        GameObject descObj = new GameObject("Description");
        descObj.transform.SetParent(signalObj.transform, false);

        var descText = descObj.AddComponent<TextMeshProUGUI>();
        descText.text = signal.Description;
        descText.fontSize = 16;
        descText.color = Color.white;
        descText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var descRect = descObj.GetComponent<RectTransform>();
        descRect.sizeDelta = new Vector2(panelWidth - 120, 30);
        descRect.anchoredPosition = new Vector2(20, 12);

        // Recommendation
        GameObject recObj = new GameObject("Recommendation");
        recObj.transform.SetParent(signalObj.transform, false);

        var recText = recObj.AddComponent<TextMeshProUGUI>();
        recText.text = signal.RecommendedAction;
        recText.fontSize = 14;
        recText.fontStyle = FontStyles.Italic;
        recText.color = new Color(0.7f, 0.7f, 0.7f);
        recText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var recRect = recObj.GetComponent<RectTransform>();
        recRect.sizeDelta = new Vector2(panelWidth - 120, 25);
        recRect.anchoredPosition = new Vector2(20, -15);
    }

    private void UpdateConceptsText()
    {
        // Get unique De Becker concepts mentioned
        var concepts = vulnerabilitySignals
            .Select(s => s.DeBeckerConcept)
            .Distinct()
            .ToList();

        if (concepts.Count > 0)
        {
            conceptsText.text = "<b>De Becker Concepts Applied:</b>\n" +
                string.Join("\n", concepts.Select(c => $"- {c}"));
        }
        else
        {
            conceptsText.text = "";
        }
    }

    private void ClearSignals()
    {
        if (signalsContainer != null)
        {
            foreach (Transform child in signalsContainer)
            {
                Destroy(child.gameObject);
            }
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Refreshes the analysis.
    /// </summary>
    public void Refresh()
    {
        AnalyzeAndPopulate();
    }

    /// <summary>
    /// Gets the vulnerability score (0-100, lower is more vulnerable).
    /// </summary>
    public int GetVulnerabilityScore()
    {
        int strengths = vulnerabilitySignals.Count(s => s.Type == SignalType.Strength);
        int vulnerabilities = vulnerabilitySignals.Count(s => s.Type == SignalType.Vulnerability);

        int total = strengths + vulnerabilities;
        if (total == 0) return 50;

        return Mathf.RoundToInt((float)strengths / total * 100f);
    }

    /// <summary>
    /// Gets summary feedback text.
    /// </summary>
    public string GetSummaryFeedback()
    {
        int score = GetVulnerabilityScore();

        if (score >= 70)
        {
            return "You projected strong boundary signals that made you a less attractive target.";
        }
        else if (score >= 40)
        {
            return "Your signals were mixed. Some boundary behaviors were good, but there's room for improvement.";
        }
        else
        {
            return "Your behavior signaled vulnerability. Focus on awareness, verbal boundaries, and physical positioning.";
        }
    }

    /// <summary>
    /// Analyzes a list of events and returns analysis results.
    /// </summary>
    public VulnerabilityAnalysis AnalyzeEvents(List<PlayerEvent> events)
    {
        var analysis = new VulnerabilityAnalysis();
        analysis.Signals = new List<VulnerabilitySignalData>();

        if (events == null || events.Count == 0)
        {
            return analysis;
        }

        // Analyze Cooper states
        var cooperEvents = events.Where(e => e.EventType == PlayerEventType.CooperStateChange).ToList();
        if (cooperEvents.Any(e => e.Metadata.TryGetValue("State", out string s) && s == "White"))
        {
            analysis.Signals.Add(new VulnerabilitySignalData
            {
                Description = "White Cooper state detected during approach",
                IsVulnerability = true,
                Concept = "Awareness"
            });
        }

        // Analyze position changes (yielded space)
        var positionEvents = events.Where(e => e.Position != Vector3.zero).ToList();
        if (positionEvents.Count >= 2)
        {
            var first = positionEvents.First().Position;
            var last = positionEvents.Last().Position;
            if ((last - first).magnitude > 0.5f)
            {
                analysis.Signals.Add(new VulnerabilitySignalData
                {
                    Description = "Position change during encounter",
                    IsVulnerability = false, // Neutral
                    Concept = "Space Management"
                });
            }
        }

        // Analyze verbal commands
        var verbalEvents = events.Where(e => e.EventType == PlayerEventType.VerbalCommand).ToList();
        if (verbalEvents.Count == 0)
        {
            analysis.Signals.Add(new VulnerabilitySignalData
            {
                Description = "No verbal boundary setting",
                IsVulnerability = true,
                Concept = "Verbal Boundaries"
            });
        }

        return analysis;
    }

    /// <summary>
    /// Gets a list of De Becker concepts used in the analysis.
    /// </summary>
    public List<string> GetDeBeckerConcepts()
    {
        return new List<string>
        {
            "Pre-Incident Indicators (PINs)",
            "Target Selection",
            "Awareness Levels",
            "Space Management",
            "Verbal Boundary Signals",
            "Physical Boundary Signals",
            "Environmental Awareness"
        };
    }

    #endregion
}

/// <summary>
/// Results of vulnerability analysis.
/// </summary>
public class VulnerabilityAnalysis
{
    public List<VulnerabilitySignalData> Signals { get; set; }

    public int VulnerabilityCount => Signals?.Count(s => s.IsVulnerability) ?? 0;
    public int StrengthCount => Signals?.Count(s => !s.IsVulnerability) ?? 0;
}

/// <summary>
/// Data for a single vulnerability signal.
/// </summary>
public class VulnerabilitySignalData
{
    public string Description { get; set; }
    public bool IsVulnerability { get; set; }
    public string Concept { get; set; }
}
