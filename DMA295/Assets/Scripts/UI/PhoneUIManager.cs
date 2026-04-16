using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Manages the in-game phone UI activated by pinch-to-ear gesture.
/// Provides 911 call, clock, and call-a-friend functionality.
///
/// Per issue #63:
/// "The phone is a world-space panel near the player's ear/hand.
/// Acceptance criteria: phone activates and deactivates cleanly with the gesture,
/// 911 call triggers appropriate scenario events and scoring, clock matches
/// the scenario timer, phone UI is readable in the hand-held position."
/// </summary>
public class PhoneUIManager : MonoBehaviour
{
    private static PhoneUIManager _instance;
    public static PhoneUIManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<PhoneUIManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Positioning")]
    [SerializeField] private float phoneDistance = 0.25f;
    [SerializeField] private float phoneScale = 0.0005f;
    [SerializeField] private Vector3 phoneOffset = new Vector3(0.05f, 0f, 0.1f);

    [Header("UI References")]
    [SerializeField] private Canvas phoneCanvas;
    [SerializeField] private GameObject phonePanel;
    [SerializeField] private Button call911Button;
    [SerializeField] private Button callFriendButton;
    [SerializeField] private TextMeshProUGUI clockText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Image phoneBackground;

    [Header("Call 911 UI")]
    [SerializeField] private GameObject call911ActivePanel;
    [SerializeField] private TextMeshProUGUI dispatcherDialogueText;
    [SerializeField] private Button endCallButton;

    [Header("Visual Settings")]
    [SerializeField] private Color activeColor = new Color(0.2f, 0.2f, 0.2f);
    [SerializeField] private Color inactiveColor = new Color(0.1f, 0.1f, 0.1f);

    [Header("Audio")]
    [SerializeField] private AudioClip phoneRingClip;
    [SerializeField] private AudioClip dialToneClip;
    [SerializeField] private AudioClip connectedClip;

    [Header("State")]
    [SerializeField] private bool isPhoneActive = false;
    [SerializeField] private bool isInCall = false;
    [SerializeField] private bool is911CallMade = false;

    private Transform dominantHand;
    private AudioSource audioSource;

    // 911 call state
    private Coroutine callCoroutine;
    private string[] dispatcherDialogue = new string[]
    {
        "911, what is your emergency?",
        "Are you in immediate danger?",
        "Can you describe the situation?",
        "What is your location?",
        "Help is on the way. Stay on the line."
    };

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
    }

    private void Start()
    {
        CreatePhoneUI();

        // Subscribe to gesture events
        EventBus.Subscribe<GestureDetectedEvent>(OnGestureDetected);
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);

        // Hide phone initially
        SetPhoneActive(false);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<GestureDetectedEvent>(OnGestureDetected);
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void CreatePhoneUI()
    {
        if (phoneCanvas != null) return;

        // Create canvas
        GameObject canvasObj = new GameObject("PhoneCanvas");
        canvasObj.transform.SetParent(transform, false);

        phoneCanvas = canvasObj.AddComponent<Canvas>();
        phoneCanvas.renderMode = RenderMode.WorldSpace;
        canvasObj.transform.localScale = Vector3.one * phoneScale;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // Create phone panel
        phonePanel = new GameObject("PhonePanel");
        phonePanel.transform.SetParent(canvasObj.transform, false);

        phoneBackground = phonePanel.AddComponent<Image>();
        phoneBackground.color = activeColor;

        var panelRect = phonePanel.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(300, 500);

        // Create clock display
        GameObject clockObj = new GameObject("Clock");
        clockObj.transform.SetParent(phonePanel.transform, false);

        clockText = clockObj.AddComponent<TextMeshProUGUI>();
        clockText.text = "5:00";
        clockText.fontSize = 48;
        clockText.alignment = TextAlignmentOptions.Center;
        clockText.color = Color.white;

        var clockRect = clockObj.GetComponent<RectTransform>();
        clockRect.sizeDelta = new Vector2(280, 80);
        clockRect.anchoredPosition = new Vector2(0, 180);

        // Create 911 button
        call911Button = CreateButton(phonePanel.transform, "Call 911", new Vector2(0, 50), OnCall911Pressed);
        var button911Image = call911Button.GetComponent<Image>();
        button911Image.color = new Color(0.8f, 0.2f, 0.2f);

        // Create Call Friend button
        callFriendButton = CreateButton(phonePanel.transform, "Call Friend", new Vector2(0, -50), OnCallFriendPressed);

        // Create status text
        GameObject statusObj = new GameObject("Status");
        statusObj.transform.SetParent(phonePanel.transform, false);

        statusText = statusObj.AddComponent<TextMeshProUGUI>();
        statusText.text = "";
        statusText.fontSize = 24;
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.color = Color.gray;

        var statusRect = statusObj.GetComponent<RectTransform>();
        statusRect.sizeDelta = new Vector2(280, 40);
        statusRect.anchoredPosition = new Vector2(0, -150);

        // Create 911 call active panel (hidden by default)
        call911ActivePanel = new GameObject("Call911Active");
        call911ActivePanel.transform.SetParent(phonePanel.transform, false);

        var activeRect = call911ActivePanel.AddComponent<RectTransform>();
        activeRect.sizeDelta = new Vector2(280, 400);

        var activeBg = call911ActivePanel.AddComponent<Image>();
        activeBg.color = new Color(0.15f, 0.15f, 0.15f);

        // Dispatcher dialogue text
        GameObject dialogueObj = new GameObject("DispatcherDialogue");
        dialogueObj.transform.SetParent(call911ActivePanel.transform, false);

        dispatcherDialogueText = dialogueObj.AddComponent<TextMeshProUGUI>();
        dispatcherDialogueText.text = "";
        dispatcherDialogueText.fontSize = 28;
        dispatcherDialogueText.alignment = TextAlignmentOptions.Center;
        dispatcherDialogueText.color = Color.white;
        dispatcherDialogueText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var dialogueRect = dialogueObj.GetComponent<RectTransform>();
        dialogueRect.sizeDelta = new Vector2(260, 200);
        dialogueRect.anchoredPosition = new Vector2(0, 50);

        // End call button
        endCallButton = CreateButton(call911ActivePanel.transform, "End Call", new Vector2(0, -120), OnEndCallPressed);
        var endCallImage = endCallButton.GetComponent<Image>();
        endCallImage.color = new Color(0.8f, 0.2f, 0.2f);

        call911ActivePanel.SetActive(false);
    }

    private Button CreateButton(Transform parent, string text, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject(text.Replace(" ", "") + "Button");
        buttonObj.transform.SetParent(parent, false);

        var image = buttonObj.AddComponent<Image>();
        image.color = new Color(0.3f, 0.3f, 0.3f);

        var button = buttonObj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        var buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(200, 60);
        buttonRect.anchoredPosition = position;

        // Add collider for VR interaction
        var collider = buttonObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(200, 60, 10);
        collider.isTrigger = true;

        // Add text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        var tmpText = textObj.AddComponent<TextMeshProUGUI>();
        tmpText.text = text;
        tmpText.fontSize = 28;
        tmpText.alignment = TextAlignmentOptions.Center;
        tmpText.color = Color.white;

        var textRect = textObj.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(200, 60);
        textRect.anchoredPosition = Vector2.zero;

        return button;
    }

    private void Update()
    {
        if (!isPhoneActive) return;

        UpdatePhonePosition();
        UpdateClock();
        UpdateCallFriendAvailability();
    }

    private void UpdatePhonePosition()
    {
        if (dominantHand == null)
        {
            // Get dominant hand based on settings
            var handState = HandTrackingState.Instance;
            if (handState != null)
            {
                bool isRightHanded = SettingsManager.Instance?.IsRightHanded ?? true;
                dominantHand = isRightHanded ? handState.Right.HandTransform : handState.Left.HandTransform;
            }
        }

        if (dominantHand != null && phoneCanvas != null)
        {
            // Position near hand
            Vector3 offset = dominantHand.right * phoneOffset.x +
                            dominantHand.up * phoneOffset.y +
                            dominantHand.forward * phoneOffset.z;

            phoneCanvas.transform.position = dominantHand.position + offset;

            // Face the player's head
            Transform head = HandTrackingState.Instance?.HeadTransform ?? Camera.main?.transform;
            if (head != null)
            {
                phoneCanvas.transform.LookAt(head.position);
                phoneCanvas.transform.Rotate(0, 180, 0);
            }
        }
    }

    private void UpdateClock()
    {
        if (clockText != null && ScenarioStateMachine.Instance != null)
        {
            clockText.text = ScenarioStateMachine.Instance.CountdownFormatted;
        }
    }

    private void UpdateCallFriendAvailability()
    {
        if (callFriendButton != null)
        {
            bool isPostIncident = ScenarioStateMachine.Instance?.CurrentState == ScenarioState.PostIncident;
            callFriendButton.interactable = isPostIncident;

            var text = callFriendButton.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.color = isPostIncident ? Color.white : Color.gray;
            }
        }
    }

    #region Phone Actions

    private void SetPhoneActive(bool active)
    {
        isPhoneActive = active;

        if (phoneCanvas != null)
        {
            phoneCanvas.gameObject.SetActive(active);
        }

        if (active)
        {
            // Log phone activation
            if (EventLogger.Instance != null)
            {
                EventLogger.Instance.LogEvent(PlayerEventType.GestureDetected, "Phone activated",
                    new System.Collections.Generic.Dictionary<string, string>
                    {
                        { "Gesture", "PhonePinch" },
                        { "Action", "Activate" }
                    });
            }
        }
    }

    private void OnCall911Pressed()
    {
        if (isInCall || is911CallMade) return;

        is911CallMade = true;
        isInCall = true;

        // Show call panel
        if (call911ActivePanel != null)
        {
            call911ActivePanel.SetActive(true);
        }

        if (call911Button != null)
        {
            call911Button.gameObject.SetActive(false);
        }

        // Start 911 call sequence
        callCoroutine = StartCoroutine(Call911Sequence());

        // Log and score
        EventBus.Publish(new Phone911CalledEvent
        {
            Timestamp = Time.time,
            ScenarioState = ScenarioStateMachine.Instance?.CurrentState ?? ScenarioState.None
        });

        Debug.Log("[PhoneUI] 911 call initiated.");
    }

    private IEnumerator Call911Sequence()
    {
        // Play dial tone
        if (dialToneClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(dialToneClip);
        }

        yield return new WaitForSeconds(2f);

        // Connected
        if (connectedClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(connectedClip);
        }

        // Show dispatcher dialogue
        foreach (string dialogue in dispatcherDialogue)
        {
            if (dispatcherDialogueText != null)
            {
                dispatcherDialogueText.text = dialogue;
            }

            // Also show as subtitle
            if (SubtitleManager.Instance != null)
            {
                SubtitleManager.Instance.ShowSubtitle("911Dispatcher", "911 Dispatcher", dialogue, 4f);
            }

            yield return new WaitForSeconds(4f);
        }

        // Call complete
        EndCall();
    }

    private void OnEndCallPressed()
    {
        EndCall();
    }

    private void EndCall()
    {
        isInCall = false;

        if (callCoroutine != null)
        {
            StopCoroutine(callCoroutine);
            callCoroutine = null;
        }

        if (call911ActivePanel != null)
        {
            call911ActivePanel.SetActive(false);
        }

        if (statusText != null)
        {
            statusText.text = "Call ended";
        }

        Debug.Log("[PhoneUI] 911 call ended.");
    }

    private void OnCallFriendPressed()
    {
        if (isInCall) return;

        // Only available in post-incident
        if (ScenarioStateMachine.Instance?.CurrentState != ScenarioState.PostIncident)
        {
            if (statusText != null)
            {
                statusText.text = "Not available right now";
            }
            return;
        }

        // Log for scoring
        EventBus.Publish(new PhoneCallFriendEvent
        {
            Timestamp = Time.time
        });

        if (statusText != null)
        {
            statusText.text = "Calling friend...";
        }

        // Could trigger additional dialogue/events here
        Debug.Log("[PhoneUI] Call friend initiated.");
    }

    #endregion

    #region Event Handlers

    private void OnGestureDetected(GestureDetectedEvent e)
    {
        if (e.Gesture == GestureType.PhonePinch)
        {
            // Toggle phone
            SetPhoneActive(!isPhoneActive);
        }
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // Update UI based on scenario state
        UpdateCallFriendAvailability();

        // Auto-hide phone when transitioning to debrief
        if (e.NewState == ScenarioState.Debrief)
        {
            SetPhoneActive(false);
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Shows the phone UI.
    /// </summary>
    public void ShowPhone()
    {
        SetPhoneActive(true);
    }

    /// <summary>
    /// Hides the phone UI.
    /// </summary>
    public void HidePhone()
    {
        SetPhoneActive(false);
    }

    /// <summary>
    /// Checks if 911 has been called this session.
    /// </summary>
    public bool Has911BeenCalled => is911CallMade;

    /// <summary>
    /// Checks if currently in a call.
    /// </summary>
    public bool IsInCall => isInCall;

    /// <summary>
    /// Programmatically triggers a 911 call.
    /// </summary>
    public void Call911()
    {
        OnCall911Pressed();
    }

    /// <summary>
    /// Programmatically triggers calling a friend.
    /// </summary>
    public void CallFriend()
    {
        OnCallFriendPressed();
    }

    #endregion
}

/// <summary>
/// Event published when player calls 911.
/// Used for scoring (Delegate strategy).
/// </summary>
public struct Phone911CalledEvent
{
    public float Timestamp;
    public ScenarioState ScenarioState;
}

/// <summary>
/// Event published when player calls a friend (post-incident).
/// Used for scoring (Post-Incident Response).
/// </summary>
public struct PhoneCallFriendEvent
{
    public float Timestamp;
}
