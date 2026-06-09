using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Monitors all AudioSources in the scene and logs when audio starts/stops playing.
/// Attach to GameManager or any persistent object.
/// </summary>
public class AudioDebugLogger : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool enableLogging = true;
    [SerializeField] private bool logOnlyNamedClips = false; // Skip logging for null clip names
    [SerializeField] private float scanInterval = 0.1f; // How often to check for new AudioSources

    private Dictionary<AudioSource, AudioSourceState> trackedSources = new Dictionary<AudioSource, AudioSourceState>();
    private float lastScanTime;

    private class AudioSourceState
    {
        public bool wasPlaying;
        public AudioClip lastClip;
        public string sourcePath;
    }

    private void Start()
    {
        Debug.Log("[AudioDebugLogger] Started monitoring audio sources");
        ScanForAudioSources();
    }

    private void Update()
    {
        if (!enableLogging) return;

        // Periodically scan for new AudioSources
        if (Time.unscaledTime - lastScanTime > scanInterval)
        {
            ScanForAudioSources();
            lastScanTime = Time.unscaledTime;
        }

        // Check state changes on all tracked sources
        List<AudioSource> toRemove = null;

        foreach (var kvp in trackedSources)
        {
            AudioSource source = kvp.Key;
            AudioSourceState state = kvp.Value;

            // Handle destroyed sources
            if (source == null)
            {
                toRemove ??= new List<AudioSource>();
                toRemove.Add(source);
                continue;
            }

            bool isPlaying = source.isPlaying;
            AudioClip currentClip = source.clip;

            // Detect start
            if (isPlaying && !state.wasPlaying)
            {
                string clipName = currentClip != null ? currentClip.name : "(no clip)";
                if (!logOnlyNamedClips || currentClip != null)
                {
                    Debug.Log($"[Audio START] \"{clipName}\" on {state.sourcePath}");
                }
                state.lastClip = currentClip;
            }
            // Detect stop
            else if (!isPlaying && state.wasPlaying)
            {
                string clipName = state.lastClip != null ? state.lastClip.name : "(no clip)";
                if (!logOnlyNamedClips || state.lastClip != null)
                {
                    Debug.Log($"[Audio STOP] \"{clipName}\" on {state.sourcePath}");
                }
            }
            // Detect clip change while playing
            else if (isPlaying && currentClip != state.lastClip)
            {
                string oldClipName = state.lastClip != null ? state.lastClip.name : "(no clip)";
                string newClipName = currentClip != null ? currentClip.name : "(no clip)";
                if (!logOnlyNamedClips || currentClip != null)
                {
                    Debug.Log($"[Audio CHANGE] \"{oldClipName}\" -> \"{newClipName}\" on {state.sourcePath}");
                }
                state.lastClip = currentClip;
            }

            state.wasPlaying = isPlaying;
        }

        // Clean up destroyed sources
        if (toRemove != null)
        {
            foreach (var source in toRemove)
            {
                trackedSources.Remove(source);
            }
        }
    }

    private void ScanForAudioSources()
    {
        AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var source in allSources)
        {
            if (!trackedSources.ContainsKey(source))
            {
                trackedSources[source] = new AudioSourceState
                {
                    wasPlaying = source.isPlaying,
                    lastClip = source.clip,
                    sourcePath = GetGameObjectPath(source.gameObject)
                };
            }
        }
    }

    private string GetGameObjectPath(GameObject obj)
    {
        string path = obj.name;
        Transform parent = obj.transform.parent;

        // Limit depth to avoid super long paths
        int depth = 0;
        while (parent != null && depth < 3)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
            depth++;
        }

        if (parent != null)
        {
            path = ".../" + path;
        }

        return path;
    }

    /// <summary>
    /// Manually log a PlayOneShot call (call this from other scripts if needed)
    /// </summary>
    public static void LogPlayOneShot(AudioSource source, AudioClip clip)
    {
        if (clip != null)
        {
            string sourceName = source != null ? source.gameObject.name : "Unknown";
            Debug.Log($"[Audio PlayOneShot] \"{clip.name}\" on {sourceName}");
        }
    }
}
