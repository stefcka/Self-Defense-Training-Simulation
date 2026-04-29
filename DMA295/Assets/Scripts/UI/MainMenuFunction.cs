using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuFunctions : MonoBehaviour
{
    public GameObject MainMenuPanel;
    public GameObject SettingsPanel;
    public bool showMenuAtStart;

    private bool isPaused;


    private void Start()
    {
        SettingsPanel.SetActive(false);
        if (!showMenuAtStart)
        {
            MainMenuPanel.SetActive(false);
        }
        else
        {
            MainMenuPanel.SetActive(true);
        }
        

    }

    void Update()
    {
        if (!showMenuAtStart)
        {
            if (OVRInput.GetDown(OVRInput.Button.Two))
            {
                if (!isPaused)
                {
                    Pause();
                }
                else
                {
                    Continue();
                }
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

