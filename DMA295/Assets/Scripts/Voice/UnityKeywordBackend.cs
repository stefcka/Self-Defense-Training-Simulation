using UnityEngine;
using System;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using UnityEngine.Windows.Speech;
#endif

/// <summary>
/// Voice backend using Unity's built-in KeywordRecognizer.
/// Only works on Windows. On Android/Quest, use Porcupine or Wit.ai instead.
/// </summary>
public class UnityKeywordBackend : MonoBehaviour, IVoiceBackend
{
    public event Action<string> OnPhraseDetected;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [Header("Settings")]
    [SerializeField] private ConfidenceLevel minimumConfidence = ConfidenceLevel.Medium;

    private KeywordRecognizer keywordRecognizer;
#endif

    private string[] keywords;
    private bool isInitialized = false;
    private bool isListening = false;

    public void Initialize(string[] keywords)
    {
        this.keywords = keywords;

        if (keywords == null || keywords.Length == 0)
        {
            Debug.LogWarning("[UnityKeywordBackend] No keywords provided");
            return;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            keywordRecognizer = new KeywordRecognizer(keywords, minimumConfidence);
            keywordRecognizer.OnPhraseRecognized += OnPhraseRecognizedCallback;
            isInitialized = true;
            Debug.Log($"[UnityKeywordBackend] Initialized with {keywords.Length} keywords");
        }
        catch (Exception e)
        {
            Debug.LogError($"[UnityKeywordBackend] Failed to initialize: {e.Message}");
        }
#else
        Debug.LogWarning("[UnityKeywordBackend] KeywordRecognizer not supported on this platform. Use Porcupine for Quest.");
        isInitialized = false;
#endif
    }

    public void StartListening()
    {
        if (!isInitialized || isListening) return;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            keywordRecognizer.Start();
            isListening = true;
            Debug.Log("[UnityKeywordBackend] Started listening");
        }
        catch (Exception e)
        {
            Debug.LogError($"[UnityKeywordBackend] Failed to start: {e.Message}");
        }
#endif
    }

    public void StopListening()
    {
        if (!isInitialized || !isListening) return;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            keywordRecognizer.Stop();
            isListening = false;
            Debug.Log("[UnityKeywordBackend] Stopped listening");
        }
        catch (Exception e)
        {
            Debug.LogError($"[UnityKeywordBackend] Failed to stop: {e.Message}");
        }
#endif
    }

    public void Shutdown()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (keywordRecognizer != null)
        {
            if (isListening)
                keywordRecognizer.Stop();

            keywordRecognizer.OnPhraseRecognized -= OnPhraseRecognizedCallback;
            keywordRecognizer.Dispose();
            keywordRecognizer = null;
        }
#endif
        isInitialized = false;
        isListening = false;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private void OnPhraseRecognizedCallback(PhraseRecognizedEventArgs args)
    {
        Debug.Log($"[UnityKeywordBackend] Recognized: {args.text} (confidence: {args.confidence})");
        OnPhraseDetected?.Invoke(args.text);
    }
#endif

    private void OnDestroy()
    {
        Shutdown();
    }

    public bool IsInitialized => isInitialized;
    public bool IsListening => isListening;
}
