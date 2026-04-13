using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Cooper Color Code border effect using a world-space canvas.
///
/// Per TDD Section 7.5:
/// "The Cooper Color Code screen border is a full-screen post-processing effect
/// that draws a colored vignette around the screen edges that changes based on
/// the player's Cooper state."
///
/// This implementation uses a world-space canvas positioned near the camera,
/// which is compatible with VR rendering. For best results, use the
/// CooperBorderVignette shader material.
/// </summary>
public class CooperBorderRenderer : MonoBehaviour
{
    private static CooperBorderRenderer _instance;
    public static CooperBorderRenderer Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<CooperBorderRenderer>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Colors")]
    [SerializeField] private Color yellowColor = new Color(1f, 0.9f, 0.2f, 0.3f);
    [SerializeField] private Color orangeColor = new Color(1f, 0.5f, 0.1f, 0.5f);
    [SerializeField] private Color redColor = new Color(1f, 0.1f, 0.1f, 0.6f);
    [SerializeField] private Color blackFlashColor = new Color(0.1f, 0f, 0f, 0.8f);

    [Header("Border Settings")]
    [SerializeField] private float borderWidth = 0.15f;
    [SerializeField] private float borderSoftness = 0.1f;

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

    [Header("References")]
    [SerializeField] private Material borderMaterial;

    // Canvas components
    private Canvas overlayCanvas;
    private RawImage borderImage;
    private Transform cameraTransform;
    private float targetIntensity = 0f;

    // Shader property IDs
    private static readonly int BorderColorId = Shader.PropertyToID("_BorderColor");
    private static readonly int BorderWidthId = Shader.PropertyToID("_BorderWidth");
    private static readonly int BorderSoftnessId = Shader.PropertyToID("_BorderSoftness");
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        CreateOverlayCanvas();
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
    }

    private void CreateOverlayCanvas()
    {
        // Find camera to attach to
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            cameraTransform = cameraRig.centerEyeAnchor;
        }
        else
        {
            cameraTransform = Camera.main?.transform;
        }

        // Create canvas
        GameObject canvasObj = new GameObject("CooperBorderCanvas");
        canvasObj.transform.SetParent(transform);

        overlayCanvas = canvasObj.AddComponent<Canvas>();
        // Use WorldSpace for VR - ScreenSpaceOverlay doesn't work in VR
        overlayCanvas.renderMode = RenderMode.WorldSpace;
        overlayCanvas.sortingOrder = 1000; // On top of everything

        // Set canvas size and scale for VR (positioned close to camera)
        RectTransform canvasRect = overlayCanvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1920, 1080);
        canvasRect.localScale = Vector3.one * 0.001f; // Scale down for VR world units

        // Create border image using RawImage for shader support
        GameObject imageObj = new GameObject("BorderImage");
        imageObj.transform.SetParent(canvasObj.transform);

        borderImage = imageObj.AddComponent<RawImage>();
        borderImage.color = Color.white;
        borderImage.raycastTarget = false;

        // Assign material if available
        if (borderMaterial != null)
        {
            borderImage.material = borderMaterial;
        }

        // Set to fill canvas
        RectTransform rect = borderImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void Update()
    {
        UpdateBorderEffect();
    }

    private void LateUpdate()
    {
        // Keep canvas in front of camera for VR
        if (overlayCanvas != null && cameraTransform != null)
        {
            overlayCanvas.transform.position = cameraTransform.position + cameraTransform.forward * 0.3f;
            overlayCanvas.transform.rotation = cameraTransform.rotation;
        }
    }

    private void UpdateBorderEffect()
    {
        // Get current color and pulse based on state
        Color targetColor = Color.clear;
        float pulseRate = 0f;

        switch (currentState)
        {
            case CooperState.White:
                targetColor = Color.clear;
                targetIntensity = 0f;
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
                // Flash between red and black
                float flash = Mathf.Sin(Time.time * blackFlashRate * Mathf.PI);
                targetColor = flash > 0 ? redColor : blackFlashColor;
                targetIntensity = targetColor.a;
                pulseRate = 0; // Flash handles intensity
                break;
        }

        // Apply pulse
        if (pulseRate > 0)
        {
            float pulse = (Mathf.Sin(Time.time * pulseRate * Mathf.PI * 2f) + 1f) / 2f;
            targetIntensity *= 0.5f + pulse * 0.5f;
        }

        // Smooth transition
        currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, Time.deltaTime * transitionSpeed);

        // Apply to material if using shader
        if (borderMaterial != null)
        {
            borderMaterial.SetColor(BorderColorId, targetColor);
            borderMaterial.SetFloat(BorderWidthId, borderWidth);
            borderMaterial.SetFloat(BorderSoftnessId, borderSoftness);
            borderMaterial.SetFloat(IntensityId, currentIntensity);
        }

        // Also update image color for fallback
        if (borderImage != null)
        {
            if (borderMaterial == null)
            {
                // Simple color overlay fallback
                Color displayColor = targetColor;
                displayColor.a = currentIntensity;
                borderImage.color = displayColor;
            }
            else
            {
                // When using shader, set image to white (shader handles color)
                borderImage.color = Color.white;
            }

            // Hide when not needed
            borderImage.enabled = currentIntensity > 0.001f;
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
    /// Temporarily forces a border state (for tutorials/demos).
    /// </summary>
    public void ForceState(CooperState state)
    {
        currentState = state;
    }

    /// <summary>
    /// Disables the border effect.
    /// </summary>
    public void Disable()
    {
        if (borderImage != null)
            borderImage.enabled = false;
    }

    /// <summary>
    /// Enables the border effect.
    /// </summary>
    public void Enable()
    {
        if (borderImage != null)
            borderImage.enabled = true;
    }

    /// <summary>
    /// Gets whether the effect is currently enabled.
    /// </summary>
    public bool IsEnabled => borderImage != null && borderImage.enabled;

    /// <summary>
    /// Gets the current Cooper state being displayed.
    /// </summary>
    public CooperState CurrentDisplayState => currentState;

    #region Demo/Tutorial Methods

    private bool isDemoMode = false;
    private CooperState demoState;
    private Coroutine flashCoroutine;

    /// <summary>
    /// Sets the border to a specific state for demonstration purposes.
    /// Disconnects from normal Cooper state tracking until ClearDemoState is called.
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

        // Return to actual Cooper state if tracker exists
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
    /// Gets whether the border is currently in demo mode.
    /// </summary>
    public bool IsDemoMode => isDemoMode;

    /// <summary>
    /// Flashes the border to a specific state a number of times.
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
            // Flash on
            currentState = state;
            yield return new WaitForSeconds(0.2f);

            // Flash off
            currentState = CooperState.White;
            yield return new WaitForSeconds(0.15f);
        }

        // Restore previous state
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
