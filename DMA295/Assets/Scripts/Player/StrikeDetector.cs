using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Detects palm strikes for physical defense interactions.
///
/// Per TDD Section 3.1.3:
/// "Quest 3's hand tracking loses accuracy during fast hand movements,
/// so the detector uses a last-known-velocity approach: it continuously
/// records hand velocity from the OVRSkeleton wrist joint, and when
/// tracking confidence drops below a threshold, it uses the last reliable
/// velocity vector to determine strike direction and force."
/// </summary>
public class StrikeDetector : MonoBehaviour
{
    public static StrikeDetector Instance { get; private set; }

    [Header("Strike Detection")]
    [Tooltip("Minimum velocity for a strike (m/s)")]
    [SerializeField] private float minStrikeVelocity = 2f;

    [Tooltip("Velocity threshold for strong strike")]
    [SerializeField] private float strongStrikeVelocity = 4f;

    [Header("Hand Pose Requirements")]
    [Tooltip("Require open palm for strike")]
    [SerializeField] private bool requireOpenPalm = true;

    [Header("Target Zones")]
    [SerializeField] private LayerMask targetLayerMask;

    [Header("Current State")]
    [SerializeField] private bool leftStrikeReady = false;
    [SerializeField] private bool rightStrikeReady = false;

    // Velocity tracking
    private Vector3 lastLeftVelocity;
    private Vector3 lastRightVelocity;
    private float lastLeftConfidence = 1f;
    private float lastRightConfidence = 1f;

    // Strike cooldown
    private float leftStrikeCooldown = 0f;
    private float rightStrikeCooldown = 0f;
    private const float STRIKE_COOLDOWN = 0.5f;

    // Events
    public event System.Action<StrikeData> OnStrikeDetected;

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

        // Update cooldowns
        if (leftStrikeCooldown > 0) leftStrikeCooldown -= Time.deltaTime;
        if (rightStrikeCooldown > 0) rightStrikeCooldown -= Time.deltaTime;

        // Track velocities and detect strikes
        TrackLeftHand();
        TrackRightHand();
    }

    private void TrackLeftHand()
    {
        var hand = HandTrackingState.Instance.Left;

        if (!hand.IsTracked)
        {
            // Use last known velocity if tracking dropped during fast movement
            if (lastLeftConfidence > 0.5f && lastLeftVelocity.magnitude > minStrikeVelocity)
            {
                CheckStrike(lastLeftVelocity, hand, OVRPlugin.Hand.HandLeft);
            }
            return;
        }

        // Store velocity while confidence is high
        if (hand.IsHighConfidence)
        {
            lastLeftVelocity = hand.WristVelocity;
            lastLeftConfidence = 1f;
        }
        else
        {
            lastLeftConfidence *= 0.9f; // Decay confidence
        }

        // Check for strike conditions
        bool poseValid = !requireOpenPalm || hand.IsOpenPalm;
        leftStrikeReady = poseValid && hand.WristVelocity.magnitude > minStrikeVelocity * 0.5f;

        if (poseValid && leftStrikeCooldown <= 0)
        {
            CheckStrike(hand.WristVelocity, hand, OVRPlugin.Hand.HandLeft);
        }
    }

    private void TrackRightHand()
    {
        var hand = HandTrackingState.Instance.Right;

        if (!hand.IsTracked)
        {
            if (lastRightConfidence > 0.5f && lastRightVelocity.magnitude > minStrikeVelocity)
            {
                CheckStrike(lastRightVelocity, hand, OVRPlugin.Hand.HandRight);
            }
            return;
        }

        if (hand.IsHighConfidence)
        {
            lastRightVelocity = hand.WristVelocity;
            lastRightConfidence = 1f;
        }
        else
        {
            lastRightConfidence *= 0.9f;
        }

        bool poseValid = !requireOpenPalm || hand.IsOpenPalm;
        rightStrikeReady = poseValid && hand.WristVelocity.magnitude > minStrikeVelocity * 0.5f;

        if (poseValid && rightStrikeCooldown <= 0)
        {
            CheckStrike(hand.WristVelocity, hand, OVRPlugin.Hand.HandRight);
        }
    }

    private void CheckStrike(Vector3 velocity, HandState hand, OVRPlugin.Hand handType)
    {
        float speed = velocity.magnitude;

        if (speed < minStrikeVelocity)
            return;

        // Raycast to find target
        Vector3 strikeDirection = velocity.normalized;
        Vector3 strikeOrigin = hand.PalmPosition;

        StrikeData strike = new StrikeData
        {
            Hand = handType,
            Velocity = speed,
            Direction = strikeDirection,
            Position = strikeOrigin,
            IsStrong = speed >= strongStrikeVelocity,
            Timestamp = Time.time
        };

        // Check for target hit
        if (Physics.Raycast(strikeOrigin, strikeDirection, out RaycastHit hit, 0.5f, targetLayerMask))
        {
            strike.HitTarget = true;
            strike.TargetZone = DetermineTargetZone(hit);
            strike.HitPoint = hit.point;
            strike.HitObject = hit.collider.gameObject;
        }
        else
        {
            // Also check sphere overlap for close targets
            Collider[] hits = Physics.OverlapSphere(strikeOrigin + strikeDirection * 0.2f, 0.15f, targetLayerMask);
            if (hits.Length > 0)
            {
                strike.HitTarget = true;
                strike.TargetZone = DetermineTargetZone(hits[0]);
                strike.HitPoint = hits[0].ClosestPoint(strikeOrigin);
                strike.HitObject = hits[0].gameObject;
            }
        }

        // Fire event
        OnStrikeDetected?.Invoke(strike);

        EventBus.Publish(new StrikeDetectedEvent
        {
            TargetZone = strike.TargetZone,
            Velocity = strike.Velocity,
            Hand = handType,
            Timestamp = Time.time
        });

        // Set cooldown
        if (handType == OVRPlugin.Hand.HandLeft)
            leftStrikeCooldown = STRIKE_COOLDOWN;
        else
            rightStrikeCooldown = STRIKE_COOLDOWN;

        Debug.Log($"[StrikeDetector] Strike detected: {strike.TargetZone} at {speed:F1} m/s");
    }

    private string DetermineTargetZone(RaycastHit hit)
    {
        // Check for StrikeTarget component
        var target = hit.collider.GetComponent<StrikeTarget>();
        if (target != null)
            return target.ZoneName;

        // Fallback to collider name
        return hit.collider.name;
    }

    private string DetermineTargetZone(Collider collider)
    {
        var target = collider.GetComponent<StrikeTarget>();
        if (target != null)
            return target.ZoneName;

        return collider.name;
    }

    /// <summary>
    /// Evaluates strike form quality for scoring.
    /// </summary>
    public float EvaluateStrikeForm(StrikeData strike)
    {
        float score = 0f;

        // Velocity component (0-40 points)
        float velocityScore = Mathf.Clamp01(strike.Velocity / strongStrikeVelocity) * 40f;
        score += velocityScore;

        // Palm orientation (0-30 points)
        // Would need reference pose comparison
        score += 20f; // Placeholder

        // Target accuracy (0-30 points)
        if (strike.HitTarget)
            score += 30f;

        return score;
    }
}

/// <summary>
/// Data about a detected strike.
/// </summary>
[System.Serializable]
public struct StrikeData
{
    public OVRPlugin.Hand Hand;
    public float Velocity;
    public Vector3 Direction;
    public Vector3 Position;
    public bool IsStrong;
    public bool HitTarget;
    public string TargetZone;
    public Vector3 HitPoint;
    public GameObject HitObject;
    public float Timestamp;
}

/// <summary>
/// Attach to colliders that can be struck.
/// </summary>
public class StrikeTarget : MonoBehaviour
{
    public string ZoneName = "Body";
    public int PointValue = 10;
    public bool IsCritical = false;
}
