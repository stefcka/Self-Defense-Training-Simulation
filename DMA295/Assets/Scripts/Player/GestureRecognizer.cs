using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Detects specific hand gestures for gameplay interactions.
///
/// Per TDD Section 3.1.4:
/// "The Gesture Recognizer detects four specific hand gestures used for
/// gameplay interactions. Each gesture is defined by a set of conditions
/// on finger joint angles and hand position."
///
/// Gestures:
/// - Phone Pinch: Spawns virtual phone
/// - Pointing: Identifies environmental elements, activates voice recognition
/// - Beckoning: Invites NPC to approach
/// - Push: Defensive push gesture
/// </summary>
public class GestureRecognizer : MonoBehaviour
{
    public static GestureRecognizer Instance { get; private set; }

    [Header("Phone Pinch Settings")]
    [SerializeField] private float pinchDistance = 0.02f;
    [SerializeField] private float phoneMinHeight = -0.5f; // Below chest
    [SerializeField] private float phoneMaxHeight = -0.2f; // Above hip
    [SerializeField] private float phoneSustainTime = 0.3f;

    [Header("Pointing Settings")]
    [SerializeField] private float pointSustainTime = 0.2f;

    [Header("Beckoning Settings")]
    [SerializeField] private int beckonCyclesRequired = 2;
    [SerializeField] private float beckonTimeWindow = 2f;

    [Header("Push Settings")]
    [SerializeField] private float pushVelocityThreshold = 2f;

    [Header("Voice Activation Settings")]
    [SerializeField] private float voiceActivationPointTime = 0.5f;

    [Header("Current State")]
    [SerializeField] private GestureType? currentGesture = null;
    [SerializeField] private bool isVoiceActivationReady = false;

    public GestureType? CurrentGesture => currentGesture;
    public bool IsVoiceActivationReady => isVoiceActivationReady;
    public bool IsPointing => pointingTimer > 0;

    // Events
    public event System.Action<GestureType, OVRPlugin.Hand> OnGestureDetected;
    public event System.Action OnVoiceActivationTriggered;

    // Timers for sustained gestures
    private float leftPinchTimer = 0f;
    private float rightPinchTimer = 0f;
    private float leftPointTimer = 0f;
    private float rightPointTimer = 0f;
    private float pointingTimer = 0f;
    private float voiceActivationTimer = 0f;

    // Beckoning tracking
    private List<float> leftBeckonTimes = new List<float>();
    private List<float> rightBeckonTimes = new List<float>();
    private bool leftWasCurled = false;
    private bool rightWasCurled = false;

    // Push tracking
    private Vector3 lastLeftVelocity;
    private Vector3 lastRightVelocity;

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

        var handState = HandTrackingState.Instance;

        // Check all gesture types
        CheckPhonePinch(handState);
        CheckPointing(handState);
        CheckBeckoning(handState);
        CheckPush(handState);
        CheckVoiceActivation(handState);
    }

    #region Phone Pinch

    private void CheckPhonePinch(HandTrackingState handState)
    {
        var headTransform = handState.HeadTransform;
        if (headTransform == null) return;

        // Check left hand
        if (IsValidPhonePinch(handState.Left, headTransform))
        {
            leftPinchTimer += Time.deltaTime;
            if (leftPinchTimer >= phoneSustainTime)
            {
                TriggerGesture(GestureType.PhonePinch, OVRPlugin.Hand.HandLeft);
                leftPinchTimer = 0f;
            }
        }
        else
        {
            leftPinchTimer = 0f;
        }

        // Check right hand
        if (IsValidPhonePinch(handState.Right, headTransform))
        {
            rightPinchTimer += Time.deltaTime;
            if (rightPinchTimer >= phoneSustainTime)
            {
                TriggerGesture(GestureType.PhonePinch, OVRPlugin.Hand.HandRight);
                rightPinchTimer = 0f;
            }
        }
        else
        {
            rightPinchTimer = 0f;
        }
    }

    private bool IsValidPhonePinch(HandState hand, Transform headTransform)
    {
        if (!hand.IsTracked || !hand.IsPinching)
            return false;

        // Check height (waist to chest level)
        Vector3 relativePos = handState.GetPositionRelativeToHead(hand.WristPosition);
        float heightDiff = hand.WristPosition.y - headTransform.position.y;

        if (heightDiff < phoneMinHeight || heightDiff > phoneMaxHeight)
            return false;

        // Check if hand is in front of body
        Vector3 toHand = hand.WristPosition - headTransform.position;
        float forwardDot = Vector3.Dot(toHand.normalized, headTransform.forward);

        return forwardDot > 0.2f; // Hand should be somewhat in front
    }

    #endregion

    #region Pointing

    private void CheckPointing(HandTrackingState handState)
    {
        bool leftPointing = handState.Left.IsTracked && handState.Left.IsPointing;
        bool rightPointing = handState.Right.IsTracked && handState.Right.IsPointing;

        // Update timers
        if (leftPointing)
        {
            leftPointTimer += Time.deltaTime;
            if (leftPointTimer >= pointSustainTime && currentGesture != GestureType.Pointing)
            {
                TriggerGesture(GestureType.Pointing, OVRPlugin.Hand.HandLeft);
            }
        }
        else
        {
            leftPointTimer = 0f;
        }

        if (rightPointing)
        {
            rightPointTimer += Time.deltaTime;
            if (rightPointTimer >= pointSustainTime && currentGesture != GestureType.Pointing)
            {
                TriggerGesture(GestureType.Pointing, OVRPlugin.Hand.HandRight);
            }
        }
        else
        {
            rightPointTimer = 0f;
        }

        // Track pointing state for other systems
        pointingTimer = Mathf.Max(leftPointTimer, rightPointTimer);
    }

    /// <summary>
    /// Gets the pointing ray from the current pointing hand.
    /// </summary>
    public Ray GetPointingRay()
    {
        var handState = HandTrackingState.Instance;
        if (handState == null)
            return new Ray(Vector3.zero, Vector3.forward);

        HandState hand = rightPointTimer > leftPointTimer ? handState.Right : handState.Left;

        if (hand.IsTracked && hand.IsPointing)
        {
            return new Ray(hand.IndexTipPosition, hand.IndexPointingDirection);
        }

        return new Ray(Vector3.zero, Vector3.forward);
    }

    #endregion

    #region Beckoning

    private void CheckBeckoning(HandTrackingState handState)
    {
        // Clean up old beckon times
        float currentTime = Time.time;
        leftBeckonTimes.RemoveAll(t => currentTime - t > beckonTimeWindow);
        rightBeckonTimes.RemoveAll(t => currentTime - t > beckonTimeWindow);

        // Check left hand curl cycles
        bool leftCurled = !handState.Left.IsIndexExtended && !handState.Left.IsMiddleExtended;
        if (leftCurled && !leftWasCurled && handState.Left.IsTracked)
        {
            // Completed a curl cycle
            leftBeckonTimes.Add(currentTime);

            if (leftBeckonTimes.Count >= beckonCyclesRequired)
            {
                TriggerGesture(GestureType.Beckoning, OVRPlugin.Hand.HandLeft);
                leftBeckonTimes.Clear();
            }
        }
        leftWasCurled = leftCurled;

        // Check right hand curl cycles
        bool rightCurled = !handState.Right.IsIndexExtended && !handState.Right.IsMiddleExtended;
        if (rightCurled && !rightWasCurled && handState.Right.IsTracked)
        {
            rightBeckonTimes.Add(currentTime);

            if (rightBeckonTimes.Count >= beckonCyclesRequired)
            {
                TriggerGesture(GestureType.Beckoning, OVRPlugin.Hand.HandRight);
                rightBeckonTimes.Clear();
            }
        }
        rightWasCurled = rightCurled;
    }

    #endregion

    #region Push

    private void CheckPush(HandTrackingState handState)
    {
        // Check left hand push
        if (handState.Left.IsTracked && handState.Left.IsOpenPalm)
        {
            float forwardVelocity = Vector3.Dot(handState.Left.WristVelocity,
                handState.HeadTransform?.forward ?? Vector3.forward);

            if (forwardVelocity > pushVelocityThreshold &&
                Vector3.Dot(lastLeftVelocity, handState.HeadTransform?.forward ?? Vector3.forward) < pushVelocityThreshold * 0.5f)
            {
                TriggerGesture(GestureType.Push, OVRPlugin.Hand.HandLeft);
            }

            lastLeftVelocity = handState.Left.WristVelocity;
        }

        // Check right hand push
        if (handState.Right.IsTracked && handState.Right.IsOpenPalm)
        {
            float forwardVelocity = Vector3.Dot(handState.Right.WristVelocity,
                handState.HeadTransform?.forward ?? Vector3.forward);

            if (forwardVelocity > pushVelocityThreshold &&
                Vector3.Dot(lastRightVelocity, handState.HeadTransform?.forward ?? Vector3.forward) < pushVelocityThreshold * 0.5f)
            {
                TriggerGesture(GestureType.Push, OVRPlugin.Hand.HandRight);
            }

            lastRightVelocity = handState.Right.WristVelocity;
        }
    }

    #endregion

    #region Voice Activation

    private void CheckVoiceActivation(HandTrackingState handState)
    {
        // Voice activation requires sustained pointing for 0.5 seconds
        bool isPointing = (handState.Left.IsTracked && handState.Left.IsPointing) ||
                         (handState.Right.IsTracked && handState.Right.IsPointing);

        if (isPointing)
        {
            voiceActivationTimer += Time.deltaTime;

            if (voiceActivationTimer >= voiceActivationPointTime && !isVoiceActivationReady)
            {
                isVoiceActivationReady = true;
                OnVoiceActivationTriggered?.Invoke();

                EventBus.Publish(new GestureDetectedEvent
                {
                    Gesture = GestureType.Pointing,
                    Hand = handState.Right.IsPointing ? OVRPlugin.Hand.HandRight : OVRPlugin.Hand.HandLeft,
                    Position = handState.Right.IsPointing ? handState.Right.IndexTipPosition : handState.Left.IndexTipPosition,
                    Timestamp = Time.time
                });
            }
        }
        else
        {
            voiceActivationTimer = 0f;
            isVoiceActivationReady = false;
        }
    }

    #endregion

    private void TriggerGesture(GestureType gesture, OVRPlugin.Hand hand)
    {
        currentGesture = gesture;

        OnGestureDetected?.Invoke(gesture, hand);

        var handState = HandTrackingState.Instance;
        Vector3 position = hand == OVRPlugin.Hand.HandLeft ?
            handState.Left.WristPosition :
            handState.Right.WristPosition;

        EventBus.Publish(new GestureDetectedEvent
        {
            Gesture = gesture,
            Hand = hand,
            Position = position,
            Timestamp = Time.time
        });

        // Clear gesture after a short delay
        Invoke(nameof(ClearCurrentGesture), 0.5f);
    }

    private void ClearCurrentGesture()
    {
        currentGesture = null;
    }

    /// <summary>
    /// Returns HandTrackingState.Instance. May be null if not initialized.
    /// Note: Most methods receive handState as a parameter from Update(),
    /// so this property is rarely used directly.
    /// </summary>
    private HandTrackingState handState => HandTrackingState.Instance;
}
