using UnityEngine;
using System;

/// <summary>
/// Manages the player's physical presence in VR.
/// Handles roomscale boundary awareness (Guardian integration), floor height calibration,
/// and height-based NPC scaling adjustments.
///
/// Per Issue #16:
/// "Implement the Player Controller that manages the player's physical presence in VR.
/// Handle roomscale boundary awareness (Guardian integration), floor height calibration,
/// and height-based NPC scaling adjustments."
/// </summary>
public class PlayerController : MonoBehaviour
{
    private static PlayerController _instance;
    public static PlayerController Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<PlayerController>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("VR References")]
    [SerializeField] private Transform vrCameraRig;
    [SerializeField] private Transform centerEyeAnchor;
    [SerializeField] private Transform leftHandAnchor;
    [SerializeField] private Transform rightHandAnchor;

    [Header("Calibration")]
    [SerializeField] private float calibratedFloorHeight = 0f;
    [SerializeField] private float calibratedPlayerHeight = 1.7f;
    [SerializeField] private float averageHumanHeight = 1.7f;

    [Header("Personal Space")]
    [SerializeField] private float personalSpaceRadius = 0.6f;
    [SerializeField] private float intimateSpaceRadius = 0.3f;

    [Header("Guardian")]
    [SerializeField] private bool hasGuardianData = false;
    [SerializeField] private Vector3[] guardianBoundary;
    [SerializeField] private Vector2 playAreaDimensions;

    [Header("Development Locomotion")]
    [SerializeField] private bool enableThumbstickLocomotion = true;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float snapTurnAngle = 45f;
    [SerializeField] private float snapTurnCooldown = 0.3f;
    private float lastSnapTurnTime = 0f;

    // Events
    public event Action<float> OnHeightCalibrated;
    public event Action<Vector3[]> OnGuardianBoundaryUpdated;
    public event Action<bool> OnPlayerNearBoundary;

    // Public accessors
    public Vector3 WorldPosition => centerEyeAnchor != null ? centerEyeAnchor.position : transform.position;
    public Vector3 HeadPosition => centerEyeAnchor != null ? centerEyeAnchor.position : transform.position;
    public Vector3 ForwardDirection => centerEyeAnchor != null ? centerEyeAnchor.forward : transform.forward;
    public Vector3 FlatForwardDirection
    {
        get
        {
            Vector3 forward = ForwardDirection;
            forward.y = 0;
            return forward.normalized;
        }
    }

    public Quaternion HeadRotation => centerEyeAnchor != null ? centerEyeAnchor.rotation : transform.rotation;
    public float CurrentHeight => HeadPosition.y - calibratedFloorHeight;
    public float CalibratedPlayerHeight => calibratedPlayerHeight;
    public float PersonalSpaceRadius => personalSpaceRadius;
    public float IntimateSpaceRadius => intimateSpaceRadius;

    public Transform LeftHand => leftHandAnchor;
    public Transform RightHand => rightHandAnchor;
    public Transform DominantHand => SettingsManager.Instance != null && SettingsManager.Instance.IsRightHanded
        ? rightHandAnchor
        : leftHandAnchor;

    public bool HasGuardianData
    {
        get
        {
            EnsureInitialized();
            return hasGuardianData;
        }
    }

    public Vector3[] GuardianBoundary
    {
        get
        {
            EnsureInitialized();
            return guardianBoundary;
        }
    }

    public Vector2 PlayAreaDimensions
    {
        get
        {
            EnsureInitialized();
            return playAreaDimensions;
        }
    }

    private float boundaryWarningDistance = 0.5f;
    private bool wasNearBoundary = false;

    private bool _initialized = false;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        // Initialize boundary data immediately
        EnsureInitialized();
    }

    private void Start()
    {
        FindVRComponents();
        // InitializeGuardianData is already called in Awake
    }

    /// <summary>
    /// Ensures guardian data is initialized. Safe to call multiple times.
    /// </summary>
    public void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        InitializeGuardianData();
    }

    private void Update()
    {
        CheckBoundaryProximity();

        if (enableThumbstickLocomotion)
        {
            HandleThumbstickLocomotion();
        }
    }

    private void HandleThumbstickLocomotion()
    {
        if (vrCameraRig == null)
        {
            // Try to find it again if not found initially
            FindVRComponents();
            if (vrCameraRig == null) return;
        }

        // Left thumbstick for movement - try both Primary and LThumbstick in case controller mapping differs
        Vector2 leftStick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);

        // Fallback: try without explicit controller specification
        if (leftStick.magnitude < 0.01f)
        {
            leftStick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);
        }

        if (leftStick.magnitude > 0.1f)
        {
            // Get movement direction relative to head orientation
            Vector3 forward = centerEyeAnchor != null ? centerEyeAnchor.forward : vrCameraRig.forward;
            Vector3 right = centerEyeAnchor != null ? centerEyeAnchor.right : vrCameraRig.right;

            // Flatten to horizontal plane
            forward.y = 0;
            forward.Normalize();
            right.y = 0;
            right.Normalize();

            // Calculate movement direction
            Vector3 moveDirection = (forward * leftStick.y + right * leftStick.x).normalized;

            // Apply movement to camera rig
            vrCameraRig.position += moveDirection * moveSpeed * Time.deltaTime;
        }

        // Right thumbstick for snap turning
        Vector2 rightStick = OVRInput.Get(OVRInput.Axis2D.SecondaryThumbstick);

        if (Mathf.Abs(rightStick.x) > 0.7f && Time.time - lastSnapTurnTime > snapTurnCooldown)
        {
            float turnDirection = rightStick.x > 0 ? 1f : -1f;
            vrCameraRig.RotateAround(
                centerEyeAnchor != null ? centerEyeAnchor.position : vrCameraRig.position,
                Vector3.up,
                snapTurnAngle * turnDirection
            );
            lastSnapTurnTime = Time.time;
        }
    }

    private void FindVRComponents()
    {
        if (vrCameraRig == null)
        {
            // Try to find OVRCameraRig
            var ovrRig = FindAnyObjectByType<OVRCameraRig>();
            if (ovrRig != null)
            {
                vrCameraRig = ovrRig.transform;
                centerEyeAnchor = ovrRig.centerEyeAnchor;
                leftHandAnchor = ovrRig.leftHandAnchor;
                rightHandAnchor = ovrRig.rightHandAnchor;
                Debug.Log("[PlayerController] Found OVRCameraRig");
            }
            else
            {
                // Fallback to main camera
                var mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    centerEyeAnchor = mainCamera.transform;
                    Debug.Log("[PlayerController] Using main camera as fallback");
                }
            }
        }
    }

    private void InitializeGuardianData()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        TryGetOVRGuardianData();
#else
        // Use fallback in editor
        UseFallbackBoundary();
#endif
    }

    private void TryGetOVRGuardianData()
    {
        try
        {
            if (OVRManager.boundary != null && OVRManager.boundary.GetConfigured())
            {
                Vector3[] points = OVRManager.boundary.GetGeometry(OVRBoundary.BoundaryType.PlayArea);
                if (points != null && points.Length > 0)
                {
                    guardianBoundary = points;
                    hasGuardianData = true;

                    // Calculate play area dimensions
                    CalculatePlayAreaDimensions(points);

                    Debug.Log($"[PlayerController] Guardian boundary loaded: {points.Length} points");
                    OnGuardianBoundaryUpdated?.Invoke(guardianBoundary);
                    return;
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[PlayerController] Failed to get Guardian data: {e.Message}");
        }

        UseFallbackBoundary();
    }

    private void UseFallbackBoundary()
    {
        // Create a default 3x3m play area
        float halfSize = 1.5f;
        guardianBoundary = new Vector3[]
        {
            new Vector3(-halfSize, 0, -halfSize),
            new Vector3(halfSize, 0, -halfSize),
            new Vector3(halfSize, 0, halfSize),
            new Vector3(-halfSize, 0, halfSize)
        };
        playAreaDimensions = new Vector2(3f, 3f);
        hasGuardianData = false;

        Debug.Log("[PlayerController] Using fallback 3x3m boundary");
    }

    private void CalculatePlayAreaDimensions(Vector3[] points)
    {
        if (points == null || points.Length < 3) return;

        float minX = float.MaxValue, maxX = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;

        foreach (var point in points)
        {
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minZ = Mathf.Min(minZ, point.z);
            maxZ = Mathf.Max(maxZ, point.z);
        }

        playAreaDimensions = new Vector2(maxX - minX, maxZ - minZ);
    }

    private void CheckBoundaryProximity()
    {
        if (guardianBoundary == null || guardianBoundary.Length < 3) return;

        Vector3 playerPos = WorldPosition;
        playerPos.y = 0; // Project to floor

        float distanceToBoundary = GetDistanceToBoundary(playerPos);
        bool isNearBoundary = distanceToBoundary < boundaryWarningDistance;

        if (isNearBoundary != wasNearBoundary)
        {
            OnPlayerNearBoundary?.Invoke(isNearBoundary);
            wasNearBoundary = isNearBoundary;
        }
    }

    /// <summary>
    /// Gets the distance from a point to the nearest boundary edge.
    /// </summary>
    public float GetDistanceToBoundary(Vector3 point)
    {
        EnsureInitialized();

        if (guardianBoundary == null || guardianBoundary.Length < 3)
            return float.MaxValue;

        float minDistance = float.MaxValue;

        for (int i = 0; i < guardianBoundary.Length; i++)
        {
            int nextIndex = (i + 1) % guardianBoundary.Length;
            Vector3 a = guardianBoundary[i];
            Vector3 b = guardianBoundary[nextIndex];

            float distance = DistanceToLineSegment(point, a, b);
            minDistance = Mathf.Min(minDistance, distance);
        }

        return minDistance;
    }

    private float DistanceToLineSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        Vector3 ap = point - a;

        float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Vector3.Dot(ab, ab));
        Vector3 closest = a + t * ab;

        return Vector3.Distance(new Vector3(point.x, 0, point.z), new Vector3(closest.x, 0, closest.z));
    }

    /// <summary>
    /// Checks if a point is inside the play area boundary.
    /// </summary>
    public bool IsPointInPlayArea(Vector3 point)
    {
        EnsureInitialized();

        if (guardianBoundary == null || guardianBoundary.Length < 3)
            return true; // Default to inside if no boundary

        // Point-in-polygon test (ray casting method)
        int intersections = 0;
        Vector2 p = new Vector2(point.x, point.z);

        for (int i = 0; i < guardianBoundary.Length; i++)
        {
            int j = (i + 1) % guardianBoundary.Length;
            Vector2 vi = new Vector2(guardianBoundary[i].x, guardianBoundary[i].z);
            Vector2 vj = new Vector2(guardianBoundary[j].x, guardianBoundary[j].z);

            if ((vi.y > p.y) != (vj.y > p.y))
            {
                float intersectX = (vj.x - vi.x) * (p.y - vi.y) / (vj.y - vi.y) + vi.x;
                if (p.x < intersectX)
                {
                    intersections++;
                }
            }
        }

        return (intersections % 2) == 1;
    }

    #region Calibration

    /// <summary>
    /// Calibrates the floor height based on current head position.
    /// Call this when the player is standing upright.
    /// </summary>
    public void CalibrateFloorHeight()
    {
        if (centerEyeAnchor == null) return;

        // Assume current head position is at standing height
        calibratedFloorHeight = centerEyeAnchor.position.y - calibratedPlayerHeight;

        Debug.Log($"[PlayerController] Floor calibrated to {calibratedFloorHeight}m");
    }

    /// <summary>
    /// Calibrates the player's height based on current standing position.
    /// </summary>
    public void CalibratePlayerHeight()
    {
        if (centerEyeAnchor == null) return;

        calibratedPlayerHeight = centerEyeAnchor.position.y - calibratedFloorHeight;

        Debug.Log($"[PlayerController] Player height calibrated to {calibratedPlayerHeight}m");
        OnHeightCalibrated?.Invoke(calibratedPlayerHeight);
    }

    /// <summary>
    /// Sets the player height manually (for accessibility).
    /// </summary>
    public void SetPlayerHeight(float height)
    {
        calibratedPlayerHeight = Mathf.Clamp(height, 1.0f, 2.2f);
        OnHeightCalibrated?.Invoke(calibratedPlayerHeight);
    }

    /// <summary>
    /// Gets a scale factor for NPCs based on player height.
    /// This ensures NPCs appear proportionally correct regardless of player's physical height.
    /// </summary>
    public float GetNPCScaleFactor()
    {
        // NPCs are designed for average height (1.7m)
        // Scale NPCs up for shorter players, down for taller players
        return calibratedPlayerHeight / averageHumanHeight;
    }

    /// <summary>
    /// Gets the recommended NPC eye level for the current player.
    /// </summary>
    public float GetNPCEyeLevel(float npcDesignHeight)
    {
        // NPCs look at the player's actual eye level, not design height
        return HeadPosition.y;
    }

    #endregion

    #region Spatial Queries

    /// <summary>
    /// Gets the distance from the player's head to a world point.
    /// </summary>
    public float GetDistanceToPoint(Vector3 point)
    {
        return Vector3.Distance(HeadPosition, point);
    }

    /// <summary>
    /// Gets the horizontal distance from the player to a world point (ignoring height).
    /// </summary>
    public float GetHorizontalDistanceToPoint(Vector3 point)
    {
        Vector3 playerFlat = new Vector3(WorldPosition.x, 0, WorldPosition.z);
        Vector3 pointFlat = new Vector3(point.x, 0, point.z);
        return Vector3.Distance(playerFlat, pointFlat);
    }

    /// <summary>
    /// Checks if a point is within the player's personal space.
    /// </summary>
    public bool IsInPersonalSpace(Vector3 point)
    {
        return GetHorizontalDistanceToPoint(point) < personalSpaceRadius;
    }

    /// <summary>
    /// Checks if a point is within the player's intimate space (very close).
    /// </summary>
    public bool IsInIntimateSpace(Vector3 point)
    {
        return GetHorizontalDistanceToPoint(point) < intimateSpaceRadius;
    }

    /// <summary>
    /// Gets the direction from the player to a target point.
    /// </summary>
    public Vector3 GetDirectionToPoint(Vector3 point)
    {
        return (point - HeadPosition).normalized;
    }

    /// <summary>
    /// Gets the angle between the player's forward direction and a target point.
    /// </summary>
    public float GetAngleToPoint(Vector3 point)
    {
        Vector3 toTarget = GetDirectionToPoint(point);
        return Vector3.Angle(FlatForwardDirection, new Vector3(toTarget.x, 0, toTarget.z).normalized);
    }

    /// <summary>
    /// Checks if a point is in front of the player (within a cone angle).
    /// </summary>
    public bool IsInFrontOfPlayer(Vector3 point, float coneAngle = 90f)
    {
        return GetAngleToPoint(point) < coneAngle * 0.5f;
    }

    /// <summary>
    /// Gets position at the edge of the player's personal space toward a target.
    /// Useful for NPCs to position themselves at comfortable distance.
    /// </summary>
    public Vector3 GetPositionAtPersonalSpaceEdge(Vector3 targetDirection)
    {
        Vector3 direction = new Vector3(targetDirection.x, 0, targetDirection.z).normalized;
        Vector3 playerFlat = new Vector3(WorldPosition.x, 0, WorldPosition.z);
        return playerFlat + direction * personalSpaceRadius;
    }

    #endregion

    #region Hand Tracking

    /// <summary>
    /// Gets the position of the specified hand.
    /// </summary>
    public Vector3 GetHandPosition(bool isRightHand)
    {
        Transform hand = isRightHand ? rightHandAnchor : leftHandAnchor;
        return hand != null ? hand.position : WorldPosition;
    }

    /// <summary>
    /// Gets the forward direction of the specified hand.
    /// </summary>
    public Vector3 GetHandForward(bool isRightHand)
    {
        Transform hand = isRightHand ? rightHandAnchor : leftHandAnchor;
        return hand != null ? hand.forward : ForwardDirection;
    }

    #endregion
}

// Events
public struct PlayerHeightCalibratedEvent
{
    public float Height;
}

public struct PlayerNearBoundaryEvent
{
    public bool IsNearBoundary;
    public float DistanceToBoundary;
}
