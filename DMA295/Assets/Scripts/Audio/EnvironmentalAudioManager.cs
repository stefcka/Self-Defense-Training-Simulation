using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages environmental/ambient audio for the bus stop scenario.
///
/// Per issue #81: "Create and implement environmental audio assets including:
/// - Ambient city soundscape (traffic, distant sirens, urban noise)
/// - Bus stop specific sounds (engine idle, door mechanics)
/// - Time-of-day ambient variations
/// - Weather audio (if implemented)"
/// </summary>
public class EnvironmentalAudioManager : MonoBehaviour
{
    private static EnvironmentalAudioManager _instance;
    public static EnvironmentalAudioManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<EnvironmentalAudioManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Ambient Layers")]
    [SerializeField] private AmbientLayer cityAmbience;
    [SerializeField] private AmbientLayer trafficNearby;
    [SerializeField] private AmbientLayer trafficDistant;
    [SerializeField] private AmbientLayer busStopAmbience;

    [Header("One-Shot Sounds")]
    [SerializeField] private AudioClip[] carPassBySounds;
    [SerializeField] private AudioClip[] hornSounds;
    [SerializeField] private AudioClip[] sirenSounds;
    [SerializeField] private AudioClip[] birdSounds;
    [SerializeField] private AudioClip[] pedestrianFootsteps;
    [SerializeField] private AudioClip[] distantVoices;

    [Header("Bus Sounds")]
    [SerializeField] private AudioClip busApproach;
    [SerializeField] private AudioClip busIdle;
    [SerializeField] private AudioClip busDoorOpen;
    [SerializeField] private AudioClip busDoorClose;
    [SerializeField] private AudioClip busDepart;
    [SerializeField] private AudioClip busHorn;

    [Header("Settings")]
    [SerializeField] private float masterAmbientVolume = 0.6f;
    [SerializeField] private float oneShowtMinInterval = 5f;
    [SerializeField] private float oneShotMaxInterval = 15f;
    [SerializeField] private float spatialBlend = 0.8f;

    [Header("Scenario Integration")]
    [SerializeField] private bool autoStart = true;
    [SerializeField] private bool adjustForTension = true;
    [SerializeField] private float tensionDuckAmount = 0.3f;

    [Header("Intro Music")]
    [SerializeField] private bool playIntroMusic = true;
    [SerializeField] private float introMusicDuration = 5f;
    [SerializeField] private float introMusicVolume = 0.5f;

    // Runtime state
    private float oneShotTimer = 0f;
    private float currentTensionLevel = 0f;
    private bool isPlaying = false;
    private AudioSource busAudioSource;
    private AudioSource introMusicSource;

    [System.Serializable]
    public class AmbientLayer
    {
        public string name;
        public AudioClip clip;
        public AudioSource source;
        [Range(0f, 1f)]
        public float baseVolume = 0.5f;
        public bool loop = true;
        public float fadeInTime = 2f;
        public float fadeOutTime = 2f;

        [HideInInspector]
        public float targetVolume;
        [HideInInspector]
        public bool isActive;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        InitializeAudioSources();
    }

    private void Start()
    {
        LoadSettings();
        SubscribeToEvents();

        if (autoStart)
        {
            StartAmbience();
        }

        if (playIntroMusic)
        {
            StartCoroutine(WaitForStatusBarThenPlayIntroMusic());
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }

    private void Update()
    {
        if (!isPlaying)
            return;

        UpdateAmbientLayers();
        UpdateOneShotTimer();
    }

    private void InitializeAudioSources()
    {
        // Initialize ambient layers
        InitializeLayer(ref cityAmbience, "CityAmbience");
        InitializeLayer(ref trafficNearby, "TrafficNearby");
        InitializeLayer(ref trafficDistant, "TrafficDistant");
        InitializeLayer(ref busStopAmbience, "BusStopAmbience");

        // Create bus audio source
        GameObject busAudioObj = new GameObject("BusAudio");
        busAudioObj.transform.SetParent(transform);
        busAudioSource = busAudioObj.AddComponent<AudioSource>();
        busAudioSource.spatialBlend = 1f; // Full 3D
        busAudioSource.minDistance = 2f;
        busAudioSource.maxDistance = 30f;
        busAudioSource.playOnAwake = false;
    }

    private void InitializeLayer(ref AmbientLayer layer, string name)
    {
        if (layer == null)
        {
            layer = new AmbientLayer { name = name };
        }

        if (layer.source == null)
        {
            GameObject layerObj = new GameObject($"AmbientLayer_{name}");
            layerObj.transform.SetParent(transform);
            layer.source = layerObj.AddComponent<AudioSource>();
        }

        layer.source.clip = layer.clip;
        layer.source.loop = layer.loop;
        layer.source.volume = 0f;
        layer.source.spatialBlend = 0f; // 2D ambient
        layer.source.playOnAwake = false;
        layer.targetVolume = layer.baseVolume;
    }

    private void LoadSettings()
    {
        masterAmbientVolume = PlayerPrefs.GetFloat("AmbientVolume", 0.6f);
    }

    #region Event Subscriptions

    private void SubscribeToEvents()
    {
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<TensionChangedEvent>(OnTensionChanged);
        EventBus.Subscribe<BusArrivalEvent>(OnBusArrival);
    }

    private void UnsubscribeFromEvents()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<TensionChangedEvent>(OnTensionChanged);
        EventBus.Unsubscribe<BusArrivalEvent>(OnBusArrival);
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        switch (e.NewState)
        {
            case ScenarioState.Scanning:
                // Full ambience during scanning
                SetLayerTarget(cityAmbience, 1f);
                SetLayerTarget(trafficNearby, 0.8f);
                SetLayerTarget(trafficDistant, 0.6f);
                SetLayerTarget(busStopAmbience, 0.7f);
                break;

            case ScenarioState.Phase1_SocialViolence:
            case ScenarioState.Phase2_Approach:
                // Reduce ambience to focus on NPC
                SetLayerTarget(cityAmbience, 0.5f);
                SetLayerTarget(trafficNearby, 0.4f);
                SetLayerTarget(trafficDistant, 0.3f);
                SetLayerTarget(busStopAmbience, 0.4f);
                break;

            case ScenarioState.Debrief:
                // Quiet for debrief
                SetLayerTarget(cityAmbience, 0.2f);
                SetLayerTarget(trafficNearby, 0.1f);
                SetLayerTarget(trafficDistant, 0.1f);
                SetLayerTarget(busStopAmbience, 0.2f);
                break;

            default:
                // Normal levels
                SetLayerTarget(cityAmbience, 0.7f);
                SetLayerTarget(trafficNearby, 0.5f);
                SetLayerTarget(trafficDistant, 0.5f);
                SetLayerTarget(busStopAmbience, 0.5f);
                break;
        }
    }

    private void OnTensionChanged(TensionChangedEvent e)
    {
        currentTensionLevel = e.TensionLevel;

        if (adjustForTension)
        {
            // Duck ambient sounds as tension rises
            float duckMultiplier = 1f - (currentTensionLevel * tensionDuckAmount);

            SetLayerTarget(cityAmbience, cityAmbience.baseVolume * duckMultiplier);
            SetLayerTarget(trafficNearby, trafficNearby.baseVolume * duckMultiplier);
            SetLayerTarget(trafficDistant, trafficDistant.baseVolume * duckMultiplier);
        }
    }

    private void OnBusArrival(BusArrivalEvent e)
    {
        if (e.IsArriving)
        {
            PlayBusApproach(e.BusPosition);
        }
        else
        {
            PlayBusDepart(e.BusPosition);
        }
    }

    #endregion

    #region Ambient Layer Management

    private void SetLayerTarget(AmbientLayer layer, float targetMultiplier)
    {
        if (layer == null)
            return;

        layer.targetVolume = layer.baseVolume * targetMultiplier * masterAmbientVolume;
    }

    private void UpdateAmbientLayers()
    {
        UpdateLayer(cityAmbience);
        UpdateLayer(trafficNearby);
        UpdateLayer(trafficDistant);
        UpdateLayer(busStopAmbience);
    }

    private void UpdateLayer(AmbientLayer layer)
    {
        if (layer == null || layer.source == null)
            return;

        float currentVolume = layer.source.volume;
        float targetVolume = layer.targetVolume;

        if (!Mathf.Approximately(currentVolume, targetVolume))
        {
            float fadeSpeed = currentVolume < targetVolume
                ? 1f / layer.fadeInTime
                : 1f / layer.fadeOutTime;

            layer.source.volume = Mathf.MoveTowards(currentVolume, targetVolume, fadeSpeed * Time.deltaTime);
        }
    }

    #endregion

    #region One-Shot Sounds

    private void UpdateOneShotTimer()
    {
        oneShotTimer -= Time.deltaTime;

        if (oneShotTimer <= 0f)
        {
            PlayRandomOneShot();
            oneShotTimer = Random.Range(oneShowtMinInterval, oneShotMaxInterval);

            // Reduce frequency during high tension
            oneShotTimer *= (1f + currentTensionLevel);
        }
    }

    private void PlayRandomOneShot()
    {
        // Weight the selection
        float rand = Random.value;

        if (rand < 0.3f && carPassBySounds.Length > 0)
        {
            PlayRandomFromArray(carPassBySounds, GetRandomNearbyPosition(), 0.4f);
        }
        else if (rand < 0.4f && birdSounds.Length > 0)
        {
            PlayRandomFromArray(birdSounds, GetRandomSkyPosition(), 0.3f);
        }
        else if (rand < 0.5f && distantVoices.Length > 0)
        {
            PlayRandomFromArray(distantVoices, GetRandomDistantPosition(), 0.2f);
        }
        else if (rand < 0.55f && hornSounds.Length > 0)
        {
            PlayRandomFromArray(hornSounds, GetRandomDistantPosition(), 0.3f);
        }
        else if (rand < 0.57f && sirenSounds.Length > 0)
        {
            PlayRandomFromArray(sirenSounds, GetRandomDistantPosition(), 0.25f);
        }
    }

    private void PlayRandomFromArray(AudioClip[] clips, Vector3 position, float volume)
    {
        if (clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, position, volume * masterAmbientVolume);
        }
    }

    private Vector3 GetRandomNearbyPosition()
    {
        Vector3 playerPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = Random.Range(5f, 15f);

        return playerPos + new Vector3(Mathf.Cos(angle) * distance, 0, Mathf.Sin(angle) * distance);
    }

    private Vector3 GetRandomDistantPosition()
    {
        Vector3 playerPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = Random.Range(20f, 40f);

        return playerPos + new Vector3(Mathf.Cos(angle) * distance, Random.Range(0f, 5f), Mathf.Sin(angle) * distance);
    }

    private Vector3 GetRandomSkyPosition()
    {
        Vector3 playerPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = Random.Range(10f, 25f);

        return playerPos + new Vector3(Mathf.Cos(angle) * distance, Random.Range(5f, 15f), Mathf.Sin(angle) * distance);
    }

    #endregion

    #region Bus Sounds

    public void PlayBusApproach(Vector3 busPosition)
    {
        if (busApproach == null)
            return;

        busAudioSource.transform.position = busPosition;
        busAudioSource.clip = busApproach;
        busAudioSource.volume = masterAmbientVolume;
        busAudioSource.loop = false;
        busAudioSource.Play();
    }

    public void PlayBusIdle(Vector3 busPosition)
    {
        if (busIdle == null)
            return;

        busAudioSource.transform.position = busPosition;
        busAudioSource.clip = busIdle;
        busAudioSource.volume = masterAmbientVolume * 0.5f;
        busAudioSource.loop = true;
        busAudioSource.Play();
    }

    public void PlayBusDoorOpen()
    {
        if (busDoorOpen != null && busAudioSource != null)
        {
            busAudioSource.PlayOneShot(busDoorOpen, masterAmbientVolume);
        }
    }

    public void PlayBusDoorClose()
    {
        if (busDoorClose != null && busAudioSource != null)
        {
            busAudioSource.PlayOneShot(busDoorClose, masterAmbientVolume);
        }
    }

    public void PlayBusDepart(Vector3 busPosition)
    {
        if (busDepart == null)
            return;

        busAudioSource.transform.position = busPosition;
        busAudioSource.clip = busDepart;
        busAudioSource.volume = masterAmbientVolume;
        busAudioSource.loop = false;
        busAudioSource.Play();
    }

    public void PlayBusHorn()
    {
        if (busHorn != null && busAudioSource != null)
        {
            busAudioSource.PlayOneShot(busHorn, masterAmbientVolume);
        }
    }

    public void StopBusAudio()
    {
        if (busAudioSource != null)
        {
            busAudioSource.Stop();
        }
    }

    #endregion

    #region Intro Music

    /// <summary>
    /// Waits for StatusBar to be visible before playing intro music.
    /// </summary>
    private System.Collections.IEnumerator WaitForStatusBarThenPlayIntroMusic()
    {
        // Wait until StatusBar exists and is enabled
        float waitTimeout = 10f;
        float waitTime = 0f;

        while (waitTime < waitTimeout)
        {
            if (StatusBar.Instance != null && StatusBar.Instance.IsEnabled)
            {
                Debug.Log("[EnvironmentalAudioManager] StatusBar is visible, playing intro music");
                PlayIntroMusic();
                yield break;
            }

            yield return null;
            waitTime += Time.deltaTime;
        }

        // Timeout - play anyway
        Debug.LogWarning("[EnvironmentalAudioManager] StatusBar not found after timeout, playing intro music anyway");
        PlayIntroMusic();
    }

    /// <summary>
    /// Plays the intro music for the configured duration.
    /// </summary>
    private void PlayIntroMusic()
    {
        // Load soundtrack from Resources
        AudioClip introClip = Resources.Load<AudioClip>("Audio/soundtrack");
        if (introClip == null)
        {
            Debug.LogWarning("[EnvironmentalAudioManager] Could not load intro music from Resources/Audio/soundtrack");
            return;
        }

        // Create audio source for intro music
        if (introMusicSource == null)
        {
            GameObject introObj = new GameObject("IntroMusic");
            introObj.transform.SetParent(transform);
            introMusicSource = introObj.AddComponent<AudioSource>();
            introMusicSource.spatialBlend = 0f; // 2D sound
            introMusicSource.playOnAwake = false;
        }

        introMusicSource.clip = introClip;
        introMusicSource.volume = introMusicVolume;
        introMusicSource.loop = false;
        introMusicSource.Play();

        Debug.Log($"[EnvironmentalAudioManager] Playing intro music for {introMusicDuration} seconds");

        // Stop after duration
        StartCoroutine(StopIntroMusicAfterDelay(introMusicDuration));
    }

    private System.Collections.IEnumerator StopIntroMusicAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (introMusicSource != null && introMusicSource.isPlaying)
        {
            // Fade out over 1 second
            float fadeTime = 1f;
            float startVolume = introMusicSource.volume;

            for (float t = 0; t < fadeTime; t += Time.deltaTime)
            {
                introMusicSource.volume = Mathf.Lerp(startVolume, 0f, t / fadeTime);
                yield return null;
            }

            introMusicSource.Stop();
            introMusicSource.volume = startVolume; // Reset for potential replay
            Debug.Log("[EnvironmentalAudioManager] Intro music stopped");
        }
    }

    /// <summary>
    /// Stops the intro music immediately.
    /// </summary>
    public void StopIntroMusic()
    {
        if (introMusicSource != null)
        {
            introMusicSource.Stop();
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Starts playing all ambient layers.
    /// </summary>
    public void StartAmbience()
    {
        isPlaying = true;

        StartLayer(cityAmbience);
        StartLayer(trafficNearby);
        StartLayer(trafficDistant);
        StartLayer(busStopAmbience);

        oneShotTimer = Random.Range(oneShowtMinInterval, oneShotMaxInterval);

        Debug.Log("[EnvironmentalAudioManager] Ambience started");
    }

    /// <summary>
    /// Stops all ambient sounds.
    /// </summary>
    public void StopAmbience()
    {
        isPlaying = false;

        StopLayer(cityAmbience);
        StopLayer(trafficNearby);
        StopLayer(trafficDistant);
        StopLayer(busStopAmbience);

        Debug.Log("[EnvironmentalAudioManager] Ambience stopped");
    }

    /// <summary>
    /// Pauses ambient sounds (doesn't reset state).
    /// </summary>
    public void PauseAmbience()
    {
        if (cityAmbience?.source != null) cityAmbience.source.Pause();
        if (trafficNearby?.source != null) trafficNearby.source.Pause();
        if (trafficDistant?.source != null) trafficDistant.source.Pause();
        if (busStopAmbience?.source != null) busStopAmbience.source.Pause();
    }

    /// <summary>
    /// Resumes paused ambient sounds.
    /// </summary>
    public void ResumeAmbience()
    {
        if (cityAmbience?.source != null) cityAmbience.source.UnPause();
        if (trafficNearby?.source != null) trafficNearby.source.UnPause();
        if (trafficDistant?.source != null) trafficDistant.source.UnPause();
        if (busStopAmbience?.source != null) busStopAmbience.source.UnPause();
    }

    private void StartLayer(AmbientLayer layer)
    {
        if (layer?.source != null && layer.clip != null)
        {
            layer.source.Play();
            layer.isActive = true;
        }
    }

    private void StopLayer(AmbientLayer layer)
    {
        if (layer?.source != null)
        {
            layer.source.Stop();
            layer.isActive = false;
        }
    }

    /// <summary>
    /// Sets the master ambient volume.
    /// </summary>
    public void SetMasterVolume(float volume)
    {
        masterAmbientVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat("AmbientVolume", masterAmbientVolume);
    }

    public bool IsPlaying => isPlaying;
    public float CurrentTensionLevel => currentTensionLevel;

    #endregion
}

#region Supporting Events

public struct TensionChangedEvent
{
    public float TensionLevel;
    public float PreviousLevel;
}

public struct BusArrivalEvent
{
    public bool IsArriving;
    public Vector3 BusPosition;
}

#endregion
