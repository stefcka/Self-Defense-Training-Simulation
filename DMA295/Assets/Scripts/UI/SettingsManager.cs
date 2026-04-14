using UnityEngine;
using UnityEngine.Audio;
using System;

/// <summary>
/// Centralizes all game settings with PlayerPrefs persistence.
/// Used by both MainMenu and PauseMenu settings screens.
///
/// Per issue #67:
/// "Settings include: master volume, dialogue volume, ambient volume,
/// subtitle toggle, subtitle text size, hand dominance (left/right),
/// racial content toggle (with explanation text), and comfort vignette toggle."
/// </summary>
public class SettingsManager : MonoBehaviour
{
    private static SettingsManager _instance;
    public static SettingsManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<SettingsManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Default Values")]
    [SerializeField] private float defaultMasterVolume = 1f;
    [SerializeField] private float defaultDialogueVolume = 1f;
    [SerializeField] private float defaultAmbientVolume = 0.7f;
    [SerializeField] private bool defaultSubtitlesEnabled = true;
    [SerializeField] private int defaultSubtitleSize = 1; // Medium
    [SerializeField] private int defaultHandDominance = 1; // Right
    [SerializeField] private bool defaultRacialContentEnabled = true;
    [SerializeField] private bool defaultComfortVignetteEnabled = false;

    // PlayerPrefs keys
    private const string KEY_MASTER_VOLUME = "MasterVolume";
    private const string KEY_DIALOGUE_VOLUME = "DialogueVolume";
    private const string KEY_AMBIENT_VOLUME = "AmbientVolume";
    private const string KEY_SUBTITLES_ENABLED = "SubtitlesEnabled";
    private const string KEY_SUBTITLE_SIZE = "SubtitleSize";
    private const string KEY_HAND_DOMINANCE = "HandDominance";
    private const string KEY_RACIAL_CONTENT = "RacialContentEnabled";
    private const string KEY_COMFORT_VIGNETTE = "ComfortVignetteEnabled";

    // Cached values
    private float _masterVolume;
    private float _dialogueVolume;
    private float _ambientVolume;
    private bool _subtitlesEnabled;
    private int _subtitleSize;
    private int _handDominance;
    private bool _racialContentEnabled;
    private bool _comfortVignetteEnabled;

    // Events for settings changes
    public event Action<float> OnMasterVolumeChanged;
    public event Action<float> OnDialogueVolumeChanged;
    public event Action<float> OnAmbientVolumeChanged;
    public event Action<bool> OnSubtitlesEnabledChanged;
    public event Action<int> OnSubtitleSizeChanged;
    public event Action<int> OnHandDominanceChanged;
    public event Action<bool> OnRacialContentChanged;
    public event Action<bool> OnComfortVignetteChanged;

    // Public properties
    public float MasterVolume
    {
        get => _masterVolume;
        set
        {
            _masterVolume = Mathf.Clamp01(value);
            ApplyMasterVolume();
            OnMasterVolumeChanged?.Invoke(_masterVolume);
        }
    }

    public float DialogueVolume
    {
        get => _dialogueVolume;
        set
        {
            _dialogueVolume = Mathf.Clamp01(value);
            ApplyDialogueVolume();
            OnDialogueVolumeChanged?.Invoke(_dialogueVolume);
        }
    }

    public float AmbientVolume
    {
        get => _ambientVolume;
        set
        {
            _ambientVolume = Mathf.Clamp01(value);
            ApplyAmbientVolume();
            OnAmbientVolumeChanged?.Invoke(_ambientVolume);
        }
    }

    public bool SubtitlesEnabled
    {
        get => _subtitlesEnabled;
        set
        {
            _subtitlesEnabled = value;
            OnSubtitlesEnabledChanged?.Invoke(_subtitlesEnabled);
        }
    }

    public int SubtitleSize
    {
        get => _subtitleSize;
        set
        {
            _subtitleSize = Mathf.Clamp(value, 0, 2);
            OnSubtitleSizeChanged?.Invoke(_subtitleSize);
        }
    }

    public SubtitleSizeOption SubtitleSizeOption
    {
        get => (SubtitleSizeOption)_subtitleSize;
        set => SubtitleSize = (int)value;
    }

    public int HandDominance
    {
        get => _handDominance;
        set
        {
            _handDominance = Mathf.Clamp(value, 0, 1);
            OnHandDominanceChanged?.Invoke(_handDominance);
        }
    }

    public bool IsRightHanded => _handDominance == 1;
    public bool IsLeftHanded => _handDominance == 0;

    public bool RacialContentEnabled
    {
        get => _racialContentEnabled;
        set
        {
            _racialContentEnabled = value;
            OnRacialContentChanged?.Invoke(_racialContentEnabled);
        }
    }

    public bool ComfortVignetteEnabled
    {
        get => _comfortVignetteEnabled;
        set
        {
            _comfortVignetteEnabled = value;
            ApplyComfortVignette();
            OnComfortVignetteChanged?.Invoke(_comfortVignetteEnabled);
        }
    }

    private bool _initialized = false;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        Initialize();
    }

    /// <summary>
    /// Initialize settings. Called automatically in Awake, but can be called manually for EditMode tests.
    /// </summary>
    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        // Set defaults first (in case PlayerPrefs is empty)
        _masterVolume = defaultMasterVolume;
        _dialogueVolume = defaultDialogueVolume;
        _ambientVolume = defaultAmbientVolume;
        _subtitlesEnabled = defaultSubtitlesEnabled;
        _subtitleSize = defaultSubtitleSize;
        _handDominance = defaultHandDominance;
        _racialContentEnabled = defaultRacialContentEnabled;
        _comfortVignetteEnabled = defaultComfortVignetteEnabled;

        LoadSettings();
        ApplyAllSettings();
    }

    #region Load/Save

    /// <summary>
    /// Loads all settings from PlayerPrefs.
    /// </summary>
    public void LoadSettings()
    {
        _masterVolume = PlayerPrefs.GetFloat(KEY_MASTER_VOLUME, defaultMasterVolume);
        _dialogueVolume = PlayerPrefs.GetFloat(KEY_DIALOGUE_VOLUME, defaultDialogueVolume);
        _ambientVolume = PlayerPrefs.GetFloat(KEY_AMBIENT_VOLUME, defaultAmbientVolume);
        _subtitlesEnabled = PlayerPrefs.GetInt(KEY_SUBTITLES_ENABLED, defaultSubtitlesEnabled ? 1 : 0) == 1;
        _subtitleSize = PlayerPrefs.GetInt(KEY_SUBTITLE_SIZE, defaultSubtitleSize);
        _handDominance = PlayerPrefs.GetInt(KEY_HAND_DOMINANCE, defaultHandDominance);
        _racialContentEnabled = PlayerPrefs.GetInt(KEY_RACIAL_CONTENT, defaultRacialContentEnabled ? 1 : 0) == 1;
        _comfortVignetteEnabled = PlayerPrefs.GetInt(KEY_COMFORT_VIGNETTE, defaultComfortVignetteEnabled ? 1 : 0) == 1;

        Debug.Log("[SettingsManager] Settings loaded from PlayerPrefs.");
    }

    /// <summary>
    /// Saves all settings to PlayerPrefs.
    /// </summary>
    public void SaveSettings()
    {
        PlayerPrefs.SetFloat(KEY_MASTER_VOLUME, _masterVolume);
        PlayerPrefs.SetFloat(KEY_DIALOGUE_VOLUME, _dialogueVolume);
        PlayerPrefs.SetFloat(KEY_AMBIENT_VOLUME, _ambientVolume);
        PlayerPrefs.SetInt(KEY_SUBTITLES_ENABLED, _subtitlesEnabled ? 1 : 0);
        PlayerPrefs.SetInt(KEY_SUBTITLE_SIZE, _subtitleSize);
        PlayerPrefs.SetInt(KEY_HAND_DOMINANCE, _handDominance);
        PlayerPrefs.SetInt(KEY_RACIAL_CONTENT, _racialContentEnabled ? 1 : 0);
        PlayerPrefs.SetInt(KEY_COMFORT_VIGNETTE, _comfortVignetteEnabled ? 1 : 0);

        PlayerPrefs.Save();
        Debug.Log("[SettingsManager] Settings saved to PlayerPrefs.");
    }

    /// <summary>
    /// Resets all settings to default values.
    /// </summary>
    public void ResetToDefaults()
    {
        MasterVolume = defaultMasterVolume;
        DialogueVolume = defaultDialogueVolume;
        AmbientVolume = defaultAmbientVolume;
        SubtitlesEnabled = defaultSubtitlesEnabled;
        SubtitleSize = defaultSubtitleSize;
        HandDominance = defaultHandDominance;
        RacialContentEnabled = defaultRacialContentEnabled;
        ComfortVignetteEnabled = defaultComfortVignetteEnabled;

        SaveSettings();
        Debug.Log("[SettingsManager] Settings reset to defaults.");
    }

    #endregion

    #region Apply Settings

    private void ApplyAllSettings()
    {
        ApplyMasterVolume();
        ApplyDialogueVolume();
        ApplyAmbientVolume();
        ApplyComfortVignette();
    }

    private void ApplyMasterVolume()
    {
        // Apply to AudioListener for global volume
        AudioListener.volume = _masterVolume;

        // Also apply to AudioMixer if available
        if (audioMixer != null)
        {
            // Convert linear 0-1 to decibels (-80 to 0)
            float dB = _masterVolume > 0 ? Mathf.Log10(_masterVolume) * 20f : -80f;
            audioMixer.SetFloat("MasterVolume", dB);
        }
    }

    private void ApplyDialogueVolume()
    {
        if (audioMixer != null)
        {
            float dB = _dialogueVolume > 0 ? Mathf.Log10(_dialogueVolume) * 20f : -80f;
            audioMixer.SetFloat("DialogueVolume", dB);
        }

        // Notify AudioPriorityManager if available
        // (It will adjust NPC voice volumes accordingly)
    }

    private void ApplyAmbientVolume()
    {
        if (audioMixer != null)
        {
            float dB = _ambientVolume > 0 ? Mathf.Log10(_ambientVolume) * 20f : -80f;
            audioMixer.SetFloat("AmbientVolume", dB);
        }
    }

    private void ApplyComfortVignette()
    {
        // Find and configure comfort vignette effect
        // This would typically be on a post-processing volume or OVR component
        #if UNITY_ANDROID && !UNITY_EDITOR
        // Meta Quest comfort vignette via OVRManager
        // OVRManager.instance.settings.enableAdaptiveResolution = _comfortVignetteEnabled;
        #endif
    }

    #endregion

    #region Subtitle Size Helper

    /// <summary>
    /// Gets the font size for subtitles based on current setting.
    /// </summary>
    public float GetSubtitleFontSize()
    {
        return _subtitleSize switch
        {
            0 => 24f,  // Small
            1 => 32f,  // Medium
            2 => 42f,  // Large
            _ => 32f
        };
    }

    /// <summary>
    /// Gets the subtitle size name for UI display.
    /// </summary>
    public string GetSubtitleSizeName()
    {
        return _subtitleSize switch
        {
            0 => "Small",
            1 => "Medium",
            2 => "Large",
            _ => "Medium"
        };
    }

    #endregion

    #region Racial Content Explanation

    /// <summary>
    /// Gets the explanation text for the racial content toggle.
    /// </summary>
    public string GetRacialContentExplanation()
    {
        return "StandGuard VR includes scenarios that explore how bias and prejudice " +
               "can affect real-world encounters. These scenarios are designed to be " +
               "educational and promote awareness of how implicit bias influences behavior.\n\n" +
               "When enabled, some NPCs and scenarios will include racial diversity and " +
               "related training content. When disabled, scenarios will use neutral " +
               "character presentations.\n\n" +
               "This content was developed in consultation with subject matter experts " +
               "in de-escalation training and diversity education.";
    }

    #endregion

    private void OnApplicationPause(bool pauseStatus)
    {
        // Auto-save when app is backgrounded
        if (pauseStatus)
        {
            SaveSettings();
        }
    }

    private void OnApplicationQuit()
    {
        SaveSettings();
    }
}

/// <summary>
/// Subtitle size options.
/// </summary>
public enum SubtitleSizeOption
{
    Small = 0,
    Medium = 1,
    Large = 2
}
