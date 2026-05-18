using UnityEngine;
using System;
using Meta.WitAi.Dictation;

/// <summary>
/// Voice backend using Meta's Dictation BuildingBlock for speech-to-text.
///
/// This backend uses the on-device dictation capabilities of the Meta Quest,
/// which provides real-time transcription without requiring a Wit.ai server token.
///
/// Usage:
/// 1. Add the [BuildingBlock] Dictation to your scene via the Meta Building Blocks menu
/// 2. Set VoiceInputManager's activeBackend to MetaDictation
/// 3. The backend will auto-find the DictationService or you can assign it manually
/// </summary>
public class MetaDictationBackend : MonoBehaviour, IVoiceBackend
{
    [Header("Dictation Service Reference")]
    [SerializeField] private DictationService dictationService;

    [Header("Settings")]
    [Tooltip("Minimum confidence threshold for phrase matching (0-1)")]
    [SerializeField] private float confidenceThreshold = 0.5f;

    [Tooltip("Use partial transcriptions for faster response (may be less accurate)")]
    [SerializeField] private bool usePartialTranscriptions = true;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogging = true;
    [SerializeField] private string lastTranscription = "";

    public event Action<string> OnPhraseDetected;

    private string[] keywords;
    private bool isListening = false;
    private bool isSubscribed = false;
    private bool initializedKeywords = false;

    /// <summary>
    /// Returns true if dictation is properly set up and listening.
    /// </summary>
    public bool IsDictationReady => dictationService != null && isSubscribed && isListening;

    /// <summary>
    /// Returns diagnostic info about dictation state.
    /// </summary>
    public string GetDiagnosticStatus()
    {
        if (dictationService == null)
            return "MIC OFF (no DictationService)";
        if (!isSubscribed)
            return "MIC OFF (not subscribed)";
        if (!isListening)
            return "MIC OFF (not listening)";
        return "MIC ON";
    }

    public void Initialize(string[] keywords)
    {
        Debug.Log($"[MetaDictationBackend] Initialize called with {keywords?.Length ?? 0} keywords");
        this.keywords = keywords;
        this.initializedKeywords = true;

        // Try to find and setup DictationService
        TryFindDictationService();
    }

    /// <summary>
    /// Attempts to find and connect to a DictationService.
    /// Can be called multiple times (e.g., after scene changes).
    /// </summary>
    private bool TryFindDictationService()
    {
        // Already have a valid service
        if (dictationService != null && isSubscribed)
        {
            Debug.Log("[MetaDictationBackend] Already have valid DictationService");
            return true;
        }

        // Try to find one
        if (dictationService == null)
        {
            dictationService = FindAnyObjectByType<DictationService>();
            Debug.Log($"[MetaDictationBackend] FindAnyObjectByType<DictationService> returned: {(dictationService != null ? dictationService.name : "NULL")}");
        }

        if (dictationService == null)
        {
            Debug.LogWarning("[MetaDictationBackend] No DictationService found in scene. " +
                "Voice commands will be available when a scene with [BuildingBlock] Dictation is loaded.");
            return false;
        }

        // Make the DictationService persist across scenes
        if (dictationService.transform.parent == null)
        {
            DontDestroyOnLoad(dictationService.gameObject);
            if (enableDebugLogging)
            {
                Debug.Log("[MetaDictationBackend] Made DictationService persistent across scenes.");
            }
        }

        // Subscribe to dictation events
        SubscribeToDictationEvents();

        if (enableDebugLogging)
        {
            Debug.Log($"[MetaDictationBackend] Connected to DictationService: {dictationService.name}. " +
                $"Keywords: {keywords?.Length ?? 0}");
        }

        return true;
    }

    private void SubscribeToDictationEvents()
    {
        if (dictationService == null || isSubscribed) return;

        if (dictationService.DictationEvents != null)
        {
            dictationService.DictationEvents.OnFullTranscription.AddListener(OnFullTranscription);

            if (usePartialTranscriptions)
            {
                dictationService.DictationEvents.OnPartialTranscription.AddListener(OnPartialTranscription);
            }

            isSubscribed = true;
            Debug.Log("[MetaDictationBackend] Subscribed to DictationEvents successfully");
        }
        else
        {
            Debug.LogError("[MetaDictationBackend] DictationEvents is NULL - transcription won't work!");
        }
    }

    private void UnsubscribeFromDictationEvents()
    {
        if (dictationService == null || !isSubscribed) return;

        if (dictationService.DictationEvents != null)
        {
            dictationService.DictationEvents.OnFullTranscription.RemoveListener(OnFullTranscription);
            dictationService.DictationEvents.OnPartialTranscription.RemoveListener(OnPartialTranscription);
        }

        isSubscribed = false;
    }

    public void StartListening()
    {
        Debug.Log($"[MetaDictationBackend] StartListening called. dictationService={dictationService != null}, isListening={isListening}, isSubscribed={isSubscribed}");

        // Try to find DictationService if we don't have one (e.g., scene changed)
        if (dictationService == null)
        {
            if (!TryFindDictationService())
            {
                Debug.LogWarning("[MetaDictationBackend] Cannot start - no DictationService found. " +
                    "Voice commands will be available when a scene with [BuildingBlock] Dictation is loaded.");
                return;
            }
        }

        if (isListening)
        {
            Debug.Log("[MetaDictationBackend] Already listening, skipping");
            return;
        }

        isListening = true;

        // Wrap activation in try-catch to handle destroyed Mic object
        try
        {
            dictationService.Activate();
            Debug.Log($"[MetaDictationBackend] Called dictationService.Activate() on {dictationService.name}");
        }
        catch (MissingReferenceException e)
        {
            Debug.LogWarning($"[MetaDictationBackend] Mic object was destroyed, attempting recovery: {e.Message}");
            isListening = false;
            StartCoroutine(RecoverFromDestroyedMic());
        }
    }

    /// <summary>
    /// Attempts to recover when the internal Mic object has been destroyed.
    /// Re-finds the DictationService and re-subscribes.
    /// </summary>
    private System.Collections.IEnumerator RecoverFromDestroyedMic()
    {
        Debug.Log("[MetaDictationBackend] Recovering from destroyed Mic...");

        // Unsubscribe from old service
        UnsubscribeFromDictationEvents();
        dictationService = null;

        // Wait a frame for Unity to clean up
        yield return null;

        // Try to find a new DictationService
        if (TryFindDictationService())
        {
            yield return new WaitForSecondsRealtime(0.2f);

            // Try to activate again
            try
            {
                isListening = true;
                dictationService.Activate();
                Debug.Log("[MetaDictationBackend] Recovery successful - dictation reactivated");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[MetaDictationBackend] Recovery failed: {e.Message}");
                isListening = false;
            }
        }
        else
        {
            Debug.LogWarning("[MetaDictationBackend] Recovery failed - no DictationService found");
        }
    }

    /// <summary>
    /// Force restart the dictation service. Call this if dictation stops working.
    /// </summary>
    public void ForceRestart()
    {
        Debug.Log("[MetaDictationBackend] ForceRestart called");

        if (dictationService != null)
        {
            dictationService.Deactivate();
            isListening = false;

            // Small delay then reactivate
            StartCoroutine(RestartCoroutine());
        }
    }

    private System.Collections.IEnumerator RestartCoroutine()
    {
        yield return new WaitForSecondsRealtime(0.1f);

        if (dictationService == null)
        {
            Debug.LogWarning("[MetaDictationBackend] DictationService is null during restart");
            yield break;
        }

        isListening = true;

        try
        {
            dictationService.Activate();
            Debug.Log("[MetaDictationBackend] Dictation reactivated after restart");
        }
        catch (MissingReferenceException e)
        {
            Debug.LogWarning($"[MetaDictationBackend] Mic destroyed during restart: {e.Message}");
            isListening = false;
            StartCoroutine(RecoverFromDestroyedMic());
        }
    }

    public void StopListening()
    {
        if (dictationService == null || !isListening)
        {
            return;
        }

        isListening = false;
        dictationService.Deactivate();

        if (enableDebugLogging)
        {
            Debug.Log("[MetaDictationBackend] Stopped listening");
        }
    }

    public void Shutdown()
    {
        StopListening();

        if (dictationService != null && dictationService.DictationEvents != null)
        {
            dictationService.DictationEvents.OnFullTranscription.RemoveListener(OnFullTranscription);
            dictationService.DictationEvents.OnPartialTranscription.RemoveListener(OnPartialTranscription);
        }

        if (enableDebugLogging)
        {
            Debug.Log("[MetaDictationBackend] Shutdown complete");
        }
    }

    private void OnPartialTranscription(string transcription)
    {
        Debug.Log($"[MetaDictationBackend] OnPartialTranscription called: \"{transcription}\", isListening={isListening}");

        if (!isListening || string.IsNullOrEmpty(transcription))
        {
            return;
        }

        lastTranscription = transcription;

        if (enableDebugLogging)
        {
            Debug.Log($"[MetaDictationBackend] Partial: \"{transcription}\"");
        }

        // Check for keyword matches in partial transcription
        string matchedPhrase = FindMatchingKeyword(transcription);
        if (!string.IsNullOrEmpty(matchedPhrase))
        {
            if (enableDebugLogging)
            {
                Debug.Log($"[MetaDictationBackend] Partial match found: \"{matchedPhrase}\"");
            }

            OnPhraseDetected?.Invoke(matchedPhrase);
        }
    }

    private void OnFullTranscription(string transcription)
    {
        Debug.Log($"[MetaDictationBackend] OnFullTranscription called: \"{transcription}\", isListening={isListening}");

        if (string.IsNullOrEmpty(transcription))
        {
            Debug.Log("[MetaDictationBackend] Transcription was empty, ignoring");
            // Re-activate for next transcription even on empty
            if (isListening && dictationService != null)
            {
                StartCoroutine(ReactivateAfterTranscription());
            }
            return;
        }

        lastTranscription = transcription;

        if (enableDebugLogging)
        {
            Debug.Log($"[MetaDictationBackend] Full transcription: \"{transcription}\"");
        }

        // Check for keyword matches
        string matchedPhrase = FindMatchingKeyword(transcription);
        if (!string.IsNullOrEmpty(matchedPhrase))
        {
            if (enableDebugLogging)
            {
                Debug.Log($"[MetaDictationBackend] Match found: \"{matchedPhrase}\"");
            }

            OnPhraseDetected?.Invoke(matchedPhrase);
        }
        else
        {
            // Even if no keyword match, still fire the event with the raw transcription
            // This allows for more flexible phrase handling
            OnPhraseDetected?.Invoke(transcription);
        }

        // Re-activate dictation for next transcription
        // Meta's DictationService ends the session after a full transcription
        if (isListening && dictationService != null)
        {
            StartCoroutine(ReactivateAfterTranscription());
        }
    }

    /// <summary>
    /// Re-activates dictation after a brief delay.
    /// Called after each full transcription since Meta's DictationService ends the session.
    /// </summary>
    private System.Collections.IEnumerator ReactivateAfterTranscription()
    {
        yield return new WaitForSecondsRealtime(0.15f);

        if (isListening && dictationService != null)
        {
            try
            {
                dictationService.Activate();
                Debug.Log("[MetaDictationBackend] Re-activated dictation for continuous listening");
            }
            catch (MissingReferenceException e)
            {
                Debug.LogWarning($"[MetaDictationBackend] Mic destroyed during reactivation: {e.Message}");
                isListening = false;
                StartCoroutine(RecoverFromDestroyedMic());
            }
        }
    }

    /// <summary>
    /// Finds a matching keyword in the transcription using fuzzy matching.
    /// </summary>
    private string FindMatchingKeyword(string transcription)
    {
        if (keywords == null || keywords.Length == 0)
        {
            return null;
        }

        string lowerTranscription = transcription.ToLower().Trim();

        // First, check for exact contains matches
        foreach (var keyword in keywords)
        {
            if (string.IsNullOrEmpty(keyword)) continue;

            string lowerKeyword = keyword.ToLower();

            // Check if the transcription contains the keyword
            if (lowerTranscription.Contains(lowerKeyword))
            {
                return keyword; // Return original casing
            }
        }

        // Second pass: check for partial word matches (for robustness against transcription errors)
        foreach (var keyword in keywords)
        {
            if (string.IsNullOrEmpty(keyword)) continue;

            string[] keywordWords = keyword.ToLower().Split(' ');
            int matchedWords = 0;

            foreach (var word in keywordWords)
            {
                if (word.Length < 3) continue; // Skip short words

                if (lowerTranscription.Contains(word))
                {
                    matchedWords++;
                }
            }

            // If most of the keyword words are present, consider it a match
            float matchRatio = keywordWords.Length > 0 ? (float)matchedWords / keywordWords.Length : 0;
            if (matchRatio >= confidenceThreshold)
            {
                return keyword;
            }
        }

        return null;
    }

    private void OnDestroy()
    {
        Shutdown();
    }
}
