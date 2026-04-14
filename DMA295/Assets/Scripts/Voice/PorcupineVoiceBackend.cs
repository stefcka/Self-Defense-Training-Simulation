using UnityEngine;
using System;

/// <summary>
/// Voice backend using Picovoice Porcupine for wake word detection.
/// Requires Porcupine Unity SDK to be imported.
///
/// Setup:
/// 1. Sign up at https://picovoice.ai/
/// 2. Get an access key
/// 3. Import Porcupine Unity SDK from Asset Store
/// 4. Set access key in inspector
/// </summary>
public class PorcupineVoiceBackend : MonoBehaviour, IVoiceBackend
{
    public event Action<string> OnPhraseDetected;

    [Header("Porcupine Settings")]
    [SerializeField] private string accessKey = "YOUR_ACCESS_KEY";
    [SerializeField] private string[] wakeWords = { "porcupine", "bumblebee" };

    [Header("State")]
    [SerializeField] private bool isInitialized = false;
    [SerializeField] private bool isListening = false;

    private string[] keywords;

    // Porcupine references would go here
    // private Porcupine porcupine;
    // private PorcupineManager porcupineManager;

    public void Initialize(string[] keywords)
    {
        this.keywords = keywords;

#if PORCUPINE_AVAILABLE
        try
        {
            // Initialize Porcupine with wake words
            // porcupineManager = new PorcupineManager(
            //     accessKey,
            //     wakeWords,
            //     OnWakeWordDetected
            // );
            isInitialized = true;
            Debug.Log("[PorcupineBackend] Initialized");
        }
        catch (Exception e)
        {
            Debug.LogError($"[PorcupineBackend] Failed to initialize: {e.Message}");
        }
#else
        Debug.LogWarning("[PorcupineBackend] Porcupine SDK not imported. Using fallback.");
        InitializeFallback();
#endif
    }

    private void InitializeFallback()
    {
        // Use Unity's built-in as fallback
        var unityBackend = gameObject.AddComponent<UnityKeywordBackend>();
        unityBackend.OnPhraseDetected += OnPhraseDetected;
        unityBackend.Initialize(keywords);
        isInitialized = true;
    }

    public void StartListening()
    {
        if (!isInitialized || isListening) return;

#if PORCUPINE_AVAILABLE
        // porcupineManager?.Start();
#endif
        isListening = true;
        Debug.Log("[PorcupineBackend] Started listening");
    }

    public void StopListening()
    {
        if (!isInitialized || !isListening) return;

#if PORCUPINE_AVAILABLE
        // porcupineManager?.Stop();
#endif
        isListening = false;
        Debug.Log("[PorcupineBackend] Stopped listening");
    }

    public void Shutdown()
    {
#if PORCUPINE_AVAILABLE
        // porcupineManager?.Delete();
        // porcupineManager = null;
#endif
        isInitialized = false;
        isListening = false;
    }

    private void OnWakeWordDetected(int keywordIndex)
    {
        if (keywordIndex >= 0 && keywordIndex < wakeWords.Length)
        {
            string detected = wakeWords[keywordIndex];
            Debug.Log($"[PorcupineBackend] Wake word detected: {detected}");
            OnPhraseDetected?.Invoke(detected);
        }
    }

    private void OnDestroy()
    {
        Shutdown();
    }
}
