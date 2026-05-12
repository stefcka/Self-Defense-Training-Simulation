using UnityEngine;

public class TouchCubeActivate : MonoBehaviour
{
    //[SerializeField] private GameObject objectToActivate;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            //objectToActivate.SetActive(true);

            Debug.Log("Cube touched!");
            AlertOverlay.Instance.ShowMessage("Objective Updated");

        }
    }
}