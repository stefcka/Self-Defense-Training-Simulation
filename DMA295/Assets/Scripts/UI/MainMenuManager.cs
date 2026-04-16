using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages the main menu scene.
///
/// Per TDD Section 2.1:
/// "Entry point after the Game Manager initializes. Presents the main menu:
/// Start Scenario, Tutorials, Training Modules, Settings, Quit.
/// Performs the play space size check on first load."
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    public static MainMenuManager Instance { get; private set; }

    [Header("Menu Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject playSpaceWarningPanel;

    [Header("Main Menu Buttons")]
    [SerializeField] private Button startScenarioButton;
    [SerializeField] private Button tutorialsButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Play Space Warning")]
    [SerializeField] private TextMeshProUGUI warningText;
    [SerializeField] private Button continueAnywayButton;
    [SerializeField] private Button dismissWarningButton;

    [Header("Settings")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider narratorVolumeSlider;
    [SerializeField] private Toggle subtitlesToggle;
    [SerializeField] private Toggle racialContentToggle;
    [SerializeField] private TMP_Dropdown handDominanceDropdown;
    [SerializeField] private Button backButton;

    [Header("Play Space Requirements")]
    [SerializeField] private float minPlaySpaceWidth = 3f;  // 3m = ~10ft
    [SerializeField] private float minPlaySpaceDepth = 3f;

    [Header("State")]
    [SerializeField] private bool playSpaceValid = false;
    [SerializeField] private bool warningDismissed = false;

    [Header("Canvas Alignment")]
    [SerializeField] private float canvasDistance = 2f;
    [SerializeField] private float canvasHeight = 1.5f;
    [SerializeField] private bool alignCanvasToPlayer = true;

    private void Awake()
    {
        Debug.Log("======== [MainMenuManager] AWAKE CALLED ========");
        Debug.Log($"[MainMenuManager] Time: {System.DateTime.Now}");

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Debug.Log("[MainMenuManager] Instance set successfully");
    }

    private void FindButtonsIfNeeded()
    {
        // Find the canvas first - panels are children of the canvas
        Canvas canvas = FindAnyObjectByType<Canvas>();

        // Find panels - use GetComponentsInChildren to find inactive panels
        if (canvas != null)
        {
            var allPanels = canvas.GetComponentsInChildren<RectTransform>(true);
            foreach (var panel in allPanels)
            {
                if (panel.gameObject.name == "PlaySpaceWarningPanel" && playSpaceWarningPanel == null)
                {
                    playSpaceWarningPanel = panel.gameObject;
                    Debug.Log("[MainMenuManager] Found PlaySpaceWarningPanel via canvas search");
                }
                else if (panel.gameObject.name == "MainPanel" && mainPanel == null)
                {
                    mainPanel = panel.gameObject;
                    Debug.Log("[MainMenuManager] Found MainPanel via canvas search");
                }
                else if (panel.gameObject.name == "SettingsPanel" && settingsPanel == null)
                {
                    settingsPanel = panel.gameObject;
                    Debug.Log("[MainMenuManager] Found SettingsPanel via canvas search");
                }
            }
        }

        // Fallback to GameObject.Find for active panels
        if (playSpaceWarningPanel == null)
        {
            var panel = GameObject.Find("PlaySpaceWarningPanel");
            if (panel != null) playSpaceWarningPanel = panel;
        }

        if (mainPanel == null)
        {
            var panel = GameObject.Find("MainPanel");
            if (panel != null) mainPanel = panel;
        }

        if (settingsPanel == null)
        {
            var panel = GameObject.Find("SettingsPanel");
            if (panel != null) settingsPanel = panel;
        }

        Debug.Log($"[MainMenuManager] Panels found - Main: {mainPanel != null}, Settings: {settingsPanel != null}, Warning: {playSpaceWarningPanel != null}");

        // Find warning text within the warning panel (works with inactive)
        if (warningText == null && playSpaceWarningPanel != null)
        {
            var textComponents = playSpaceWarningPanel.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
            foreach (var tmp in textComponents)
            {
                if (tmp.gameObject.name == "WarningText")
                {
                    warningText = tmp;
                    Debug.Log("[MainMenuManager] Found WarningText in panel children");
                    break;
                }
            }
        }

        // Fallback for warning text
        if (warningText == null)
        {
            var textObj = GameObject.Find("WarningText");
            if (textObj != null)
            {
                warningText = textObj.GetComponent<TMPro.TextMeshProUGUI>();
                Debug.Log($"[MainMenuManager] Found WarningText via Find: {warningText != null}");
            }
        }

        // Find warning panel buttons - these are in an inactive panel so we need to search differently
        if (playSpaceWarningPanel != null)
        {
            if (continueAnywayButton == null)
            {
                // Search within the warning panel (works even when inactive)
                var buttons = playSpaceWarningPanel.GetComponentsInChildren<Button>(true);
                foreach (var btn in buttons)
                {
                    if (btn.gameObject.name == "ContinueAnywayButton")
                    {
                        continueAnywayButton = btn;
                        Debug.Log("[MainMenuManager] Found ContinueAnywayButton in panel children");
                    }
                    else if (btn.gameObject.name == "DismissWarningButton")
                    {
                        dismissWarningButton = btn;
                        Debug.Log("[MainMenuManager] Found DismissWarningButton in panel children");
                    }
                }
            }
        }

        // Fallback to GameObject.Find if panel search didn't work
        if (continueAnywayButton == null)
        {
            var btn = GameObject.Find("ContinueAnywayButton");
            if (btn != null) continueAnywayButton = btn.GetComponent<Button>();
        }

        if (dismissWarningButton == null)
        {
            var btn = GameObject.Find("DismissWarningButton");
            if (btn != null) dismissWarningButton = btn.GetComponent<Button>();
        }

        // Find main panel buttons (main panel is active, so GameObject.Find works)
        if (mainPanel != null)
        {
            var mainButtons = mainPanel.GetComponentsInChildren<Button>(true);
            foreach (var btn in mainButtons)
            {
                switch (btn.gameObject.name)
                {
                    case "StartScenarioButton":
                        if (startScenarioButton == null) startScenarioButton = btn;
                        break;
                    case "TutorialsButton":
                        if (tutorialsButton == null) tutorialsButton = btn;
                        break;
                    case "SettingsButton":
                        if (settingsButton == null) settingsButton = btn;
                        break;
                    case "QuitButton":
                        if (quitButton == null) quitButton = btn;
                        break;
                }
            }
            Debug.Log($"[MainMenuManager] Main panel buttons - Start: {startScenarioButton != null}, Tutorials: {tutorialsButton != null}, Settings: {settingsButton != null}, Quit: {quitButton != null}");
        }

        // Find settings panel buttons (settings panel is INACTIVE, need includeInactive=true)
        if (settingsPanel != null)
        {
            var settingsButtons = settingsPanel.GetComponentsInChildren<Button>(true);
            foreach (var btn in settingsButtons)
            {
                if (btn.gameObject.name == "BackButton" && backButton == null)
                {
                    backButton = btn;
                    Debug.Log("[MainMenuManager] Found BackButton in settings panel children");
                }
            }

            // Also find sliders and toggles in settings panel
            if (masterVolumeSlider == null)
            {
                var sliders = settingsPanel.GetComponentsInChildren<Slider>(true);
                foreach (var slider in sliders)
                {
                    if (slider.gameObject.name == "MasterVolumeSlider") masterVolumeSlider = slider;
                    else if (slider.gameObject.name == "NarratorVolumeSlider") narratorVolumeSlider = slider;
                }
            }

            if (subtitlesToggle == null)
            {
                var toggles = settingsPanel.GetComponentsInChildren<Toggle>(true);
                foreach (var toggle in toggles)
                {
                    if (toggle.gameObject.name == "SubtitlesToggle") subtitlesToggle = toggle;
                    else if (toggle.gameObject.name == "RacialContentToggle") racialContentToggle = toggle;
                }
            }

            if (handDominanceDropdown == null)
            {
                var dropdowns = settingsPanel.GetComponentsInChildren<TMPro.TMP_Dropdown>(true);
                foreach (var dropdown in dropdowns)
                {
                    if (dropdown.gameObject.name == "HandDominanceDropdown") handDominanceDropdown = dropdown;
                }
            }

            Debug.Log($"[MainMenuManager] Settings panel - Back: {backButton != null}, MasterVol: {masterVolumeSlider != null}, Subtitles: {subtitlesToggle != null}");
        }

        // Fallback to GameObject.Find for any still missing buttons
        if (startScenarioButton == null)
        {
            var btn = GameObject.Find("StartScenarioButton");
            if (btn != null) startScenarioButton = btn.GetComponent<Button>();
        }
        if (tutorialsButton == null)
        {
            var btn = GameObject.Find("TutorialsButton");
            if (btn != null) tutorialsButton = btn.GetComponent<Button>();
        }
        if (settingsButton == null)
        {
            var btn = GameObject.Find("SettingsButton");
            if (btn != null) settingsButton = btn.GetComponent<Button>();
        }
        if (quitButton == null)
        {
            var btn = GameObject.Find("QuitButton");
            if (btn != null) quitButton = btn.GetComponent<Button>();
        }
        if (backButton == null)
        {
            var btn = GameObject.Find("BackButton");
            if (btn != null) backButton = btn.GetComponent<Button>();
        }

        Debug.Log($"[MainMenuManager] All buttons - Start: {startScenarioButton != null}, Settings: {settingsButton != null}, Quit: {quitButton != null}, Back: {backButton != null}");

        // Add colliders to all buttons for raycast interaction
        AddColliderToButton(continueAnywayButton);
        AddColliderToButton(dismissWarningButton);
        AddColliderToButton(startScenarioButton);
        AddColliderToButton(tutorialsButton);
        AddColliderToButton(settingsButton);
        AddColliderToButton(quitButton);
        AddColliderToButton(backButton);
    }

    private void AddColliderToButton(Button button)
    {
        if (button == null) return;
        if (button.GetComponent<BoxCollider>() != null) return;

        var rectTransform = button.GetComponent<RectTransform>();
        if (rectTransform == null) return;

        var collider = button.gameObject.AddComponent<BoxCollider>();
        Vector3 size = rectTransform.rect.size;
        collider.size = new Vector3(size.x, size.y, 10f); // Thicker for easier raycast
        collider.center = Vector3.zero;

        Debug.Log($"[MainMenuManager] Added collider to button: {button.name} (size: {size})");
    }

    private void Start()
    {
        // Align canvas to face the player
        if (alignCanvasToPlayer)
        {
            AlignCanvasToPlayer();
        }

        // Auto-find buttons if not assigned
        FindButtonsIfNeeded();

        // Setup button listeners
        if (startScenarioButton != null) startScenarioButton.onClick.AddListener(StartScenario);
        if (tutorialsButton != null) tutorialsButton.onClick.AddListener(GoToTutorials);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (backButton != null) backButton.onClick.AddListener(CloseSettings);
        if (continueAnywayButton != null) continueAnywayButton.onClick.AddListener(ContinueAnywayPressed);
        if (dismissWarningButton != null) dismissWarningButton.onClick.AddListener(DismissWarning);

        // Load settings
        LoadSettings();

        // Check play space - this may show warning panel
        bool warningShown = CheckPlaySpace();

        // Only show main panel if warning wasn't shown
        if (!warningShown)
        {
            ShowMainPanel();
        }

        // Run button verification test
        VerifyAllButtons();

        Debug.Log($"[MainMenuManager] Start complete - warningShown: {warningShown}, warningDismissed: {warningDismissed}");
    }

    /// <summary>
    /// Verifies all buttons are properly configured with listeners and colliders.
    /// Logs results to debug console.
    /// </summary>
    private void VerifyAllButtons()
    {
        Debug.Log("=== BUTTON VERIFICATION TEST ===");

        VerifyButton("ContinueAnywayButton", continueAnywayButton);
        VerifyButton("DismissWarningButton", dismissWarningButton);
        VerifyButton("StartScenarioButton", startScenarioButton);
        VerifyButton("TutorialsButton", tutorialsButton);
        VerifyButton("SettingsButton", settingsButton);
        VerifyButton("QuitButton", quitButton);
        VerifyButton("BackButton", backButton);

        Debug.Log("=== END BUTTON VERIFICATION ===");
    }

    private void VerifyButton(string name, Button button)
    {
        if (button == null)
        {
            Debug.LogError($"[BUTTON TEST] {name}: NOT FOUND");
            return;
        }

        bool hasCollider = button.GetComponent<BoxCollider>() != null;
        int listenerCount = button.onClick.GetPersistentEventCount();
        bool isInteractable = button.interactable;
        bool isActiveInHierarchy = button.gameObject.activeInHierarchy;

        // Check for runtime listeners (added via AddListener)
        // Note: GetPersistentEventCount only shows inspector-assigned listeners
        // Runtime listeners are always present if we added them in Start()

        string status = hasCollider && isInteractable ? "OK" : "ISSUE";

        Debug.Log($"[BUTTON TEST] {name}: {status} | " +
                  $"Collider: {hasCollider} | " +
                  $"Interactable: {isInteractable} | " +
                  $"Active: {isActiveInHierarchy} | " +
                  $"PersistentListeners: {listenerCount}");
    }

    /// <summary>
    /// Checks play space dimensions and shows warning if too small.
    /// </summary>
    /// <returns>True if warning panel was shown, false otherwise.</returns>
    private bool CheckPlaySpace()
    {
        // Check if warning was previously dismissed
        warningDismissed = PlayerPrefs.GetInt("PlaySpaceWarningDismissed", 0) == 1;

        Debug.Log($"[MainMenuManager] CheckPlaySpace - warningDismissed from PlayerPrefs: {warningDismissed}");

        // Try to get Guardian boundary dimensions
        #if UNITY_ANDROID && !UNITY_EDITOR
        Vector3 dimensions = Vector3.zero;

        try
        {
            if (OVRManager.boundary != null)
            {
                dimensions = OVRManager.boundary.GetDimensions(OVRBoundary.BoundaryType.PlayArea);
                Debug.Log($"[MainMenuManager] Play space dimensions: {dimensions.x:F2}m x {dimensions.z:F2}m (min: {minPlaySpaceWidth}m x {minPlaySpaceDepth}m)");
            }
            else
            {
                Debug.LogWarning("[MainMenuManager] OVRManager.boundary is null");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[MainMenuManager] Failed to get boundary dimensions: {e.Message}");
        }

        playSpaceValid = dimensions.x >= minPlaySpaceWidth && dimensions.z >= minPlaySpaceDepth;

        Debug.Log($"[MainMenuManager] playSpaceValid: {playSpaceValid}");

        if (!playSpaceValid && !warningDismissed)
        {
            ShowPlaySpaceWarning(dimensions);
            return true; // Warning was shown
        }

        return false; // Warning was not shown
        #else
        // In editor, assume valid
        playSpaceValid = true;
        return false;
        #endif
    }

    /// <summary>
    /// Resets the play space warning dismissal. Call this for testing.
    /// </summary>
    public void ResetPlaySpaceWarning()
    {
        PlayerPrefs.DeleteKey("PlaySpaceWarningDismissed");
        PlayerPrefs.Save();
        warningDismissed = false;
        Debug.Log("[MainMenuManager] Play space warning reset - will show again on next launch");
    }

    private void ShowPlaySpaceWarning(Vector3 dimensions)
    {
        Debug.Log($"[MainMenuManager] ShowPlaySpaceWarning called - dimensions: {dimensions}");

        // Hide other panels first, then show warning panel
        SetPanelActive(mainPanel, false);
        SetPanelActive(settingsPanel, false);
        SetPanelActive(playSpaceWarningPanel, true);

        // Find warning text within the panel if not already assigned
        if (warningText == null && playSpaceWarningPanel != null)
        {
            // Search within the warning panel for the text component
            var textComponents = playSpaceWarningPanel.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
            foreach (var tmp in textComponents)
            {
                if (tmp.gameObject.name == "WarningText")
                {
                    warningText = tmp;
                    Debug.Log($"[MainMenuManager] Found WarningText in panel children");
                    break;
                }
            }
        }

        Debug.Log($"[MainMenuManager] warningText is {(warningText != null ? "found" : "NULL")}");

        if (warningText != null)
        {
            string newText = $"Your play space ({dimensions.x:F1}m x {dimensions.z:F1}m) " +
                              $"is smaller than recommended ({minPlaySpaceWidth}m x {minPlaySpaceDepth}m).\n\n" +
                              "StandGuard VR requires physical movement. " +
                              "A larger space will provide the best experience.\n\n" +
                              "<b>Continue Anyway</b> - Start the scenario with your current play space\n" +
                              "<b>Dismiss</b> - Return to the main menu";

            warningText.text = newText;
            Debug.Log($"[MainMenuManager] Set warningText.text to: {newText.Substring(0, Mathf.Min(50, newText.Length))}...");

            // Ensure text area is large enough for the content
            var textRect = warningText.GetComponent<RectTransform>();
            if (textRect != null)
            {
                // Expand text area to fit explanatory text
                textRect.sizeDelta = new Vector2(550, 300);  // Increased height
                textRect.anchoredPosition = new Vector2(0, 30);  // Centered vertically
                warningText.textWrappingMode = TMPro.TextWrappingModes.Normal;
                warningText.overflowMode = TMPro.TextOverflowModes.Overflow;
                Debug.Log($"[MainMenuManager] WarningText rect adjusted: size={textRect.sizeDelta}, pos={textRect.anchoredPosition}");
            }
        }
        else
        {
            Debug.LogError("[MainMenuManager] WARNING: warningText is NULL! Cannot display warning message.");
        }

        // Make the panel background fully opaque and ensure it's large enough
        var panelRect = playSpaceWarningPanel?.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            // Ensure panel is tall enough
            if (panelRect.sizeDelta.y < 550)
            {
                panelRect.sizeDelta = new Vector2(600, 550);  // Fixed size
                Debug.Log($"[MainMenuManager] Panel resized to: {panelRect.sizeDelta}");
            }
        }

        var panelImage = playSpaceWarningPanel?.GetComponent<UnityEngine.UI.Image>();
        if (panelImage != null)
        {
            Color c = panelImage.color;
            c.a = 1f;
            panelImage.color = c;
        }

        // Move buttons lower if they might overlap with text
        if (continueAnywayButton != null)
        {
            var btnRect = continueAnywayButton.GetComponent<RectTransform>();
            if (btnRect != null)
            {
                btnRect.anchoredPosition = new Vector2(-100, -220);  // Lower position
                Debug.Log($"[MainMenuManager] ContinueAnyway button moved to: {btnRect.anchoredPosition}");
            }
        }

        if (dismissWarningButton != null)
        {
            var btnRect = dismissWarningButton.GetComponent<RectTransform>();
            if (btnRect != null)
            {
                btnRect.anchoredPosition = new Vector2(100, -220);  // Lower position
                Debug.Log($"[MainMenuManager] Dismiss button moved to: {btnRect.anchoredPosition}");
            }
        }

        // Re-add colliders to ensure proper sizes after repositioning
        AddColliderToButton(continueAnywayButton);
        AddColliderToButton(dismissWarningButton);

        // Log button status
        Debug.Log($"[MainMenuManager] ContinueAnyway button: {continueAnywayButton?.name ?? "NULL"}, interactable: {continueAnywayButton?.interactable}");
        Debug.Log($"[MainMenuManager] Dismiss button: {dismissWarningButton?.name ?? "NULL"}, interactable: {dismissWarningButton?.interactable}");
        Debug.Log("[MainMenuManager] PlaySpaceWarning panel shown with colliders");
    }

    /// <summary>
    /// "Continue Anyway" button - dismisses warning and starts the scenario.
    /// </summary>
    private void ContinueAnywayPressed()
    {
        Debug.Log("[MainMenuManager] ContinueAnywayPressed() - starting scenario!");

        warningDismissed = true;
        PlayerPrefs.SetInt("PlaySpaceWarningDismissed", 1);
        PlayerPrefs.Save();

        SetPanelActive(playSpaceWarningPanel, false);

        // Start the scenario immediately
        if (GameManager.Instance != null)
        {
            Debug.Log("[MainMenuManager] Loading BusStopScenario...");
            GameManager.Instance.LoadBusStopScenario();
        }
        else
        {
            Debug.LogWarning("[MainMenuManager] GameManager not found, showing main menu instead");
            ShowMainPanel();
        }
    }

    /// <summary>
    /// "Dismiss" button - dismisses warning and returns to main menu.
    /// </summary>
    private void DismissWarning()
    {
        Debug.Log("[MainMenuManager] DismissWarning() - returning to main menu");

        warningDismissed = true;
        PlayerPrefs.SetInt("PlaySpaceWarningDismissed", 1);
        PlayerPrefs.Save();

        SetPanelActive(playSpaceWarningPanel, false);
        Debug.Log("[MainMenuManager] PlaySpaceWarningPanel hidden");

        ShowMainPanel();
        Debug.Log("[MainMenuManager] Main panel shown");
    }

    #region Navigation

    private void ShowMainPanel()
    {
        Debug.Log("[MainMenuManager] ShowMainPanel()");

        SetPanelActive(mainPanel, true);
        SetPanelActive(settingsPanel, false);
        if (warningDismissed)
        {
            SetPanelActive(playSpaceWarningPanel, false);
        }
    }

    /// <summary>
    /// Activates/deactivates a panel and all its colliders.
    /// This prevents inactive panels from blocking raycasts to panels behind them.
    /// </summary>
    private void SetPanelActive(GameObject panel, bool active)
    {
        if (panel == null) return;

        panel.SetActive(active);

        // Enable/disable all colliders in the panel
        var colliders = panel.GetComponentsInChildren<Collider>(true);
        foreach (var col in colliders)
        {
            col.enabled = active;
        }

        Debug.Log($"[MainMenuManager] Panel '{panel.name}' set to {(active ? "ACTIVE" : "INACTIVE")} ({colliders.Length} colliders)");
    }

    public void StartScenario()
    {
        Debug.Log("[MainMenuManager] StartScenario() clicked!");

        if (!playSpaceValid && !warningDismissed)
        {
            Debug.Log("[MainMenuManager] Playspace not valid, showing warning");
            #if UNITY_ANDROID && !UNITY_EDITOR
            Vector3 dimensions = OVRManager.boundary.GetDimensions(OVRBoundary.BoundaryType.PlayArea);
            ShowPlaySpaceWarning(dimensions);
            #endif
            return;
        }

        if (GameManager.Instance != null)
        {
            Debug.Log("[MainMenuManager] Loading BusStopScenario...");
            GameManager.Instance.LoadBusStopScenario();
        }
        else
        {
            Debug.LogWarning("[MainMenuManager] GameManager.Instance is null!");
        }
    }

    public void GoToTutorials()
    {
        Debug.Log("[MainMenuManager] GoToTutorials() clicked!");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadTutorialHub();
        }
        else
        {
            Debug.LogWarning("[MainMenuManager] GameManager.Instance is null!");
        }
    }

    public void OpenSettings()
    {
        Debug.Log("[MainMenuManager] OpenSettings() clicked!");

        SetPanelActive(mainPanel, false);
        SetPanelActive(settingsPanel, true);
    }

    public void CloseSettings()
    {
        Debug.Log("[MainMenuManager] CloseSettings() clicked!");

        SaveSettings();
        ShowMainPanel();
    }

    public void QuitGame()
    {
        Debug.Log("[MainMenuManager] QuitGame() clicked!");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.QuitGame();
        }
        else
        {
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }
    }

    #endregion

    #region Settings

    private void LoadSettings()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f);
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        }

        if (narratorVolumeSlider != null)
        {
            narratorVolumeSlider.value = PlayerPrefs.GetFloat("NarratorVolume", 1f);
        }

        if (subtitlesToggle != null)
        {
            subtitlesToggle.isOn = PlayerPrefs.GetInt("Subtitles", 1) == 1;
        }

        if (racialContentToggle != null)
        {
            racialContentToggle.isOn = PlayerPrefs.GetInt("RacialContent", 1) == 1;
        }

        if (handDominanceDropdown != null)
        {
            handDominanceDropdown.value = PlayerPrefs.GetInt("HandDominance", 0); // 0 = Right, 1 = Left
        }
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

        if (handDominanceDropdown != null)
            PlayerPrefs.SetInt("HandDominance", handDominanceDropdown.value);

        PlayerPrefs.Save();
    }

    private void OnMasterVolumeChanged(float value)
    {
        AudioListener.volume = value;
    }

    #endregion

    #region Canvas Alignment

    /// <summary>
    /// Rotates the camera rig/tracking origin to face the canvas.
    /// This is preferred over moving the canvas because it respects the designed scene layout.
    /// </summary>
    private void AlignCanvasToPlayer()
    {
        // Find the canvas
        Canvas canvas = GetComponentInChildren<Canvas>();
        if (canvas == null)
        {
            canvas = FindAnyObjectByType<Canvas>();
        }

        if (canvas == null)
        {
            Debug.LogWarning("[MainMenuManager] No canvas found for alignment");
            return;
        }

        // Find the camera rig (OVRCameraRig or XR Origin)
        Transform cameraRig = null;

        // Try to find OVRCameraRig
        var ovrRig = FindAnyObjectByType<OVRCameraRig>();
        if (ovrRig != null)
        {
            cameraRig = ovrRig.transform;
            Debug.Log("[MainMenuManager] Found OVRCameraRig for alignment");
        }

        // Fallback: look for a parent of Camera.main that's at the scene root
        if (cameraRig == null && Camera.main != null)
        {
            Transform t = Camera.main.transform;
            while (t.parent != null)
            {
                t = t.parent;
            }
            cameraRig = t;
            Debug.Log($"[MainMenuManager] Using {cameraRig.name} as camera rig");
        }

        if (cameraRig == null)
        {
            Debug.LogWarning("[MainMenuManager] No camera rig found for alignment");
            return;
        }

        // Log actual positions for debugging
        Debug.Log($"[MainMenuManager] Canvas world position: {canvas.transform.position}");
        Debug.Log($"[MainMenuManager] Camera rig position: {cameraRig.position}");

        // Calculate direction from rig to canvas (horizontal only)
        Vector3 toCanvas = canvas.transform.position - cameraRig.position;
        Debug.Log($"[MainMenuManager] Direction to canvas (before y=0): {toCanvas}");
        toCanvas.y = 0;
        Debug.Log($"[MainMenuManager] Direction to canvas (after y=0): {toCanvas}, sqrMag: {toCanvas.sqrMagnitude}");

        if (toCanvas.sqrMagnitude < 0.01f)
        {
            // Canvas is directly above/below or at same position as rig
            // Use scene design default: canvas is at +Z, so face forward
            Debug.LogWarning("[MainMenuManager] Canvas too close to rig horizontally - using default forward (+Z) direction");
            toCanvas = Vector3.forward;
        }

        // Calculate the rotation needed to face the canvas
        Quaternion targetRotation = Quaternion.LookRotation(toCanvas.normalized);

        // Apply rotation to the rig
        cameraRig.rotation = targetRotation;

        Debug.Log($"[MainMenuManager] Camera rig rotated to face canvas. New rotation: {cameraRig.rotation.eulerAngles}");
    }

    /// <summary>
    /// Call this to re-align the player to face the canvas.
    /// </summary>
    public void RecenterToCanvas()
    {
        AlignCanvasToPlayer();
    }

    #endregion

    #region VR Interaction

    private void Update()
    {
        // Handle pointing and selection for VR
        HandleVRInteraction();
    }

    private void HandleVRInteraction()
    {
        if (GestureRecognizer.Instance == null) return;

        if (GestureRecognizer.Instance.IsPointing)
        {
            Ray pointRay = GestureRecognizer.Instance.GetPointingRay();

            if (Physics.Raycast(pointRay, out RaycastHit hit, 5f))
            {
                // Check for button
                var button = hit.collider.GetComponent<Button>();
                if (button != null)
                {
                    button.Select();

                    // Check for pinch to click
                    var handState = HandTrackingState.Instance;
                    if (handState != null)
                    {
                        if (handState.Left.IsPinching || handState.Right.IsPinching)
                        {
                            button.onClick.Invoke();
                        }
                    }
                }

                // Check for slider
                var slider = hit.collider.GetComponent<Slider>();
                if (slider != null)
                {
                    // Update slider based on hit position
                    // (simplified - would need proper slider interaction)
                }

                // Check for toggle
                var toggle = hit.collider.GetComponent<Toggle>();
                if (toggle != null)
                {
                    var handState = HandTrackingState.Instance;
                    if (handState != null)
                    {
                        if (handState.Left.IsPinching || handState.Right.IsPinching)
                        {
                            toggle.isOn = !toggle.isOn;
                        }
                    }
                }
            }
        }
    }

    #endregion
}
