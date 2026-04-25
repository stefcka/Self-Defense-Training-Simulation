using System;
using System.Collections.Generic;

/// <summary>
/// Data structure for session information sent to Discord.
/// </summary>
[Serializable]
public class SessionData
{
    public string oculusUserId;
    public string deviceModel;
    public string appVersion;
    public string sessionId;
    public string sessionStartUtc;
    public string sessionEndUtc;
    public float sessionDurationSeconds;
    public string finalScenarioState;
    public int totalEventsLogged;
    public List<string> scenarioStatesVisited;
    public List<string> eventSummary;
    public List<string> infoPanelMessages;

    public SessionData()
    {
        sessionId = Guid.NewGuid().ToString("N").Substring(0, 8);
        scenarioStatesVisited = new List<string>();
        eventSummary = new List<string>();
        infoPanelMessages = new List<string>();
    }
}
