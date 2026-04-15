using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Pause menu activated by looking at open palm for 2 seconds.
///
/// Per TDD Section 7.7:
/// "The pause menu activates when the player looks at their open palm for 2 seconds.
/// A radial progress ring fills around the palm during the 2-second gaze,
/// preventing accidental activation."
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance { get; private set; }

    [Header("Activation Settings")]
    [SerializeField] private float activationTime = 2f;
    [SerializeField] private float palmGazeAngle = 30f;

    [Header("UI References")]
    [SerializeField] private Canvas pauseMenuCanvas;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private Image progressRing;

    [Header("Menu Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button tutorialsButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Settings Panel")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider narratorVolumeSlider;
    [SerializeField] private Toggle subtitlesToggle;
    [SerializeField] private Toggle racialContentToggle;

    [Header("State")]
    [SerializeField] private bool isPaused = false;
    [SerializeField] private float activationProgress = 0f;
    [SerializeField] private bool isLookingAtPalm = false;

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

        // Setup button listeners
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (tutorialsButton != null) tutorialsButton.onClick.AddListener(GoToTutorials);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);

        // Load settings
        LoadSettings();

        // Initially hidden
        HideMenu();
    }

    private void FindUIComponentsIfNeeded()
    {
        // Find the canvas first
        if (pauseMenuCanvas == null)
        {
            pauseMenuCanvas = GetComponentInChildren<Canvas>(true);
            if (pauseMenuCanvas == null)
            {
                pauseMenuCanvas = GetComponent<Canvas>();
            }
        }

        // Find panels by searching children or by name
        if (menuPanel == null)
        {
            menuPanel = FindChildByName("MenuPanel") ?? FindChildByName("PauseMenuPanel");
        }

        if (settingsPanel == null)
        {
            settingsPanel = FindChildByName("SettingsPanel") ?? FindChildByName("PauseSettingsPanel");
        }

        // Find progress ring
        if (progressRing == null)
        {
            var images = GetComponentsInChildren<Image>(true);
            foreach (var img in images)
            {
                if (img.gameObject.name.Contains("Progress") || img.gameObject.name.Contains("Ring"))
                {
                    if (img.type == Image.Type.Filled)
                    {
                        progressRing = img;
                        break;
                    }
                }
            }
        }

        // Find menu buttons
        FindButtonsInPanel(menuPanel);

        // Find settings panel components
        FindSettingsComponents();

        // Log warning if critical elements are missing
        if (pauseMenuCanvas == null || menuPanel == null || resumeButton == null)
        {
            Debug.LogWarning("[PauseMenu] UI elements not found! Run 'Tools > StandGuard > Generate Pause Menu UI' in the Editor to create them.");
        }

        Debug.Log($"[PauseMenu] Auto-find complete - Canvas: {pauseMenuCanvas != null}, MenuPanel: {menuPanel != null}, " +
                  $"SettingsPanel: {settingsPanel != null}, Resume: {resumeButton != null}, Settings: {settingsButton != null}");
    }

    private GameObject FindChildByName(string name)
    {
        // Search in children first (includes inactive)
        var transforms = GetComponentsInChildren<Transform>(true);
        foreach (var t in transforms)
        {
            if (t.gameObject.name == name)
            {
                return t.gameObject;
            }
        }

        // Fallback to GameObject.Find (active only)
        return GameObject.Find(name);
    }

    private void FindButtonsInPanel(GameObject panel)
    {
        if (panel == null)
        {
            // Search all buttons in this object's hierarchy
            var allButtons = GetComponentsInChildren<Button>(true);
            foreach (var btn in allButtons)
            {
                AssignButtonByName(btn);
            }
            return;
        }

        var buttons = panel.GetComponentsInChildren<Button>(true);
        foreach (var btn in buttons)
        {
            AssignButtonByName(btn);
        }
    }

    private void AssignButtonByName(Button btn)
    {
        string name = btn.gameObject.name;

        if (resumeButton == null && (name.Contains("Resume") || name == "ResumeButton"))
            resumeButton = btn;
        else if (restartButton == null && (name.Contains("Restart") || name == "RestartButton"))
            restartButton = btn;
        else if (tutorialsButton == null && (name.Contains("Tutorial") || name == "TutorialsButton"))
            tutorialsButton = btn;
        else if (settingsButton == null && (name.Contains("Settings") || name == "SettingsButton"))
            settingsButton = btn;
        else if (quitButton == null && (name.Contains("Quit") || name.Contains("Exit") || name == "QuitButton"))
            quitButton = btn;
    }

    private void FindSettingsComponents()
    {
        GameObject searchRoot = settingsPanel != null ? settingsPanel : gameObject;

        // Find sliders
        var sliders = searchRoot.GetComponentsInChildren<Slider>(true);
        foreach (var slider in sliders)
        {
            string name = slider.gameObject.name;
            if (masterVolumeSlider == null && (name.Contains("Master") || name.Contains("Volume")))
                masterVolumeSlider = slider;
            else if (narratorVolumeSlider == null && (name.Contains("Narrator") || name.Contains("Dialogue")))
                narratorVolumeSlider = slider;
        }

        // Find toggles
        var toggles = searchRoot.GetComponentsInChildren<Toggle>(true);
        foreach (var toggle in toggles)
        {
            string name = toggle.gameObject.name;
            if (subtitlesToggle == null && name.Contains("Subtitle"))
                subtitlesToggle = toggle;
            else if (racialContentToggle == null && (name.Contains("Racial") || name.Contains("Content")))
                racialContentToggle = toggle;
        }
    }

    private void Update()
    {
        if (isPaused)
        {
            UpdateMenuInteraction();
            return;
        }

        // Check for palm gaze activation
        CheckPalmGaze();
    }

    private void CheckPalmGaze()
    {
        var handState = HandTrackingState.Instance;
        var headTransform = handState?.HeadTransform;

        if (handState == null || headTransform == null)
        {
            ResetActivation();
            return;
        }

        // Check if looking at either open palm
        isLookingAtPalm = false;

        if (IsLookingAtOpenPalm(handState.Left, headTransform) ||
            IsLookingAtOpenPalm(handState.Right, headTransform))
        {
            isLookingAtPalm = true;
            activationProgress += Time.deltaTime;

            // Update progress ring
            if (progressRing != null)
            {
                progressRing.fillAmount = activationProgress / activationTime;
                progressRing.gameObject.SetActive(true);

                // Position at palm
                var activePalm = handState.Left.IsOpenPalm ? handState.Left : handState.Right;
                progressRing.transform.position = activePalm.PalmPosition;
                progressRing.transform.LookAt(headTransform);
            }

            // Check for activation
            if (activationProgress >= activationTime)
            {
                ShowMenu();
            }
        }
        else
        {
            ResetActivation();
        }
    }

    private bool IsLookingAtOpenPalm(HandState hand, Transform headTransform)
    {
        if (!hand.IsTracked || !hand.IsOpenPalm)
            return false;

        // Check if palm is facing toward head
        float palmFaceAngle = Vector3.Angle(-hand.PalmNormal, headTransform.forward);
        if (palmFaceAngle > 90f)
            return false;

        // Check if head is looking at palm
        Vector3 toPalm = (hand.PalmPosition - headTransform.position).normalized;
        float gazeAngle = Vector3.Angle(headTransform.forward, toPalm);

        return gazeAngle <= palmGazeAngle;
    }

    private void ResetActivation()
    {
        activationProgress = 0f;
        isLookingAtPalm = false;

        if (progressRing != null)
        {
            progressRing.fillAmount = 0f;
            progressRing.gameObject.SetActive(false);
        }
    }

    private void UpdateMenuInteraction()
    {
        // Handle pointing at menu buttons
        if (GestureRecognizer.Instance != null && GestureRecognizer.Instance.IsPointing)
        {
            Ray pointRay = GestureRecognizer.Instance.GetPointingRay();

            if (Physics.Raycast(pointRay, out RaycastHit hit, 2f))
            {
                var button = hit.collider.GetComponent<Button>();
                if (button != null)
                {
                    // Highlight button
                    button.Select();

                    // Check for pinch to click
                    var handState = HandTrackingState.Instance;
                    if (handState != null && (handState.Left.IsPinching || handState.Right.IsPinching))
                    {
                        button.onClick.Invoke();
                    }
                }
            }
        }
    }

    #region Menu Actions

    public void ShowMenu()
    {
        isPaused = true;
        ResetActivation();

        if (pauseMenuCanvas != null)
            pauseMenuCanvas.gameObject.SetActive(true);

        if (menuPanel != null)
            menuPanel.SetActive(true);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        // Position in front of player
        PositionMenuInFront();

        // Pause game
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PauseGame();
        }

        EventBus.Publish(new PauseMenuOpenedEvent());
    }

    public void HideMenu()
    {
        isPaused = false;

        if (pauseMenuCanvas != null)
            pauseMenuCanvas.gameObject.SetActive(false);

        if (progressRing != null)
            progressRing.gameObject.SetActive(false);

        EventBus.Publish(new PauseMenuClosedEvent());
    }

    private void PositionMenuInFront()
    {
        var headTransform = HandTrackingState.Instance?.HeadTransform;
        if (headTransform == null)
            headTransform = Camera.main?.transform;

        if (headTransform != null && pauseMenuCanvas != null)
        {
            Vector3 forward = headTransform.forward;
            forward.y = 0;
            forward.Normalize();

            pauseMenuCanvas.transform.position = headTransform.position + forward * 1.5f;
            pauseMenuCanvas.transform.LookAt(headTransform);
            pauseMenuCanvas.transform.Rotate(0, 180, 0);
        }
    }

    public void Resume()
    {
        HideMenu();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
        }
    }

    public void Restart()
    {
        HideMenu();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
            GameManager.Instance.LoadBusStopScenario();
        }
    }

    public void GoToTutorials()
    {
        HideMenu();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
            GameManager.Instance.LoadTutorialHub();
        }
    }

    public void OpenSettings()
    {
        if (menuPanel != null)
            menuPanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        SaveSettings();

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (menuPanel != null)
            menuPanel.SetActive(true);
    }

    public void Quit()
    {
        HideMenu();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
            GameManager.Instance.LoadMainMenu();
        }
    }

    #endregion

    #region Settings

    private void LoadSettings()
    {
        if (masterVolumeSlider != null)
            masterVolumeSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f);

        if (narratorVolumeSlider != null)
            narratorVolumeSlider.value = PlayerPrefs.GetFloat("NarratorVolume", 1f);

        if (subtitlesToggle != null)
            subtitlesToggle.isOn = PlayerPrefs.GetInt("Subtitles", 1) == 1;

        if (racialContentToggle != null)
            racialContentToggle.isOn = PlayerPrefs.GetInt("RacialContent", 1) == 1;
    }

    private void SaveSettings()
    {
        if (masterVolumeSlider != null)
            PlayerPrefs.SetFloat("MasterVolume", masterVolumeSlider.value);

        if (narratorVolumeSlider != null)
            PlayerPrefs.SetFloat("NarratorVolume", narratorVolumeSlider.value);

        if (subtitlesToggle != null)
            PlayerPrefs.SetInt("Subtitles", subtitlesToggle.isOn ? 1 : 0);

        if (racialContentToggle != null)
            PlayerPrefs.SetInt("RacialContent", racialContentToggle.isOn ? 1 : 0);

        PlayerPrefs.Save();
    }

    #endregion
}
