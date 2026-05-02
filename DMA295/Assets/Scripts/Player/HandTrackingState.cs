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

    [Header("Controller Anchor Fallback")]
    [SerializeField] private Transform leftHandAnchor;
    [SerializeField] private Transform rightHandAnchor;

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

    private bool handReferencesFound = false;

    private void Start()
    {
        FindHandReferences();
        FindHeadTransform();
        EnsureHandVisualizer();
        EnsurePlayerNavMeshObstacle();

        // Log initial state for debugging
        Debug.Log($"[HandTrackingState] Initialized - leftHand: {(leftHand != null ? leftHand.name : "NULL")}, rightHand: {(rightHand != null ? rightHand.name : "NULL")}");
        Debug.Log($"[HandTrackingState] leftSkeleton: {(leftSkeleton != null ? leftSkeleton.name : "NULL")}, rightSkeleton: {(rightSkeleton != null ? rightSkeleton.name : "NULL")}");
        Debug.Log($"[HandTrackingState] HeadTransform: {(HeadTransform != null ? HeadTransform.name : "NULL")}");

        // Check controller status
        bool leftController = OVRInput.IsControllerConnected(OVRInput.Controller.LTouch);
        bool rightController = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);
        Debug.Log($"[HandTrackingState] Controllers - Left: {leftController}, Right: {rightController}");

        // Mark if we found valid anchors
        handReferencesFound = (leftHandAnchor != null && rightHandAnchor != null);

        // If not found, retry after delay (Building Blocks might initialize later)
        if (!handReferencesFound)
        {
            Debug.Log("[HandTrackingState] Hand anchors not found yet, will retry in 0.5s");
            Invoke(nameof(RetryFindHandReferences), 0.5f);
        }
    }

    private void RetryFindHandReferences()
    {
        if (handReferencesFound) return;

        Debug.Log("[HandTrackingState] Retrying to find hand references...");
        FindHandReferences();

        handReferencesFound = (leftHandAnchor != null && rightHandAnchor != null);

        if (!handReferencesFound)
        {
            // Try one more time after a longer delay
            Invoke(nameof(RetryFindHandReferences), 1f);
        }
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
        // Try multiple approaches to find hand references

        // Approach 1: Standard OVRCameraRig
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            leftHandAnchor = cameraRig.leftHandAnchor;
            rightHandAnchor = cameraRig.rightHandAnchor;
            Debug.Log($"[HandTrackingState] OVRCameraRig anchors - Left: {(leftHandAnchor != null)}, Right: {(rightHandAnchor != null)}");
        }

        // Approach 2: Search for Building Block hand anchors
        if (leftHandAnchor == null || rightHandAnchor == null)
        {
            var leftAnchorObj = GameObject.Find("LeftHandAnchor");
            var rightAnchorObj = GameObject.Find("RightHandAnchor");
            if (leftAnchorObj != null) leftHandAnchor = leftAnchorObj.transform;
            if (rightAnchorObj != null) rightHandAnchor = rightAnchorObj.transform;
            Debug.Log($"[HandTrackingState] GameObject.Find anchors - Left: {(leftHandAnchor != null)}, Right: {(rightHandAnchor != null)}");
        }

        // Approach 3: Search for OVRInteractionComprehensive hands (Interaction SDK)
        // These often have "LeftHand" or "RightHand" in their name
        if (leftHandAnchor == null || (leftHandAnchor.position.sqrMagnitude < 0.01f))
        {
            var leftHandObj = GameObject.Find("LeftHand");
            if (leftHandObj == null) leftHandObj = GameObject.Find("Left Hand");
            if (leftHandObj == null) leftHandObj = GameObject.Find("LeftHandSynthetic");
            if (leftHandObj != null)
            {
                leftHandAnchor = leftHandObj.transform;
                Debug.Log($"[HandTrackingState] Found Interaction SDK left hand: {leftHandObj.name}");
            }
        }

        if (rightHandAnchor == null || (rightHandAnchor.position.sqrMagnitude < 0.01f))
        {
            var rightHandObj = GameObject.Find("RightHand");
            if (rightHandObj == null) rightHandObj = GameObject.Find("Right Hand");
            if (rightHandObj == null) rightHandObj = GameObject.Find("RightHandSynthetic");
            if (rightHandObj != null)
            {
                rightHandAnchor = rightHandObj.transform;
                Debug.Log($"[HandTrackingState] Found Interaction SDK right hand: {rightHandObj.name}");
            }
        }

        // Approach 4: Search for any OVRHand components in the scene
        if (leftHand == null || rightHand == null)
        {
            var allOVRHands = FindObjectsByType<OVRHand>(FindObjectsInactive.Include);
            foreach (var hand in allOVRHands)
            {
                string objName = hand.gameObject.name.ToLower();
                if (objName.Contains("left") && leftHand == null)
                {
                    leftHand = hand;
                    // Try to find skeleton on same object or in children
                    leftSkeleton = hand.GetComponent<OVRSkeleton>();
                    if (leftSkeleton == null)
                        leftSkeleton = hand.GetComponentInChildren<OVRSkeleton>();
                    if (leftHandAnchor == null) leftHandAnchor = hand.transform;
                    Debug.Log($"[HandTrackingState] Found OVRHand for left: {hand.gameObject.name}, skeleton: {(leftSkeleton != null ? leftSkeleton.name : "NULL")}");
                }
                else if (objName.Contains("right") && rightHand == null)
                {
                    rightHand = hand;
                    // Try to find skeleton on same object or in children
                    rightSkeleton = hand.GetComponent<OVRSkeleton>();
                    if (rightSkeleton == null)
                        rightSkeleton = hand.GetComponentInChildren<OVRSkeleton>();
                    if (rightHandAnchor == null) rightHandAnchor = hand.transform;
                    Debug.Log($"[HandTrackingState] Found OVRHand for right: {hand.gameObject.name}, skeleton: {(rightSkeleton != null ? rightSkeleton.name : "NULL")}");
                }
            }
        }

        // Approach 5: Search for OVRSkeleton components directly if not found
        if (leftSkeleton == null || rightSkeleton == null)
        {
            var allSkeletons = FindObjectsByType<OVRSkeleton>(FindObjectsInactive.Include);
            foreach (var skeleton in allSkeletons)
            {
                string objName = skeleton.gameObject.name.ToLower();
                if (objName.Contains("left") && leftSkeleton == null)
                {
                    leftSkeleton = skeleton;
                    if (leftHandAnchor == null) leftHandAnchor = skeleton.transform;
                    Debug.Log($"[HandTrackingState] Found OVRSkeleton for left: {skeleton.gameObject.name}");
                }
                else if (objName.Contains("right") && rightSkeleton == null)
                {
                    rightSkeleton = skeleton;
                    if (rightHandAnchor == null) rightHandAnchor = skeleton.transform;
                    Debug.Log($"[HandTrackingState] Found OVRSkeleton for right: {skeleton.gameObject.name}");
                }
            }
        }

        // Try to get skeleton from anchors if still not found
        if (leftSkeleton == null && leftHandAnchor != null)
        {
            leftSkeleton = leftHandAnchor.GetComponentInChildren<OVRSkeleton>();
        }
        if (rightSkeleton == null && rightHandAnchor != null)
        {
            rightSkeleton = rightHandAnchor.GetComponentInChildren<OVRSkeleton>();
        }

        // Approach 6: Search ALL transforms for visual hands (last resort)
        // The Interaction SDK may use differently named visual hand objects
        if (rightHandAnchor == null || rightHandAnchor.position.sqrMagnitude < 0.01f)
        {
            Debug.Log("[HandTrackingState] Searching ALL transforms for right hand visual...");
            var allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
            foreach (var t in allTransforms)
            {
                string name = t.name.ToLower();
                // Look for visual/synthetic/tracked hand objects
                if ((name.Contains("right") && name.Contains("hand")) ||
                    name.Contains("rhand") ||
                    (name.Contains("hand") && name.Contains("visual") && !name.Contains("left")))
                {
                    if (t.position.sqrMagnitude > 0.01f)
                    {
                        Debug.Log($"[HandTrackingState] Found visual right hand: {t.name} at {t.position}");
                        rightHandAnchor = t;
                        break;
                    }
                }
            }
        }

        if (leftHandAnchor == null || leftHandAnchor.position.sqrMagnitude < 0.01f)
        {
            Debug.Log("[HandTrackingState] Searching ALL transforms for left hand visual...");
            var allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
            foreach (var t in allTransforms)
            {
                string name = t.name.ToLower();
                if ((name.Contains("left") && name.Contains("hand")) ||
                    name.Contains("lhand") ||
                    (name.Contains("hand") && name.Contains("visual") && !name.Contains("right")))
                {
                    if (t.position.sqrMagnitude > 0.01f)
                    {
                        Debug.Log($"[HandTrackingState] Found visual left hand: {t.name} at {t.position}");
                        leftHandAnchor = t;
                        break;
                    }
                }
            }
        }

        // Final status log
        Debug.Log($"[HandTrackingState] Final status:");
        Debug.Log($"[HandTrackingState]   Left anchor: {(leftHandAnchor != null ? leftHandAnchor.name : "NULL")}");
        Debug.Log($"[HandTrackingState]   Right anchor: {(rightHandAnchor != null ? rightHandAnchor.name : "NULL")}");
        Debug.Log($"[HandTrackingState]   Left OVRHand: {(leftHand != null ? leftHand.name : "NULL")}");
        Debug.Log($"[HandTrackingState]   Right OVRHand: {(rightHand != null ? rightHand.name : "NULL")}");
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

    private float lastDynamicSearchTime = 0f;

    /// <summary>
    /// Dynamically searches for hand visual transforms at runtime.
    /// Called when anchor is missing or at origin.
    /// </summary>
    private void TryFindHandVisualDynamic(bool isLeft)
    {
        // Only search every 0.5 seconds to avoid performance impact
        if (Time.time - lastDynamicSearchTime < 0.5f) return;
        lastDynamicSearchTime = Time.time;

        string handName = isLeft ? "left" : "right";

        // Search for SkinnedMeshRenderers that represent visual hands
        var skinnedMeshes = FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude);
        foreach (var smr in skinnedMeshes)
        {
            string name = smr.gameObject.name.ToLower();
            if (name.Contains(handName) && (name.Contains("hand") || name.Contains("mesh")))
            {
                if (smr.transform.position.sqrMagnitude > 0.01f)
                {
                    if (isLeft)
                    {
                        leftHandAnchor = smr.transform;
                        Debug.Log($"[HandTrackingState] Dynamic: Found left hand mesh at {smr.transform.position}");
                    }
                    else
                    {
                        rightHandAnchor = smr.transform;
                        Debug.Log($"[HandTrackingState] Dynamic: Found right hand mesh at {smr.transform.position}");
                    }
                    return;
                }
            }
        }

        // Search for any transform with valid position that looks like a hand
        var allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
        foreach (var t in allTransforms)
        {
            string name = t.name.ToLower();
            bool matches = false;

            if (isLeft)
            {
                matches = (name.Contains("left") && name.Contains("hand")) ||
                          name == "lhand" || name.Contains("lefthand") ||
                          (name.Contains("hand") && name.Contains("l_"));
            }
            else
            {
                matches = (name.Contains("right") && name.Contains("hand")) ||
                          name == "rhand" || name.Contains("righthand") ||
                          (name.Contains("hand") && name.Contains("r_"));
            }

            if (matches && t.position.sqrMagnitude > 0.01f)
            {
                if (isLeft)
                {
                    leftHandAnchor = t;
                    Debug.Log($"[HandTrackingState] Dynamic: Found left hand transform '{t.name}' at {t.position}");
                }
                else
                {
                    rightHandAnchor = t;
                    Debug.Log($"[HandTrackingState] Dynamic: Found right hand transform '{t.name}' at {t.position}");
                }
                return;
            }
        }
    }

    private float lastDebugLogTime = 0f;

    private void Update()
    {
        // Try to recover missing anchors dynamically
        if (rightHandAnchor == null || rightHandAnchor.position.sqrMagnitude < 0.01f)
        {
            TryFindHandVisualDynamic(false);
        }
        if (leftHandAnchor == null || leftHandAnchor.position.sqrMagnitude < 0.01f)
        {
            TryFindHandVisualDynamic(true);
        }

        UpdateHandStates();

        // Periodic debug logging every 2 seconds
        if (Time.time - lastDebugLogTime > 2f)
        {
            lastDebugLogTime = Time.time;

            bool leftController = OVRInput.IsControllerConnected(OVRInput.Controller.LTouch);
            bool rightController = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);

            Debug.Log($"[HandTrackingState] === PERIODIC STATUS ===");
            Debug.Log($"[HandTrackingState] Left - tracked: {Left.IsTracked}, wrist: {Left.WristPosition}");
            Debug.Log($"[HandTrackingState] Right - tracked: {Right.IsTracked}, wrist: {Right.WristPosition}");
            Debug.Log($"[HandTrackingState] Controllers - L: {leftController}, R: {rightController}");

            // Show hand tracking availability
            bool lHandConnected = OVRInput.IsControllerConnected(OVRInput.Controller.LHand);
            bool rHandConnected = OVRInput.IsControllerConnected(OVRInput.Controller.RHand);
            Debug.Log($"[HandTrackingState] Hand tracking - L: {lHandConnected}, R: {rHandConnected}");

            // Log anchor positions
            if (leftHandAnchor != null)
                Debug.Log($"[HandTrackingState] Left anchor pos: {leftHandAnchor.position}");
            else
                Debug.Log($"[HandTrackingState] Left anchor: NULL");

            if (rightHandAnchor != null)
                Debug.Log($"[HandTrackingState] Right anchor pos: {rightHandAnchor.position}");
            else
                Debug.Log($"[HandTrackingState] Right anchor: NULL");

            if (leftHand != null)
            {
                Debug.Log($"[HandTrackingState] OVRHand left.IsTracked: {leftHand.IsTracked}, pos: {leftHand.transform.position}");
                if (leftHand.transform.parent != null)
                    Debug.Log($"[HandTrackingState] OVRHand left parent: {leftHand.transform.parent.name} at {leftHand.transform.parent.position}");
            }
            if (rightHand != null)
            {
                Debug.Log($"[HandTrackingState] OVRHand right.IsTracked: {rightHand.IsTracked}, pos: {rightHand.transform.position}");
                if (rightHand.transform.parent != null)
                    Debug.Log($"[HandTrackingState] OVRHand right parent: {rightHand.transform.parent.name} at {rightHand.transform.parent.position}");
            }

            // Log hand controller positions from OVRInput
            if (OVRInput.IsControllerConnected(OVRInput.Controller.LHand))
            {
                Vector3 lHandPos = OVRInput.GetLocalControllerPosition(OVRInput.Controller.LHand);
                Debug.Log($"[HandTrackingState] OVRInput LHand connected, local pos: {lHandPos}");
            }
            if (OVRInput.IsControllerConnected(OVRInput.Controller.RHand))
            {
                Vector3 rHandPos = OVRInput.GetLocalControllerPosition(OVRInput.Controller.RHand);
                Debug.Log($"[HandTrackingState] OVRInput RHand connected, local pos: {rHandPos}");
            }
        }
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
        bool isLeftHand = (state == Left);
        OVRInput.Controller controller = isLeftHand ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        Transform handAnchor = isLeftHand ? leftHandAnchor : rightHandAnchor;

        // PRIORITY 1: Use OVRSkeleton bones if available and hand is tracked
        // This is the most accurate source for hand tracking
        if (hand != null && hand.IsTracked)
        {
            if (skeleton == null)
            {
                if (Time.frameCount % 120 == 0)
                    Debug.LogWarning($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} - OVRHand tracked but skeleton is NULL");
            }
            else
            {
                var bones = skeleton.Bones;
                if (bones == null || bones.Count == 0)
                {
                    if (Time.frameCount % 120 == 0)
                        Debug.LogWarning($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} - skeleton exists but bones null/empty");
                }
                else
                {
                    Vector3 wristPos = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_WristRoot);
                    if (Time.frameCount % 120 == 0)
                    {
                        Debug.Log($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} skeleton bones count: {bones.Count}, wristPos: {wristPos}");
                    }
                    if (wristPos.sqrMagnitude > 0.01f)
                    {
                        state.IsTracked = true;
                        state.WristPosition = wristPos;
                        state.Confidence = hand.HandConfidence;
                        state.IsHighConfidence = hand.HandConfidence == OVRHand.TrackingConfidence.High;

                        // Calculate velocity
                        if (Time.deltaTime > 0 && previousWristPos.sqrMagnitude > 0.01f)
                        {
                            state.WristVelocity = (state.WristPosition - previousWristPos) / Time.deltaTime;
                        }

                        // Update finger data
                        UpdateFingerData(bones, state);

                        if (debugMode && Time.frameCount % 60 == 0)
                        {
                            Debug.Log($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} using skeleton wrist: {state.WristPosition}");
                        }
                        return;
                    }
                }
            }
        }

        // PRIORITY 2: Try OVRInput hand tracking position (LHand/RHand) - MOST RELIABLE
        // This gives correct world-space positions from Meta's hand tracking
        OVRInput.Controller handController = isLeftHand ? OVRInput.Controller.LHand : OVRInput.Controller.RHand;
        if (OVRInput.IsControllerConnected(handController))
        {
            Vector3 handPos = OVRInput.GetLocalControllerPosition(handController);
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null && cameraRig.trackingSpace != null)
            {
                handPos = cameraRig.trackingSpace.TransformPoint(handPos);
            }
            // Validate position is reasonable (above floor level)
            if (handPos.sqrMagnitude > 0.01f && handPos.y > 0.3f)
            {
                state.IsTracked = true;
                state.WristPosition = handPos;
                state.IsHighConfidence = true;

                if (Time.deltaTime > 0 && previousWristPos.sqrMagnitude > 0.01f)
                {
                    state.WristVelocity = (state.WristPosition - previousWristPos) / Time.deltaTime;
                }

                if (Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} using OVRInput hand tracking: {state.WristPosition}");
                }
                return;
            }
        }

        // PRIORITY 3: Try OVRInput controller position (Touch controllers)
        if (OVRInput.IsControllerConnected(controller))
        {
            state.IsTracked = true;
            state.WristPosition = OVRInput.GetLocalControllerPosition(controller);
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null && cameraRig.trackingSpace != null)
            {
                state.WristPosition = cameraRig.trackingSpace.TransformPoint(state.WristPosition);
            }
            state.IsHighConfidence = true;
            if (debugMode && Time.frameCount % 60 == 0)
            {
                Debug.Log($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} using OVRInput controller: {state.WristPosition}");
            }
            return;
        }

        // PRIORITY 4: Use hand anchor position directly
        // Only if anchor position is reasonable (above floor, not at origin)
        if (handAnchor != null)
        {
            Vector3 anchorPos = handAnchor.position;
            // Validate: must be above 0.3m (not near floor) and not at origin
            if (anchorPos.sqrMagnitude > 0.01f && anchorPos.y > 0.3f)
            {
                state.IsTracked = true;
                state.WristPosition = anchorPos;
                state.IsHighConfidence = true;

                if (Time.deltaTime > 0 && previousWristPos.sqrMagnitude > 0.01f)
                {
                    state.WristVelocity = (state.WristPosition - previousWristPos) / Time.deltaTime;
                }

                if (debugMode && Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} using anchor position: {state.WristPosition}");
                }
                return;
            }
        }

        // PRIORITY 4: Use OVRHand transform position as last resort
        if (hand != null && hand.IsTracked)
        {
            Vector3 handPos = hand.transform.position;
            if (handPos.sqrMagnitude > 0.01f)
            {
                state.IsTracked = true;
                state.WristPosition = handPos;
                state.IsHighConfidence = true;

                if (debugMode && Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} using OVRHand transform: {state.WristPosition}");
                }
                return;
            }

            // Try parent transform (OVRHand might be child of actual tracked transform)
            if (hand.transform.parent != null)
            {
                handPos = hand.transform.parent.position;
                if (handPos.sqrMagnitude > 0.01f)
                {
                    state.IsTracked = true;
                    state.WristPosition = handPos;
                    state.IsHighConfidence = true;
                    if (Time.frameCount % 60 == 0)
                    {
                        Debug.Log($"[HandTrackingState] {(isLeftHand ? "Left" : "Right")} using OVRHand parent: {state.WristPosition}");
                    }
                    return;
                }
            }
        }

        // No valid position found
        state.IsTracked = false;

        // Always log failure details to help diagnose
        if (Time.frameCount % 60 == 0)
        {
            string handName = isLeftHand ? "Left" : "Right";
            bool hasHand = hand != null;
            bool handTracked = hand != null && hand.IsTracked;
            bool hasSkeleton = skeleton != null;
            int boneCount = (skeleton != null && skeleton.Bones != null) ? skeleton.Bones.Count : 0;
            Vector3 anchorPos = handAnchor != null ? handAnchor.position : Vector3.zero;

            Debug.LogWarning($"[HandTrackingState] {handName} - NO VALID POSITION! " +
                $"OVRHand={hasHand}, IsTracked={handTracked}, Skeleton={hasSkeleton}, Bones={boneCount}, AnchorPos={anchorPos}");
        }
    }

    // Keep the bone-reading code for when skeleton IS available
    private void UpdateSingleHandStateWithSkeleton(OVRSkeleton skeleton, HandState state, Vector3 previousWristPos)
    {
        var bones = skeleton.Bones;
        if (bones == null || bones.Count == 0)
        {
            return;
        }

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

    /// <summary>
    /// Updates finger position and gesture data from skeleton bones.
    /// Called when we have hand tracking data available alongside controller position.
    /// </summary>
    private void UpdateFingerData(IList<OVRBone> bones, HandState state)
    {
        // Cache key joint positions
        state.IndexTipPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_IndexTip);
        state.ThumbTipPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_ThumbTip);
        state.MiddleTipPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_MiddleTip);
        state.PalmPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_Middle1);

        // Calculate palm normal
        state.PalmNormal = CalculatePalmNormal(bones);

        // Get finger curl states
        state.IsIndexExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Index1, OVRSkeleton.BoneId.Hand_IndexTip);
        state.IsMiddleExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Middle1, OVRSkeleton.BoneId.Hand_MiddleTip);
        state.IsRingExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Ring1, OVRSkeleton.BoneId.Hand_RingTip);
        state.IsPinkyExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Pinky1, OVRSkeleton.BoneId.Hand_PinkyTip);
        state.IsThumbExtended = IsFingerExtended(bones, OVRSkeleton.BoneId.Hand_Thumb1, OVRSkeleton.BoneId.Hand_ThumbTip);

        // Check for pinch gesture
        float pinchDistance = Vector3.Distance(state.ThumbTipPosition, state.IndexTipPosition);
        state.IsPinching = pinchDistance < 0.02f;

        // Store finger positions for detailed analysis
        state.IndexMCPPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_Index1);
        state.IndexPIPPosition = GetBonePosition(bones, OVRSkeleton.BoneId.Hand_Index2);

        // Calculate index finger pointing direction
        if (state.IsIndexExtended)
        {
            state.IndexPointingDirection = (state.IndexTipPosition - state.IndexPIPPosition).normalized;
        }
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
