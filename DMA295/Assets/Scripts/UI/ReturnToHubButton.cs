using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple button component that returns to the TutorialHub scene when clicked.
/// Attach to any UI Button to enable return-to-hub functionality.
/// </summary>
[RequireComponent(typeof(Button))]
public class ReturnToHubButton : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private string hubSceneName = "TutorialHub";
    [SerializeField] private bool useGameManager = true;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (button != null)
        {
            button.onClick.AddListener(OnClick);
        }
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OnClick);
        }
    }

    private void OnClick()
    {
        Debug.Log("[ReturnToHubButton] Returning to TutorialHub");

        // Stop voice input before scene transition to prevent Meta SDK errors
        if (VoiceInputManager.Instance != null)
        {
            VoiceInputManager.Instance.DeactivateVoice();
        }

        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.ReturnToHub();
        }
        else if (useGameManager && GameManager.Instance != null)
        {
            GameManager.Instance.LoadScene(hubSceneName);
        }
        else
        {
            StartCoroutine(LoadSceneAfterDelay(hubSceneName));
        }
    }

    private System.Collections.IEnumerator LoadSceneAfterDelay(string sceneName)
    {
        yield return new WaitForSecondsRealtime(0.1f);
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }
}
