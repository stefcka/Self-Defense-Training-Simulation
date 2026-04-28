using UnityEngine;
using UnityEngine.SceneManagement;

public class ChangeScenes : MonoBehaviour
{
    public void GoToGameScene()
    {
        SceneManager.LoadScene("BusStopScenario");
    }

    public void GoToMainMenu()
    {

    }
}
