using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// Content warning screen shown before scenario starts.
/// Per GDD: "Content warning screen displays before the scenario begins,
/// informing users about the confrontational content and providing options
/// to proceed, adjust settings, or exit."
/// </summary>
public class ContentWarningScreen : MonoBehaviour
{
    public static ContentWarningScreen Instance { get; private set; }

    [Header("UI Elements")]
    [SerializeField] private GameObject warningPanel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI warningBodyText;
    [SerializeField] private TextMeshProUGUI tipsText;

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button adjustSettingsButton;
    [SerializeField] private Button exitButton;

    [Header("Options")]
    [SerializeField] private Toggle dontShowAgainToggle;
    [SerializeField] private Toggle racialContentToggle;

    [Header("Settings")]
    [SerializeField] private bool showOnEveryStart = false;
    [SerializeField] private float fadeInDuration = 0.5f;

    private CanvasGroup canvasGroup;
    private Action onContinueCallback;
    private bool isShowing = false;

    private const string PREF_DONT_SHOW_WARNING = "DontShowContentWarning";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        canvasGroup = warningPanel?.GetComponent<CanvasGroup>();
        if (canvasGroup == null && warningPanel != null)
        {
            canvasGroup = warningPanel.AddComponent<CanvasGroup>();
        }
    }

    private void Start()
    {
        // Auto-find UI components if not assigned
        FindUIComponentsIfNeeded();

        SetupButtons();
        SetupToggles();
        SetupWarningText();

        // Add colliders for hand/controller raycast interaction
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            UIColliderSetup.SetupCollidersInCanvas(canvas);
        }

        // Hide by default
        if (warningPanel != null)
        {
            warningPanel.SetActive(false);
        }
    }

    private void FindUIComponentsIfNeeded()
    {
        // Find warning panel
        if (warningPanel == null)
        {
            warningPanel = FindChildByName("WarningPanel") ?? FindChildByName("ContentWarningPanel");
        }

        // Find text components
        var allText = GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var txt in allText)
        {
            string name = txt.gameObject.name.ToLower();
            if (titleText == null && name.Contains("title"))
                titleText = txt;
            else if (warningBodyText == null && (name.Contains("body") || name.Contains("warning") && name.Contains("text")))
                warningBodyText = txt;
            else if (tipsText == null && name.Contains("tip"))
                tipsText = txt;
        }

        // Find buttons
        var allButtons = GetComponentsInChildren<Button>(true);
        foreach (var btn in allButtons)
        {
            string name = btn.gameObject.name.ToLower();
            if (continueButton == null && name.Contains("continue"))
                continueButton = btn;
            else if (adjustSettingsButton == null && (name.Contains("setting") || name.Contains("adjust")))
                adjustSettingsButton = btn;
            else if (exitButton == null && (name.Contains("exit") || name.Contains("back") || name.Contains("cancel")))
                exitButton = btn;
        }

        // Find toggles
        var allToggles = GetComponentsInChildren<Toggle>(true);
        foreach (var toggle in allToggles)
        {
            string name = toggle.gameObject.name.ToLower();
            if (dontShowAgainToggle == null && (name.Contains("dont") || name.Contains("show")))
                dontShowAgainToggle = toggle;
            else if (racialContentToggle == null && name.Contains("racial"))
                racialContentToggle = toggle;
        }

        Debug.Log($"[ContentWarningScreen] Auto-find complete - Panel: {warningPanel != null}, " +
                  $"Continue: {continueButton != null}, Exit: {exitButton != null}");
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

    private void SetupButtons()
    {
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinuePressed);
        }

        if (adjustSettingsButton != null)
        {
            adjustSettingsButton.onClick.AddListener(OnAdjustSettingsPressed);
        }

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(OnExitPressed);
        }
    }

    private void SetupToggles()
    {
        if (dontShowAgainToggle != null)
        {
            dontShowAgainToggle.isOn = PlayerPrefs.GetInt(PREF_DONT_SHOW_WARNING, 0) == 1;
            dontShowAgainToggle.onValueChanged.AddListener(OnDontShowAgainChanged);
        }

        if (racialContentToggle != null)
        {
            racialContentToggle.isOn = PlayerPrefs.GetInt("RacialContent", 1) == 1;
            racialContentToggle.onValueChanged.AddListener(OnRacialContentChanged);
        }
    }

    private void SetupWarningText()
    {
        if (titleText != null)
        {
            titleText.text = "Content Warning";
        }

        if (warningBodyText != null)
        {
            warningBodyText.text =
                "This scenario contains realistic confrontational situations including:\n\n" +
                "• Verbal confrontation and aggressive language\n" +
                "• Simulated physical threat\n" +
                "• Potential for intense emotional responses\n" +
                "• Stress-inducing audiovisual effects\n\n" +
                "This training is designed to help you recognize and respond to " +
                "potentially dangerous situations. If you experience significant " +
                "distress, please remove the headset and take a break.\n\n" +
                "Your safety and well-being are important. " +
                "There is no failure in stepping away.";
        }

        if (tipsText != null)
        {
            tipsText.text =
                "Tips for a safe experience:\n" +
                "• Clear your play space of obstacles\n" +
                "• Have a clear exit from your VR area\n" +
                "• Remove the headset if you feel overwhelmed\n" +
                "• Take breaks as needed";
        }
    }

    /// <summary>
    /// Shows the content warning screen.
    /// </summary>
    /// <param name="onContinue">Callback when user chooses to continue.</param>
    /// <returns>True if warning was shown, false if skipped due to user preference.</returns>
    public bool Show(Action onContinue = null)
    {
        // Check if user opted to skip
        if (!showOnEveryStart && PlayerPrefs.GetInt(PREF_DONT_SHOW_WARNING, 0) == 1)
        {
            onContinue?.Invoke();
            return false;
        }

        onContinueCallback = onContinue;
        isShowing = true;

        if (warningPanel != null)
        {
            warningPanel.SetActive(true);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                StartCoroutine(FadeIn());
            }
        }

        EventBus.Publish(new ContentWarningShownEvent());
        return true;
    }

    /// <summary>
    /// Hides the content warning screen.
    /// </summary>
    public void Hide()
    {
        isShowing = false;

        if (warningPanel != null)
        {
            warningPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Forces the warning to show regardless of user preference.
    /// </summary>
    public void ForceShow(Action onContinue = null)
    {
        onContinueCallback = onContinue;
        isShowing = true;

        if (warningPanel != null)
        {
            warningPanel.SetActive(true);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                StartCoroutine(FadeIn());
            }
        }

        EventBus.Publish(new ContentWarningShownEvent());
    }

    private System.Collections.IEnumerator FadeIn()
    {
        float elapsed = 0f;

        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            }
            yield return null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }
    }

    private void OnContinuePressed()
    {
        Hide();

        EventBus.Publish(new ContentWarningAcceptedEvent
        {
            RacialContentEnabled = racialContentToggle?.isOn ?? true
        });

        onContinueCallback?.Invoke();
        onContinueCallback = null;
    }

    private void OnAdjustSettingsPressed()
    {
        // Open settings panel
        if (MainMenuManager.Instance != null)
        {
            MainMenuManager.Instance.OpenSettings();
        }

        EventBus.Publish(new ContentWarningSettingsOpenedEvent());
    }

    private void OnExitPressed()
    {
        Hide();

        EventBus.Publish(new ContentWarningDeclinedEvent());

        // Return to main menu
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadMainMenu();
        }
    }

    private void OnDontShowAgainChanged(bool value)
    {
        PlayerPrefs.SetInt(PREF_DONT_SHOW_WARNING, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void OnRacialContentChanged(bool value)
    {
        PlayerPrefs.SetInt("RacialContent", value ? 1 : 0);
        PlayerPrefs.Save();

        EventBus.Publish(new RacialContentSettingChangedEvent { Enabled = value });
    }

    /// <summary>
    /// Resets the "don't show again" preference.
    /// </summary>
    public void ResetDontShowPreference()
    {
        PlayerPrefs.SetInt(PREF_DONT_SHOW_WARNING, 0);
        PlayerPrefs.Save();

        if (dontShowAgainToggle != null)
        {
            dontShowAgainToggle.isOn = false;
        }
    }

    public bool IsShowing => isShowing;
}

#region Events

public struct ContentWarningShownEvent { }

public struct ContentWarningAcceptedEvent
{
    public bool RacialContentEnabled;
}

public struct ContentWarningDeclinedEvent { }

public struct ContentWarningSettingsOpenedEvent { }

public struct RacialContentSettingChangedEvent
{
    public bool Enabled;
}

#endregion
