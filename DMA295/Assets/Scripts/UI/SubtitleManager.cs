using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Manages world-space subtitle display for NPC dialogue.
/// Uses lazy-follow pattern to keep subtitles in comfortable reading position.
///
/// Per issue #58:
/// "World-space subtitle display that shows NPC dialogue text. Subtitles
/// lazy-follow the player's gaze (positioned at lower peripheral). Include
/// speaker name with a color-coded highlight per NPC. Support configurable
/// text size and background opacity. Subtitles must be optional (toggle in settings)."
///
/// Per issue #122:
/// "Polish the subtitle system for full accessibility compliance:
/// - Minimum text size meets VR accessibility guidelines
/// - Background contrast panel with configurable opacity
/// - Speaker identification via icon (not just color)
/// - Subtitles work correctly in all scenarios and tutorials
/// - Color blind friendly mode support"
/// </summary>
public class SubtitleManager : MonoBehaviour
{
    private static SubtitleManager _instance;
    public static SubtitleManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<SubtitleManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Panel Settings")]
    [SerializeField] private float panelDistance = 1.2f;
    [SerializeField] private float panelHeight = -0.4f; // Below eye level for lower peripheral
    [SerializeField] private float lazyFollowSpeed = 2f;
    [SerializeField] private float followAngleThreshold = 90f;

    [Header("Visual Settings")]
    [SerializeField] private float backgroundOpacity = 0.85f; // Increased for better contrast
    [SerializeField] private Color backgroundColor = new Color(0.05f, 0.05f, 0.05f); // Near black
    [SerializeField] private Color defaultTextColor = Color.white;
    [SerializeField] private float fadeDuration = 0.3f;

    [Header("Accessibility - Text Size")]
    [SerializeField] private float minFontSize = 28f; // Minimum per VR accessibility guidelines
    [SerializeField] private float smallFontSize = 28f;
    [SerializeField] private float mediumFontSize = 36f;
    [SerializeField] private float largeFontSize = 44f;
    [SerializeField] private float speakerNameScale = 0.75f; // Relative to subtitle text

    [Header("Accessibility - Color Blind Support")]
    [SerializeField] private bool useColorBlindMode = false;
    [SerializeField] private bool showSpeakerIcons = true;

    [Header("Speaker Colors - Normal")]
    [SerializeField] private Color narratorColor = new Color(0.9f, 0.9f, 0.5f); // Light yellow
    [SerializeField] private Color homelessNPCColor = new Color(0.6f, 0.8f, 1f); // Light blue
    [SerializeField] private Color criminalNPCColor = new Color(1f, 0.5f, 0.5f); // Light red
    [SerializeField] private Color oldLadyColor = new Color(0.8f, 0.6f, 1f); // Light purple
    [SerializeField] private Color pedestrianColor = new Color(0.6f, 1f, 0.6f); // Light green
    [SerializeField] private Color busDriverColor = new Color(1f, 0.8f, 0.5f); // Light orange

    [Header("Speaker Colors - Color Blind Friendly")]
    [SerializeField] private Color cbNarratorColor = new Color(1f, 1f, 1f); // White
    [SerializeField] private Color cbHomelessNPCColor = new Color(0.4f, 0.7f, 1f); // Blue
    [SerializeField] private Color cbCriminalNPCColor = new Color(1f, 0.6f, 0f); // Orange
    [SerializeField] private Color cbOldLadyColor = new Color(0.7f, 0.4f, 1f); // Purple
    [SerializeField] private Color cbPedestrianColor = new Color(0.2f, 0.8f, 0.9f); // Cyan
    [SerializeField] private Color cbBusDriverColor = new Color(1f, 0.9f, 0.3f); // Yellow

    [Header("Speaker Icons")]
    [SerializeField] private Sprite narratorIcon;
    [SerializeField] private Sprite homelessIcon;
    [SerializeField] private Sprite criminalIcon;
    [SerializeField] private Sprite oldLadyIcon;
    [SerializeField] private Sprite pedestrianIcon;
    [SerializeField] private Sprite busDriverIcon;
    [SerializeField] private Sprite defaultIcon;

    [Header("References")]
    [SerializeField] private Canvas subtitleCanvas;
    [SerializeField] private Image backgroundPanel;
    [SerializeField] private Image speakerIconImage;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private Image borderImage;

    // Speaker color mapping
    private Dictionary<string, Color> speakerColors = new Dictionary<string, Color>();
    private Dictionary<string, Color> speakerColorsCB = new Dictionary<string, Color>();
    private Dictionary<string, Sprite> speakerIcons = new Dictionary<string, Sprite>();

    // State
    private Transform playerHead;
    private Vector3 targetPosition;
    private bool isShowing = false;
    private float currentAlpha = 0f;
    private float hideTimer = 0f;
    private string currentSpeakerId = "";
    private int currentTextSizeSetting = 1; // 0=small, 1=medium, 2=large

    // Queued subtitles
    private Queue<SubtitleEntry> subtitleQueue = new Queue<SubtitleEntry>();
    private SubtitleEntry? currentEntry = null;

    private struct SubtitleEntry
    {
        public string SpeakerId;
        public string SpeakerName;
        public string Text;
        public float Duration;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        InitializeSpeakerColors();
        CreateSubtitleUI();
    }

    private void Start()
    {
        // Get player head reference
        playerHead = HandTrackingState.Instance?.HeadTransform;
        if (playerHead == null)
            playerHead = Camera.main?.transform;

        // Subscribe to events
        EventBus.Subscribe<SpeakerChangedEvent>(OnSpeakerChanged);
        EventBus.Subscribe<SubtitleTextEvent>(OnSubtitleText);

        // Subscribe to settings changes
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnSubtitlesEnabledChanged += OnSubtitlesSettingChanged;
            SettingsManager.Instance.OnSubtitleSizeChanged += OnSubtitleSizeChanged;
        }

        // Initialize position
        if (playerHead != null)
        {
            targetPosition = CalculateTargetPosition();
            if (subtitleCanvas != null)
            {
                subtitleCanvas.transform.position = targetPosition;
            }
        }

        // Check initial subtitle setting
        UpdateVisibility();
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<SpeakerChangedEvent>(OnSpeakerChanged);
        EventBus.Unsubscribe<SubtitleTextEvent>(OnSubtitleText);

        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnSubtitlesEnabledChanged -= OnSubtitlesSettingChanged;
            SettingsManager.Instance.OnSubtitleSizeChanged -= OnSubtitleSizeChanged;
        }
    }

    private void InitializeSpeakerColors()
    {
        // Normal colors
        speakerColors["Narrator"] = narratorColor;
        speakerColors["Homeless"] = homelessNPCColor;
        speakerColors["HomelessNPC"] = homelessNPCColor;
        speakerColors["Criminal"] = criminalNPCColor;
        speakerColors["CriminalNPC"] = criminalNPCColor;
        speakerColors["OldLady"] = oldLadyColor;
        speakerColors["OldLadyNPC"] = oldLadyColor;
        speakerColors["Pedestrian"] = pedestrianColor;
        speakerColors["PedestrianNPC"] = pedestrianColor;
        speakerColors["BusDriver"] = busDriverColor;
        speakerColors["BusDriverNPC"] = busDriverColor;

        // Color blind friendly colors (high contrast, shape-distinguishable patterns)
        speakerColorsCB["Narrator"] = cbNarratorColor;
        speakerColorsCB["Homeless"] = cbHomelessNPCColor;
        speakerColorsCB["HomelessNPC"] = cbHomelessNPCColor;
        speakerColorsCB["Criminal"] = cbCriminalNPCColor;
        speakerColorsCB["CriminalNPC"] = cbCriminalNPCColor;
        speakerColorsCB["OldLady"] = cbOldLadyColor;
        speakerColorsCB["OldLadyNPC"] = cbOldLadyColor;
        speakerColorsCB["Pedestrian"] = cbPedestrianColor;
        speakerColorsCB["PedestrianNPC"] = cbPedestrianColor;
        speakerColorsCB["BusDriver"] = cbBusDriverColor;
        speakerColorsCB["BusDriverNPC"] = cbBusDriverColor;

        // Speaker icons
        speakerIcons["Narrator"] = narratorIcon;
        speakerIcons["Homeless"] = homelessIcon;
        speakerIcons["HomelessNPC"] = homelessIcon;
        speakerIcons["Criminal"] = criminalIcon;
        speakerIcons["CriminalNPC"] = criminalIcon;
        speakerIcons["OldLady"] = oldLadyIcon;
        speakerIcons["OldLadyNPC"] = oldLadyIcon;
        speakerIcons["Pedestrian"] = pedestrianIcon;
        speakerIcons["PedestrianNPC"] = pedestrianIcon;
        speakerIcons["BusDriver"] = busDriverIcon;
        speakerIcons["BusDriverNPC"] = busDriverIcon;

        // Load color blind setting
        useColorBlindMode = PlayerPrefs.GetInt("ColorBlindMode", 0) == 1;
    }

    private void CreateSubtitleUI()
    {
        if (subtitleCanvas != null) return;

        // Create canvas
        GameObject canvasObj = new GameObject("SubtitleCanvas");
        canvasObj.transform.SetParent(transform, false);

        subtitleCanvas = canvasObj.AddComponent<Canvas>();
        subtitleCanvas.renderMode = RenderMode.WorldSpace;

        // Scale for VR readability
        canvasObj.transform.localScale = Vector3.one * 0.002f;

        // Add canvas scaler
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        // Add raycaster for potential interaction
        canvasObj.AddComponent<GraphicRaycaster>();

        // Create border (accessibility - visible boundary)
        GameObject borderObj = new GameObject("Border");
        borderObj.transform.SetParent(canvasObj.transform, false);

        borderImage = borderObj.AddComponent<Image>();
        borderImage.color = new Color(0.3f, 0.3f, 0.3f, backgroundOpacity);

        var borderRect = borderObj.GetComponent<RectTransform>();
        borderRect.sizeDelta = new Vector2(820, 170);
        borderRect.anchoredPosition = Vector2.zero;

        // Create background panel
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);

        backgroundPanel = bgObj.AddComponent<Image>();
        backgroundPanel.color = new Color(backgroundColor.r, backgroundColor.g, backgroundColor.b, backgroundOpacity);

        var bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(800, 150);
        bgRect.anchoredPosition = Vector2.zero;

        // Create speaker icon
        GameObject iconObj = new GameObject("SpeakerIcon");
        iconObj.transform.SetParent(canvasObj.transform, false);

        speakerIconImage = iconObj.AddComponent<Image>();
        speakerIconImage.preserveAspect = true;
        speakerIconImage.color = Color.white;

        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.sizeDelta = new Vector2(50, 50);
        iconRect.anchoredPosition = new Vector2(-360, 35);

        // Create speaker name text (positioned after icon)
        GameObject speakerObj = new GameObject("SpeakerName");
        speakerObj.transform.SetParent(canvasObj.transform, false);

        speakerNameText = speakerObj.AddComponent<TextMeshProUGUI>();
        speakerNameText.fontSize = mediumFontSize * speakerNameScale;
        speakerNameText.fontStyle = FontStyles.Bold;
        speakerNameText.alignment = TextAlignmentOptions.Left;
        speakerNameText.color = defaultTextColor;

        var speakerRect = speakerObj.GetComponent<RectTransform>();
        speakerRect.sizeDelta = new Vector2(680, 45);
        speakerRect.anchoredPosition = new Vector2(30, 35);

        // Create subtitle text
        GameObject textObj = new GameObject("SubtitleText");
        textObj.transform.SetParent(canvasObj.transform, false);

        subtitleText = textObj.AddComponent<TextMeshProUGUI>();
        subtitleText.fontSize = mediumFontSize;
        subtitleText.alignment = TextAlignmentOptions.Left;
        subtitleText.color = defaultTextColor;
        subtitleText.textWrappingMode = TMPro.TextWrappingModes.Normal;
        subtitleText.overflowMode = TextOverflowModes.Ellipsis;

        var textRect = textObj.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(760, 90);
        textRect.anchoredPosition = new Vector2(0, -25);

        // Apply initial text size setting
        ApplyTextSize(currentTextSizeSetting);

        // Start hidden
        SetAlpha(0);
    }

    private void Update()
    {
        if (!AreSubtitlesEnabled()) return;

        UpdatePanelPosition();
        UpdateFade();
        UpdateTimer();
    }

    private void UpdatePanelPosition()
    {
        if (playerHead == null || subtitleCanvas == null) return;

        // Calculate ideal position
        Vector3 idealPos = CalculateTargetPosition();

        // Check if player turned significantly
        Vector3 toPanel = subtitleCanvas.transform.position - playerHead.position;
        toPanel.y = 0;

        Vector3 forward = playerHead.forward;
        forward.y = 0;
        forward.Normalize();

        float angle = Vector3.Angle(toPanel.normalized, forward);

        if (angle > followAngleThreshold || !isShowing)
        {
            targetPosition = idealPos;
        }

        // Smooth follow
        subtitleCanvas.transform.position = Vector3.Lerp(
            subtitleCanvas.transform.position,
            targetPosition,
            Time.deltaTime * lazyFollowSpeed
        );

        // Face player
        subtitleCanvas.transform.LookAt(playerHead.position);
        subtitleCanvas.transform.Rotate(0, 180, 0);
    }

    private Vector3 CalculateTargetPosition()
    {
        if (playerHead == null) return Vector3.zero;

        Vector3 forward = playerHead.forward;
        forward.y = 0;
        forward.Normalize();

        return playerHead.position + forward * panelDistance + Vector3.up * panelHeight;
    }

    private void UpdateFade()
    {
        float targetAlpha = isShowing ? 1f : 0f;

        if (!Mathf.Approximately(currentAlpha, targetAlpha))
        {
            currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, Time.deltaTime / fadeDuration);
            SetAlpha(currentAlpha);
        }
    }

    private void UpdateTimer()
    {
        if (isShowing && currentEntry.HasValue)
        {
            hideTimer -= Time.deltaTime;

            if (hideTimer <= 0)
            {
                // Check for queued subtitles
                if (subtitleQueue.Count > 0)
                {
                    ShowNextSubtitle();
                }
                else
                {
                    HideSubtitle();
                }
            }
        }
    }

    private void SetAlpha(float alpha)
    {
        if (backgroundPanel != null)
        {
            var c = backgroundPanel.color;
            c.a = alpha * backgroundOpacity;
            backgroundPanel.color = c;
        }

        if (borderImage != null)
        {
            var c = borderImage.color;
            c.a = alpha * backgroundOpacity;
            borderImage.color = c;
        }

        if (speakerIconImage != null)
        {
            var c = speakerIconImage.color;
            c.a = alpha;
            speakerIconImage.color = c;
        }

        if (speakerNameText != null)
        {
            var c = speakerNameText.color;
            c.a = alpha;
            speakerNameText.color = c;
        }

        if (subtitleText != null)
        {
            var c = subtitleText.color;
            c.a = alpha;
            subtitleText.color = c;
        }
    }

    #region Accessibility Settings

    /// <summary>
    /// Sets the subtitle text size (0=Small, 1=Medium, 2=Large).
    /// </summary>
    public void SetTextSize(int sizeSetting)
    {
        currentTextSizeSetting = Mathf.Clamp(sizeSetting, 0, 2);
        ApplyTextSize(currentTextSizeSetting);
        PlayerPrefs.SetInt("SubtitleTextSize", currentTextSizeSetting);
    }

    /// <summary>
    /// Enables or disables color blind friendly mode.
    /// </summary>
    public void SetColorBlindMode(bool enabled)
    {
        useColorBlindMode = enabled;
        PlayerPrefs.SetInt("ColorBlindMode", enabled ? 1 : 0);

        // Refresh current subtitle if showing
        if (isShowing && currentEntry.HasValue)
        {
            DisplaySubtitle(currentEntry.Value);
        }
    }

    /// <summary>
    /// Enables or disables speaker icons.
    /// </summary>
    public void SetShowSpeakerIcons(bool show)
    {
        showSpeakerIcons = show;
        PlayerPrefs.SetInt("ShowSpeakerIcons", show ? 1 : 0);

        if (speakerIconImage != null)
        {
            speakerIconImage.enabled = show && isShowing;
        }
    }

    /// <summary>
    /// Sets the background opacity (0-1).
    /// </summary>
    public void SetBackgroundOpacity(float opacity)
    {
        backgroundOpacity = Mathf.Clamp01(opacity);
        PlayerPrefs.SetFloat("SubtitleBackgroundOpacity", backgroundOpacity);

        if (isShowing)
        {
            SetAlpha(currentAlpha);
        }
    }

    /// <summary>
    /// Gets accessibility settings info for display.
    /// </summary>
    public (int textSize, bool colorBlindMode, bool showIcons, float opacity) GetAccessibilitySettings()
    {
        return (currentTextSizeSetting, useColorBlindMode, showSpeakerIcons, backgroundOpacity);
    }

    public bool IsColorBlindModeEnabled => useColorBlindMode;
    public bool AreIconsEnabled => showSpeakerIcons;
    public int CurrentTextSize => currentTextSizeSetting;

    #endregion

    #region Public Methods

    /// <summary>
    /// Shows a subtitle with speaker identification.
    /// </summary>
    public void ShowSubtitle(string speakerId, string speakerName, string text, float duration = 3f)
    {
        if (!AreSubtitlesEnabled()) return;

        var entry = new SubtitleEntry
        {
            SpeakerId = speakerId,
            SpeakerName = speakerName,
            Text = text,
            Duration = duration
        };

        // If currently showing, queue this subtitle
        if (isShowing && currentEntry.HasValue)
        {
            subtitleQueue.Enqueue(entry);
        }
        else
        {
            DisplaySubtitle(entry);
        }
    }

    /// <summary>
    /// Immediately hides any visible subtitle.
    /// </summary>
    public void HideSubtitle()
    {
        isShowing = false;
        currentEntry = null;
        currentSpeakerId = "";
    }

    /// <summary>
    /// Clears all queued subtitles.
    /// </summary>
    public void ClearQueue()
    {
        subtitleQueue.Clear();
    }

    /// <summary>
    /// Registers a custom speaker color.
    /// </summary>
    public void RegisterSpeakerColor(string speakerId, Color color)
    {
        speakerColors[speakerId] = color;
    }

    #endregion

    #region Private Methods

    private void DisplaySubtitle(SubtitleEntry entry)
    {
        currentEntry = entry;
        currentSpeakerId = entry.SpeakerId;
        hideTimer = entry.Duration;
        isShowing = true;

        // Update speaker icon
        if (speakerIconImage != null && showSpeakerIcons)
        {
            Sprite icon = GetSpeakerIcon(entry.SpeakerId);
            speakerIconImage.sprite = icon;
            speakerIconImage.enabled = icon != null;
            speakerIconImage.color = GetSpeakerColor(entry.SpeakerId);
        }
        else if (speakerIconImage != null)
        {
            speakerIconImage.enabled = false;
        }

        // Update speaker name with color
        if (speakerNameText != null)
        {
            speakerNameText.text = entry.SpeakerName;
            speakerNameText.color = GetSpeakerColor(entry.SpeakerId);
            speakerNameText.fontSize = GetSubtitleFontSize() * speakerNameScale;
        }

        // Update subtitle text
        if (subtitleText != null)
        {
            subtitleText.text = entry.Text;
            subtitleText.fontSize = GetSubtitleFontSize();
        }

        Debug.Log($"[SubtitleManager] Showing: [{entry.SpeakerName}] {entry.Text}");
    }

    private void ShowNextSubtitle()
    {
        if (subtitleQueue.Count > 0)
        {
            var entry = subtitleQueue.Dequeue();
            DisplaySubtitle(entry);
        }
    }

    private Color GetSpeakerColor(string speakerId)
    {
        var colorDict = useColorBlindMode ? speakerColorsCB : speakerColors;

        if (colorDict.TryGetValue(speakerId, out Color color))
        {
            return color;
        }

        // Try partial match
        foreach (var kvp in colorDict)
        {
            if (speakerId.Contains(kvp.Key) || kvp.Key.Contains(speakerId))
            {
                return kvp.Value;
            }
        }

        return defaultTextColor;
    }

    private Sprite GetSpeakerIcon(string speakerId)
    {
        if (speakerIcons.TryGetValue(speakerId, out Sprite icon) && icon != null)
        {
            return icon;
        }

        // Try partial match
        foreach (var kvp in speakerIcons)
        {
            if ((speakerId.Contains(kvp.Key) || kvp.Key.Contains(speakerId)) && kvp.Value != null)
            {
                return kvp.Value;
            }
        }

        return defaultIcon;
    }

    private float GetSubtitleFontSize()
    {
        return currentTextSizeSetting switch
        {
            0 => Mathf.Max(smallFontSize, minFontSize),
            1 => Mathf.Max(mediumFontSize, minFontSize),
            2 => Mathf.Max(largeFontSize, minFontSize),
            _ => Mathf.Max(mediumFontSize, minFontSize)
        };
    }

    private void ApplyTextSize(int sizeSetting)
    {
        currentTextSizeSetting = sizeSetting;
        float fontSize = GetSubtitleFontSize();

        if (subtitleText != null)
        {
            subtitleText.fontSize = fontSize;
        }

        if (speakerNameText != null)
        {
            speakerNameText.fontSize = fontSize * speakerNameScale;
        }

        // Adjust panel size based on text size
        if (backgroundPanel != null)
        {
            float heightMultiplier = sizeSetting switch
            {
                0 => 1f,
                1 => 1.2f,
                2 => 1.5f,
                _ => 1.2f
            };

            var bgRect = backgroundPanel.GetComponent<RectTransform>();
            if (bgRect != null)
            {
                bgRect.sizeDelta = new Vector2(800, 150 * heightMultiplier);
            }
        }
    }

    private bool AreSubtitlesEnabled()
    {
        if (SettingsManager.Instance != null)
        {
            return SettingsManager.Instance.SubtitlesEnabled;
        }
        return true; // Default to enabled
    }

    private void UpdateVisibility()
    {
        if (!AreSubtitlesEnabled())
        {
            HideSubtitle();
            ClearQueue();
        }
    }

    #endregion

    #region Event Handlers

    private void OnSpeakerChanged(SpeakerChangedEvent e)
    {
        // When speaker changes, we might want to update the subtitle display
        if (string.IsNullOrEmpty(e.SpeakerId))
        {
            // Speaker finished, could trigger subtitle fade
        }
    }

    private void OnSubtitleText(SubtitleTextEvent e)
    {
        ShowSubtitle(e.SpeakerId, GetSpeakerDisplayName(e.SpeakerId), e.Text, e.Duration);
    }

    private string GetSpeakerDisplayName(string speakerId)
    {
        // Convert internal IDs to display names
        return speakerId switch
        {
            "Narrator" => "Narrator",
            "Homeless" or "HomelessNPC" => "Homeless Man",
            "Criminal" or "CriminalNPC" => "Stranger",
            "OldLady" or "OldLadyNPC" => "Old Lady",
            "Pedestrian" or "PedestrianNPC" => "Passerby",
            "BusDriver" or "BusDriverNPC" => "Bus Driver",
            _ => speakerId
        };
    }

    private void OnSubtitlesSettingChanged(bool enabled)
    {
        UpdateVisibility();
    }

    private void OnSubtitleSizeChanged(int size)
    {
        // Update current subtitle if showing
        if (subtitleText != null && isShowing)
        {
            subtitleText.fontSize = GetSubtitleFontSize();
        }
    }

    #endregion
}

/// <summary>
/// Event for displaying subtitle text.
/// Published by NPC dialogue systems.
/// </summary>
public struct SubtitleTextEvent
{
    public string SpeakerId;
    public string Text;
    public float Duration;
}
