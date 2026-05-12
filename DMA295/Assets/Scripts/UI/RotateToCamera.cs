using UnityEngine;

public class RotateToCamera : MonoBehaviour
{
    private Camera cam;

    [Header("Rotation Smoothing")]
    [SerializeField] private float rotationSmoothSpeed = 10f;

    void Start()
    {
        cam = Camera.main;
    }

    void LateUpdate()
    {
        if (!cam) return;

        // Direction from camera to HUD
        Vector3 directionFromCamera = transform.position - cam.transform.position;

        // Create rotation so the front (+Z) faces the camera
        Quaternion targetRotation = Quaternion.LookRotation(directionFromCamera, Vector3.up);

        // Smoothly rotate
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSmoothSpeed);
    }
}