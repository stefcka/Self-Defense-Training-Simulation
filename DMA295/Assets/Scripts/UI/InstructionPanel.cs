using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Display component for instruction panels.
/// Used by InstructionalPauseManager to show pauses at key scenario moments.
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

    [Header("Smoothing")]
    [SerializeField] private float positionSmoothTime = 0.1f; // Time to smooth position changes
    [SerializeField] private float rotationSmoothSpeed = 8f; // Speed of rotation smoothing

    private Transform cameraTransform;
    private bool isShowing = false;

    // Smoothing state
    private Vector3 currentVelocity;
    private bool smoothingInitialized = false;
    private ScenarioState currentInstructionState;
    private Coroutine inputPollingCoroutine;

    // Hand tracking
    private OVRHand leftHand;
    private OVRHand rightHand;
    private bool wasPinching = false;

    // Fence position requirement
    private bool requiresFencePosition = false;
    private float fenceHoldTime = 0f;
    private bool fenceRequirementMet = false;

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
        FindCamera();
        CreateUIIfNeeded();

        EventBus.Subscribe<KeywordDetectedEvent>(OnKeywordDetected);

        // Initially hidden
        HidePanel();

        Debug.Log("[InstructionPanel] Started - display component ready");
    }

    private void OnDestroy()
    {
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

        // Update fence position tracking for Phase 2
        if (requiresFencePosition)
        {
            UpdateFenceRequirement();
        }

        // Check for controller input to dismiss (only if fence requirement met or not required)
        if (!requiresFencePosition || fenceRequirementMet)
        {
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
        }

        // Keep panel positioned in front of player
        PositionPanel();
    }

    private void UpdateFenceRequirement()
    {
        if (fenceRequirementMet) return;

        // Check if both hands are in the guide boxes
        bool inFencePosition = FencePositionGuide.Instance != null &&
                               FencePositionGuide.Instance.BothHandsInBoxes;

        if (inFencePosition)
        {
            fenceHoldTime += Time.unscaledDeltaTime; // Use unscaled time since game may be frozen

            // Update prompt with progress every frame
            float remaining = requiredFenceHoldTime - fenceHoldTime;
            if (remaining > 0)
            {
                if (promptText != null)
                {
                    promptText.text = $"Hold fence position... {remaining:F2}s";
                    promptText.color = new Color(1f, 0.9f, 0f); // Bright yellow while holding
                }
            }

            if (fenceHoldTime >= requiredFenceHoldTime)
            {
                fenceRequirementMet = true;
                Debug.Log($"[InstructionPanel] Fence position held for {requiredFenceHoldTime}s - requirement met");

                if (promptText != null)
                {
                    // If there's a next slide, prompt for that; otherwise prompt for start
                    if (hasNextSlide)
                    {
                        promptText.text = "Say \"NEXT SLIDE\" to continue";
                    }
                    else
                    {
                        promptText.text = "Say \"START SCENARIO\" to continue";
                    }
                    promptText.color = new Color(0.5f, 1f, 0.5f); // Green when ready
                }
            }
        }
        else
        {
            // Reset if fence position is lost
            if (fenceHoldTime > 0)
            {
                Debug.Log($"[InstructionPanel] Fence position lost at {fenceHoldTime:F1}s - resetting");
            }
            fenceHoldTime = 0f;

            if (promptText != null)
            {
                promptText.text = $"Hold FENCE POSITION for {requiredFenceHoldTime:F0} seconds";
                promptText.color = new Color(1f, 0.5f, 0.5f); // Red when not in position
            }
        }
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
            var hands = FindObjectsByType<OVRHand>(FindObjectsInactive.Exclude);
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

        // Metro sign style colors (from BusStopSign.prefab)
        Color orangeTitle = new Color(0.925f, 0.427f, 0.133f, 1f);
        Color blackBlock = new Color(0f, 0f, 0f, 0.95f);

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

        // Create panel root (no background - blocks have their own)
        panelRoot = new GameObject("PanelRoot");
        panelRoot.transform.SetParent(canvasObj.transform, false);

        RectTransform panelRect = panelRoot.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // ===== TITLE BLOCK (Orange) =====
        GameObject titleBlock = new GameObject("TitleBlock");
        titleBlock.transform.SetParent(panelRoot.transform, false);

        var titleBg = titleBlock.AddComponent<Image>();
        titleBg.color = orangeTitle;

        RectTransform titleBlockRect = titleBlock.GetComponent<RectTransform>();
        titleBlockRect.anchorMin = new Vector2(0f, 0.85f);
        titleBlockRect.anchorMax = new Vector2(1f, 1f);
        titleBlockRect.offsetMin = Vector2.zero;
        titleBlockRect.offsetMax = Vector2.zero;

        // Title text inside block
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(titleBlock.transform, false);

        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "Instructions";
        titleText.fontSize = 48;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = Color.white;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.verticalAlignment = VerticalAlignmentOptions.Middle;

        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = new Vector2(20f, 0f);
        titleRect.offsetMax = new Vector2(-20f, 0f);

        // ===== BODY BLOCK (Black) =====
        GameObject bodyBlock = new GameObject("BodyBlock");
        bodyBlock.transform.SetParent(panelRoot.transform, false);

        var bodyBg = bodyBlock.AddComponent<Image>();
        bodyBg.color = blackBlock;

        RectTransform bodyBlockRect = bodyBlock.GetComponent<RectTransform>();
        bodyBlockRect.anchorMin = new Vector2(0f, 0.25f);
        bodyBlockRect.anchorMax = new Vector2(1f, 0.85f);
        bodyBlockRect.offsetMin = Vector2.zero;
        bodyBlockRect.offsetMax = Vector2.zero;

        // Body text inside block
        GameObject bodyObj = new GameObject("Body");
        bodyObj.transform.SetParent(bodyBlock.transform, false);

        bodyText = bodyObj.AddComponent<TextMeshProUGUI>();
        bodyText.text = "";
        bodyText.fontSize = 28;
        bodyText.color = Color.white;
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        RectTransform bodyRect = bodyObj.GetComponent<RectTransform>();
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(40f, 20f);
        bodyRect.offsetMax = new Vector2(-40f, -20f);

        // ===== TIP/SUBTITLE BLOCK (Black) =====
        GameObject tipBlock = new GameObject("TipBlock");
        tipBlock.transform.SetParent(panelRoot.transform, false);

        var tipBg = tipBlock.AddComponent<Image>();
        tipBg.color = blackBlock;

        RectTransform tipBlockRect = tipBlock.GetComponent<RectTransform>();
        tipBlockRect.anchorMin = new Vector2(0f, 0.12f);
        tipBlockRect.anchorMax = new Vector2(1f, 0.25f);
        tipBlockRect.offsetMin = Vector2.zero;
        tipBlockRect.offsetMax = Vector2.zero;

        // Subtitle text inside tip block
        GameObject subtitleObj = new GameObject("Subtitle");
        subtitleObj.transform.SetParent(tipBlock.transform, false);

        subtitleText = subtitleObj.AddComponent<TextMeshProUGUI>();
        subtitleText.text = "";
        subtitleText.fontSize = 32;
        subtitleText.fontStyle = FontStyles.Italic;
        subtitleText.color = Color.white;
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.verticalAlignment = VerticalAlignmentOptions.Middle;

        RectTransform subtitleRect = subtitleObj.GetComponent<RectTransform>();
        subtitleRect.anchorMin = Vector2.zero;
        subtitleRect.anchorMax = Vector2.one;
        subtitleRect.offsetMin = new Vector2(20f, 0f);
        subtitleRect.offsetMax = new Vector2(-20f, 0f);

        // ===== PROMPT BLOCK (Black) =====
        GameObject promptBlock = new GameObject("PromptBlock");
        promptBlock.transform.SetParent(panelRoot.transform, false);

        var promptBg = promptBlock.AddComponent<Image>();
        promptBg.color = blackBlock;

        RectTransform promptBlockRect = promptBlock.GetComponent<RectTransform>();
        promptBlockRect.anchorMin = new Vector2(0f, 0f);
        promptBlockRect.anchorMax = new Vector2(1f, 0.12f);
        promptBlockRect.offsetMin = Vector2.zero;
        promptBlockRect.offsetMax = Vector2.zero;

        // Prompt text inside block
        GameObject promptObj = new GameObject("Prompt");
        promptObj.transform.SetParent(promptBlock.transform, false);

        promptText = promptObj.AddComponent<TextMeshProUGUI>();
        promptText.text = "Say \"START SCENARIO\" to continue";
        promptText.fontSize = 24;
        promptText.fontStyle = FontStyles.Italic;
        promptText.color = new Color(0.5f, 0.8f, 1f);
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.verticalAlignment = VerticalAlignmentOptions.Middle;

        RectTransform promptRect = promptObj.GetComponent<RectTransform>();
        promptRect.anchorMin = Vector2.zero;
        promptRect.anchorMax = Vector2.one;
        promptRect.offsetMin = new Vector2(20f, 0f);
        promptRect.offsetMax = new Vector2(-20f, 0f);

        Debug.Log("[InstructionPanel] Created UI elements (metro sign style)");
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

        // Calculate target rotation: LookAt(camera) then Rotate(0,180,0) in local space
        Quaternion lookRot = Quaternion.LookRotation(cameraTransform.position - panelCanvas.transform.position);
        Quaternion targetRot = lookRot * Quaternion.Euler(0, 180, 0);

        // Initialize smoothing on first frame or after re-showing
        if (!smoothingInitialized)
        {
            panelCanvas.transform.position = targetPos;
            panelCanvas.transform.rotation = targetRot;
            smoothingInitialized = true;
            return;
        }

        // Smooth position using SmoothDamp (works with unscaled time for paused state)
        float dt = Time.unscaledDeltaTime;
        panelCanvas.transform.position = Vector3.SmoothDamp(
            panelCanvas.transform.position, targetPos, ref currentVelocity, positionSmoothTime, Mathf.Infinity, dt);

        // Smooth rotation using Slerp
        float rotLerp = 1f - Mathf.Exp(-rotationSmoothSpeed * dt);
        panelCanvas.transform.rotation = Quaternion.Slerp(panelCanvas.transform.rotation, targetRot, rotLerp);
    }

    /// <summary>
    /// Called when a keyword is detected in Keyword mode.
    /// This is more reliable than waiting for full phrase recognition.
    /// </summary>
    private void OnKeywordDetected(KeywordDetectedEvent e)
    {
        Debug.Log($"[InstructionPanel] OnKeywordDetected: keyword='{e.Keyword}', phrase='{e.FullPhrase}', isShowing={isShowing}, hasNextSlide={hasNextSlide}");

        if (!isShowing)
        {
            return;
        }

        string keyword = e.Keyword.ToLower();
        string phrase = e.FullPhrase.ToLower();

        // Handle "quit game" / "exit game" - always allowed, even during fence requirement
        if (phrase.Contains("quit game") || phrase.Contains("exit game"))
        {
            Debug.Log("[InstructionPanel] Quit game detected - exiting application");
            if (ScenarioStateMachine.Instance != null)
            {
                ScenarioStateMachine.Instance.QuitGame();
            }
            return;
        }

        // Check if fence requirement must be met first (blocks ALL keywords until met)
        if (requiresFencePosition && !fenceRequirementMet)
        {
            Debug.Log("[InstructionPanel] Keyword detected but fence requirement not met - ignoring");
            return;
        }

        // Handle "next slide" for pauses with sequences
        if (hasNextSlide)
        {
            // Check for "next" or "slide" keywords, or phrase containing "next slide"
            if (keyword == "next" || keyword == "slide" || phrase.Contains("next slide"))
            {
                Debug.Log("[InstructionPanel] NEXT SLIDE detected - advancing to next pause");
                AdvanceToNextSlide();
                return;
            }
        }

        // Ignore "next" and "slide" keywords if there's no next slide (race condition protection)
        if (!hasNextSlide && (keyword == "next" || keyword == "slide"))
        {
            Debug.Log($"[InstructionPanel] Ignoring '{keyword}' - no next slide available");
            return;
        }

        // Ignore "start" if the phrase is actually "restart" (let ScenarioStateMachine handle it)
        if (keyword == "start" && phrase.Contains("restart"))
        {
            Debug.Log("[InstructionPanel] Ignoring 'start' in 'restart' - letting ScenarioStateMachine handle restart");
            return;
        }

        // Ignore "scenario" or "skip" if the phrase contains "skip" (let ScenarioStateMachine handle skip commands)
        if (phrase.Contains("skip"))
        {
            Debug.Log($"[InstructionPanel] Ignoring '{keyword}' in skip phrase - letting ScenarioStateMachine handle skip");
            return;
        }

        // Ignore "quit", "exit", "game" keywords that aren't part of "quit game" / "exit game"
        if (keyword == "quit" || keyword == "exit" || keyword == "game")
        {
            Debug.Log($"[InstructionPanel] Ignoring '{keyword}' - not a valid quit command");
            return;
        }

        // Any other keyword match dismisses the panel (start, scenario, continue)
        Debug.Log($"[InstructionPanel] Dismissed via keyword '{e.Keyword}' in phrase '{e.FullPhrase}'");
        DismissPanel();
    }

    public void HidePanel()
    {
        isShowing = false;
        hasNextSlide = false;

        // Reset smoothing so next show snaps to correct initial position
        smoothingInitialized = false;
        currentVelocity = Vector3.zero;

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

        // Hide fence position guide and reset state
        if (FencePositionGuide.Instance != null)
        {
            FencePositionGuide.Instance.SetGuideVisible(false);
        }
        requiresFencePosition = false;
        fenceHoldTime = 0f;
        fenceRequirementMet = false;
    }

    public void DismissPanel()
    {
        Debug.Log($"[InstructionPanel] DismissPanel called. isShowing={isShowing}");

        if (!isShowing)
        {
            Debug.Log("[InstructionPanel] DismissPanel aborted - panel not showing");
            return;
        }

        isShowing = false;
        hasNextSlide = false;

        // Reset smoothing so next show snaps to correct initial position
        smoothingInitialized = false;
        currentVelocity = Vector3.zero;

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

        // Hide fence position guide
        if (FencePositionGuide.Instance != null)
        {
            FencePositionGuide.Instance.SetGuideVisible(false);
        }

        // Reset fence tracking state
        requiresFencePosition = false;
        fenceHoldTime = 0f;
        fenceRequirementMet = false;

        // Exit Keyword mode and return to Dictation mode for gameplay
        if (VoiceInputManager.Instance != null)
        {
            VoiceInputManager.Instance.ExitKeywordMode();
        }

        // Call the dismiss callback (InstructionalPauseManager handles state machine advancement)
        var callback = onPauseDismiss;
        onPauseDismiss = null;
        onNextSlide = null;

        if (callback != null)
        {
            Debug.Log("[TRACE1][InstructionPanel] Invoking onPauseDismiss callback");
            callback.Invoke();
            Debug.Log("[TRACE1][InstructionPanel] onPauseDismiss callback completed");
        }
        else
        {
            Debug.LogWarning("[TRACE1][InstructionPanel] onPauseDismiss callback is NULL - state machine will not advance!");
        }
    }

    public bool IsShowing => isShowing;

    #region Pause Display (Unified)

    private System.Action onPauseDismiss;
    private System.Action onNextSlide;
    private bool hasNextSlide = false;
    private float requiredFenceHoldTime = 3f;

    /// <summary>
    /// Shows a pause on the instruction panel. This is the unified method used by InstructionalPauseManager.
    /// </summary>
    /// <param name="title">Panel title</param>
    /// <param name="content">Main body content</param>
    /// <param name="tip">Subtitle/tip text</param>
    /// <param name="promptOverride">Custom prompt text (null for default)</param>
    /// <param name="onNextSlideCallback">Called when user says "next slide" (null if no next slide)</param>
    /// <param name="onDismissCallback">Called when dismissed</param>
    /// <param name="requiresFence">If true, requires fence position hold before dismissal</param>
    /// <param name="fenceHoldTime">How long to hold fence position (default 3s)</param>
    public void ShowPause(string title, string content, string tip, string promptOverride,
        System.Action onNextSlideCallback, System.Action onDismissCallback,
        bool requiresFence = false, float fenceHoldTime = 3f)
    {
        // Ensure UI exists before trying to show it (fixes race condition on skip)
        CreateUIIfNeeded();
        FindCamera();

        // Reset smoothing so panel snaps to correct initial position
        smoothingInitialized = false;
        currentVelocity = Vector3.zero;

        onPauseDismiss = onDismissCallback;
        onNextSlide = onNextSlideCallback;
        hasNextSlide = onNextSlideCallback != null;

        // Fence position requirement
        requiresFencePosition = requiresFence;
        this.fenceHoldTime = 0f;
        fenceRequirementMet = false;
        requiredFenceHoldTime = fenceHoldTime;

        // Setup fence position guide if required
        if (requiresFencePosition)
        {
            SetupFencePositionGuide();
        }
        else if (FencePositionGuide.Instance != null)
        {
            FencePositionGuide.Instance.SetGuideVisible(false);
        }

        currentInstructionState = ScenarioState.None;

        if (titleText != null)
            titleText.text = title;

        if (subtitleText != null)
            subtitleText.text = tip;

        if (bodyText != null)
            bodyText.text = content;

        if (promptText != null)
        {
            if (requiresFencePosition)
            {
                promptText.text = $"Hold FENCE POSITION for {fenceHoldTime:F0} seconds";
                promptText.color = new Color(1f, 0.5f, 0.5f); // Red until in position
            }
            else if (!string.IsNullOrEmpty(promptOverride))
            {
                promptText.text = promptOverride;
                promptText.color = new Color(0.5f, 0.8f, 1f);
            }
            else if (hasNextSlide)
            {
                promptText.text = "Say \"NEXT SLIDE\" to continue, or \"START SCENARIO\" to skip";
                promptText.color = new Color(0.5f, 0.8f, 1f);
            }
            else
            {
                promptText.text = "Say \"START SCENARIO\" or press any button to continue";
                promptText.color = new Color(0.5f, 0.8f, 1f);
            }
        }

        if (panelRoot != null)
            panelRoot.SetActive(true);

        if (panelCanvas != null)
            panelCanvas.gameObject.SetActive(true);

        // Enter Keyword mode for reliable voice detection
        // Note: Avoid broad keywords like "go", "ready", "begin" which can be misrecognized
        if (VoiceInputManager.Instance != null)
        {
            string[] keywords = hasNextSlide
                ? new[] { "start", "scenario", "skip", "next", "slide", "phase", "three", "restart", "quit", "exit", "game" }
                : new[] { "start", "scenario", "skip", "continue", "phase", "three", "restart", "quit", "exit", "game" };
            Debug.Log($"[TRACE1][InstructionPanel] Entering keyword mode for '{title}' with keywords: [{string.Join(", ", keywords)}]");
            VoiceInputManager.Instance.EnterKeywordMode(keywords);
        }
        else
        {
            Debug.LogWarning("[TRACE1][InstructionPanel] VoiceInputManager.Instance is NULL - voice commands will not work!");
        }

        isShowing = true;
        PositionPanel();

        // Start input polling coroutine
        if (inputPollingCoroutine != null)
        {
            StopCoroutine(inputPollingCoroutine);
        }
        inputPollingCoroutine = StartCoroutine(InputPollingCoroutine());

        Debug.Log($"[InstructionPanel] ShowPause: {title}, hasNextSlide: {hasNextSlide}, requiresFence: {requiresFencePosition}, panelRoot: {panelRoot != null}, panelCanvas: {panelCanvas != null}, camera: {cameraTransform != null}");
    }

    private void SetupFencePositionGuide()
    {
        // Ensure FencePositionDetector exists for hand tracking
        if (FencePositionDetector.Instance == null)
        {
            var existingDetector = FindAnyObjectByType<FencePositionDetector>();
            if (existingDetector == null)
            {
                Debug.Log("[InstructionPanel] Creating FencePositionDetector at runtime");
                GameObject detectorObj = new GameObject("FencePositionDetector");
                detectorObj.AddComponent<FencePositionDetector>();
            }
        }

        // Find or create FencePositionGuide
        if (FencePositionGuide.Instance == null)
        {
            var existing = FindAnyObjectByType<FencePositionGuide>();
            if (existing == null)
            {
                Debug.Log("[InstructionPanel] Creating FencePositionGuide at runtime");
                GameObject guideObj = new GameObject("FencePositionGuide");
                guideObj.AddComponent<FencePositionGuide>();
            }
        }

        if (FencePositionGuide.Instance != null)
        {
            FencePositionGuide.Instance.SetGuideVisible(true);
            Debug.Log("[InstructionPanel] Showing FencePositionGuide");
        }
    }

    /// <summary>
    /// Called when "next slide" is detected.
    /// </summary>
    public void AdvanceToNextSlide()
    {
        if (!isShowing || !hasNextSlide)
        {
            Debug.Log("[InstructionPanel] AdvanceToNextSlide called but not applicable");
            return;
        }

        Debug.Log("[InstructionPanel] Advancing to next slide");

        // Reset smoothing so next slide snaps to correct initial position
        smoothingInitialized = false;
        currentVelocity = Vector3.zero;

        // Stop input polling (will restart when next pause shows)
        if (inputPollingCoroutine != null)
        {
            StopCoroutine(inputPollingCoroutine);
            inputPollingCoroutine = null;
        }

        // Hide current panel (next pause will show it again)
        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (panelCanvas != null)
            panelCanvas.gameObject.SetActive(false);

        isShowing = false;
        hasNextSlide = false;

        // Don't exit keyword mode - next pause will use it
        // Don't call onPauseDismiss - that's for final dismissal

        // Call the next slide callback
        var callback = onNextSlide;
        onNextSlide = null;
        callback?.Invoke();
    }

    #endregion
}
