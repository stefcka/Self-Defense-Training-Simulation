using UnityEngine;
using System;
using System.Collections;
using UnityEngine.Networking;

/// <summary>
/// Voice backend using Meta's Wit.ai for natural language understanding.
/// Requires Wit.ai Unity SDK or direct API calls.
///
/// Setup:
/// 1. Create app at https://wit.ai/
/// 2. Train intents for verbal playlist phrases
/// 3. Get server access token
/// 4. Set token in inspector
/// </summary>
public class WitAIVoiceBackend : MonoBehaviour, IVoiceBackend
{
    public event Action<string> OnPhraseDetected;

    [Header("Wit.ai Settings")]
    [SerializeField] private string serverAccessToken = "YOUR_WIT_AI_TOKEN";
    [SerializeField] private string witApiVersion = "20230215";

    [Header("Audio Settings")]
    [SerializeField] private int sampleRate = 16000;
    [SerializeField] private int recordingLength = 5;

    [Header("State")]
    [SerializeField] private bool isInitialized = false;
    [SerializeField] private bool isListening = false;
    [SerializeField] private bool isProcessing = false;

    private string[] keywords;
    private AudioClip recordingClip;
    private Coroutine recordingCoroutine;

    public void Initialize(string[] keywords)
    {
        this.keywords = keywords;

        // Check for microphone
        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("[WitAIBackend] No microphone detected");
            return;
        }

        isInitialized = true;
        Debug.Log($"[WitAIBackend] Initialized with device: {Microphone.devices[0]}");
    }

    public void StartListening()
    {
        if (!isInitialized || isListening) return;

        isListening = true;
        recordingCoroutine = StartCoroutine(RecordingLoop());
        Debug.Log("[WitAIBackend] Started listening");
    }

    public void StopListening()
    {
        if (!isListening) return;

        isListening = false;

        if (recordingCoroutine != null)
        {
            StopCoroutine(recordingCoroutine);
            recordingCoroutine = null;
        }

        if (Microphone.IsRecording(null))
        {
            Microphone.End(null);
        }

        Debug.Log("[WitAIBackend] Stopped listening");
    }

    public void Shutdown()
    {
        StopListening();
        isInitialized = false;
    }

    private IEnumerator RecordingLoop()
    {
        while (isListening)
        {
            // Record audio
            recordingClip = Microphone.Start(null, false, recordingLength, sampleRate);

            // Wait for recording
            yield return new WaitForSeconds(recordingLength);

            if (!isListening) break;

            Microphone.End(null);

            // Process with Wit.ai
            if (!isProcessing)
            {
                StartCoroutine(ProcessAudioWithWit(recordingClip));
            }
        }
    }

    private IEnumerator ProcessAudioWithWit(AudioClip clip)
    {
        isProcessing = true;

        // Convert AudioClip to WAV bytes
        byte[] wavData = ConvertToWav(clip);

        if (wavData == null || wavData.Length == 0)
        {
            isProcessing = false;
            yield break;
        }

        // Send to Wit.ai
        string url = $"https://api.wit.ai/speech?v={witApiVersion}";

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(wavData);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Authorization", $"Bearer {serverAccessToken}");
            request.SetRequestHeader("Content-Type", "audio/wav");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                ProcessWitResponse(request.downloadHandler.text);
            }
            else
            {
                Debug.LogWarning($"[WitAIBackend] API error: {request.error}");
            }
        }

        isProcessing = false;
    }

    private void ProcessWitResponse(string jsonResponse)
    {
        try
        {
            // Parse Wit.ai response
            var response = JsonUtility.FromJson<WitResponse>(jsonResponse);

            if (!string.IsNullOrEmpty(response.text))
            {
                Debug.Log($"[WitAIBackend] Recognized: {response.text}");
                OnPhraseDetected?.Invoke(response.text);
            }

            // Check intents
            if (response.intents != null && response.intents.Length > 0)
            {
                var topIntent = response.intents[0];
                Debug.Log($"[WitAIBackend] Intent: {topIntent.name} ({topIntent.confidence:P0})");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[WitAIBackend] Parse error: {e.Message}");
        }
    }

    private byte[] ConvertToWav(AudioClip clip)
    {
        if (clip == null) return null;

        float[] samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);

        // Convert to 16-bit PCM
        short[] intData = new short[samples.Length];
        for (int i = 0; i < samples.Length; i++)
        {
            intData[i] = (short)(samples[i] * 32767f);
        }

        byte[] bytesData = new byte[intData.Length * 2];
        Buffer.BlockCopy(intData, 0, bytesData, 0, bytesData.Length);

        // Create WAV header
        byte[] wav = new byte[44 + bytesData.Length];

        // RIFF header
        Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("RIFF"), 0, wav, 0, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(wav.Length - 8), 0, wav, 4, 4);
        Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("WAVE"), 0, wav, 8, 4);

        // fmt chunk
        Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("fmt "), 0, wav, 12, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(16), 0, wav, 16, 4); // Chunk size
        Buffer.BlockCopy(BitConverter.GetBytes((short)1), 0, wav, 20, 2); // Audio format (PCM)
        Buffer.BlockCopy(BitConverter.GetBytes((short)clip.channels), 0, wav, 22, 2);
        Buffer.BlockCopy(BitConverter.GetBytes(clip.frequency), 0, wav, 24, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(clip.frequency * clip.channels * 2), 0, wav, 28, 4);
        Buffer.BlockCopy(BitConverter.GetBytes((short)(clip.channels * 2)), 0, wav, 32, 2);
        Buffer.BlockCopy(BitConverter.GetBytes((short)16), 0, wav, 34, 2); // Bits per sample

        // data chunk
        Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("data"), 0, wav, 36, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(bytesData.Length), 0, wav, 40, 4);
        Buffer.BlockCopy(bytesData, 0, wav, 44, bytesData.Length);

        return wav;
    }

    private void OnDestroy()
    {
        Shutdown();
    }
}

[Serializable]
public class WitResponse
{
    public string text;
    public WitIntent[] intents;
    public WitEntity[] entities;
}

[Serializable]
public class WitIntent
{
    public string id;
    public string name;
    public float confidence;
}

[Serializable]
public class WitEntity
{
    public string id;
    public string name;
    public string role;
    public string value;
    public float confidence;
}
