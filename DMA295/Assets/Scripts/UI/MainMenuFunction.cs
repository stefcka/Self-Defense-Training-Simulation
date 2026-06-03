using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MainMenuFunctions : MonoBehaviour
{
    public GameObject MainMenuPanel;
    public GameObject SettingsPanel;
    public bool showMenuAtStart;

    private bool isPaused;


    private void Start()
    {
        Time.timeScale = 1f;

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
        LoadSceneWithVoiceCleanup(SceneManager.GetActiveScene().name);
    }

    public void goToMainMenu()
    {
        LoadSceneWithVoiceCleanup("BusStopScenario");
    }

    public void goToBusStop()
    {
        LoadSceneWithVoiceCleanup("BusStopScenario");
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void goToTutorial()
    {
        LoadSceneWithVoiceCleanup("TutorialHub");
    }

    /// <summary>
    /// Loads a scene after properly shutting down voice input to prevent Meta SDK errors.
    /// </summary>
    private void LoadSceneWithVoiceCleanup(string sceneName)
    {
        // Stop voice input before scene transition
        if (VoiceInputManager.Instance != null)
        {
            VoiceInputManager.Instance.DeactivateVoice();
        }

        // Resume time if paused
        Time.timeScale = 1;

        StartCoroutine(LoadSceneAfterDelay(sceneName));
    }

    private IEnumerator LoadSceneAfterDelay(string sceneName)
    {
        // Small delay to allow voice SDK to clean up
        yield return new WaitForSecondsRealtime(0.1f);
        SceneManager.LoadScene(sceneName);
    }
}

