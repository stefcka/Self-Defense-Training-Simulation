using UnityEngine;

public class VRHandAnchor : MonoBehaviour
{
    public Transform target;

    public Vector3 positionOffset;
    public Vector3 rotationOffset;

    void LateUpdate()
    {
        if (!target) return;

        // Position offset relative to target orientation
        transform.position = target.TransformPoint(positionOffset);

        // Rotation offset
        transform.rotation = target.rotation * Quaternion.Euler(rotationOffset);
    }
}