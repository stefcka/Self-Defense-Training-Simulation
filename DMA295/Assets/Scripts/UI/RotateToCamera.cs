using UnityEngine;

public class RotateToCamera : MonoBehaviour
{
    private Camera cam;

    [Header("Rotation Smoothing")]
    [SerializeField] private float rotationSmoothSpeed = 10f;

    [SerializeField]
    private bool yawOnly = false;

    void Start()
    {
        cam = Camera.main;
    }

    void LateUpdate()
    {
        if (!cam) return;

        // Direction from camera to object
        Vector3 directionFromCamera =
            transform.position - cam.transform.position;

        // Ignore vertical difference if yaw only
        if (yawOnly)
        {
            directionFromCamera.y = 0f;
        }

        // Prevent zero direction errors
        if (directionFromCamera.sqrMagnitude < 0.001f)
            return;

        // Rotate so front (+Z) faces camera
        Quaternion targetRotation =
            Quaternion.LookRotation(directionFromCamera.normalized, Vector3.up);

        // Smooth rotation
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Time.unscaledDeltaTime * rotationSmoothSpeed
        );
    }
}