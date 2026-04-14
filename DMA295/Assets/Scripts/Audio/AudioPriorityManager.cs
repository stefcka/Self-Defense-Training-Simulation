using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Enforces audio priority rules - only one NPC speaks at a time.
/// Also handles Meta Spatializer integration for spatial audio.
///
/// Per TDD Section 8.2:
/// "The Audio Priority Manager enforces the rule that at most one NPC speaks
/// at a time. Simultaneous NPC dialogue is prohibited because it creates
/// confusion in spatial audio and makes subtitles unreadable."
///
/// Per issue #87:
/// "Configure the Meta Spatializer plugin across all audio sources.
/// Set up room acoustics simulation parameters for the outdoor bus stop environment."
///
/// Priority:
/// 1. Narrator (highest)
/// 2. Critical NPC (Homeless during Phase 1, Criminal during Phase 2)
/// 3. Ambient NPC (lowest)
/// </summary>
public class AudioPriorityManager : MonoBehaviour
{
    public static AudioPriorityManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private float duckVolume = 0.2f;
    [SerializeField] private float duckFadeTime = 0.2f;
    [SerializeField] private float voiceRecognitionDuckVolume = 0.5f;

    [Header("Meta Spatializer Settings")]
    [SerializeField] private bool enableMetaSpatializer = true;
    [SerializeField] private float minDistance = 1f;
    [SerializeField] private float maxDistance = 15f;
    [SerializeField] private AnimationCurve distanceAttenuation;
    [SerializeField] private float roomReverbLevel = 0.1f; // Low for outdoor

    [Header("Current State")]
    [SerializeField] private string currentSpeakerId = "";
    [SerializeField] private AudioPriority currentPriority = AudioPriority.None;
    [SerializeField] private bool isVoiceRecognitionActive = false;

    public enum AudioPriority
    {
        None = 0,
        Ambient = 1,
        CriticalNPC = 2,
        Narrator = 3
    }

    // Registered audio sources
    private Dictionary<string, AudioSourceData> registeredSources = new Dictionary<string, AudioSourceData>();

    private class AudioSourceData
    {
        public AudioSource Source;
        public AudioPriority Priority;
        public float OriginalVolume;
        public bool IsDucked;
    }

    // Queue of pending audio requests
    private Queue<AudioRequest> pendingRequests = new Queue<AudioRequest>();

    private struct AudioRequest
    {
        public string SpeakerId;
        public AudioClip Clip;
        public AudioPriority Priority;
    }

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
        // Subscribe to voice recognition events
        if (GestureRecognizer.Instance != null)
        {
            GestureRecognizer.Instance.OnVoiceActivationTriggered += OnVoiceActivationStart;
        }
    }

    private void Update()
    {
        // Check if current speaker finished
        if (!string.IsNullOrEmpty(currentSpeakerId))
        {
            if (registeredSources.TryGetValue(currentSpeakerId, out var data))
            {
                if (!data.Source.isPlaying)
                {
                    OnSpeakerFinished(currentSpeakerId);
                }
            }
        }

        // Process pending requests
        ProcessPendingRequests();
    }

    #region Registration

    /// <summary>
    /// Registers an audio source with the priority manager.
    /// </summary>
    public void RegisterSource(string id, AudioSource source, AudioPriority priority)
    {
        if (registeredSources.ContainsKey(id))
        {
            registeredSources[id].Source = source;
            registeredSources[id].Priority = priority;
        }
        else
        {
            registeredSources[id] = new AudioSourceData
            {
                Source = source,
                Priority = priority,
                OriginalVolume = source.volume,
                IsDucked = false
            };
        }
    }

    /// <summary>
    /// Unregisters an audio source.
    /// </summary>
    public void UnregisterSource(string id)
    {
        registeredSources.Remove(id);

        if (currentSpeakerId == id)
        {
            currentSpeakerId = "";
            currentPriority = AudioPriority.None;
            RestoreAllVolumes();
        }
    }

    #endregion

    #region Playback Control

    /// <summary>
    /// Requests to play audio. Will be queued if lower priority than current.
    /// </summary>
    public bool RequestSpeak(string speakerId, AudioClip clip, AudioPriority priority)
    {
        if (clip == null)
            return false;

        // If higher or equal priority, interrupt current
        if (priority >= currentPriority)
        {
            // Stop current if any
            if (!string.IsNullOrEmpty(currentSpeakerId) && registeredSources.ContainsKey(currentSpeakerId))
            {
                registeredSources[currentSpeakerId].Source.Stop();
            }

            // Start new speaker
            PlaySpeaker(speakerId, clip, priority);
            return true;
        }
        else
        {
            // Queue the request
            pendingRequests.Enqueue(new AudioRequest
            {
                SpeakerId = speakerId,
                Clip = clip,
                Priority = priority
            });
            return false;
        }
    }

    private void PlaySpeaker(string speakerId, AudioClip clip, AudioPriority priority)
    {
        if (!registeredSources.TryGetValue(speakerId, out var speakerData))
        {
            Debug.LogWarning($"[AudioPriorityManager] Speaker not registered: {speakerId}");
            return;
        }

        currentSpeakerId = speakerId;
        currentPriority = priority;

        // Duck other sources
        DuckOtherSources(speakerId);

        // Play the clip
        speakerData.Source.clip = clip;
        speakerData.Source.volume = speakerData.OriginalVolume;
        speakerData.Source.Play();

        // Notify subtitle manager
        EventBus.Publish(new SpeakerChangedEvent
        {
            SpeakerId = speakerId,
            Priority = priority
        });

        Debug.Log($"[AudioPriorityManager] Now speaking: {speakerId} ({priority})");
    }

    private void OnSpeakerFinished(string speakerId)
    {
        if (currentSpeakerId != speakerId)
            return;

        currentSpeakerId = "";
        currentPriority = AudioPriority.None;

        RestoreAllVolumes();

        EventBus.Publish(new SpeakerChangedEvent
        {
            SpeakerId = "",
            Priority = AudioPriority.None
        });
    }

    private void ProcessPendingRequests()
    {
        if (currentPriority == AudioPriority.None && pendingRequests.Count > 0)
        {
            var request = pendingRequests.Dequeue();

            if (registeredSources.ContainsKey(request.SpeakerId))
            {
                PlaySpeaker(request.SpeakerId, request.Clip, request.Priority);
            }
        }
    }

    #endregion

    #region Volume Control

    private void DuckOtherSources(string excludeId)
    {
        foreach (var kvp in registeredSources)
        {
            if (kvp.Key != excludeId && !kvp.Value.IsDucked)
            {
                StartCoroutine(FadeVolume(kvp.Value, duckVolume, duckFadeTime));
                kvp.Value.IsDucked = true;
            }
        }
    }

    private void RestoreAllVolumes()
    {
        foreach (var kvp in registeredSources)
        {
            if (kvp.Value.IsDucked)
            {
                StartCoroutine(FadeVolume(kvp.Value, kvp.Value.OriginalVolume, duckFadeTime));
                kvp.Value.IsDucked = false;
            }
        }
    }

    private System.Collections.IEnumerator FadeVolume(AudioSourceData data, float targetVolume, float duration)
    {
        if (data.Source == null) yield break;

        float startVolume = data.Source.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (data.Source != null)
            {
                data.Source.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / duration);
            }
            yield return null;
        }

        if (data.Source != null)
        {
            data.Source.volume = targetVolume;
        }
    }

    #endregion

    #region Voice Recognition Ducking

    private void OnVoiceActivationStart()
    {
        if (!isVoiceRecognitionActive)
        {
            isVoiceRecognitionActive = true;
            DuckAllForVoiceRecognition();
        }
    }

    /// <summary>
    /// Call when voice recognition listen window closes.
    /// </summary>
    public void OnVoiceActivationEnd()
    {
        if (isVoiceRecognitionActive)
        {
            isVoiceRecognitionActive = false;
            RestoreFromVoiceRecognitionDuck();
        }
    }

    private void DuckAllForVoiceRecognition()
    {
        foreach (var kvp in registeredSources)
        {
            if (kvp.Value.Source != null)
            {
                kvp.Value.Source.volume *= voiceRecognitionDuckVolume;
            }
        }

        // Also duck ambient audio via AudioListener or AudioMixer if available
        AudioListener.volume = voiceRecognitionDuckVolume;
    }

    private void RestoreFromVoiceRecognitionDuck()
    {
        foreach (var kvp in registeredSources)
        {
            if (kvp.Value.Source != null && !kvp.Value.IsDucked)
            {
                kvp.Value.Source.volume = kvp.Value.OriginalVolume;
            }
        }

        AudioListener.volume = 1f;
    }

    #endregion

    /// <summary>
    /// Gets the current speaker ID.
    /// </summary>
    public string GetCurrentSpeaker() => currentSpeakerId;

    /// <summary>
    /// Checks if a specific source is currently speaking.
    /// </summary>
    public bool IsSpeaking(string speakerId) => currentSpeakerId == speakerId;

    #region Meta Spatializer Integration

    /// <summary>
    /// Configures an audio source for Meta Spatializer spatial audio.
    /// Per issue #87: "Configure the Meta Spatializer plugin across all audio sources."
    /// </summary>
    public void ConfigureMetaSpatializer(AudioSource source)
    {
        if (source == null || !enableMetaSpatializer) return;

        // Enable spatialization
        source.spatialize = true;
        source.spatialBlend = 1f; // Full 3D

        // Configure distance attenuation for bus stop scale
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.rolloffMode = AudioRolloffMode.Custom;

        // Apply custom rolloff curve if available
        if (distanceAttenuation != null && distanceAttenuation.keys.Length > 0)
        {
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, distanceAttenuation);
        }
        else
        {
            // Default outdoor attenuation curve
            source.rolloffMode = AudioRolloffMode.Linear;
        }

        // Doppler settings (minimal for VR comfort)
        source.dopplerLevel = 0.2f;

        // Spread for voice sources
        source.spread = 30f;

        #if UNITY_ANDROID && !UNITY_EDITOR
        // Meta XR Audio specific settings
        ConfigureMetaXRAudio(source);
        #endif

        Debug.Log($"[AudioPriorityManager] Configured Meta Spatializer for: {source.gameObject.name}");
    }

    /// <summary>
    /// Configures all registered audio sources for Meta Spatializer.
    /// </summary>
    public void ConfigureAllSourcesForSpatializer()
    {
        foreach (var kvp in registeredSources)
        {
            if (kvp.Value.Source != null)
            {
                ConfigureMetaSpatializer(kvp.Value.Source);
            }
        }

        Debug.Log($"[AudioPriorityManager] Configured {registeredSources.Count} sources for Meta Spatializer.");
    }

    private void ConfigureMetaXRAudio(AudioSource source)
    {
        // Meta XR Audio plugin integration
        // Configure basic Unity spatialization as fallback
        // Full Meta XR Audio requires additional package setup

        if (source != null)
        {
            source.spatialize = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 15f;
        }

        // Note: For full Meta XR Audio spatialization, add the Meta XR Audio package
        // and configure MetaXRAudioSource components manually or via prefabs
    }

    /// <summary>
    /// Sets the room reverb level for all spatial audio.
    /// Lower values for outdoor environments like the bus stop.
    /// </summary>
    public void SetRoomReverbLevel(float level)
    {
        roomReverbLevel = Mathf.Clamp01(level);

        // Room reverb would be applied via Meta XR Audio or Unity Audio Mixer
        // For now, this stores the value for reference
        Debug.Log($"[AudioPriorityManager] Room reverb level set to {roomReverbLevel}");
    }

    /// <summary>
    /// Creates a default distance attenuation curve for outdoor environments.
    /// </summary>
    public static AnimationCurve CreateOutdoorAttenuationCurve()
    {
        return new AnimationCurve(
            new Keyframe(0f, 1f),      // Full volume at min distance
            new Keyframe(0.3f, 0.7f),  // Gradual drop
            new Keyframe(0.6f, 0.3f),  // Continue dropping
            new Keyframe(1f, 0f)       // Silent at max distance
        );
    }

    private void InitializeDefaultAttenuation()
    {
        if (distanceAttenuation == null || distanceAttenuation.keys.Length == 0)
        {
            distanceAttenuation = CreateOutdoorAttenuationCurve();
        }
    }

    #endregion
}

// Event for speaker changes
public struct SpeakerChangedEvent
{
    public string SpeakerId;
    public AudioPriorityManager.AudioPriority Priority;
}
