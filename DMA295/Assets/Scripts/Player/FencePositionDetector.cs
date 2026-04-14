using UnityEngine;

/// <summary>
/// Detects whether the player's hands are in a defensive "fence" posture.
///
/// Per TDD Section 3.1.2:
/// "The fence is defined as: both hands between chin height and chest height
/// relative to the headset, palms facing generally forward (palm normal within
/// 60 degrees of the headset's forward vector), and within 30cm of the body's
/// forward axis (preventing arms spread wide)."
/// </summary>
public class FencePositionDetector : MonoBehaviour
{
    public static FencePositionDetector Instance { get; private set; }

    [Header("Detection Parameters")]
    [Tooltip("Minimum height below head for fence (negative = below)")]
    [SerializeField] private float minHeightBelowHead = -0.5f; // Chest level

    [Tooltip("Maximum height below head for fence (negative = below)")]
    [SerializeField] private float maxHeightBelowHead = -0.1f; // Chin level

    [Tooltip("Maximum angle between palm normal and forward vector")]
    [SerializeField] private float maxPalmAngle = 60f;

    [Tooltip("Maximum lateral distance from body center")]
    [SerializeField] private float maxLateralDistance = 0.3f;

    [Tooltip("Maximum forward distance from body")]
    [SerializeField] private float maxForwardDistance = 0.5f;

    [Tooltip("Minimum forward distance (hands shouldn't be behind body)")]
    [SerializeField] private float minForwardDistance = 0.1f;

    [Header("Partial Detection (Yellow) Tolerances")]
    [SerializeField] private float partialHeightTolerance = 0.15f;
    [SerializeField] private float partialAngleTolerance = 20f;
    [SerializeField] private float partialLateralTolerance = 0.15f;

    [Header("Current State")]
    [SerializeField] private FenceQuality currentQuality = FenceQuality.Absent;
    [SerializeField] private FenceQuality leftHandQuality = FenceQuality.Absent;
    [SerializeField] private FenceQuality rightHandQuality = FenceQuality.Absent;

    [Header("Debug")]
    [SerializeField] private bool debugMode = false;

    // Public properties
    public FenceQuality CurrentQuality => currentQuality;
    public FenceQuality LeftHandQuality => leftHandQuality;
    public FenceQuality RightHandQuality => rightHandQuality;

    // Event for state changes
    public event System.Action<FenceQuality, FenceQuality> OnFenceQualityChanged;

    private FenceQuality previousQuality = FenceQuality.Absent;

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
        if (HandTrackingState.Instance == null)
            return;

        EvaluateFencePosition();

        // Check for state change
        if (currentQuality != previousQuality)
        {
            OnFenceQualityChanged?.Invoke(previousQuality, currentQuality);

            // Publish event
            EventBus.Publish(new FenceStateChangedEvent
            {
                PreviousQuality = previousQuality,
                NewQuality = currentQuality,
                Timestamp = Time.time
            });

            previousQuality = currentQuality;
        }
    }

    private void EvaluateFencePosition()
    {
        var handState = HandTrackingState.Instance;
        var headTransform = handState.HeadTransform;

        if (headTransform == null)
        {
            currentQuality = FenceQuality.Absent;
            return;
        }

        // Evaluate each hand
        leftHandQuality = EvaluateSingleHand(handState.Left, headTransform);
        rightHandQuality = EvaluateSingleHand(handState.Right, headTransform);

        // Combined quality: both hands must be at least Partial for overall Partial,
        // both must be Good for overall Good
        if (leftHandQuality == FenceQuality.Good && rightHandQuality == FenceQuality.Good)
        {
            currentQuality = FenceQuality.Good;
        }
        else if (leftHandQuality >= FenceQuality.Partial && rightHandQuality >= FenceQuality.Partial)
        {
            currentQuality = FenceQuality.Partial;
        }
        else
        {
            currentQuality = FenceQuality.Absent;
        }

        if (debugMode)
        {
            DebugVisualize(headTransform);
        }
    }

    private FenceQuality EvaluateSingleHand(HandState hand, Transform headTransform)
    {
        if (!hand.IsTracked)
            return FenceQuality.Absent;

        Vector3 headPos = headTransform.position;
        Vector3 headForward = headTransform.forward;
        Vector3 headRight = headTransform.right;

        // Get hand position relative to head
        Vector3 handPos = hand.WristPosition;
        Vector3 toHand = handPos - headPos;

        // Height check (relative to head)
        float heightDiff = toHand.y;

        // Lateral distance (how far left/right from center)
        float lateralDist = Mathf.Abs(Vector3.Dot(toHand, headRight));

        // Forward distance
        float forwardDist = Vector3.Dot(toHand, headForward);

        // Palm angle check
        float palmAngle = Vector3.Angle(hand.PalmNormal, headForward);

        // Evaluate strict criteria (Good)
        bool heightGood = heightDiff >= minHeightBelowHead && heightDiff <= maxHeightBelowHead;
        bool lateralGood = lateralDist <= maxLateralDistance;
        bool forwardGood = forwardDist >= minForwardDistance && forwardDist <= maxForwardDistance;
        bool palmGood = palmAngle <= maxPalmAngle;

        if (heightGood && lateralGood && forwardGood && palmGood)
        {
            return FenceQuality.Good;
        }

        // Evaluate relaxed criteria (Partial)
        bool heightPartial = heightDiff >= (minHeightBelowHead - partialHeightTolerance) &&
                            heightDiff <= (maxHeightBelowHead + partialHeightTolerance);
        bool lateralPartial = lateralDist <= (maxLateralDistance + partialLateralTolerance);
        bool forwardPartial = forwardDist >= 0f && forwardDist <= (maxForwardDistance + 0.2f);
        bool palmPartial = palmAngle <= (maxPalmAngle + partialAngleTolerance);

        if (heightPartial && lateralPartial && forwardPartial && palmPartial)
        {
            return FenceQuality.Partial;
        }

        return FenceQuality.Absent;
    }

    private void DebugVisualize(Transform headTransform)
    {
        Vector3 headPos = headTransform.position;
        Vector3 headForward = headTransform.forward;

        // Draw fence zone
        Vector3 fenceCenter = headPos + headForward * 0.3f + Vector3.up * ((minHeightBelowHead + maxHeightBelowHead) / 2f);

        // Color based on current quality
        Color zoneColor = currentQuality switch
        {
            FenceQuality.Good => Color.green,
            FenceQuality.Partial => Color.yellow,
            _ => Color.red
        };

        Debug.DrawRay(fenceCenter, Vector3.up * 0.2f, zoneColor);
        Debug.DrawRay(fenceCenter, Vector3.right * maxLateralDistance, zoneColor);
        Debug.DrawRay(fenceCenter, Vector3.left * maxLateralDistance, zoneColor);
    }

    /// <summary>
    /// Checks if the fence has been held for a minimum duration.
    /// Useful for determining sustained defensive posture.
    /// </summary>
    public bool HasHeldFenceFor(float duration, FenceQuality minimumQuality = FenceQuality.Partial)
    {
        // This would need a timer implementation
        // For now, just return current state
        return currentQuality >= minimumQuality;
    }
}
