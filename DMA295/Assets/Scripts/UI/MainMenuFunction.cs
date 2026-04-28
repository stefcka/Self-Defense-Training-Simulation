using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuFunctions : MonoBehaviour
{
    
    public GameObject MainMenuPanel;
    public GameObject SettingsPanel;

    private bool isPaused;
    

    private void Start()
    {
        
        SettingsPanel.SetActive(false);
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
        MainMenuPanel.SetActive(true);
        isPaused = true;
        Time.timeScale = 0;
    }

    public void Continue()
    {
        MainMenuPanel.SetActive(false);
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

    public void QuitGame()
    {
        Application.Quit();
    }

    public void goToTutorial()
    {
        SceneManager.LoadScene("TutorialHub");
    }
}

