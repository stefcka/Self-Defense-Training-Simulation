using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{

    public GameObject SettingsMenu;
    public GameObject PauseMenu;
    public GameObject HUDMenu;

    public Image targetIcon;     // UI Image component
    public Sprite pauseSprite;      // Sprite to switch to
    public Sprite playSprite;


    private bool SettingsOn;
    private bool isPaused;

    public void Start()
    {
        PauseMenu.SetActive(false);
        SettingsMenu.SetActive(false);
        isPaused = false;
    }

    public void togglePause()
    {
        if (isPaused)
        {
            TurnOffPauseMenu();
        }
        else
        {
            TurnOnPauseMenu();
        }

    }

    public void TurnOnPauseMenu()
    {
        PauseMenu.SetActive(true);
        isPaused = true;
        HUDMenu.SetActive(false);
        targetIcon.sprite = playSprite;
        //Time.timeScale = 0f;
    }

    public void TurnOffPauseMenu()
    {
        PauseMenu.SetActive(false);
        isPaused = false;
        HUDMenu.SetActive(true);

        targetIcon.sprite = pauseSprite; // Change the sprite to the pause sprite
        //Time.timeScale = 1f;
        
    }

    public void TurnOnSettingsMenu()
    {
        SettingsOn = true;
        SettingsMenu.SetActive(true);
        PauseMenu.SetActive(false);
    }
    
    public void TurnOffSettingsMenu()
    {
        SettingsOn = false;
        SettingsMenu.SetActive(false);
        PauseMenu.SetActive(true);
    }

    public void ToggleSettings()
    {
        if (SettingsOn)
        {
            SettingsMenu.SetActive(false);
        }
        else
        {
            SettingsMenu.SetActive(true);
        }
    }

    public void restartCurrentScene()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    public void goToMainMenu()
    {
        SceneManager.LoadScene("MainMenuV2");

    }

    public void goToBusStop()
    {
        SceneManager.LoadScene("BusStopScenario");
    }
}
