using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles navigation button clicks for tutorial modules.
/// Connects UI buttons to the TutorialModuleBase navigation methods.
/// </summary>
[RequireComponent(typeof(Button))]
public class ModuleNavigationButton : MonoBehaviour
{
    [SerializeField] private bool isNextButton = true;

    private Button button;
    private TutorialModuleBase module;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void Start()
    {
        // Find the module in the scene
        module = FindAnyObjectByType<TutorialModuleBase>();

        if (button != null)
        {
            button.onClick.AddListener(OnButtonClicked);
        }

        if (module == null)
        {
            Debug.LogWarning($"[ModuleNavigationButton] No TutorialModuleBase found in scene for {gameObject.name}");
        }
    }

    private void OnButtonClicked()
    {
        if (module == null)
        {
            module = FindAnyObjectByType<TutorialModuleBase>();
        }

        if (module != null)
        {
            if (isNextButton)
            {
                Debug.Log("[ModuleNavigationButton] Next button clicked");
                module.NextExercise();
            }
            else
            {
                Debug.Log("[ModuleNavigationButton] Previous button clicked");
                module.PreviousExercise();
            }
        }
        else
        {
            Debug.LogWarning("[ModuleNavigationButton] Cannot navigate - no module found");
        }
    }

    /// <summary>
    /// Sets whether this is a Next button (true) or Previous button (false).
    /// Called by TutorialSceneGenerator during scene creation.
    /// </summary>
    public void SetButtonType(bool isNext)
    {
        isNextButton = isNext;
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OnButtonClicked);
        }
    }
}
