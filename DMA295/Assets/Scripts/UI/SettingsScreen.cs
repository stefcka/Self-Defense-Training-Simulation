using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// UI controller for the settings screen.
/// Can be used in both MainMenu and PauseMenu contexts.
///
/// Per issue #67:
/// "All settings persist via PlayerPrefs or equivalent.
/// Acceptance criteria: all settings function correctly,
/// changes take effect immediately, racial content toggle
/// includes a clear, respectful explanation."
/// </summary>
public class SettingsScreen : MonoBehaviour
{
    [Header("Volume Controls")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TextMeshProUGUI masterVolumeLabel;
    [SerializeField] private Slider dialogueVolumeSlider;
    [SerializeField] private TextMeshProUGUI dialogueVolumeLabel;
    [SerializeField] private Slider ambientVolumeSlider;
    [SerializeField] private TextMeshProUGUI ambientVolumeLabel;

    [Header("Subtitle Controls")]
    [SerializeField] private Toggle subtitlesToggle;
    [SerializeField] private TMP_Dropdown subtitleSizeDropdown;
    [SerializeField] private GameObject subtitleSizeContainer; // Hidden when subtitles disabled

    [Header("Accessibility Controls")]
    [SerializeField] private TMP_Dropdown handDominanceDropdown;
    [SerializeField] private Toggle comfortVignetteToggle;

    [Header("Content Controls")]
    [SerializeField] private Toggle racialContentToggle;
    [SerializeField] private Button racialContentInfoButton;
    [SerializeField] private GameObject racialContentInfoPanel;
    [SerializeField] private TextMeshProUGUI racialContentExplanationText;
    [SerializeField] private Button closeInfoPanelButton;

    [Header("Navigation")]
    [SerializeField] private Button backButton;
    [SerializeField] private Button resetDefaultsButton;

    // Events
    public event Action OnBackPressed;
    public event Action OnSettingsChanged;

    private bool isInitialized = false;

    private void Start()
    {
        // Auto-find UI components if not assigned
        FindUIComponentsIfNeeded();
        InitializeUI();
    }

    private void FindUIComponentsIfNeeded()
    {
        // Find sliders
        var allSliders = GetComponentsInChildren<Slider>(true);
        foreach (var slider in allSliders)
        {
            string name = slider.gameObject.name.ToLower();
            if (masterVolumeSlider == null && name.Contains("master"))
                masterVolumeSlider = slider;
            else if (dialogueVolumeSlider == null && (name.Contains("dialogue") || name.Contains("narrator")))
                dialogueVolumeSlider = slider;
            else if (ambientVolumeSlider == null && name.Contains("ambient"))
                ambientVolumeSlider = slider;
        }

        // Find volume labels (next to sliders)
        var allText = GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var txt in allText)
        {
            string name = txt.gameObject.name.ToLower();
            if (masterVolumeLabel == null && name.Contains("master") && name.Contains("label"))
                masterVolumeLabel = txt;
            else if (dialogueVolumeLabel == null && (name.Contains("dialogue") || name.Contains("narrator")) && name.Contains("label"))
                dialogueVolumeLabel = txt;
            else if (ambientVolumeLabel == null && name.Contains("ambient") && name.Contains("label"))
                ambientVolumeLabel = txt;
            else if (racialContentExplanationText == null && name.Contains("racial") && name.Contains("explanation"))
                racialContentExplanationText = txt;
        }

        // Find toggles
        var allToggles = GetComponentsInChildren<Toggle>(true);
        foreach (var toggle in allToggles)
        {
            string name = toggle.gameObject.name.ToLower();
            if (subtitlesToggle == null && name.Contains("subtitle"))
                subtitlesToggle = toggle;
            else if (comfortVignetteToggle == null && (name.Contains("comfort") || name.Contains("vignette")))
                comfortVignetteToggle = toggle;
            else if (racialContentToggle == null && name.Contains("racial"))
                racialContentToggle = toggle;
        }

        // Find dropdowns
        var allDropdowns = GetComponentsInChildren<TMP_Dropdown>(true);
        foreach (var dropdown in allDropdowns)
        {
            string name = dropdown.gameObject.name.ToLower();
            if (subtitleSizeDropdown == null && name.Contains("subtitle") && name.Contains("size"))
                subtitleSizeDropdown = dropdown;
            else if (handDominanceDropdown == null && (name.Contains("hand") || name.Contains("dominance")))
                handDominanceDropdown = dropdown;
        }

        // Find buttons
        var allButtons = GetComponentsInChildren<Button>(true);
        foreach (var btn in allButtons)
        {
            string name = btn.gameObject.name.ToLower();
            if (backButton == null && (name.Contains("back") || name.Contains("close")))
                backButton = btn;
            else if (resetDefaultsButton == null && (name.Contains("reset") || name.Contains("default")))
                resetDefaultsButton = btn;
            else if (racialContentInfoButton == null && name.Contains("info") && name.Contains("racial"))
                racialContentInfoButton = btn;
            else if (closeInfoPanelButton == null && name.Contains("close") && name.Contains("info"))
                closeInfoPanelButton = btn;
        }

        // Find panels/containers
        var allTransforms = GetComponentsInChildren<Transform>(true);
        foreach (var t in allTransforms)
        {
            string name = t.gameObject.name.ToLower();
            if (subtitleSizeContainer == null && name.Contains("subtitle") && name.Contains("container"))
                subtitleSizeContainer = t.gameObject;
            else if (racialContentInfoPanel == null && name.Contains("racial") && name.Contains("info") && name.Contains("panel"))
                racialContentInfoPanel = t.gameObject;
        }

        Debug.Log($"[SettingsScreen] Auto-find complete - MasterSlider: {masterVolumeSlider != null}, " +
                  $"SubtitlesToggle: {subtitlesToggle != null}, BackButton: {backButton != null}");
    }

    private void OnEnable()
    {
        if (isInitialized)
        {
            RefreshUI();
        }
    }

    private void InitializeUI()
    {
        // Ensure SettingsManager exists
        if (SettingsManager.Instance == null)
        {
            Debug.LogWarning("[SettingsScreen] SettingsManager not found. Creating one.");
            var go = new GameObject("SettingsManager");
            go.AddComponent<SettingsManager>();
        }

        SetupVolumeControls();
        SetupSubtitleControls();
        SetupAccessibilityControls();
        SetupContentControls();
        SetupNavigationButtons();

        RefreshUI();
        isInitialized = true;
    }

    #region Setup

    private void SetupVolumeControls()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0f;
            masterVolumeSlider.maxValue = 1f;
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        }

        if (dialogueVolumeSlider != null)
        {
            dialogueVolumeSlider.minValue = 0f;
            dialogueVolumeSlider.maxValue = 1f;
            dialogueVolumeSlider.onValueChanged.AddListener(OnDialogueVolumeChanged);
        }

        if (ambientVolumeSlider != null)
        {
            ambientVolumeSlider.minValue = 0f;
            ambientVolumeSlider.maxValue = 1f;
            ambientVolumeSlider.onValueChanged.AddListener(OnAmbientVolumeChanged);
        }
    }

    private void SetupSubtitleControls()
    {
        if (subtitlesToggle != null)
        {
            subtitlesToggle.onValueChanged.AddListener(OnSubtitlesToggleChanged);
        }

        if (subtitleSizeDropdown != null)
        {
            subtitleSizeDropdown.ClearOptions();
            subtitleSizeDropdown.AddOptions(new System.Collections.Generic.List<string>
            {
                "Small",
                "Medium",
                "Large"
            });
            subtitleSizeDropdown.onValueChanged.AddListener(OnSubtitleSizeChanged);
        }
    }

    private void SetupAccessibilityControls()
    {
        if (handDominanceDropdown != null)
        {
            handDominanceDropdown.ClearOptions();
            handDominanceDropdown.AddOptions(new System.Collections.Generic.List<string>
            {
                "Left-Handed",
                "Right-Handed"
            });
            handDominanceDropdown.onValueChanged.AddListener(OnHandDominanceChanged);
        }

        if (comfortVignetteToggle != null)
        {
            comfortVignetteToggle.onValueChanged.AddListener(OnComfortVignetteChanged);
        }
    }

    private void SetupContentControls()
    {
        if (racialContentToggle != null)
        {
            racialContentToggle.onValueChanged.AddListener(OnRacialContentToggleChanged);
        }

        if (racialContentInfoButton != null)
        {
            racialContentInfoButton.onClick.AddListener(ShowRacialContentInfo);
        }

        if (closeInfoPanelButton != null)
        {
            closeInfoPanelButton.onClick.AddListener(HideRacialContentInfo);
        }

        // Set explanation text
        if (racialContentExplanationText != null && SettingsManager.Instance != null)
        {
            racialContentExplanationText.text = SettingsManager.Instance.GetRacialContentExplanation();
        }

        // Initially hide info panel
        if (racialContentInfoPanel != null)
        {
            racialContentInfoPanel.SetActive(false);
        }
    }

    private void SetupNavigationButtons()
    {
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackButtonPressed);
        }

        if (resetDefaultsButton != null)
        {
            resetDefaultsButton.onClick.AddListener(OnResetDefaultsPressed);
        }
    }

    #endregion

    #region Refresh UI

    /// <summary>
    /// Updates all UI elements to reflect current settings.
    /// </summary>
    public void RefreshUI()
    {
        if (SettingsManager.Instance == null) return;

        var settings = SettingsManager.Instance;

        // Volume sliders
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.SetValueWithoutNotify(settings.MasterVolume);
            UpdateVolumeLabel(masterVolumeLabel, settings.MasterVolume);
        }

        if (dialogueVolumeSlider != null)
        {
            dialogueVolumeSlider.SetValueWithoutNotify(settings.DialogueVolume);
            UpdateVolumeLabel(dialogueVolumeLabel, settings.DialogueVolume);
        }

        if (ambientVolumeSlider != null)
        {
            ambientVolumeSlider.SetValueWithoutNotify(settings.AmbientVolume);
            UpdateVolumeLabel(ambientVolumeLabel, settings.AmbientVolume);
        }

        // Subtitle controls
        if (subtitlesToggle != null)
        {
            subtitlesToggle.SetIsOnWithoutNotify(settings.SubtitlesEnabled);
        }

        if (subtitleSizeDropdown != null)
        {
            subtitleSizeDropdown.SetValueWithoutNotify(settings.SubtitleSize);
        }

        if (subtitleSizeContainer != null)
        {
            subtitleSizeContainer.SetActive(settings.SubtitlesEnabled);
        }

        // Accessibility controls
        if (handDominanceDropdown != null)
        {
            handDominanceDropdown.SetValueWithoutNotify(settings.HandDominance);
        }

        if (comfortVignetteToggle != null)
        {
            comfortVignetteToggle.SetIsOnWithoutNotify(settings.ComfortVignetteEnabled);
        }

        // Content controls
        if (racialContentToggle != null)
        {
            racialContentToggle.SetIsOnWithoutNotify(settings.RacialContentEnabled);
        }
    }

    private void UpdateVolumeLabel(TextMeshProUGUI label, float value)
    {
        if (label != null)
        {
            label.text = $"{Mathf.RoundToInt(value * 100)}%";
        }
    }

    #endregion

    #region Event Handlers

    private void OnMasterVolumeChanged(float value)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.MasterVolume = value;
            SettingsManager.Instance.SaveSettings();
            UpdateVolumeLabel(masterVolumeLabel, value);
            OnSettingsChanged?.Invoke();
        }
    }

    private void OnDialogueVolumeChanged(float value)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.DialogueVolume = value;
            SettingsManager.Instance.SaveSettings();
            UpdateVolumeLabel(dialogueVolumeLabel, value);
            OnSettingsChanged?.Invoke();
        }
    }

    private void OnAmbientVolumeChanged(float value)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.AmbientVolume = value;
            SettingsManager.Instance.SaveSettings();
            UpdateVolumeLabel(ambientVolumeLabel, value);
            OnSettingsChanged?.Invoke();
        }
    }

    private void OnSubtitlesToggleChanged(bool isOn)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.SubtitlesEnabled = isOn;
            SettingsManager.Instance.SaveSettings();

            // Show/hide subtitle size dropdown
            if (subtitleSizeContainer != null)
            {
                subtitleSizeContainer.SetActive(isOn);
            }

            OnSettingsChanged?.Invoke();
        }
    }

    private void OnSubtitleSizeChanged(int value)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.SubtitleSize = value;
            SettingsManager.Instance.SaveSettings();
            OnSettingsChanged?.Invoke();
        }
    }

    private void OnHandDominanceChanged(int value)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.HandDominance = value;
            SettingsManager.Instance.SaveSettings();
            OnSettingsChanged?.Invoke();
        }
    }

    private void OnComfortVignetteChanged(bool isOn)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.ComfortVignetteEnabled = isOn;
            SettingsManager.Instance.SaveSettings();
            OnSettingsChanged?.Invoke();
        }
    }

    private void OnRacialContentToggleChanged(bool isOn)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.RacialContentEnabled = isOn;
            SettingsManager.Instance.SaveSettings();
            OnSettingsChanged?.Invoke();
        }
    }

    private void ShowRacialContentInfo()
    {
        if (racialContentInfoPanel != null)
        {
            racialContentInfoPanel.SetActive(true);
        }
    }

    private void HideRacialContentInfo()
    {
        if (racialContentInfoPanel != null)
        {
            racialContentInfoPanel.SetActive(false);
        }
    }

    private void OnBackButtonPressed()
    {
        // Save settings when leaving
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.SaveSettings();
        }

        OnBackPressed?.Invoke();
    }

    private void OnResetDefaultsPressed()
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.ResetToDefaults();
            RefreshUI();
        }
    }

    #endregion
}
