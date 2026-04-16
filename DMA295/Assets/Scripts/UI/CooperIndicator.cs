using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Displays the Cooper Color Code as a circle indicator in the lower left corner.
/// The indicator changes color based on the player's Cooper state.
/// </summary>
public class CooperIndicator : MonoBehaviour
{
    private static CooperIndicator _instance;
    public static CooperIndicator Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<CooperIndicator>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Colors")]
    [SerializeField] private Color whiteColor = new Color(0.8f, 0.8f, 0.8f, 0.5f);
    [SerializeField] private Color yellowColor = new Color(1f, 0.9f, 0.2f, 0.8f);
    [SerializeField] private Color orangeColor = new Color(1f, 0.5f, 0.1f, 0.9f);
    [SerializeField] private Color redColor = new Color(1f, 0.1f, 0.1f, 1f);
    [SerializeField] private Color blackFlashColor = new Color(0.1f, 0f, 0f, 1f);

    [Header("Pulse Settings")]
    [SerializeField] private float yellowPulseRate = 1f;
    [SerializeField] private float orangePulseRate = 2f;
    [SerializeField] private float redPulseRate = 3f;
    [SerializeField] private float blackFlashRate = 5f;

    [Header("Current State")]
    [SerializeField] private CooperState currentState = CooperState.White;
    [SerializeField] private float currentIntensity = 0f;

    [Header("Transition")]
    [SerializeField] private float transitionSpeed = 5f;

    // Canvas components
    private Canvas overlayCanvas;
    private float targetIntensity = 0f;

    // Circle indicator
    private RawImage circleIndicator;
    private Texture2D circleTexture;
    private TextMeshProUGUI captionText;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        CreateIndicatorCanvas();
    }

    private void Start()
    {
        // Subscribe to Cooper state changes
        if (CooperStateTracker.Instance != null)
        {
            CooperStateTracker.Instance.OnStateChanged += OnCooperStateChanged;
        }

        EventBus.Subscribe<CooperStateChangedEvent>(OnCooperStateChangedEvent);
    }

    private void OnDestroy()
    {
        if (CooperStateTracker.Instance != null)
        {
            CooperStateTracker.Instance.OnStateChanged -= OnCooperStateChanged;
        }

        EventBus.Unsubscribe<CooperStateChangedEvent>(OnCooperStateChangedEvent);

        // Clean up procedural texture
        if (circleTexture != null)
        {
            Destroy(circleTexture);
        }
    }

    private void CreateIndicatorCanvas()
    {
        // Create canvas
        GameObject canvasObj = new GameObject("CooperIndicatorCanvas");
        canvasObj.transform.SetParent(transform);

        overlayCanvas = canvasObj.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 1000;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Create circle indicator
        CreateCircleIndicator(canvasObj.transform);
    }

    private void CreateCircleIndicator(Transform parent)
    {
        // Create a circle texture procedurally
        int textureSize = 128;
        circleTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);

        int centerX = textureSize / 2;
        int centerY = textureSize / 2;
        float radius = textureSize / 2f - 2f;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float dist = Mathf.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));
                if (dist <= radius)
                {
                    circleTexture.SetPixel(x, y, Color.white);
                }
                else if (dist <= radius + 2f)
                {
                    float alpha = 1f - (dist - radius) / 2f;
                    circleTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                else
                {
                    circleTexture.SetPixel(x, y, Color.clear);
                }
            }
        }
        circleTexture.Apply();

        // Create circle indicator image
        GameObject circleObj = new GameObject("CooperCircle");
        circleObj.transform.SetParent(parent);

        circleIndicator = circleObj.AddComponent<RawImage>();
        circleIndicator.texture = circleTexture;
        circleIndicator.color = whiteColor;
        circleIndicator.raycastTarget = false;

        // Position in lower left corner at 5% of screen size
        float canvasWidth = 1920f;
        float canvasHeight = 1080f;
        float circleSize = Mathf.Min(canvasWidth, canvasHeight) * 0.05f;
        float margin = circleSize * 0.3f;

        RectTransform rect = circleIndicator.rectTransform;
        rect.anchorMin = new Vector2(0, 0);
        rect.anchorMax = new Vector2(0, 0);
        rect.pivot = new Vector2(0.5f, 0);
        rect.sizeDelta = new Vector2(circleSize, circleSize);
        rect.anchoredPosition = new Vector2(margin + circleSize / 2f, margin + circleSize * 0.3f);

        // Create caption text below the circle
        GameObject textObj = new GameObject("CooperCaption");
        textObj.transform.SetParent(parent);

        captionText = textObj.AddComponent<TextMeshProUGUI>();
        captionText.text = "Cooper Code";
        captionText.fontSize = circleSize * 0.25f;
        captionText.color = Color.white;
        captionText.alignment = TextAlignmentOptions.Center;
        captionText.raycastTarget = false;

        RectTransform textRect = captionText.rectTransform;
        textRect.anchorMin = new Vector2(0, 0);
        textRect.anchorMax = new Vector2(0, 0);
        textRect.pivot = new Vector2(0.5f, 1);
        textRect.sizeDelta = new Vector2(circleSize * 2f, circleSize * 0.3f);
        textRect.anchoredPosition = new Vector2(margin + circleSize / 2f, margin);

        Debug.Log("[CooperIndicator] Created indicator in lower left corner");
    }

    private void Update()
    {
        UpdateIndicator();
    }

    private void UpdateIndicator()
    {
        Color targetColor = whiteColor;
        float pulseRate = 0f;

        switch (currentState)
        {
            case CooperState.White:
                targetColor = whiteColor;
                targetIntensity = whiteColor.a;
                break;

            case CooperState.Yellow:
                targetColor = yellowColor;
                pulseRate = yellowPulseRate;
                targetIntensity = yellowColor.a;
                break;

            case CooperState.Orange:
                targetColor = orangeColor;
                pulseRate = orangePulseRate;
                targetIntensity = orangeColor.a;
                break;

            case CooperState.Red:
                targetColor = redColor;
                pulseRate = redPulseRate;
                targetIntensity = redColor.a;
                break;

            case CooperState.Black:
                float flash = Mathf.Sin(Time.time * blackFlashRate * Mathf.PI);
                targetColor = flash > 0 ? redColor : blackFlashColor;
                targetIntensity = targetColor.a;
                pulseRate = 0;
                break;
        }

        // Apply pulse
        if (pulseRate > 0)
        {
            float pulse = (Mathf.Sin(Time.time * pulseRate * Mathf.PI * 2f) + 1f) / 2f;
            targetIntensity *= 0.7f + pulse * 0.3f;
        }

        // Smooth transition
        currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, Time.deltaTime * transitionSpeed);

        // Update circle indicator
        if (circleIndicator != null)
        {
            Color displayColor = targetColor;
            displayColor.a = currentIntensity;
            circleIndicator.color = displayColor;
            circleIndicator.enabled = true;
        }
    }

    private void OnCooperStateChanged(CooperState previous, CooperState current)
    {
        if (!isDemoMode)
        {
            currentState = current;
        }
    }

    private void OnCooperStateChangedEvent(CooperStateChangedEvent e)
    {
        if (!isDemoMode)
        {
            currentState = e.NewState;
        }
    }

    /// <summary>
    /// Temporarily forces a state (for tutorials/demos).
    /// </summary>
    public void ForceState(CooperState state)
    {
        currentState = state;
    }

    /// <summary>
    /// Disables the indicator.
    /// </summary>
    public void Disable()
    {
        if (circleIndicator != null)
            circleIndicator.enabled = false;
        if (captionText != null)
            captionText.enabled = false;
    }

    /// <summary>
    /// Enables the indicator.
    /// </summary>
    public void Enable()
    {
        if (circleIndicator != null)
            circleIndicator.enabled = true;
        if (captionText != null)
            captionText.enabled = true;
    }

    /// <summary>
    /// Gets whether the indicator is currently enabled.
    /// </summary>
    public bool IsEnabled => circleIndicator != null && circleIndicator.enabled;

    /// <summary>
    /// Gets the current Cooper state being displayed.
    /// </summary>
    public CooperState CurrentDisplayState => currentState;

    #region Demo/Tutorial Methods

    private bool isDemoMode = false;
    private CooperState demoState;
    private Coroutine flashCoroutine;

    /// <summary>
    /// Sets the indicator to a specific state for demonstration purposes.
    /// </summary>
    public void SetDemoState(CooperState state)
    {
        isDemoMode = true;
        demoState = state;
        currentState = state;
    }

    /// <summary>
    /// Clears demo mode and returns to normal Cooper state tracking.
    /// </summary>
    public void ClearDemoState()
    {
        isDemoMode = false;

        if (CooperStateTracker.Instance != null)
        {
            currentState = CooperStateTracker.Instance.CurrentState;
        }
        else
        {
            currentState = CooperState.White;
        }
    }

    /// <summary>
    /// Gets whether the indicator is currently in demo mode.
    /// </summary>
    public bool IsDemoMode => isDemoMode;

    /// <summary>
    /// Flashes the indicator to a specific state a number of times.
    /// </summary>
    public void FlashState(CooperState state, int times)
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(FlashStateCoroutine(state, times));
    }

    private System.Collections.IEnumerator FlashStateCoroutine(CooperState state, int times)
    {
        CooperState previousState = currentState;
        bool wasDemoMode = isDemoMode;

        for (int i = 0; i < times; i++)
        {
            currentState = state;
            yield return new WaitForSeconds(0.2f);

            currentState = CooperState.White;
            yield return new WaitForSeconds(0.15f);
        }

        if (wasDemoMode)
        {
            currentState = demoState;
        }
        else if (CooperStateTracker.Instance != null)
        {
            currentState = CooperStateTracker.Instance.CurrentState;
        }
        else
        {
            currentState = previousState;
        }

        flashCoroutine = null;
    }

    #endregion
}
