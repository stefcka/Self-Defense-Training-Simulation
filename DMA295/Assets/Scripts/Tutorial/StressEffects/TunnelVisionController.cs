using UnityEngine;
#if UNITY_URP
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

/// <summary>
/// Tunnel vision stress effect controller.
/// Per issue #119: Progressively darken and blur peripheral vision
/// while maintaining central clarity. Adjustable 0-100% intensity.
/// </summary>
public class TunnelVisionController : MonoBehaviour
{
    private static TunnelVisionController _instance;
    public static TunnelVisionController Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<TunnelVisionController>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Settings")]
    [SerializeField] [Range(0f, 1f)] private float intensity = 0f;
    [SerializeField] private float transitionSpeed = 2f;
    [SerializeField] private float centralRadius = 0.3f; // Clear center radius
    [SerializeField] private float edgeSoftness = 0.2f;

    [Header("Visual Settings")]
    [SerializeField] private Color vignetteColor = Color.black;
    [SerializeField] private float maxVignetteIntensity = 0.8f;
    [SerializeField] private float maxBlurAmount = 1f;

    [Header("References")]
    [SerializeField] private Material tunnelVisionMaterial;

#if UNITY_URP
    [SerializeField] private Volume postProcessVolume;
    private Vignette vignette;
    private DepthOfField depthOfField;
#endif

    private float targetIntensity = 0f;

    // Events
    public event System.Action<float> OnIntensityChanged;

    // Public accessors
    public float Intensity => intensity;
    public float TargetIntensity => targetIntensity;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        InitializeEffects();
    }

    private void InitializeEffects()
    {
#if UNITY_URP
        if (postProcessVolume == null)
        {
            // Try to find or create a volume
            postProcessVolume = FindAnyObjectByType<Volume>();
            if (postProcessVolume == null)
            {
                var volumeObj = new GameObject("TunnelVisionVolume");
                postProcessVolume = volumeObj.AddComponent<Volume>();
                postProcessVolume.isGlobal = true;
                postProcessVolume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            }
        }

        // Get or add vignette
        if (!postProcessVolume.profile.TryGet(out vignette))
        {
            vignette = postProcessVolume.profile.Add<Vignette>();
        }
        vignette.active = false;

        // Get or add depth of field
        if (!postProcessVolume.profile.TryGet(out depthOfField))
        {
            depthOfField = postProcessVolume.profile.Add<DepthOfField>();
        }
        depthOfField.active = false;

        Debug.Log("[TunnelVision] URP effects initialized");
#else
        Debug.Log("[TunnelVision] Running without URP - using material-based fallback");
#endif
    }

    private void Update()
    {
        // Smoothly transition to target intensity
        if (Mathf.Abs(intensity - targetIntensity) > 0.001f)
        {
            intensity = Mathf.MoveTowards(intensity, targetIntensity, transitionSpeed * Time.deltaTime);
            ApplyEffect();
            OnIntensityChanged?.Invoke(intensity);
        }
    }

    private void ApplyEffect()
    {
        bool effectActive = intensity > 0.01f;

#if UNITY_URP
        // Apply vignette
        if (vignette != null)
        {
            vignette.active = effectActive;
            vignette.intensity.Override(intensity * maxVignetteIntensity);
            vignette.color.Override(vignetteColor);
            vignette.smoothness.Override(edgeSoftness + (1f - edgeSoftness) * intensity);
            vignette.center.Override(new Vector2(0.5f, 0.5f));
        }

        // Apply depth of field for peripheral blur
        if (depthOfField != null)
        {
            depthOfField.active = effectActive && intensity > 0.3f;
            if (depthOfField.active)
            {
                depthOfField.mode.Override(DepthOfFieldMode.Gaussian);
                depthOfField.gaussianStart.Override(3f - intensity * 2f);
                depthOfField.gaussianEnd.Override(10f);
                depthOfField.gaussianMaxRadius.Override(intensity * maxBlurAmount);
            }
        }
#endif

        // Apply custom shader if available (works without URP)
        if (tunnelVisionMaterial != null)
        {
            tunnelVisionMaterial.SetFloat("_Intensity", intensity);
            tunnelVisionMaterial.SetFloat("_CentralRadius", centralRadius * (1f - intensity * 0.5f));
            tunnelVisionMaterial.SetFloat("_EdgeSoftness", edgeSoftness);
        }
    }

    #region Public API

    /// <summary>
    /// Sets the tunnel vision intensity (0-1).
    /// </summary>
    public void SetIntensity(float newIntensity)
    {
        targetIntensity = Mathf.Clamp01(newIntensity);
    }

    /// <summary>
    /// Sets the tunnel vision intensity immediately without transition.
    /// </summary>
    public void SetIntensityImmediate(float newIntensity)
    {
        intensity = Mathf.Clamp01(newIntensity);
        targetIntensity = intensity;
        ApplyEffect();
        OnIntensityChanged?.Invoke(intensity);
    }

    /// <summary>
    /// Fades tunnel vision in over duration.
    /// </summary>
    public void FadeIn(float duration = 1f)
    {
        transitionSpeed = 1f / Mathf.Max(0.1f, duration);
        SetIntensity(1f);
    }

    /// <summary>
    /// Fades tunnel vision out over duration.
    /// </summary>
    public void FadeOut(float duration = 1f)
    {
        transitionSpeed = 1f / Mathf.Max(0.1f, duration);
        SetIntensity(0f);
    }

    /// <summary>
    /// Clears the tunnel vision effect immediately.
    /// </summary>
    public void Clear()
    {
        SetIntensityImmediate(0f);
    }

    /// <summary>
    /// Sets the central radius (0-1).
    /// </summary>
    public void SetCentralRadius(float radius)
    {
        centralRadius = Mathf.Clamp01(radius);
        ApplyEffect();
    }

    #endregion
}
