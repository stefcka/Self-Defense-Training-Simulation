using UnityEngine;

public class AnchorToTarget : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = Vector3.zero;

   

    [Header("Smoothing")]
    public bool smoothFollow = false;
    public float followSpeed = 10f;

    void LateUpdate()
    {
        if (!target) return;

        Vector3 desiredPosition =
            target.position +
            target.right * offset.x +
            target.up * offset.y +
            target.forward * offset.z;

        if (smoothFollow)
        {
            transform.position = Vector3.Lerp(
                transform.position,
                desiredPosition,
                Time.unscaledDeltaTime * followSpeed
            );
        }
        else
        {
            transform.position = desiredPosition;
        }

        // MATCH ROTATION
        transform.rotation = target.rotation;
        transform.rotation = target.rotation * Quaternion.Euler(-90f, 180f, 0f);
    }
}