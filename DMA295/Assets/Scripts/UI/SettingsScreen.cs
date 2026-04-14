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
        InitializeUI();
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
