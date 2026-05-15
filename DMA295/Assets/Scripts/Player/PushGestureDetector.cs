using UnityEngine;

/// <summary>
/// Detects push gestures from the player's hands.
/// A push is detected when both hands move forward rapidly from fence position.
/// Uses HandTrackingState for hand position and velocity data.
/// </summary>
public class PushGestureDetector : MonoBehaviour
{
    public static PushGestureDetector Instance { get; private set; }

    [Header("Detection Settings")]
    [SerializeField] private float pushVelocityThreshold = 1.0f;  // Minimum velocity to count as push/strike (lowered for palm strikes)
    [SerializeField] private float pushDirectionThreshold = 0.5f; // Dot product threshold (how "forward" the push must be, lowered for strikes)
    [SerializeField] private float bothHandsTimeWindow = 0.3f;    // Both hands must push within this time (increased for palm strikes)
    [SerializeField] private float pushCooldown = 0.5f;           // Prevent rapid repeat detection

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogging = true;

    // Push detection
    private float lastLeftPushTime = -10f;
    private float lastRightPushTime = -10f;
    private float lastPushEventTime = -10f;

    // Events
    public event System.Action<Vector3, float, bool> OnPushDetected; // direction, force, bothHands

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        if (HandTrackingState.Instance == null) return;
        if (HandTrackingState.Instance.HeadTransform == null) return;

        CheckForPush();
    }

    private float lastDebugLogTime = 0f;

    private void CheckForPush()
    {
        // Check cooldown
        if (Time.time - lastPushEventTime < pushCooldown)
            return;

        var handState = HandTrackingState.Instance;
        Transform head = handState.HeadTransform;

        Vector3 forward = head.forward;
        forward.y = 0;
        forward.Normalize();

        // Get velocities from HandTrackingState
        Vector3 leftVelocity = handState.Left.IsTracked ? handState.Left.WristVelocity : Vector3.zero;
        Vector3 rightVelocity = handState.Right.IsTracked ? handState.Right.WristVelocity : Vector3.zero;

        // Log hand velocities periodically for debugging
        if (enableDebugLogging && Time.time - lastDebugLogTime > 0.5f)
        {
            float leftMag = leftVelocity.magnitude;
            float rightMag = rightVelocity.magnitude;
            if (leftMag > 0.3f || rightMag > 0.3f)
            {
                float leftDot = leftMag > 0.1f ? Vector3.Dot(leftVelocity.normalized, forward) : 0f;
                float rightDot = rightMag > 0.1f ? Vector3.Dot(rightVelocity.normalized, forward) : 0f;
                Debug.Log($"[TRACE1][PushDetector] L vel={leftMag:F2} dot={leftDot:F2}, R vel={rightMag:F2} dot={rightDot:F2}, threshold={pushVelocityThreshold}");
                lastDebugLogTime = Time.time;
            }
        }

        bool leftPushing = IsPushingForward(leftVelocity, forward);
        bool rightPushing = IsPushingForward(rightVelocity, forward);

        // Track individual hand push times
        if (leftPushing)
            lastLeftPushTime = Time.time;
        if (rightPushing)
            lastRightPushTime = Time.time;

        // Check if both hands pushed within the time window
        bool bothHands = Mathf.Abs(lastLeftPushTime - lastRightPushTime) < bothHandsTimeWindow;

        if (bothHands && (leftPushing || rightPushing))
        {
            // Both hands pushed together
            float force = (leftVelocity.magnitude + rightVelocity.magnitude) / 2f;
            TriggerPush(forward, force, true);
        }
        else if (leftPushing || rightPushing)
        {
            // Single hand push - less effective but still valid
            float force = leftPushing ? leftVelocity.magnitude : rightVelocity.magnitude;
            TriggerPush(forward, force, false);
        }
    }

    private bool IsPushingForward(Vector3 velocity, Vector3 forward)
    {
        if (velocity.magnitude < pushVelocityThreshold)
            return false;

        Vector3 velocityDir = velocity.normalized;
        float dot = Vector3.Dot(velocityDir, forward);

        return dot > pushDirectionThreshold;
    }

    private void TriggerPush(Vector3 direction, float force, bool bothHands)
    {
        lastPushEventTime = Time.time;

        if (enableDebugLogging)
        {
            Debug.Log($"[PushGestureDetector] PUSH DETECTED! Direction: {direction}, Force: {force:F2}, BothHands: {bothHands}");
        }

        // Invoke local event
        OnPushDetected?.Invoke(direction, force, bothHands);

        // Publish to EventBus
        EventBus.Publish(new PushDetectedEvent
        {
            Direction = direction,
            Force = force,
            BothHands = bothHands,
            Timestamp = Time.time
        });
    }

    /// <summary>
    /// For testing - simulate a push from code or button press.
    /// </summary>
    public void SimulatePush()
    {
        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            Vector3 forward = HandTrackingState.Instance.HeadTransform.forward;
            forward.y = 0;
            forward.Normalize();
            TriggerPush(forward, 2f, true);
        }
    }
}
