using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Caches per-frame hand tracking data from Meta XR SDK.
/// All hand-tracking detection systems read from this shared state
/// to avoid redundant SDK queries.
///
/// Per TDD Section 3.1.1:
/// "All hand-tracking detection systems read from a shared HandTrackingState class
/// that caches per-frame snapshots of both hands' joint positions, velocities,
/// confidence values, and tracking status."
/// </summary>
public class HandTrackingState : MonoBehaviour
{
    public static HandTrackingState Instance { get; private set; }

    [Header("Hand References")]
    [SerializeField] private OVRHand leftHand;
    [SerializeField] private OVRHand rightHand;
    [SerializeField] private OVRSkeleton leftSkeleton;
    [SerializeField] private OVRSkeleton rightSkeleton;

    [Header("Debug")]
    [SerializeField] private bool debugMode = false;

    // Cached state for left hand
    public HandState Left { get; private set; } = new HandState();

    // Cached state for right hand
    public HandState Right { get; private set; } = new HandState();

    // Reference to the camera/headset transform
    public Transform HeadTransform { get; private set; }

    // Frame tracking to ensure we only update once per frame
    private int lastUpdateFrame = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        FindHandReferences();
        FindHeadTransform();
        EnsureHandVisualizer();
        EnsurePlayerNavMeshObstacle();
    }

    private void EnsureHandVisualizer()
    {
        // Add HandControllerVisualizer if not present
        if (FindAnyObjectByType<HandControllerVisualizer>() == null)
        {
            var visualizerObj = new GameObject("HandControllerVisualizer");
            visualizerObj.AddComponent<HandControllerVisualizer>();
            Debug.Log("[HandTrackingState] Created HandControllerVisualizer.");
        }
    }

    private void EnsurePlayerNavMeshObstacle()
    {
        // Add PlayerNavMeshObstacle so NPCs avoid walking through the player
        if (FindAnyObjectByType<PlayerNavMeshObstacle>() == null)
        {
            var obstacleObj = new GameObject("PlayerNavMeshObstacle");
            obstacleObj.AddComponent<PlayerNavMeshObstacle>();
            Debug.Log("[HandTrackingState] Created PlayerNavMeshObstacle for NPC avoidance.");
        }
    }

    private void FindHandReferences()
    {
        if (leftHand == null || rightHand == null)
        {
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null)
            {
                var leftAnchor = cameraRig.transform.Find("TrackingSpace/LeftHandAnchor");
                var rightAnchor = cameraRig.transform.Find("TrackingSpace/RightHandAnchor");

                if (leftAnchor != null)
                {
                    leftHand = leftAnchor.GetComponent<OVRHand>();
                    leftSkeleton = leftAnchor.GetComponent<OVRSkeleton>();
                }

                if (rightAnchor != null)
                {
                    rightHand = rightAnchor.GetComponent<OVRHand>();
                    rightSkeleton = rightAnchor.GetComponent<OVRSkeleton>();
                }
            }
        }

        if (leftHand == null || rightHand == null)
        {
#if UNITY_EDITOR
            Debug.Log("HandTrackingState: OVRHand components not found. " +
                     "This is expected when testing in Editor without a headset.");
#else
            Debug.LogWarning("HandTrackingState: Could not find OVRHand components. " +
                           "Make sure OVRCameraRig is in the scene with hand tracking enabled.");
#endif
        }
    }

    private void FindHeadTransform()
    {
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            HeadTransform = cameraRig.centerEyeAnchor;
        }

        if (HeadTransform == null)
        {
            HeadTransform = Camera.main?.transform;
        }
    }

    private void Update()
    {
        UpdateHandStates();
    }

    /// <summary>
    /// Updates cached hand states. Called once per frame.
    /// Other systems should read from Left and Right properties.
    /// </summary>
    public void UpdateHandStates()
    {
        // Prevent multiple updates per frame
        if (Time.frameCount == lastUpdateFrame)
            return;
        lastUpdateFrame = Time.frameCount;

        // Store previous positions for velocity calculation
        Vector3 prevLeftWrist = Left.WristPosition;
        Vector3 prevRightWrist = Right.WristPosition;

        // Update left hand
        UpdateSingleHandState(leftHand, leftSkeleton, Left, prevLeftWrist);

        // Update right hand
        UpdateSingleHandState(rightHand, rightSkeleton, Right, prevRightWrist);

        if (debugMode)
        {
            DebugDrawHands();
        }
    }

    private void UpdateSingleHandState(OVRHand hand, OVRSkeleton skeleton, HandState state, Vector3 previousWristPos)
    {
        if (hand == null || skeleton == null)
        {
            state.IsTracked = false;
            return;
        }

        state.IsTracked = hand.IsTracked;
        state.Confidence = hand.HandConfidence;
        state.IsHighConfidence = hand.HandConfidence == OVRHand.TrackingConfidence.High;

        if (!state.IsTracked)
            return;

        // Get bone transforms
        var bones = skeleton.Bones;
        if (bones == null || bones.Count == 0)
            return;

        // Cache key joint positions
        state.WristPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_WristRoot);
        state.IndexTipPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_IndexTip);
        state.ThumbTipPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_ThumbTip);
        state.MiddleTipPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_MiddleTip);
        state.PalmPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_Middle1); // Approximate palm

        // Calculate palm normal (facing direction)
        state.PalmNormal = CalculatePalmNormal(bones);

        // Calculate velocity from previous frame
        if (Time.deltaTime > 0)
        {
            state.WristVelocity = (state.WristPosition - previousWristPos) / Time.deltaTime;
        }

        // Get finger curl states (simplified - checking if tips are close to palm)
        state.IsIndexExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Index1, OVRSkeleton.BoneId.Hand_IndexTip);
        state.IsMiddleExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Middle1, OVRSkeleton.BoneId.Hand_MiddleTip);
        state.IsRingExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Ring1, OVRSkeleton.BoneId.Hand_RingTip);
        state.IsPinkyExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Pinky1, OVRSkeleton.BoneId.Hand_PinkyTip);
        state.IsThumbExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Thumb1, OVRSkeleton.BoneId.Hand_ThumbTip);

        // Check for pinch gesture (thumb tip close to index tip)
        float pinchDistance = Vector3.Distance(state.ThumbTipPosition, state.IndexTipPosition);
        state.IsPinching = pinchDistance < 0.02f; // 2cm threshold

        // Store all finger data for detailed analysis
        state.IndexMCPPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_Index1);
        state.IndexPIPPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_Index2);

        // Calculate index finger pointing direction
        if (state.IsIndexExtended)
        {
            state.IndexPointingDirection = (state.IndexTipPosition - state.IndexPIPPosition).normalized;
        }
    }

    private Vector3 GetBonePosition(IList<OVRBone> bones, OVRSkeleton.BoneId boneId)
    {
        int index = (int)boneId;
        if (index >= 0 && index < bones.Count && bones[index] != null && bones[index].Transform != null)
        {
            return bones[index].Transform.position;
        }
        return Vector3.zero;
    }

    private Vector3 CalculatePalmNormal(IList<OVRBone> bones)
    {
        // Calculate palm normal from wrist, index MCP, and pinky MCP
        Vector3 wrist = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_WristRoot);
        Vector3 indexMCP = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_Index1);
        Vector3 pinkyMCP = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_Pinky1);

        Vector3 toIndex = (indexMCP - wrist).normalized;
        Vector3 toPinky = (pinkyMCP - wrist).normalized;

        // Cross product gives palm normal
        return Vector3.Cross(toIndex, toPinky).normalized;
    }

    private bool IsFingerExtended(IList<OVRBone> bones, OVRSkeleton.BoneId mcpId, OVRSkeleton.BoneId tipId)
    {
        Vector3 mcp = GetBonePosition(bones, mcpId);
        Vector3 tip = GetBonePosition(bones, tipId);
        Vector3 wrist = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_WristRoot);

        // Finger is extended if tip is further from wrist than MCP
        // (simplified heuristic)
        float mcpDist = Vector3.Distance(mcp, wrist);
        float tipDist = Vector3.Distance(tip, wrist);

        return tipDist > mcpDist * 1.3f; // Tip should be at least 30% further
    }

    private void DebugDrawHands()
    {
        if (Left.IsTracked)
        {
            Debug.DrawRay(Left.WristPosition, Left.PalmNormal * 0.1f, Color.green);
            Debug.DrawRay(Left.WristPosition, Left.WristVelocity * 0.1f, Color.red);
        }

        if (Right.IsTracked)
        {
            Debug.DrawRay(Right.WristPosition, Right.PalmNormal * 0.1f, Color.green);
            Debug.DrawRay(Right.WristPosition, Right.WristVelocity * 0.1f, Color.red);
        }
    }

    /// <summary>
    /// Gets the hand state for a specific hand type.
    /// </summary>
    public HandState GetHand(OVRPlugin.Hand handType)
    {
        return handType == OVRPlugin.Hand.HandLeft ? Left : Right;
    }

    /// <summary>
    /// Checks if both hands are currently tracked.
    /// </summary>
    public bool AreBothHandsTracked => Left.IsTracked && Right.IsTracked;

    /// <summary>
    /// Gets the left hand transform (wrist).
    /// </summary>
    public Transform LeftHandTransform => leftSkeleton?.Bones?.Count > 0
        ? leftSkeleton.Bones[(int)OVRSkeleton.BoneId.Hand_WristRoot]?.Transform
        : null;

    /// <summary>
    /// Gets the right hand transform (wrist).
    /// </summary>
    public Transform RightHandTransform => rightSkeleton?.Bones?.Count > 0
        ? rightSkeleton.Bones[(int)OVRSkeleton.BoneId.Hand_WristRoot]?.Transform
        : null;

    /// <summary>
    /// Gets the position relative to the headset.
    /// Useful for fence position detection.
    /// </summary>
    public Vector3 GetPositionRelativeToHead(Vector3 worldPosition)
    {
        if (HeadTransform == null)
            return worldPosition;

        return HeadTransform.InverseTransformPoint(worldPosition);
    }
}

/// <summary>
/// Cached state for a single hand.
/// Updated once per frame by HandTrackingState.
/// </summary>
[System.Serializable]
public class HandState
{
    // Tracking status
    public bool IsTracked;
    public OVRHand.TrackingConfidence Confidence;
    public bool IsHighConfidence;

    // Hand transform reference
    public Transform HandTransform;

    // Key positions (world space)
    public Vector3 WristPosition;
    public Vector3 PalmPosition;
    public Vector3 IndexTipPosition;
    public Vector3 ThumbTipPosition;
    public Vector3 MiddleTipPosition;
    public Vector3 IndexMCPPosition;
    public Vector3 IndexPIPPosition;

    // Palm orientation
    public Vector3 PalmNormal;

    // Velocity
    public Vector3 WristVelocity;

    // Finger states
    public bool IsIndexExtended;
    public bool IsMiddleExtended;
    public bool IsRingExtended;
    public bool IsPinkyExtended;
    public bool IsThumbExtended;

    // Gestures
    public bool IsPinching;
    public Vector3 IndexPointingDirection;

    /// <summary>
    /// Returns true if all fingers are extended (open palm).
    /// </summary>
    public bool IsOpenPalm => IsIndexExtended && IsMiddleExtended && IsRingExtended && IsPinkyExtended && IsThumbExtended;

    /// <summary>
    /// Returns true if all fingers except thumb are curled (fist).
    /// </summary>
    public bool IsFist => !IsIndexExtended && !IsMiddleExtended && !IsRingExtended && !IsPinkyExtended;

    /// <summary>
    /// Returns true if only the index finger is extended (pointing).
    /// </summary>
    public bool IsPointing => IsIndexExtended && !IsMiddleExtended && !IsRingExtended && !IsPinkyExtended;
}
