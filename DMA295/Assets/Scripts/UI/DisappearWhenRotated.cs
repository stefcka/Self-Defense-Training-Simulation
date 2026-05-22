using UnityEngine;

public class DisappearWhenRotated : MonoBehaviour
{
    public GameObject target;
    public float maxAngle = 180f;

    private bool isActive = true;

    void Start()
    {
        target.SetActive(true);
    }

    void Update()
    {
        if (Camera.main == null) return;

        // Direction the camera is facing
        Vector3 cameraForward = Camera.main.transform.forward;
        cameraForward.y = 0f;

        // Direction this object is facing
        Vector3 objectForward = transform.forward;
        objectForward.y = 0f;

        // Angle between them
        float angle = Vector3.Angle(cameraForward, objectForward);

        if (angle >= maxAngle && isActive)
        {
            isActive = false;
            target.SetActive(false);

            //Debug.Log("rotating off. angle: " + angle);
        }

        if (angle < maxAngle && !isActive)
        {
            isActive = true;
            target.SetActive(true);

            //Debug.Log("rotating on. angle: " + angle);
        }
    }
}