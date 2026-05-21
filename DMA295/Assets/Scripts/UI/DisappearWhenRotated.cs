using UnityEngine;

public class DisappearWhenRotated : MonoBehaviour
{
    public GameObject target;
    public float maxAngle = 180f;

    private Quaternion startRotation;
    private bool isActive = true;
    


    void Start()
    {
        gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        

        float y = Mathf.Abs(transform.eulerAngles.y);

        

        // TURN OFF when exceeding threshold
        if (y < maxAngle && isActive)
        {
            isActive = false;
            target.SetActive(false);
            Debug.Log("rotating off. angle:  " + y);
        }

        // TURN ON again when going back below threshold
        if (y >= maxAngle && !isActive)
        {
            isActive = true;
            target.SetActive(true);
            Debug.Log("rotating on. angle:  " + y);
        }
    }
}