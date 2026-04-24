using UnityEngine;
using System;
using System.Collections;
using Meta.WitAi.Dictation;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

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
///
/// DEBUG: This class has extensive debug logging to help diagnose speech recognition issues.
/// Check Unity Console for [MetaDictation] prefixed logs.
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
    [SerializeField] private int transcriptionCount = 0;
    [SerializeField] private int partialCount = 0;
    [SerializeField] private int fullCount = 0;
    [SerializeField] private int matchCount = 0;
    [SerializeField] private float lastTranscriptionTime = 0f;
    [SerializeField] private string debugStatus = "Not Initialized";

    public event Action<string> OnPhraseDetected;

    private string[] keywords;
    private bool isListening = false;
    private bool isSubscribed = false;
    private bool initializedKeywords = false;
    private bool permissionGranted = false;
    private bool permissionRequested = false;

    public void Initialize(string[] keywords)
    {
        this.keywords = keywords;
        this.initializedKeywords = true;
        debugStatus = "Initializing...";

        Debug.Log($"[MetaDictation] ========== INITIALIZE ==========");
        Debug.Log($"[MetaDictation] Keywords count: {keywords?.Length ?? 0}");
        if (keywords != null && keywords.Length > 0)
        {
            Debug.Log($"[MetaDictation] First 5 keywords: {string.Join(", ", keywords.Length > 5 ? keywords[..5] : keywords)}");
        }

        // Try to find and setup DictationService
        bool found = TryFindDictationService();
        debugStatus = found ? "Ready" : "No DictationService";
        Debug.Log($"[MetaDictation] Initialize complete. Status: {debugStatus}");
    }

    /// <summary>
    /// Attempts to find and connect to a DictationService.
    /// Can be called multiple times (e.g., after scene changes).
    /// </summary>
    private bool TryFindDictationService()
    {
        Debug.Log($"[MetaDictation] TryFindDictationService called");
        Debug.Log($"[MetaDictation] Current: dictationService={(dictationService != null ? dictationService.name : "NULL")}, isSubscribed={isSubscribed}");

        // Already have a valid service
        if (dictationService != null && isSubscribed)
        {
            Debug.Log("[MetaDictation] Already have valid DictationService, reusing");
            return true;
        }

        // Try to find one
        if (dictationService == null)
        {
            Debug.Log("[MetaDictation] Searching for DictationService in scene...");
            dictationService = FindAnyObjectByType<DictationService>();

            // Also try by name in case FindAnyObjectByType fails
            if (dictationService == null)
            {
                var dictObj = GameObject.Find("[BuildingBlock] Dictation");
                if (dictObj != null)
                {
                    dictationService = dictObj.GetComponent<DictationService>();
                    Debug.Log($"[MetaDictation] Found by name: {dictObj.name}");
                }
            }
        }

        if (dictationService == null)
        {
            Debug.LogError("[MetaDictation] *** NO DICTATION SERVICE FOUND ***");
            Debug.LogError("[MetaDictation] To fix: In Unity, go to Meta > Tools > Building Blocks");
            Debug.LogError("[MetaDictation] Then add '[BuildingBlock] Dictation' to your scene");
            debugStatus = "ERROR: No DictationService";
            return false;
        }

        Debug.Log($"[MetaDictation] Found DictationService: {dictationService.name}");
        Debug.Log($"[MetaDictation] DictationEvents: {(dictationService.DictationEvents != null ? "exists" : "NULL")}");

        // Make the DictationService persist across scenes
        if (dictationService.transform.parent == null)
        {
            DontDestroyOnLoad(dictationService.gameObject);
            Debug.Log("[MetaDictation] Made DictationService persistent (DontDestroyOnLoad)");
        }

        // Subscribe to dictation events
        SubscribeToDictationEvents();

        Debug.Log($"[MetaDictation] SUCCESS: Connected to DictationService");
        Debug.Log($"[MetaDictation] Keywords configured: {keywords?.Length ?? 0}");
        if (keywords != null && keywords.Length > 0)
        {
            Debug.Log($"[MetaDictation] Sample keywords: {string.Join(", ", keywords.Length > 3 ? keywords[..3] : keywords)}...");
        }

        return true;
    }

    private void Update()
    {
        // Periodic status logging (every 10 seconds while listening)
        if (isListening && Time.frameCount % 600 == 0)
        {
            Debug.Log($"[MetaDictation] STATUS: Listening for {Time.time - lastTranscriptionTime:F1}s since last transcription. " +
                $"Total: {transcriptionCount}, Matches: {matchCount}");
        }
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
        Debug.Log($"[MetaDictation] ========== START LISTENING ==========");
        Debug.Log($"[MetaDictation] Current state: isListening={isListening}, isSubscribed={isSubscribed}");
        Debug.Log($"[MetaDictation] DictationService: {(dictationService != null ? dictationService.name : "NULL")}");

        // Check microphone permission first
        if (!CheckMicrophonePermission())
        {
            Debug.LogWarning("[MetaDictation] Microphone permission not granted, requesting...");
            RequestMicrophonePermission();
            return;
        }

        // Try to find DictationService if we don't have one (e.g., scene changed)
        if (dictationService == null)
        {
            Debug.Log("[MetaDictation] No DictationService, attempting to find one...");
            if (!TryFindDictationService())
            {
                debugStatus = "ERROR: No DictationService";
                Debug.LogError("[MetaDictation] FAILED: Cannot start - no DictationService found. " +
                    "Add [BuildingBlock] Dictation to scene via Meta XR Building Blocks menu.");
                return;
            }
        }

        if (isListening)
        {
            Debug.Log("[MetaDictation] Already listening, skipping");
            return;
        }

        isListening = true;
        debugStatus = "Listening...";

        try
        {
            dictationService.Activate();
            Debug.Log("[MetaDictation] SUCCESS: DictationService.Activate() called");
            Debug.Log("[MetaDictation] Speak now! Transcriptions will appear in console.");
        }
        catch (Exception e)
        {
            debugStatus = $"ERROR: {e.Message}";
            Debug.LogError($"[MetaDictation] EXCEPTION during Activate(): {e.Message}\n{e.StackTrace}");
        }
    }

    /// <summary>
    /// Checks if microphone permission has been granted.
    /// </summary>
    private bool CheckMicrophonePermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        bool hasPermission = Permission.HasUserAuthorizedPermission(Permission.Microphone);
        Debug.Log($"[MetaDictation] Microphone permission check: {(hasPermission ? "GRANTED" : "NOT GRANTED")}");
        permissionGranted = hasPermission;
        return hasPermission;
#else
        // In editor or non-Android, assume permission granted
        Debug.Log("[MetaDictation] Non-Android platform, assuming microphone permission granted");
        permissionGranted = true;
        return true;
#endif
    }

    /// <summary>
    /// Requests microphone permission from the user.
    /// </summary>
    private void RequestMicrophonePermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (permissionRequested)
        {
            Debug.Log("[MetaDictation] Permission already requested, waiting for user response...");
            return;
        }

        permissionRequested = true;
        debugStatus = "Requesting permission...";
        Debug.Log("[MetaDictation] Requesting microphone permission...");

        var callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += OnPermissionGranted;
        callbacks.PermissionDenied += OnPermissionDenied;
        callbacks.PermissionDeniedAndDontAskAgain += OnPermissionDeniedPermanently;

        Permission.RequestUserPermission(Permission.Microphone, callbacks);
#else
        Debug.Log("[MetaDictation] Non-Android platform, no permission request needed");
        permissionGranted = true;
        StartListening();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void OnPermissionGranted(string permissionName)
    {
        Debug.Log($"[MetaDictation] *** PERMISSION GRANTED: {permissionName} ***");
        permissionGranted = true;
        debugStatus = "Permission granted";

        // Now start listening
        StartCoroutine(StartListeningDelayed());
    }

    private void OnPermissionDenied(string permissionName)
    {
        Debug.LogError($"[MetaDictation] *** PERMISSION DENIED: {permissionName} ***");
        Debug.LogError("[MetaDictation] Voice commands will not work without microphone permission.");
        debugStatus = "ERROR: Permission denied";
        permissionRequested = false; // Allow retry
    }

    private void OnPermissionDeniedPermanently(string permissionName)
    {
        Debug.LogError($"[MetaDictation] *** PERMISSION PERMANENTLY DENIED: {permissionName} ***");
        Debug.LogError("[MetaDictation] User selected 'Don't ask again'. Go to Settings > Apps > StandGuard > Permissions to enable microphone.");
        debugStatus = "ERROR: Permission permanently denied";
    }

    private IEnumerator StartListeningDelayed()
    {
        // Brief delay after permission grant
        yield return new WaitForSeconds(0.5f);
        StartListening();
    }
#endif

    public void StopListening()
    {
        Debug.Log($"[MetaDictation] ========== STOP LISTENING ==========");
        Debug.Log($"[MetaDictation] Stats: {transcriptionCount} total, {partialCount} partial, {fullCount} full, {matchCount} matches");

        if (dictationService == null)
        {
            Debug.Log("[MetaDictation] No DictationService to stop");
            return;
        }

        if (!isListening)
        {
            Debug.Log("[MetaDictation] Was not listening, nothing to stop");
            return;
        }

        isListening = false;
        debugStatus = "Stopped";
        dictationService.Deactivate();
        Debug.Log("[MetaDictation] DictationService.Deactivate() called");
    }

    public void Shutdown()
    {
        Debug.Log($"[MetaDictation] ========== SHUTDOWN ==========");
        Debug.Log($"[MetaDictation] Final stats: {transcriptionCount} total, {partialCount} partial, {fullCount} full, {matchCount} matches");

        StopListening();

        if (dictationService != null && dictationService.DictationEvents != null)
        {
            dictationService.DictationEvents.OnFullTranscription.RemoveListener(OnFullTranscription);
            dictationService.DictationEvents.OnPartialTranscription.RemoveListener(OnPartialTranscription);
            Debug.Log("[MetaDictation] Unsubscribed from DictationEvents");
        }

        debugStatus = "Shutdown";
        Debug.Log("[MetaDictation] Shutdown complete");
    }

    private void OnPartialTranscription(string transcription)
    {
        partialCount++;
        transcriptionCount++;
        lastTranscriptionTime = Time.time;

        Debug.Log($"[MetaDictation] ===== PARTIAL #{partialCount} =====");
        Debug.Log($"[MetaDictation] Text: \"{transcription}\"");
        Debug.Log($"[MetaDictation] isListening={isListening}, Time={Time.time:F2}");

        if (!isListening)
        {
            Debug.LogWarning("[MetaDictation] Received partial but NOT listening - ignoring");
            return;
        }

        if (string.IsNullOrEmpty(transcription))
        {
            Debug.LogWarning("[MetaDictation] Empty partial transcription - ignoring");
            return;
        }

        lastTranscription = transcription;

        // Check for keyword matches in partial transcription
        string matchedPhrase = FindMatchingKeyword(transcription);
        if (!string.IsNullOrEmpty(matchedPhrase))
        {
            matchCount++;
            Debug.Log($"[MetaDictation] *** PARTIAL MATCH #{matchCount} *** Keyword: \"{matchedPhrase}\"");
            OnPhraseDetected?.Invoke(matchedPhrase);
        }
        else
        {
            Debug.Log($"[MetaDictation] No keyword match in partial. Keywords: {keywords?.Length ?? 0}");
        }
    }

    private void OnFullTranscription(string transcription)
    {
        fullCount++;
        transcriptionCount++;
        lastTranscriptionTime = Time.time;

        Debug.Log($"[MetaDictation] ===== FULL #{fullCount} =====");
        Debug.Log($"[MetaDictation] Text: \"{transcription}\"");
        Debug.Log($"[MetaDictation] isListening={isListening}, Time={Time.time:F2}");

        if (string.IsNullOrEmpty(transcription))
        {
            Debug.LogWarning("[MetaDictation] Empty full transcription - ignoring");
            return;
        }

        lastTranscription = transcription;

        // LOG ALL DICTATION AS WARNING for easy filtering in console
        Debug.LogWarning($"[VOICE DICTATION] Player said: \"{transcription}\"");

        // Check for keyword matches
        string matchedPhrase = FindMatchingKeyword(transcription);
        if (!string.IsNullOrEmpty(matchedPhrase))
        {
            matchCount++;
            Debug.LogWarning($"[VOICE DICTATION] Matched keyword: \"{matchedPhrase}\"");
            OnPhraseDetected?.Invoke(matchedPhrase);
        }
        else
        {
            Debug.Log($"[MetaDictation] No keyword match, passing raw transcription");
            // Even if no keyword match, still fire the event with the raw transcription
            // This allows for more flexible phrase handling
            OnPhraseDetected?.Invoke(transcription);
        }
    }

    /// <summary>
    /// Finds a matching keyword in the transcription using fuzzy matching.
    /// </summary>
    private string FindMatchingKeyword(string transcription)
    {
        if (keywords == null || keywords.Length == 0)
        {
            Debug.Log("[MetaDictation] FindMatchingKeyword: No keywords configured!");
            return null;
        }

        string lowerTranscription = transcription.ToLower().Trim();
        Debug.Log($"[MetaDictation] FindMatchingKeyword: Searching '{lowerTranscription}' against {keywords.Length} keywords");

        // First, check for exact contains matches
        foreach (var keyword in keywords)
        {
            if (string.IsNullOrEmpty(keyword)) continue;

            string lowerKeyword = keyword.ToLower();

            // Check if the transcription contains the keyword
            if (lowerTranscription.Contains(lowerKeyword))
            {
                Debug.Log($"[MetaDictation] EXACT MATCH: '{keyword}' found in '{transcription}'");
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
                Debug.Log($"[MetaDictation] FUZZY MATCH: '{keyword}' (ratio={matchRatio:F2}) for '{transcription}'");
                return keyword;
            }
        }

        Debug.Log($"[MetaDictation] NO MATCH for '{transcription}'");
        return null;
    }

    private void OnDestroy()
    {
        Shutdown();
    }
}
