using UnityEngine;

/// <summary>
/// Plays "Scan 360" audio reminder if the player doesn't look at the NPC
/// within a specified time after spawning.
///
/// Per Issue #204:
/// "If pedestrian spawns and not seen by player in 1 second, play audio / display 'scan 360!'"
/// </summary>
[RequireComponent(typeof(NPCBase))]
public class Scan360Reminder : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float reminderDelay = 1f;
    [SerializeField] private float gazeAngleThreshold = 45f;
    [SerializeField] private string audioResourcePath = "Audio/Narration/Instructions/Scan360";

    [Header("State")]
    [SerializeField] private bool hasBeenSeen = false;
    [SerializeField] private bool reminderTriggered = false;
    [SerializeField] private float spawnTime = 0f;

    private NPCBase npcBase;
    private AudioSource audioSource;
    private Transform playerHead;

    private void Awake()
    {
        npcBase = GetComponent<NPCBase>();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D audio for UI reminder
        audioSource.volume = 2f;
    }

    private void OnEnable()
    {
        // Reset state when enabled (NPC spawned)
        hasBeenSeen = false;
        reminderTriggered = false;
        spawnTime = Time.time;

        Debug.Log($"[Scan360Reminder] Enabled on {gameObject.name}, starting 1s timer");
    }

    private void Update()
    {
        if (reminderTriggered) return;

        // Get player head if not found
        if (playerHead == null)
        {
            TryGetPlayerHead();
            if (playerHead == null) return;
        }

        // Check if player is looking at this NPC
        if (!hasBeenSeen && IsPlayerLookingAtMe())
        {
            hasBeenSeen = true;
            Debug.Log($"[Scan360Reminder] Player saw {gameObject.name} within time limit");
        }

        // Check if reminder delay has passed
        float elapsed = Time.time - spawnTime;
        if (elapsed >= reminderDelay && !hasBeenSeen)
        {
            TriggerReminder();
        }
    }

    private bool IsPlayerLookingAtMe()
    {
        if (playerHead == null) return false;

        // Get NPC head position
        Vector3 npcHeadPos = npcBase != null ? npcBase.GetHeadPosition() : (transform.position + Vector3.up * 1.6f);

        // Direction from player to NPC
        Vector3 toNPC = (npcHeadPos - playerHead.position).normalized;

        // Angle between player forward and direction to NPC
        float angle = Vector3.Angle(playerHead.forward, toNPC);

        return angle <= gazeAngleThreshold;
    }

    private void TriggerReminder()
    {
        reminderTriggered = true;
        Debug.Log($"[Scan360Reminder] Player didn't see {gameObject.name} - triggering reminder");

        // Play audio
        var clip = Resources.Load<AudioClip>(audioResourcePath);
        if (clip != null && audioSource != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
            Debug.Log($"[Scan360Reminder] Playing audio: {clip.name}");
        }
        else
        {
            Debug.LogWarning($"[Scan360Reminder] Could not load audio from: {audioResourcePath}");
        }

        // Show HUD message
        if (HeadsUpDisplay.Instance != null)
        {
            HeadsUpDisplay.Instance.AddInfoLine("SCAN 360!", Color.yellow);
        }

        // Log event
        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.LogEvent(PlayerEventType.Custom, "Scan360Reminder",
                new System.Collections.Generic.Dictionary<string, string>
                {
                    { "NPCId", npcBase?.NPCId ?? "Unknown" },
                    { "TimeSinceSpawn", (Time.time - spawnTime).ToString("F2") }
                });
        }
    }

    private void TryGetPlayerHead()
    {
        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            playerHead = HandTrackingState.Instance.HeadTransform;
        }
        else if (Camera.main != null)
        {
            playerHead = Camera.main.transform;
        }
    }
}
