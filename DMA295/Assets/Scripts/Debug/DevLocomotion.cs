using UnityEngine;

/// <summary>
/// Development locomotion for testing in stationary mode.
/// Attach to any GameObject - it will find the camera rig automatically.
/// Left thumbstick = move, Right thumbstick = snap turn.
/// </summary>
public class DevLocomotion : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool locomotionEnabled = true;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float snapTurnAngle = 45f;
    [SerializeField] private float snapTurnCooldown = 0.3f;

    private Transform cameraRig;
    private Transform centerEye;
    private float lastSnapTurnTime = 0f;

    private void Start()
    {
        FindCameraRig();
        Debug.Log($"[DevLocomotion] Started - enabled: {locomotionEnabled}, cameraRig: {(cameraRig != null ? cameraRig.name : "NULL")}, centerEye: {(centerEye != null ? centerEye.name : "NULL")}");
    }

    private void FindCameraRig()
    {
        // Try OVRCameraRig first
        var ovrRig = FindAnyObjectByType<OVRCameraRig>();
        if (ovrRig != null)
        {
            cameraRig = ovrRig.transform;
            centerEye = ovrRig.centerEyeAnchor;
            Debug.Log("[DevLocomotion] Found OVRCameraRig");
            return;
        }

        // Try to find any camera rig by name
        var rigObj = GameObject.Find("[BuildingBlock] Camera Rig");
        if (rigObj != null)
        {
            cameraRig = rigObj.transform;
            // Find center eye within building block rig
            var cam = rigObj.GetComponentInChildren<Camera>();
            if (cam != null)
            {
                centerEye = cam.transform;
            }
            Debug.Log("[DevLocomotion] Found Building Block Camera Rig");
            return;
        }

        // Fallback to main camera
        if (Camera.main != null)
        {
            centerEye = Camera.main.transform;
            cameraRig = centerEye.parent ?? centerEye;
            Debug.Log("[DevLocomotion] Using main camera as fallback");
        }
    }

    private void Update()
    {
        if (!locomotionEnabled || cameraRig == null)
        {
            // Debug: log why we're not moving (only once per second)
            if (Time.frameCount % 60 == 0 && !locomotionEnabled)
            {
                Debug.Log("[DevLocomotion] Disabled in inspector");
            }
            if (Time.frameCount % 60 == 0 && cameraRig == null)
            {
                Debug.Log("[DevLocomotion] No camera rig found - trying to find again");
                FindCameraRig();
            }
            return;
        }

        HandleMovement();
        HandleSnapTurn();
    }

    private void HandleMovement()
    {
        // Left thumbstick for movement - explicitly request from LTouch controller
        Vector2 leftStick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);

        // Fallback: try without explicit controller specification
        if (leftStick.magnitude < 0.01f)
        {
            leftStick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick);
        }

        if (leftStick.magnitude > 0.1f)
        {
            // Get movement direction relative to head orientation
            Vector3 forward = centerEye != null ? centerEye.forward : cameraRig.forward;
            Vector3 right = centerEye != null ? centerEye.right : cameraRig.right;

            // Flatten to horizontal plane
            forward.y = 0;
            forward.Normalize();
            right.y = 0;
            right.Normalize();

            // Calculate movement direction
            Vector3 moveDirection = (forward * leftStick.y + right * leftStick.x).normalized;

            // Apply movement to camera rig
            cameraRig.position += moveDirection * moveSpeed * Time.deltaTime;
        }
    }

    private void HandleSnapTurn()
    {
        // Right thumbstick for snap turning
        Vector2 rightStick = OVRInput.Get(OVRInput.Axis2D.SecondaryThumbstick);

        if (Mathf.Abs(rightStick.x) > 0.7f && Time.time - lastSnapTurnTime > snapTurnCooldown)
        {
            float turnDirection = rightStick.x > 0 ? 1f : -1f;
            Vector3 pivot = centerEye != null ? centerEye.position : cameraRig.position;
            cameraRig.RotateAround(pivot, Vector3.up, snapTurnAngle * turnDirection);
            lastSnapTurnTime = Time.time;
        }
    }
}
