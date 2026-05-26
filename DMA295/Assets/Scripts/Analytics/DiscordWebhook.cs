using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Sends formatted messages to a Discord webhook.
/// </summary>
public static class DiscordWebhook
{
    /// <summary>
    /// Send session data to Discord as a formatted embed.
    /// </summary>
    public static IEnumerator SendSessionData(string webhookUrl, SessionData data, Action<bool> onComplete = null)
    {
        if (string.IsNullOrEmpty(webhookUrl))
        {
            Debug.LogError("[DiscordWebhook] Webhook URL is not configured");
            onComplete?.Invoke(false);
            yield break;
        }

        var payload = BuildPayload(data);
        var jsonPayload = JsonUtility.ToJson(payload);

        using (var request = new UnityWebRequest(webhookUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[DiscordWebhook] Session data sent successfully");
                onComplete?.Invoke(true);
            }
            else
            {
                Debug.LogError($"[DiscordWebhook] Failed to send: {request.error}");
                onComplete?.Invoke(false);
            }
        }
    }

    /// <summary>
    /// Send a simple text message to Discord.
    /// </summary>
    public static IEnumerator SendMessage(string webhookUrl, string message, Action<bool> onComplete = null)
    {
        if (string.IsNullOrEmpty(webhookUrl))
        {
            Debug.LogError("[DiscordWebhook] Webhook URL is not configured");
            onComplete?.Invoke(false);
            yield break;
        }

        var payload = new DiscordMessage { content = message };
        var jsonPayload = JsonUtility.ToJson(payload);

        using (var request = new UnityWebRequest(webhookUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            bool success = request.result == UnityWebRequest.Result.Success;
            onComplete?.Invoke(success);
        }
    }

    private static DiscordMessage BuildPayload(SessionData data)
    {
        var fields = new List<DiscordField>
        {
            new DiscordField { name = "User ID", value = $"`{data.oculusUserId ?? "Unknown"}`", inline = true },
            new DiscordField { name = "Session ID", value = $"`{data.sessionId}`", inline = true },
            new DiscordField { name = "Device", value = data.deviceModel ?? "Unknown", inline = true },
            new DiscordField { name = "App Version", value = data.appVersion ?? "Unknown", inline = true },
            new DiscordField { name = "Duration", value = FormatDuration(data.sessionDurationSeconds), inline = true },
            new DiscordField { name = "Events Logged", value = data.totalEventsLogged.ToString(), inline = true },
            new DiscordField { name = "Final State", value = data.finalScenarioState ?? "Unknown", inline = false }
        };

        // Add states visited
        if (data.scenarioStatesVisited != null && data.scenarioStatesVisited.Count > 0)
        {
            var statesText = string.Join(" → ", data.scenarioStatesVisited);
            if (statesText.Length > 1000)
            {
                statesText = statesText.Substring(0, 1000) + "...";
            }
            fields.Add(new DiscordField { name = "Scenario Flow", value = statesText, inline = false });
        }

        // Add event summary (last N events) - split into multiple fields if needed
        if (data.eventSummary != null && data.eventSummary.Count > 0)
        {
            var chunks = SplitIntoChunks(data.eventSummary, 900); // Leave room for code block formatting
            for (int i = 0; i < chunks.Count; i++)
            {
                string fieldName = chunks.Count == 1 ? "Recent Events" : $"Recent Events ({i + 1}/{chunks.Count})";
                fields.Add(new DiscordField { name = fieldName, value = $"```\n{chunks[i]}\n```", inline = false });
            }
        }

        // Add info panel messages (voice, scans, tips) - split into multiple fields if needed
        if (data.infoPanelMessages != null && data.infoPanelMessages.Count > 0)
        {
            var chunks = SplitIntoChunks(data.infoPanelMessages, 900);
            for (int i = 0; i < chunks.Count; i++)
            {
                string fieldName = chunks.Count == 1 ? "Info Panel Messages" : $"Info Panel Messages ({i + 1}/{chunks.Count})";
                fields.Add(new DiscordField { name = fieldName, value = $"```\n{chunks[i]}\n```", inline = false });
            }
        }

        var embed = new DiscordEmbed
        {
            title = "StandGuard VR - Session Report",
            color = 3066993, // Green
            timestamp = DateTime.UtcNow.ToString("o"),
            fields = fields.ToArray(),
            footer = new DiscordFooter { text = $"Session: {data.sessionStartUtc} to {data.sessionEndUtc}" }
        };

        return new DiscordMessage
        {
            embeds = new DiscordEmbed[] { embed }
        };
    }

    private static string FormatDuration(float seconds)
    {
        var ts = TimeSpan.FromSeconds(seconds);
        if (ts.TotalHours >= 1)
        {
            return $"{(int)ts.TotalHours}h {ts.Minutes}m {ts.Seconds}s";
        }
        else if (ts.TotalMinutes >= 1)
        {
            return $"{ts.Minutes}m {ts.Seconds}s";
        }
        return $"{ts.Seconds}s";
    }

    /// <summary>
    /// Splits a list of lines into chunks that fit within Discord's field value limit.
    /// </summary>
    private static List<string> SplitIntoChunks(List<string> lines, int maxChunkLength)
    {
        var chunks = new List<string>();
        var currentChunk = new StringBuilder();

        foreach (var line in lines)
        {
            // If adding this line would exceed the limit, start a new chunk
            if (currentChunk.Length + line.Length + 1 > maxChunkLength && currentChunk.Length > 0)
            {
                chunks.Add(currentChunk.ToString());
                currentChunk.Clear();
            }

            if (currentChunk.Length > 0)
                currentChunk.Append("\n");
            currentChunk.Append(line);
        }

        // Add the last chunk if it has content
        if (currentChunk.Length > 0)
        {
            chunks.Add(currentChunk.ToString());
        }

        return chunks;
    }

    // Discord API payload structures
    [Serializable]
    private class DiscordMessage
    {
        public string content;
        public DiscordEmbed[] embeds;
    }

    [Serializable]
    private class DiscordEmbed
    {
        public string title;
        public string description;
        public int color;
        public string timestamp;
        public DiscordField[] fields;
        public DiscordFooter footer;
    }

    [Serializable]
    private class DiscordField
    {
        public string name;
        public string value;
        public bool inline;
    }

    [Serializable]
    private class DiscordFooter
    {
        public string text;
    }
}
