using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_URP
using UnityEngine.Rendering.Universal;
#endif

/// <summary>
/// Sets up scene lighting for the bus stop environment.
/// Per issue #24: "Single directional light with baked shadows"
///
/// Features:
/// - Configurable time-of-day lighting presets
/// - Optimized for Quest 3 (single directional light)
/// - Baked shadow support
/// - Ambient lighting configuration
/// </summary>
public class SceneLightingSetup : MonoBehaviour
{
    private static SceneLightingSetup _instance;
    public static SceneLightingSetup Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<SceneLightingSetup>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Main Light")]
    [SerializeField] private Light mainLight;
    [SerializeField] private float mainLightIntensity = 1.5f;
    [SerializeField] private Color mainLightColor = new Color(1f, 0.95f, 0.85f); // Warm sunlight
    [SerializeField] private Vector3 sunAngle = new Vector3(50f, -30f, 0f); // Afternoon sun

    [Header("Shadow Settings")]
    [SerializeField] private LightShadows shadowType = LightShadows.Soft;
    [SerializeField] private float shadowStrength = 0.7f;
    [SerializeField] private float shadowBias = 0.05f;
    [SerializeField] private float shadowNormalBias = 0.4f;
    [SerializeField] private int shadowResolution = 2048;

    [Header("Ambient Lighting")]
    [SerializeField] private AmbientMode ambientMode = AmbientMode.Trilight;
    [SerializeField] private Color skyColor = new Color(0.35f, 0.49f, 0.7f); // 30% darker
    [SerializeField] private Color equatorColor = new Color(0.9f, 0.9f, 0.9f); // Increased for 50% more ambient
    [SerializeField] private Color groundColor = new Color(0.45f, 0.45f, 0.38f); // Increased for 50% more ambient
    [SerializeField] private float ambientIntensity = 1.5f; // 50% increase

    [Header("Time of Day Presets")]
    [SerializeField] private TimeOfDayPreset currentPreset = TimeOfDayPreset.Afternoon;

    [Header("Reflection")]
    [SerializeField] private ReflectionProbe reflectionProbe;
    [SerializeField] private bool useReflectionProbe = false; // Disabled for performance

    [Header("Performance")]
    [SerializeField] private bool useBakedLighting = true;
    [SerializeField] private bool realtimeShadowsEnabled = true;

    public enum TimeOfDayPreset
    {
        Morning,
        Midday,
        Afternoon,
        Evening,
        Night
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    private void Start()
    {
        SetupLighting();
    }

    /// <summary>
    /// Applies all lighting settings.
    /// </summary>
    public void SetupLighting()
    {
        SetupMainLight();
        SetupAmbientLighting();
        SetupReflection();
        ApplyTimeOfDayPreset(currentPreset);
    }

    private void SetupMainLight()
    {
        if (mainLight == null)
        {
            // Find or create main directional light
            mainLight = FindAnyObjectByType<Light>();
            if (mainLight == null || mainLight.type != LightType.Directional)
            {
                GameObject lightObj = new GameObject("DirectionalLight");
                lightObj.transform.SetParent(transform);
                mainLight = lightObj.AddComponent<Light>();
                mainLight.type = LightType.Directional;
            }
        }

        // Configure light
        mainLight.intensity = mainLightIntensity;
        mainLight.color = mainLightColor;
        mainLight.transform.rotation = Quaternion.Euler(sunAngle);

        // Shadow settings
        mainLight.shadows = realtimeShadowsEnabled ? shadowType : LightShadows.None;
        mainLight.shadowStrength = shadowStrength;
        mainLight.shadowBias = shadowBias;
        mainLight.shadowNormalBias = shadowNormalBias;

        // Culling
        mainLight.cullingMask = ~0; // Everything

#if UNITY_URP
        // For URP
        var additionalLightData = mainLight.GetComponent<UniversalAdditionalLightData>();
        if (additionalLightData == null)
        {
            additionalLightData = mainLight.gameObject.AddComponent<UniversalAdditionalLightData>();
        }
        additionalLightData.usePipelineSettings = true;
#endif

        Debug.Log("[SceneLightingSetup] Main directional light configured");
    }

    private void SetupAmbientLighting()
    {
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientIntensity = ambientIntensity;

        if (ambientMode == AmbientMode.Trilight)
        {
            RenderSettings.ambientSkyColor = skyColor;
            RenderSettings.ambientEquatorColor = equatorColor;
            RenderSettings.ambientGroundColor = groundColor;
        }
        else if (ambientMode == AmbientMode.Flat)
        {
            RenderSettings.ambientLight = equatorColor;
        }

        Debug.Log("[SceneLightingSetup] Ambient lighting configured");
    }

    private void SetupReflection()
    {
        if (!useReflectionProbe)
        {
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            return;
        }

        if (reflectionProbe == null)
        {
            // Create reflection probe
            GameObject probeObj = new GameObject("ReflectionProbe");
            probeObj.transform.SetParent(transform);
            probeObj.transform.localPosition = new Vector3(0, 1.5f, 0);
            reflectionProbe = probeObj.AddComponent<ReflectionProbe>();
        }

        reflectionProbe.mode = ReflectionProbeMode.Baked;
        reflectionProbe.boxProjection = false;
        reflectionProbe.size = new Vector3(50, 10, 50);
        reflectionProbe.resolution = 256; // Low for performance
        reflectionProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;

        Debug.Log("[SceneLightingSetup] Reflection probe configured");
    }

    /// <summary>
    /// Applies a time-of-day lighting preset.
    /// </summary>
    public void ApplyTimeOfDayPreset(TimeOfDayPreset preset)
    {
        currentPreset = preset;

        switch (preset)
        {
            case TimeOfDayPreset.Morning:
                SetLightingValues(
                    sunAngle: new Vector3(20f, -60f, 0f),
                    intensity: 1.2f,
                    color: new Color(1f, 0.85f, 0.7f),
                    skyColor: new Color(0.6f, 0.75f, 1f),
                    equatorColor: new Color(0.7f, 0.65f, 0.6f),
                    groundColor: new Color(0.3f, 0.3f, 0.25f)
                );
                break;

            case TimeOfDayPreset.Midday:
                SetLightingValues(
                    sunAngle: new Vector3(70f, 0f, 0f),
                    intensity: 1.8f,
                    color: new Color(1f, 1f, 0.95f),
                    skyColor: new Color(0.5f, 0.7f, 1f),
                    equatorColor: new Color(0.6f, 0.6f, 0.6f),
                    groundColor: new Color(0.35f, 0.35f, 0.3f)
                );
                break;

            case TimeOfDayPreset.Afternoon:
                SetLightingValues(
                    sunAngle: new Vector3(50f, -30f, 0f),
                    intensity: 1.5f,
                    color: new Color(1f, 0.95f, 0.85f),
                    skyColor: new Color(0.5f, 0.7f, 1f),
                    equatorColor: new Color(0.6f, 0.6f, 0.6f),
                    groundColor: new Color(0.3f, 0.3f, 0.25f)
                );
                break;

            case TimeOfDayPreset.Evening:
                SetLightingValues(
                    sunAngle: new Vector3(10f, -80f, 0f),
                    intensity: 0.8f,
                    color: new Color(1f, 0.6f, 0.3f),
                    skyColor: new Color(0.63f, 0.35f, 0.21f), // 30% darker sky
                    equatorColor: new Color(0.6f, 0.45f, 0.45f), // 50% more ambient
                    groundColor: new Color(0.3f, 0.23f, 0.23f) // 50% more ambient
                );
                break;

            case TimeOfDayPreset.Night:
                SetLightingValues(
                    sunAngle: new Vector3(-30f, 0f, 0f),
                    intensity: 0.3f,
                    color: new Color(0.5f, 0.6f, 0.8f),
                    skyColor: new Color(0.035f, 0.035f, 0.105f), // 30% darker sky
                    equatorColor: new Color(0.15f, 0.15f, 0.23f), // 50% more ambient
                    groundColor: new Color(0.075f, 0.075f, 0.075f) // 50% more ambient
                );
                break;
        }

        Debug.Log($"[SceneLightingSetup] Applied preset: {preset}");
    }

    private void SetLightingValues(Vector3 sunAngle, float intensity, Color color,
        Color skyColor, Color equatorColor, Color groundColor)
    {
        this.sunAngle = sunAngle;
        mainLightIntensity = intensity;
        mainLightColor = color;
        this.skyColor = skyColor;
        this.equatorColor = equatorColor;
        this.groundColor = groundColor;

        if (mainLight != null)
        {
            mainLight.transform.rotation = Quaternion.Euler(sunAngle);
            mainLight.intensity = intensity;
            mainLight.color = color;
        }

        RenderSettings.ambientSkyColor = skyColor;
        RenderSettings.ambientEquatorColor = equatorColor;
        RenderSettings.ambientGroundColor = groundColor;
    }

    /// <summary>
    /// Bakes lightmaps for the scene.
    /// </summary>
    [ContextMenu("Bake Lighting")]
    public void BakeLighting()
    {
        #if UNITY_EDITOR
        UnityEditor.Lightmapping.BakeAsync();
        Debug.Log("[SceneLightingSetup] Started light baking...");
        #endif
    }

    /// <summary>
    /// Clears baked lightmaps.
    /// </summary>
    [ContextMenu("Clear Baked Lighting")]
    public void ClearBakedLighting()
    {
        #if UNITY_EDITOR
        UnityEditor.Lightmapping.Clear();
        Debug.Log("[SceneLightingSetup] Cleared baked lighting");
        #endif
    }

    /// <summary>
    /// Enables or disables realtime shadows (for performance).
    /// </summary>
    public void SetRealtimeShadows(bool enabled)
    {
        realtimeShadowsEnabled = enabled;
        if (mainLight != null)
        {
            mainLight.shadows = enabled ? shadowType : LightShadows.None;
        }
    }

    public TimeOfDayPreset CurrentPreset => currentPreset;
    public Light MainLight => mainLight;
    public bool RealtimeShadowsEnabled => realtimeShadowsEnabled;
}
