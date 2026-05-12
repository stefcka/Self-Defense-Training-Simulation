using UnityEngine;

public class FloatUI : MonoBehaviour
{
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private float floatAmount = 10f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.localPosition;
    }

    void Update()
    {
        float yOffset =
            Mathf.Sin(Time.time * floatSpeed) * floatAmount;

        transform.localPosition =
            startPos + new Vector3(0f, yOffset, 0f);
    }
}