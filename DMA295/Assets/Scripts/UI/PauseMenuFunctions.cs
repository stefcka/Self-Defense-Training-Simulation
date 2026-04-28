using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuFunctions : MonoBehaviour
{

    public GameObject PausePanel;
    private bool isPaused;

    private void Start()
    {
        PausePanel.SetActive(false);
    }


    // Update is called once per frame
    void Update()
    {
        if (OVRInput.GetDown(OVRInput.Button.Two)) 
        {
            if (!isPaused) {
                Pause();
            }
            else
            {
                Continue();
            }

            
        }
    }

    public void Pause()
    {
        PausePanel.SetActive(true);
        isPaused = true;
        Time.timeScale = 0;
    }

    public void Continue()
    {
        PausePanel.SetActive(false);
        isPaused = false;   
        Time.timeScale = 1;
    }

    public void Restart()
    {
        
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void goToMainMenu()
    {
        SceneManager.LoadScene("BusStopScenario");

    }

    public void goToBusStop()
    {
        SceneManager.LoadScene("BusStopScenario");
    }
}
}
