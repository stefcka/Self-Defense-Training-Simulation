using UnityEngine;

public class UIFollowCamera : MonoBehaviour
{
    public Transform cameraTransform;
    public float distance = 2f;

    [Header("Smoothing")]
    public float positionSmooth = 5f;
    public float rotationSmooth = 5f;

    void LateUpdate()
    {
        if (!cameraTransform) return;

        // Flatten camera forward (ignore vertical tilt)
        Vector3 flatForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;

        // Keep UI at same height (no vertical movement)
        Vector3 targetPosition = cameraTransform.position + flatForward * distance;
        targetPosition.y = transform.position.y;

        // Smooth position
        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            Time.unscaledDeltaTime * positionSmooth
        );

        // Face the camera (but only yaw)
        Vector3 lookDirection = transform.position - cameraTransform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                Time.unscaledDeltaTime * rotationSmooth
            );
        }
    }
}