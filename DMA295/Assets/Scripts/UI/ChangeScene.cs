using UnityEngine;
using UnityEngine.SceneManagement;

public class ChangeScene : MonoBehaviour
{
    public void goToMainMenu()
    {
        SceneManager.LoadScene("BusStopScenario");

    }

    public void goToBusStop()
    {
        SceneManager.LoadScene("BusStopScenario");
    }
}
