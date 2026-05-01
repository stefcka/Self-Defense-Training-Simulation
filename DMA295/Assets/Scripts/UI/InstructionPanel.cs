using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Displays instruction panels at key scenario states.
/// Panel is dismissed by saying "start scenario" or pressing controller buttons.
/// </summary>
public class InstructionPanel : MonoBehaviour
{
    public static InstructionPanel Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private Canvas panelCanvas;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private TextMeshProUGUI bodyText;
    [SerializeField] private TextMeshProUGUI promptText;

    [Header("Position Settings")]
    [SerializeField] private float distanceFromCamera = 2f;
    [SerializeField] private float verticalOffset = 0f;

    [Header("Instructions Content")]
    [SerializeField] private InstructionContent arrivalContent;
    [SerializeField] private InstructionContent pedestrianContent;
    [SerializeField] private InstructionContent phase1Content;
    [SerializeField] private InstructionContent phase2Content;

    [System.Serializable]
    public class InstructionContent
    {
        public string Title = "Instructions";
        [TextArea(5, 15)]
        public string Body = "";
        public string Subtitle = ""; // If empty, defaults to last sentence of Body
    }

    private Transform cameraTransform;
    private bool isShowing = false;
    private ScenarioState currentInstructionState;
    private Coroutine inputPollingCoroutine;

    // Hand tracking
    private OVRHand leftHand;
    private OVRHand rightHand;
    private bool wasPinching = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeDefaultContent();
    }

    private void Start()
    {
        FindCamera();
        CreateUIIfNeeded();

        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<KeywordDetectedEvent>(OnKeywordDetected);

        // Initially hidden
        HidePanel();

        Debug.Log("[InstructionPanel] Started and subscribed to events");

        // Check if we missed the Arrival state (scenario already started)
        if (ScenarioStateMachine.Instance != null &&
            ScenarioStateMachine.Instance.CurrentState == ScenarioState.Arrival)
        {
            Debug.Log("[InstructionPanel] Scenario already in Arrival state - showing panel");
            ShowPanel(arrivalContent, ScenarioState.Arrival);
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<KeywordDetectedEvent>(OnKeywordDetected);

        // Ensure we exit keyword mode if destroyed while showing
        if (isShowing && VoiceInputManager.Instance != null)
        {
            VoiceInputManager.Instance.ExitKeywordMode();
        }
    }

    private void Update()
    {
        if (!isShowing) return;

        // Check for controller input to dismiss
        if (OVRInput.GetDown(OVRInput.Button.One) ||      // A or X
            OVRInput.GetDown(OVRInput.Button.Two) ||      // B or Y
            OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger) ||
            OVRInput.GetDown(OVRInput.Button.SecondaryIndexTrigger))
        {
            Debug.Log("[InstructionPanel] Dismissed via controller button");
            DismissPanel();
            return;
        }

        // Check for hand tracking pinch gesture to dismiss
        if (CheckHandPinch())
        {
            Debug.Log("[InstructionPanel] Dismissed via hand pinch gesture");
            DismissPanel();
            return;
        }

        // Keep panel positioned in front of player
        PositionPanel();
    }

    /// <summary>
    /// Coroutine for periodic status logging and backup input polling.
    /// Primary input handling is in Update(). Keyword mode handles voice restarts.
    /// </summary>
    private IEnumerator InputPollingCoroutine()
    {
        Debug.Log("[InstructionPanel] Input polling coroutine started");
        float lastStatusLogTime = Time.realtimeSinceStartup;

        while (isShowing)
        {
            // Check for controller input to dismiss
            bool btnOne = OVRInput.GetDown(OVRInput.Button.One);
            bool btnTwo = OVRInput.GetDown(OVRInput.Button.Two);
            bool trigPri = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger);
            bool trigSec = OVRInput.GetDown(OVRInput.Button.SecondaryIndexTrigger);

            if (btnOne || btnTwo || trigPri || trigSec)
            {
                Debug.Log($"[InstructionPanel] Dismissed via controller button (from coroutine): One={btnOne}, Two={btnTwo}, PriTrig={trigPri}, SecTrig={trigSec}");
                DismissPanel();
                yield break;
            }

            // Periodic status log every 5 seconds (real time)
            if (Time.realtimeSinceStartup - lastStatusLogTime > 5f)
            {
                lastStatusLogTime = Time.realtimeSinceStartup;

                // Get detailed voice diagnostic status
                string micStatus = VoiceInputManager.Instance != null
                    ? VoiceInputManager.Instance.GetDiagnosticStatus()
                    : "MIC OFF (no VoiceInputManager)";

                string voiceMode = VoiceInputManager.Instance != null
                    ? VoiceInputManager.Instance.CurrentMode.ToString()
                    : "N/A";

                // Check if any controller is connected
                bool leftConnected = OVRInput.IsControllerConnected(OVRInput.Controller.LTouch);
                bool rightConnected = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);

                // Check hand tracking
                FindHands();
                bool leftHandTracked = leftHand != null && leftHand.IsTracked;
                bool rightHandTracked = rightHand != null && rightHand.IsTracked;

                Debug.Log($"[InstructionPanel] Status: {micStatus}, mode={voiceMode}, controllers=L:{leftConnected}/R:{rightConnected}, hands=L:{leftHandTracked}/R:{rightHandTracked}");
            }

            // Position panel (works even when time frozen)
            PositionPanel();

            // Wait before checking again
            yield return new WaitForSecondsRealtime(0.1f);
        }

        Debug.Log("[InstructionPanel] Input polling coroutine ended");
    }

    private void InitializeDefaultContent()
    {
        if (arrivalContent == null || string.IsNullOrEmpty(arrivalContent.Body))
        {
            arrivalContent = new InstructionContent
            {
                Title = "Welcome to StandGuard VR",
                Subtitle = "Do a 360 degree 'lifeguard scan' in 2-4 seconds.",
                Body = "You've just arrived at a bus stop to wait for your ride.\n\n" +
                       "In this training, you'll practice situational awareness and de-escalation techniques.\n\n" +
                       "Your first exercise is: Do a 360 degree 'lifeguard scan' in 2-4 seconds.\n\n"
            };
        }

        if (pedestrianContent == null || string.IsNullOrEmpty(pedestrianContent.Body))
        {
            pedestrianContent = new InstructionContent
            {
                Title = "Pedestrian Approaching",
                Subtitle = "Stay outside their green ring.",
                Body = "A pedestrian is about to walk by.\n\n" +
                       "Practice maintaining awareness without staring.\n\n" +
                       "Notice how they move through the space, but keep scanning.\n\n" +
                       "Move to stay outside their green ring.\n\n" +
                       "Stay relaxed but alert - Condition Yellow."
            };
        }

        if (phase1Content == null || string.IsNullOrEmpty(phase1Content.Body))
        {
            phase1Content = new InstructionContent
            {
                Title = "Phase 1: Social Violence",
                Subtitle= "Practice verbal boundaries.",
                Body = "Someone is approaching who may need help - or may be testing boundaries.\n\n" +
                       "Remember these phrases:\n" +
                       "I don't know what time it is.\n" +
                       "I don't have any money\n" +
                       "I'm not from around here.\n"
            };
        }
        if (phase2Content == null || string.IsNullOrEmpty(phase2Content.Body))
        {
            phase2Content = new InstructionContent
            {
                Title = "Phase 2: Social Violence",
                Body = "Someone is approaching who may need help - or may be testing boundaries.\n\n" +
                       "Watch for pre-incident indicators:\n" +
                       "• Unsolicited approach\n" +
                       "• \"Forced teaming\" language\n" +
                       "• Ignoring social cues\n\n" +
                       "Maintain your fence position and practice verbal boundaries."
            };
        }
    }

    private void FindCamera()
    {
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            cameraTransform = cameraRig.centerEyeAnchor;
            return;
        }

        var centerEye = GameObject.Find("CenterEyeAnchor");
        if (centerEye != null)
        {
            cameraTransform = centerEye.transform;
            return;
        }

        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void FindHands()
    {
        if (leftHand == null || rightHand == null)
        {
            var hands = FindObjectsByType<OVRHand>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var hand in hands)
            {
                // Identify hands by gameObject name since HandType property may not exist
                string name = hand.gameObject.name.ToLower();
                if (name.Contains("left") && leftHand == null)
                    leftHand = hand;
                else if (name.Contains("right") && rightHand == null)
                    rightHand = hand;
            }
        }
    }

    private bool CheckHandPinch()
    {
        FindHands();

        bool isPinching = false;

        if (leftHand != null && leftHand.IsTracked)
        {
            isPinching |= leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);
        }

        if (rightHand != null && rightHand.IsTracked)
        {
            isPinching |= rightHand.GetFingerIsPinching(OVRHand.HandFinger.Index);
        }

        // Detect pinch start (was not pinching, now is)
        bool pinchStarted = isPinching && !wasPinching;
        wasPinching = isPinching;

        return pinchStarted;
    }

    private void CreateUIIfNeeded()
    {
        if (panelCanvas != null && panelRoot != null) return;

        // Create canvas
        GameObject canvasObj = new GameObject("InstructionPanelCanvas");
        canvasObj.transform.SetParent(transform);
        canvasObj.layer = LayerMask.NameToLayer("UI");

        panelCanvas = canvasObj.AddComponent<Canvas>();
        panelCanvas.renderMode = RenderMode.WorldSpace;
        panelCanvas.sortingOrder = 100;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800f, 600f);
        canvasRect.localScale = new Vector3(0.002f, 0.002f, 1f);

        // Create panel background
        panelRoot = new GameObject("PanelRoot");
        panelRoot.transform.SetParent(canvasObj.transform, false);

        var bgImage = panelRoot.AddComponent<Image>();
        bgImage.color = new Color(0.05f, 0.05f, 0.1f, 0.95f);

        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // Create title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(panelRoot.transform, false);

        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "Instructions";
        titleText.fontSize = 48;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = Color.white;
        titleText.alignment = TextAlignmentOptions.Center;

        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 0.88f);
        titleRect.anchorMax = new Vector2(1f, 0.98f);
        titleRect.offsetMin = new Vector2(20f, 0f);
        titleRect.offsetMax = new Vector2(-20f, 0f);

        // Create body text
        GameObject bodyObj = new GameObject("Body");
        bodyObj.transform.SetParent(panelRoot.transform, false);

        bodyText = bodyObj.AddComponent<TextMeshProUGUI>();
        bodyText.text = "";
        bodyText.fontSize = 28;
        bodyText.color = new Color(0.9f, 0.9f, 0.9f);
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        RectTransform bodyRect = bodyObj.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0f, 0.25f);
        bodyRect.anchorMax = new Vector2(1f, 0.86f);
        bodyRect.offsetMin = new Vector2(40f, 0f);
        bodyRect.offsetMax = new Vector2(-40f, 0f);

        // Create subtitle (below body, same font as title but italic)
        GameObject subtitleObj = new GameObject("Subtitle");
        subtitleObj.transform.SetParent(panelRoot.transform, false);

        subtitleText = subtitleObj.AddComponent<TextMeshProUGUI>();
        subtitleText.text = "";
        subtitleText.fontSize = 48;
        subtitleText.fontStyle = FontStyles.Italic;
        subtitleText.color = Color.white;
        subtitleText.alignment = TextAlignmentOptions.Center;

        RectTransform subtitleRect = subtitleObj.GetComponent<RectTransform>();
        subtitleRect.anchorMin = new Vector2(0f, 0.12f);
        subtitleRect.anchorMax = new Vector2(1f, 0.24f);
        subtitleRect.offsetMin = new Vector2(20f, 0f);
        subtitleRect.offsetMax = new Vector2(-20f, 0f);

        // Create prompt text
        GameObject promptObj = new GameObject("Prompt");
        promptObj.transform.SetParent(panelRoot.transform, false);

        promptText = promptObj.AddComponent<TextMeshProUGUI>();
        promptText.text = "Say \"START SCENARIO\" to continue";
        promptText.fontSize = 24;
        promptText.fontStyle = FontStyles.Italic;
        promptText.color = new Color(0.5f, 0.8f, 1f);
        promptText.alignment = TextAlignmentOptions.Center;

        RectTransform promptRect = promptObj.GetComponent<RectTransform>();
        promptRect.anchorMin = new Vector2(0f, 0.02f);
        promptRect.anchorMax = new Vector2(1f, 0.12f);
        promptRect.offsetMin = new Vector2(20f, 0f);
        promptRect.offsetMax = new Vector2(-20f, 0f);

        Debug.Log("[InstructionPanel] Created UI elements");
    }

    private void PositionPanel()
    {
        if (panelCanvas == null || cameraTransform == null) return;

        Vector3 forward = cameraTransform.forward;
        forward.y = 0;
        forward.Normalize();

        if (forward.sqrMagnitude < 0.01f)
        {
            forward = cameraTransform.forward;
        }

        Vector3 targetPos = cameraTransform.position + forward * distanceFromCamera;
        targetPos.y = cameraTransform.position.y + verticalOffset;

        panelCanvas.transform.position = targetPos;
        panelCanvas.transform.LookAt(cameraTransform);
        panelCanvas.transform.Rotate(0, 180, 0);
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        Debug.Log($"[InstructionPanel] State changed: {e.PreviousState} -> {e.NewState}, isShowing={isShowing}");

        switch (e.NewState)
        {
            case ScenarioState.Arrival:
                Debug.Log("[InstructionPanel] Showing Arrival panel");
                ShowPanel(arrivalContent, ScenarioState.Arrival);
                break;

            case ScenarioState.PedestrianInstructions:
                Debug.Log("[InstructionPanel] Showing PedestrianInstructions panel");
                ShowPanel(pedestrianContent, ScenarioState.PedestrianInstructions);
                break;

            case ScenarioState.Phase1Instructions:
                Debug.Log("[InstructionPanel] Showing Phase1Instructions panel");
                ShowPanel(phase1Content, ScenarioState.Phase1Instructions);
                break;

            default:
                Debug.Log($"[InstructionPanel] State {e.NewState} does not show instructions");
                break;
        }
    }

    /// <summary>
    /// Called when a keyword is detected in Keyword mode.
    /// This is more reliable than waiting for full phrase recognition.
    /// </summary>
    private void OnKeywordDetected(KeywordDetectedEvent e)
    {
        Debug.Log($"[InstructionPanel] OnKeywordDetected: keyword='{e.Keyword}', phrase='{e.FullPhrase}', isShowing={isShowing}");

        if (!isShowing)
        {
            return;
        }

        // Any keyword match dismisses the panel
        Debug.Log($"[InstructionPanel] Dismissed via keyword '{e.Keyword}' in phrase '{e.FullPhrase}'");
        DismissPanel();
    }

    public void ShowPanel(InstructionContent content, ScenarioState state)
    {
        if (content == null)
        {
            Debug.LogWarning($"[InstructionPanel] ShowPanel called with null content for {state}");
            return;
        }

        FindCamera();
        currentInstructionState = state;

        if (titleText != null)
            titleText.text = content.Title;
        else
            Debug.LogWarning("[InstructionPanel] titleText is null!");

        // Set subtitle - default to last sentence of body if empty
        if (subtitleText != null)
        {
            string subtitle = content.Subtitle;
            if (string.IsNullOrEmpty(subtitle))
            {
                subtitle = GetLastSentence(content.Body);
            }
            subtitleText.text = subtitle;
        }
        else
            Debug.LogWarning("[InstructionPanel] subtitleText is null!");

        if (bodyText != null)
            bodyText.text = content.Body;
        else
            Debug.LogWarning("[InstructionPanel] bodyText is null!");

        if (panelRoot != null)
            panelRoot.SetActive(true);
        else
            Debug.LogWarning("[InstructionPanel] panelRoot is null!");

        if (panelCanvas != null)
            panelCanvas.gameObject.SetActive(true);
        else
            Debug.LogWarning("[InstructionPanel] panelCanvas is null!");

        // DON'T freeze time - it breaks voice and controller input
        // Instead, we'll let the scenario state machine wait for panel dismissal
        // Time.timeScale = 0f;  // REMOVED - causes dictation timeout and controller detection failure

        // Enter Keyword mode for reliable voice detection
        // This uses aggressive dictation restart and simple keyword matching
        if (VoiceInputManager.Instance != null)
        {
            Debug.Log("[InstructionPanel] Entering Keyword mode for instruction panel");
            VoiceInputManager.Instance.EnterKeywordMode();
        }
        else
        {
            Debug.LogWarning("[InstructionPanel] VoiceInputManager.Instance is null!");
        }

        isShowing = true;
        PositionPanel();

        // Start input polling coroutine (runs even when time frozen)
        if (inputPollingCoroutine != null)
        {
            StopCoroutine(inputPollingCoroutine);
        }
        inputPollingCoroutine = StartCoroutine(InputPollingCoroutine());

        Debug.Log($"[InstructionPanel] === PANEL SHOWING ===");
        Debug.Log($"[InstructionPanel]   State: {state}");
        Debug.Log($"[InstructionPanel]   Title: {content.Title}");
        Debug.Log($"[InstructionPanel]   Camera: {(cameraTransform != null ? cameraTransform.name : "NULL")}");
        Debug.Log($"[InstructionPanel]   Position: {(panelCanvas != null ? panelCanvas.transform.position.ToString() : "NULL")}");
    }

    public void DismissPanel()
    {
        Debug.Log($"[InstructionPanel] DismissPanel called. isShowing={isShowing}, currentInstructionState={currentInstructionState}");

        if (!isShowing)
        {
            Debug.Log("[InstructionPanel] DismissPanel aborted - panel not showing");
            return;
        }

        isShowing = false;

        // Stop input polling coroutine
        if (inputPollingCoroutine != null)
        {
            StopCoroutine(inputPollingCoroutine);
            inputPollingCoroutine = null;
        }

        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (panelCanvas != null)
            panelCanvas.gameObject.SetActive(false);

        // Exit Keyword mode and return to Dictation mode for gameplay
        if (VoiceInputManager.Instance != null)
        {
            VoiceInputManager.Instance.ExitKeywordMode();
        }

        // Advance to next state
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioState currentMachineState = ScenarioStateMachine.Instance.CurrentState;
            Debug.Log($"[InstructionPanel] Advancing from {currentInstructionState}. StateMachine.CurrentState={currentMachineState}");
            ScenarioStateMachine.Instance.AdvanceToNextState();
            Debug.Log($"[InstructionPanel] After AdvanceToNextState, StateMachine.CurrentState={ScenarioStateMachine.Instance.CurrentState}");
        }
        else
        {
            Debug.LogWarning("[InstructionPanel] ScenarioStateMachine.Instance is null!");
        }
    }

    public void HidePanel()
    {
        isShowing = false;

        // Stop input polling coroutine
        if (inputPollingCoroutine != null)
        {
            StopCoroutine(inputPollingCoroutine);
            inputPollingCoroutine = null;
        }

        // Exit Keyword mode if hiding while showing
        if (VoiceInputManager.Instance != null && VoiceInputManager.Instance.CurrentMode == VoiceMode.Keyword)
        {
            VoiceInputManager.Instance.ExitKeywordMode();
        }

        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (panelCanvas != null)
            panelCanvas.gameObject.SetActive(false);
    }

    public bool IsShowing => isShowing;

    /// <summary>
    /// Extracts the last sentence from a body of text.
    /// Handles sentences ending with '.', '!', or '?'
    /// </summary>
    private string GetLastSentence(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";

        // Clean up the text - remove trailing whitespace and newlines
        text = text.TrimEnd();

        // Find the last sentence by looking for sentence-ending punctuation
        int lastPeriod = text.LastIndexOf('.');
        int lastExclamation = text.LastIndexOf('!');
        int lastQuestion = text.LastIndexOf('?');

        // Find the end of the last sentence
        int lastEnd = Mathf.Max(lastPeriod, Mathf.Max(lastExclamation, lastQuestion));

        if (lastEnd <= 0)
        {
            // No sentence ending found, return the whole text
            return text;
        }

        // Find the start of the last sentence (previous sentence ending or start of text)
        string beforeLast = text.Substring(0, lastEnd);
        int prevPeriod = beforeLast.LastIndexOf('.');
        int prevExclamation = beforeLast.LastIndexOf('!');
        int prevQuestion = beforeLast.LastIndexOf('?');
        int prevNewline = beforeLast.LastIndexOf('\n');

        int lastStart = Mathf.Max(prevPeriod, Mathf.Max(prevExclamation, Mathf.Max(prevQuestion, prevNewline)));

        if (lastStart < 0)
            lastStart = -1;

        // Extract the last sentence
        string lastSentence = text.Substring(lastStart + 1, lastEnd - lastStart).Trim();

        return lastSentence;
    }
}
