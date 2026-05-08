using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Detects lateral movement (sidesteps/dodges) by monitoring headset position.
///
/// Per TDD Section 3.1.5:
/// "The Dodge/Sidestep Detector monitors the headset's world-space position
/// over time to detect lateral movement. It maintains a rolling buffer of
/// headset positions sampled at 90 Hz."
/// </summary>
public class DodgeDetector : MonoBehaviour
{
    public static DodgeDetector Instance { get; private set; }

    [Header("Detection Settings")]
    [Tooltip("Minimum lateral distance for a sidestep")]
    [SerializeField] private float minSidestepDistance = 0.6f; // 60cm - increased from 30cm to avoid VR tracking jitter false positives

    [Tooltip("Time window for sidestep detection")]
    [SerializeField] private float detectionWindow = 1f;

    [Tooltip("Sample rate for position tracking")]
    [SerializeField] private float sampleInterval = 0.011f; // ~90Hz

    [Header("Current State")]
    [SerializeField] private bool isDodging = false;
    [SerializeField] private Vector3 lastDodgeDirection = Vector3.zero;
    [SerializeField] private float lastDodgeDistance = 0f;

    public bool IsDodging => isDodging;
    public Vector3 LastDodgeDirection => lastDodgeDirection;
    public float LastDodgeDistance => lastDodgeDistance;

    // Events
    public event System.Action<Vector3, float> OnDodgeDetected;

    // Position history
    private List<PositionSample> positionHistory = new List<PositionSample>();
    private float lastSampleTime = 0f;

    private struct PositionSample
    {
        public Vector3 Position;
        public Vector3 Forward;
        public float Time;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Force minimum threshold to avoid VR jitter false positives
        // This overrides any serialized value that might be lower
        const float MINIMUM_DODGE_THRESHOLD = 0.6f;
        if (minSidestepDistance < MINIMUM_DODGE_THRESHOLD)
        {
            Debug.LogWarning($"[DodgeDetector] minSidestepDistance was {minSidestepDistance:F2}m, forcing to {MINIMUM_DODGE_THRESHOLD}m to avoid VR jitter");
            minSidestepDistance = MINIMUM_DODGE_THRESHOLD;
        }
        Debug.Log($"[DodgeDetector] Initialized with minSidestepDistance={minSidestepDistance:F2}m");
    }

    private void Update()
    {
        if (HandTrackingState.Instance?.HeadTransform == null)
            return;

        // Sample position at regular intervals
        if (Time.time - lastSampleTime >= sampleInterval)
        {
            SamplePosition();
            lastSampleTime = Time.time;
        }

        // Check for dodge
        DetectDodge();
    }

    private void SamplePosition()
    {
        var headTransform = HandTrackingState.Instance.HeadTransform;

        positionHistory.Add(new PositionSample
        {
            Position = headTransform.position,
            Forward = headTransform.forward,
            Time = Time.time
        });

        // Remove old samples
        float cutoff = Time.time - detectionWindow;
        positionHistory.RemoveAll(s => s.Time < cutoff);
    }

    private void DetectDodge()
    {
        if (positionHistory.Count < 2)
            return;

        var oldest = positionHistory[0];
        var newest = positionHistory[positionHistory.Count - 1];

        // Calculate movement
        Vector3 movement = newest.Position - oldest.Position;

        // Get lateral component (perpendicular to forward direction)
        Vector3 forward = oldest.Forward;
        forward.y = 0;
        forward.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float lateralMovement = Vector3.Dot(movement, right);

        // Check if lateral movement exceeds threshold
        float lateralDistance = Mathf.Abs(lateralMovement);

        if (lateralDistance >= minSidestepDistance && !isDodging)
        {
            isDodging = true;
            lastDodgeDirection = lateralMovement > 0 ? right : -right;
            lastDodgeDistance = lateralDistance;

            Debug.Log($"[DodgeDetector] DODGE DETECTED: lateralDist={lateralDistance:F2}m >= threshold={minSidestepDistance:F2}m, dir={lastDodgeDirection}");

            OnDodgeDetected?.Invoke(lastDodgeDirection, lastDodgeDistance);

            EventBus.Publish(new PlayerDodgedEvent
            {
                Direction = lastDodgeDirection,
                Distance = lastDodgeDistance,
                Timestamp = Time.time
            });

            // Reset dodge state after a short delay
            Invoke(nameof(ResetDodgeState), 0.5f);
        }
    }

    private void ResetDodgeState()
    {
        isDodging = false;
    }

    /// <summary>
    /// Calculates the arc angle relative to an approaching NPC.
    /// Used for Get Off the Line drill scoring.
    /// </summary>
    public float CalculateArcAngle(Vector3 npcPosition)
    {
        if (positionHistory.Count < 2)
            return 0f;

        var startPos = positionHistory[0].Position;
        var endPos = positionHistory[positionHistory.Count - 1].Position;

        // Direction from NPC to original player position
        Vector3 toPlayerStart = (startPos - npcPosition).normalized;

        // Direction from NPC to final player position
        Vector3 toPlayerEnd = (endPos - npcPosition).normalized;

        // Calculate angle between the two directions
        return Vector3.SignedAngle(toPlayerStart, toPlayerEnd, Vector3.up);
    }

    /// <summary>
    /// Checks if the player moved toward a specific clock position relative to an NPC.
    /// 3 o'clock = right, 9 o'clock = left.
    /// </summary>
    public bool MovedToClockPosition(Vector3 npcPosition, bool clockwise)
    {
        float arcAngle = CalculateArcAngle(npcPosition);

        if (clockwise)
            return arcAngle > 30f; // Moved to right (3 o'clock)
        else
            return arcAngle < -30f; // Moved to left (9 o'clock)
    }

    /// <summary>
    /// Resets all tracking data.
    /// </summary>
    public void Reset()
    {
        positionHistory.Clear();
        isDodging = false;
        lastDodgeDirection = Vector3.zero;
        lastDodgeDistance = 0f;
    }
}
