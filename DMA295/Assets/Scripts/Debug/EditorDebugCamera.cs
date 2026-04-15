using UnityEngine;

/// <summary>
/// Provides a fallback camera for testing in the Unity Editor without a VR headset.
/// Automatically activates when no VR hardware is detected.
///
/// Usage: Add this component to the same GameObject as OVRCameraRig or to a
/// dedicated EditorDebugCamera object in your scene.
/// </summary>
public class EditorDebugCamera : MonoBehaviour
{
    [Header("Debug Camera Settings")]
    [SerializeField] private Camera debugCamera;
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float lookSpeed = 2f;
    [SerializeField] private float sprintMultiplier = 2f;

    [Header("Initial Position")]
    [SerializeField] private Vector3 startPosition = new Vector3(0f, 1.6f, 0f);
    [SerializeField] private Vector3 startRotation = Vector3.zero;

    [Header("State")]
    [SerializeField] private bool isActive = false;
    [SerializeField] private bool vrDetected = false;

    private float rotationX = 0f;
    private float rotationY = 0f;

    private void Awake()
    {
        // Only run in editor
        #if !UNITY_EDITOR
        Destroy(gameObject);
        return;
        #endif
    }

    private void Start()
    {
        CheckVRStatus();

        if (!vrDetected)
        {
            ActivateDebugCamera();
        }
    }

    private void CheckVRStatus()
    {
        #if UNITY_EDITOR
        // Check if VR is available
        vrDetected = UnityEngine.XR.XRSettings.isDeviceActive;

        // Also check OVRManager if available
        var ovrManager = FindAnyObjectByType<OVRManager>();
        if (ovrManager != null)
        {
            // If HMD not mounted, we need debug camera
            vrDetected = vrDetected && OVRManager.isHmdPresent;
        }

        Debug.Log($"[EditorDebugCamera] VR Detected: {vrDetected}, XR Active: {UnityEngine.XR.XRSettings.isDeviceActive}");
        #endif
    }

    private void ActivateDebugCamera()
    {
        isActive = true;

        // Create debug camera if not assigned
        if (debugCamera == null)
        {
            CreateDebugCamera();
        }

        // Position camera
        debugCamera.transform.position = startPosition;
        debugCamera.transform.eulerAngles = startRotation;
        rotationX = startRotation.x;
        rotationY = startRotation.y;

        // Enable camera
        debugCamera.enabled = true;
        debugCamera.gameObject.SetActive(true);

        // Disable OVR cameras if present
        DisableOVRCameras();

        // Unlock cursor for editor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("[EditorDebugCamera] Debug camera activated for editor testing.");
    }

    private void CreateDebugCamera()
    {
        GameObject camObj = new GameObject("EditorDebugCamera");
        camObj.transform.SetParent(transform);

        debugCamera = camObj.AddComponent<Camera>();
        debugCamera.clearFlags = CameraClearFlags.Skybox;
        debugCamera.backgroundColor = new Color(0.2f, 0.2f, 0.3f);
        debugCamera.nearClipPlane = 0.1f;
        debugCamera.farClipPlane = 1000f;
        debugCamera.fieldOfView = 70f;
        debugCamera.tag = "MainCamera";

        // Add audio listener
        camObj.AddComponent<AudioListener>();
    }

    private void DisableOVRCameras()
    {
        // Find and disable OVRCameraRig cameras
        var cameraRig = FindAnyObjectByType<OVRCameraRig>();
        if (cameraRig != null)
        {
            var cameras = cameraRig.GetComponentsInChildren<Camera>();
            foreach (var cam in cameras)
            {
                cam.enabled = false;
            }

            var listeners = cameraRig.GetComponentsInChildren<AudioListener>();
            foreach (var listener in listeners)
            {
                listener.enabled = false;
            }
        }

        // Also check for Building Blocks Camera Rig
        var bbRig = GameObject.Find("[BuildingBlock] Camera Rig");
        if (bbRig != null)
        {
            var cameras = bbRig.GetComponentsInChildren<Camera>();
            foreach (var cam in cameras)
            {
                cam.enabled = false;
            }

            var listeners = bbRig.GetComponentsInChildren<AudioListener>();
            foreach (var listener in listeners)
            {
                listener.enabled = false;
            }
        }
    }

    private void Update()
    {
        if (!isActive) return;

        HandleMovement();
        HandleLook();
        HandleSpecialInputs();
    }

    private void HandleMovement()
    {
        if (debugCamera == null) return;

        float speed = moveSpeed;
        if (Input.GetKey(KeyCode.LeftShift)) speed *= sprintMultiplier;

        Vector3 move = Vector3.zero;

        if (Input.GetKey(KeyCode.W)) move += debugCamera.transform.forward;
        if (Input.GetKey(KeyCode.S)) move -= debugCamera.transform.forward;
        if (Input.GetKey(KeyCode.A)) move -= debugCamera.transform.right;
        if (Input.GetKey(KeyCode.D)) move += debugCamera.transform.right;
        if (Input.GetKey(KeyCode.E)) move += Vector3.up;
        if (Input.GetKey(KeyCode.Q)) move -= Vector3.up;

        debugCamera.transform.position += move.normalized * speed * Time.deltaTime;
    }

    private void HandleLook()
    {
        if (debugCamera == null) return;

        // Only look when right mouse is held
        if (Input.GetMouseButton(1))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            rotationY += Input.GetAxis("Mouse X") * lookSpeed;
            rotationX -= Input.GetAxis("Mouse Y") * lookSpeed;
            rotationX = Mathf.Clamp(rotationX, -90f, 90f);

            debugCamera.transform.eulerAngles = new Vector3(rotationX, rotationY, 0f);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void HandleSpecialInputs()
    {
        // Press R to reset position
        if (Input.GetKeyDown(KeyCode.R))
        {
            debugCamera.transform.position = startPosition;
            debugCamera.transform.eulerAngles = startRotation;
            rotationX = startRotation.x;
            rotationY = startRotation.y;
        }

        // Press F to simulate looking at something (for gaze-based UI)
        if (Input.GetKeyDown(KeyCode.F))
        {
            Debug.Log("[EditorDebugCamera] Simulating gaze interaction");
        }

        // Press Space to simulate hand gesture
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("[EditorDebugCamera] Simulating hand gesture");
            // Could publish gesture events here for testing
        }
    }

    /// <summary>
    /// Gets the debug camera transform (for systems that need to reference head position).
    /// </summary>
    public Transform GetCameraTransform()
    {
        return debugCamera != null ? debugCamera.transform : null;
    }

    public bool IsActive => isActive;
    public Camera Camera => debugCamera;
}
