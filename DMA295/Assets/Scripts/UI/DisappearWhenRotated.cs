using UnityEngine;

public class DisappearWhenRotated : MonoBehaviour
{
    public GameObject target;
    public float maxAngle = 180f;

    private Quaternion startRotation;
    private bool isActive = true;

    void Start()
    {
        startRotation = transform.rotation; // store initial world rotation
        target.SetActive(true);
        isActive = true;
    }

    void LateUpdate()
    {
        // Get relative rotation from start
        float angle = Quaternion.Angle(startRotation, transform.rotation);

        // TURN OFF when exceeding threshold
        if (angle >= maxAngle && isActive)
        {
            isActive = false;
            target.SetActive(false);
            Debug.Log("rotating off. angle: " + angle);
        }

        // TURN ON again when going back below threshold
        if (angle < maxAngle && !isActive)
        {
            isActive = true;
            target.SetActive(true);
            Debug.Log("rotating on. angle: " + angle);
        }
    }
}