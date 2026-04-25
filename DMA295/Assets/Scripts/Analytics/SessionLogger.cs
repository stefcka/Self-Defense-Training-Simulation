using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks session data and sends reports to Discord webhook.
/// Integrates with the existing EventLogger and ScenarioStateMachine.
///
/// Setup:
/// 1. Create a Discord webhook in your server (Server Settings > Integrations > Webhooks)
/// 2. Add this component to the GameManager object or create a new "SessionLogger" object
/// 3. Paste your webhook URL into the discordWebhookUrl field
/// </summary>
public class SessionLogger : MonoBehaviour
{
    #region Singleton
    private static SessionLogger _instance;
    public static SessionLogger Instance => _instance;
    #endregion

    [Header("Discord Configuration")]
    [Tooltip("Your Discord webhook URL. Create one in Discord Server Settings > Integrations > Webhooks")]
    [SerializeField]
    private string discordWebhookUrl = "https://discord.com/api/webhooks/1497361700494508073/wMxlXq0bl0g0tg6sPvz9KvJQ7I2AZcOCR2eZuZrPtfh4caHsJYo68ANvcUuqk-4hEpHQ";

    [Header("Logging Options")]
    [Tooltip("Send a notification when the session starts")]
    [SerializeField]
    private bool notifyOnSessionStart = false;

    [Tooltip("Send the full report when the session ends")]
    [SerializeField]
    private bool sendReportOnSessionEnd = true;

    [Tooltip("Send a notification when entering Debrief state")]
    [SerializeField]
    private bool notifyOnDebrief = true;

    [Tooltip("Number of recent events to include in the report")]
    [SerializeField]
    private int recentEventsToInclude = 40;

    [Header("Debug")]
    [SerializeField]
    private bool debugMode = false;

    // Session tracking
    private SessionData currentSession;
    private DateTime sessionStartTime;
    private HashSet<string> visitedStates = new HashSet<string>();
    private bool isInitialized = false;
    private bool reportSent = false;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        // Ensure we persist across scene loads if we're on a root object
        if (transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }

        InitializeSession();
    }

    private void Start()
    {
        // Subscribe to scenario state changes via EventBus
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);

        // Subscribe to info panel messages for logging
        EventBus.Subscribe<InfoPanelMessageEvent>(OnInfoPanelMessage);

        if (notifyOnSessionStart && !string.IsNullOrEmpty(discordWebhookUrl))
        {
            StartCoroutine(SendSessionStartNotification());
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<InfoPanelMessageEvent>(OnInfoPanelMessage);
    }

    private void OnApplicationQuit()
    {
        if (!reportSent)
        {
            FinalizeAndSendReport();
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        // On Quest, app pause often means user removed headset or is leaving
        // Send report on pause to ensure we capture data
        if (pauseStatus && sendReportOnSessionEnd && !reportSent)
        {
            FinalizeAndSendReport();
        }
    }

    #region Session Management

    private void InitializeSession()
    {
        sessionStartTime = DateTime.UtcNow;
        visitedStates.Clear();
        reportSent = false;

        currentSession = new SessionData
        {
            sessionStartUtc = sessionStartTime.ToString("yyyy-MM-dd HH:mm:ss UTC"),
            deviceModel = SystemInfo.deviceModel,
            appVersion = Application.version,
            oculusUserId = GetOculusUserId()
        };

        isInitialized = true;

        if (debugMode)
        {
            Debug.Log($"[SessionLogger] Session initialized: {currentSession.sessionId} for user {currentSession.oculusUserId}");
        }
    }

    private void FinalizeSession()
    {
        if (currentSession == null) return;

        var endTime = DateTime.UtcNow;
        currentSession.sessionEndUtc = endTime.ToString("yyyy-MM-dd HH:mm:ss UTC");
        currentSession.sessionDurationSeconds = (float)(endTime - sessionStartTime).TotalSeconds;

        // Get final state from ScenarioStateMachine
        if (ScenarioStateMachine.Instance != null)
        {
            currentSession.finalScenarioState = ScenarioStateMachine.Instance.CurrentState.ToString();
        }

        // Copy visited states
        currentSession.scenarioStatesVisited = new List<string>(visitedStates);

        // Get event summary from EventLogger
        if (EventLogger.Instance != null)
        {
            currentSession.totalEventsLogged = EventLogger.Instance.EventCount;

            // Get recent events
            var allEvents = EventLogger.Instance.EventLog;
            int startIndex = Math.Max(0, allEvents.Count - recentEventsToInclude);
            for (int i = startIndex; i < allEvents.Count; i++)
            {
                var evt = allEvents[i];
                currentSession.eventSummary.Add($"[{evt.Timestamp:F1}s] {evt.EventType}: {evt.Description}");
            }
        }

        if (debugMode)
        {
            Debug.Log($"[SessionLogger] Session finalized. Duration: {currentSession.sessionDurationSeconds:F1}s, Events: {currentSession.totalEventsLogged}");
        }
    }

    private void FinalizeAndSendReport()
    {
        FinalizeSession();

        if (sendReportOnSessionEnd && !string.IsNullOrEmpty(discordWebhookUrl))
        {
            reportSent = true;
            StartCoroutine(SendSessionReport());
        }
    }

    private string GetOculusUserId()
    {
        try
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
            // OVRPlugin.GetLoggedInUserID() returns the Oculus user ID
            ulong userId = OVRPlugin.GetLoggedInUserID();
            if (userId != 0)
            {
                return userId.ToString();
            }
            #endif
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SessionLogger] Could not get Oculus User ID: {ex.Message}");
        }

        // Fallback: generate a persistent device-based ID
        string deviceId = PlayerPrefs.GetString("SessionLogger_DeviceId", "");
        if (string.IsNullOrEmpty(deviceId))
        {
            deviceId = "device_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            PlayerPrefs.SetString("SessionLogger_DeviceId", deviceId);
            PlayerPrefs.Save();
        }
        return deviceId;
    }

    #endregion

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // Track visited states
        visitedStates.Add(e.NewState.ToString());

        if (debugMode)
        {
            Debug.Log($"[SessionLogger] State transition: {e.PreviousState} -> {e.NewState}");
        }

        // Send notification when reaching Debrief
        if (e.NewState == ScenarioState.Debrief && notifyOnDebrief && !reportSent)
        {
            FinalizeAndSendReport();
        }
    }

    private void OnInfoPanelMessage(InfoPanelMessageEvent e)
    {
        if (currentSession == null) return;

        // Add timestamped message to the list
        string entry = $"[{e.Timestamp:F1}s] {e.Message}";
        currentSession.infoPanelMessages.Add(entry);

        if (debugMode)
        {
            Debug.Log($"[SessionLogger] Info panel: {e.Message}");
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Check if the webhook is configured.
    /// </summary>
    public bool IsWebhookConfigured => !string.IsNullOrEmpty(discordWebhookUrl);

    /// <summary>
    /// Get the current session ID.
    /// </summary>
    public string SessionId => currentSession?.sessionId;

    /// <summary>
    /// Get the current Oculus User ID.
    /// </summary>
    public string UserId => currentSession?.oculusUserId;

    /// <summary>
    /// Manually trigger a session report without ending the session.
    /// Useful for intermediate checkpoints.
    /// </summary>
    public void SendIntermediateReport()
    {
        if (currentSession == null) return;

        // Temporarily finalize without marking as sent
        var endTime = DateTime.UtcNow;
        currentSession.sessionEndUtc = endTime.ToString("yyyy-MM-dd HH:mm:ss UTC") + " (intermediate)";
        currentSession.sessionDurationSeconds = (float)(endTime - sessionStartTime).TotalSeconds;
        currentSession.scenarioStatesVisited = new List<string>(visitedStates);

        if (ScenarioStateMachine.Instance != null)
        {
            currentSession.finalScenarioState = ScenarioStateMachine.Instance.CurrentState.ToString() + " (ongoing)";
        }

        if (EventLogger.Instance != null)
        {
            currentSession.totalEventsLogged = EventLogger.Instance.EventCount;
        }

        StartCoroutine(SendSessionReport());
    }

    /// <summary>
    /// Set a custom webhook URL at runtime (e.g., from a config file).
    /// </summary>
    public void SetWebhookUrl(string url)
    {
        discordWebhookUrl = url;
    }

    #endregion

    #region Discord Communication

    private IEnumerator SendSessionStartNotification()
    {
        string message = $"**StandGuard VR - Session Started**\n" +
                        $"👤 User: `{currentSession.oculusUserId}`\n" +
                        $"📱 Device: {currentSession.deviceModel}\n" +
                        $"📦 Version: {currentSession.appVersion}\n" +
                        $"🔑 Session: `{currentSession.sessionId}`";

        yield return DiscordWebhook.SendMessage(discordWebhookUrl, message);
    }

    private IEnumerator SendSessionReport()
    {
        if (currentSession == null)
        {
            Debug.LogWarning("[SessionLogger] No session data to send");
            yield break;
        }

        if (debugMode)
        {
            Debug.Log("[SessionLogger] Sending session report to Discord...");
        }

        bool success = false;
        yield return DiscordWebhook.SendSessionData(discordWebhookUrl, currentSession, result => success = result);

        if (debugMode)
        {
            Debug.Log($"[SessionLogger] Report send {(success ? "succeeded" : "failed")}");
        }
    }

    #endregion
}
