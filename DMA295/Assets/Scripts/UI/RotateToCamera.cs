using UnityEngine;

/// <summary>
/// Makes the attached GameObject always face the main camera.
/// Works for World Space UI or 3D objects.
/// </summary>
public class FaceCamera : MonoBehaviour
{
    [Tooltip("Optional: Assign a specific camera. If left empty, will use Camera.main.")]
    public Camera targetCamera;

    [Tooltip("If true, the object will face the camera exactly. If false, it will only rotate on the Y axis.")]
    public bool fullRotation = true;

    [Tooltip("If true, the object flip to face the camera.")]
    public bool flipCanvas = false;

    void Start()
    {
        // If no camera is assigned, use the main camera
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera == null)
        {
            Debug.LogError("FaceCamera: No camera found. Please assign a camera or tag one as MainCamera.");
            enabled = false;
        }
    }

    void LateUpdate()
    {
        if (targetCamera == null) return;

        if (fullRotation)
        {
            // Make the object face the camera directly
            transform.LookAt(transform.position + targetCamera.transform.rotation * Vector3.forward,
                             targetCamera.transform.rotation * Vector3.up);
        }
        else
        {
            // Only rotate around Y axis (useful for billboards on the ground)
            Vector3 targetPosition = targetCamera.transform.position;
            targetPosition.y = transform.position.y;
            transform.LookAt(targetPosition);
        }

        if (flipCanvas)
        {
            // Fix flipped canvas by rotating 180° around Y
            transform.Rotate(0, 180f, 0);
        }
        
    }
}