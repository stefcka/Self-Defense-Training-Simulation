using UnityEngine;

/// <summary>
/// Minimal runtime setup for tutorial module scenes.
/// Validates that required components exist and wires up any missing references.
///
/// Note: Scene content should be created statically via the Editor tool
/// (StandGuard > Generate Tutorial Scenes), not at runtime.
/// </summary>
public class TutorialSceneSetup : MonoBehaviour
{
    [Header("Module Configuration")]
    [SerializeField] private int moduleIndex = 0;

    [Header("Scene References (Auto-detected)")]
    [SerializeField] private TutorialModuleBase moduleComponent;
    [SerializeField] private Canvas moduleCanvas;
    [SerializeField] private OVRCameraRig vrRig;

    private void Start()
    {
        ValidateScene();
    }

    /// <summary>
    /// Validates that the scene has all required components.
    /// Logs warnings for any missing elements.
    /// </summary>
    private void ValidateScene()
    {
        // Find and validate VR rig
        vrRig = FindAnyObjectByType<OVRCameraRig>();
        if (vrRig == null)
        {
            Debug.LogWarning($"[TutorialSceneSetup] Module {moduleIndex + 1}: No OVRCameraRig found. VR tracking may not work.");
        }

        // Find and validate module component
        moduleComponent = FindAnyObjectByType<TutorialModuleBase>();
        if (moduleComponent == null)
        {
            Debug.LogError($"[TutorialSceneSetup] Module {moduleIndex + 1}: No TutorialModuleBase found! Exercises will not work.");
        }
        else if (moduleComponent.ModuleIndex != moduleIndex)
        {
            Debug.LogWarning($"[TutorialSceneSetup] Module index mismatch: setup={moduleIndex}, component={moduleComponent.ModuleIndex}");
        }

        // Find and validate canvas
        moduleCanvas = FindAnyObjectByType<Canvas>();
        if (moduleCanvas == null)
        {
            Debug.LogWarning($"[TutorialSceneSetup] Module {moduleIndex + 1}: No Canvas found. UI may not display.");
        }

        // Validate HandPointerUI for controller interaction
        if (FindAnyObjectByType<HandPointerUI>() == null)
        {
            Debug.LogWarning($"[TutorialSceneSetup] Module {moduleIndex + 1}: No HandPointerUI found. Controller interaction may not work.");
        }

        // Validate EventSystem for UI interaction
        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            Debug.LogWarning($"[TutorialSceneSetup] Module {moduleIndex + 1}: No EventSystem found. UI buttons may not work.");
        }

        // Log success
        if (moduleComponent != null && vrRig != null)
        {
            Debug.Log($"[TutorialSceneSetup] Module {moduleIndex + 1} ({GetModuleName()}) validated successfully");
        }
    }

    private string GetModuleName()
    {
        return moduleIndex switch
        {
            0 => "Situational Awareness",
            1 => "Criminal Psychology",
            2 => "MUC & Verbal",
            3 => "Physical Defense",
            4 => "Mental Preparedness",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Gets the module index this scene is configured for.
    /// </summary>
    public int ModuleIndex => moduleIndex;
}
