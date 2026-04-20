using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Module 1: Situational Awareness
/// Per issue #103: Implement scoring and tech showcase verification.
///
/// Exercises:
/// 1. Cooper Color Code (existing)
/// 2. OODA Loop (existing)
/// 3. Left of Bang (issue #102)
///
/// Tech verification:
/// - Gaze tracking for scanning
/// - Post-processing for Cooper borders
/// - World-space UI for labels and panels
/// </summary>
public class Module1SituationalAwareness : TutorialModuleBase
{
    [Header("Module 1 Specific")]
    [SerializeField] private CooperColorCodeExercise cooperExercise;
    [SerializeField] private OODALoopExercise oodaExercise;
    [SerializeField] private LeftOfBangExercise leftOfBangExercise;

    [Header("Tech Verification")]
    [SerializeField] private bool gazeTrackingVerified = false;
    [SerializeField] private bool postProcessingVerified = false;
    [SerializeField] private bool worldSpaceUIVerified = false;

    [Header("Scoring")]
    [SerializeField] private float cooperWeight = 0.3f;
    [SerializeField] private float oodaWeight = 0.3f;
    [SerializeField] private float leftOfBangWeight = 0.4f;

    // Events
    public event System.Action<string, bool> OnTechVerified;

    public bool IsAllTechVerified => gazeTrackingVerified && postProcessingVerified && worldSpaceUIVerified;

    protected override void Start()
    {
        Debug.Log("[Module1] ========== START ==========");
        Debug.Log($"[Module1] Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");

        moduleName = "Situational Awareness";
        moduleIndex = 0;

        // Create exercises at runtime if not assigned
        CreateExercisesIfNeeded();
        Debug.Log($"[Module1] Exercises created: cooper={cooperExercise != null}, ooda={oodaExercise != null}, leftOfBang={leftOfBangExercise != null}");

        // Set up exercises list
        exercises.Clear();
        if (cooperExercise != null) exercises.Add(cooperExercise);
        if (oodaExercise != null) exercises.Add(oodaExercise);
        if (leftOfBangExercise != null) exercises.Add(leftOfBangExercise);

        // Create module UI if not assigned
        CreateModuleUIIfNeeded();

        base.Start();
    }

    /// <summary>
    /// Creates exercise components at runtime if not assigned in inspector.
    /// </summary>
    private void CreateExercisesIfNeeded()
    {
        if (cooperExercise == null)
        {
            GameObject exerciseObj = new GameObject("CooperColorCodeExercise");
            exerciseObj.transform.SetParent(transform);
            cooperExercise = exerciseObj.AddComponent<CooperColorCodeExercise>();
            Debug.Log("[Module1] Created CooperColorCodeExercise at runtime");
        }

        if (oodaExercise == null)
        {
            GameObject exerciseObj = new GameObject("OODALoopExercise");
            exerciseObj.transform.SetParent(transform);
            oodaExercise = exerciseObj.AddComponent<OODALoopExercise>();
            Debug.Log("[Module1] Created OODALoopExercise at runtime");
        }

        if (leftOfBangExercise == null)
        {
            GameObject exerciseObj = new GameObject("LeftOfBangExercise");
            exerciseObj.transform.SetParent(transform);
            leftOfBangExercise = exerciseObj.AddComponent<LeftOfBangExercise>();
            Debug.Log("[Module1] Created LeftOfBangExercise at runtime");
        }
    }

    /// <summary>
    /// Creates module UI at runtime if not assigned.
    /// </summary>
    private void CreateModuleUIIfNeeded()
    {
        if (moduleUI != null) return;

        // Find camera for UI positioning
        Transform cameraTransform = Camera.main?.transform;
        if (cameraTransform == null)
        {
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null)
                cameraTransform = cameraRig.centerEyeAnchor;
        }

        if (cameraTransform == null)
        {
            Debug.LogWarning("[Module1] No camera found for UI positioning");
            return;
        }

        // Create world-space canvas
        moduleUI = new GameObject("Module1UI");
        moduleUI.transform.SetParent(transform);

        Canvas canvas = moduleUI.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;

        var scaler = moduleUI.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        moduleUI.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // Position in front of camera
        moduleUI.transform.position = cameraTransform.position + cameraTransform.forward * 2f;
        moduleUI.transform.rotation = Quaternion.LookRotation(moduleUI.transform.position - cameraTransform.position);
        moduleUI.transform.localScale = Vector3.one * 0.002f;

        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800, 600);

        // Create background panel
        GameObject bgPanel = new GameObject("Background");
        bgPanel.transform.SetParent(moduleUI.transform, false);
        var bgImage = bgPanel.AddComponent<UnityEngine.UI.Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.15f, 0.9f);
        RectTransform bgRect = bgPanel.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Create title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(moduleUI.transform, false);
        moduleTitle = titleObj.AddComponent<TMPro.TextMeshProUGUI>();
        moduleTitle.text = "Module 1: Situational Awareness";
        moduleTitle.fontSize = 48;
        moduleTitle.fontStyle = TMPro.FontStyles.Bold;
        moduleTitle.color = Color.white;
        moduleTitle.alignment = TMPro.TextAlignmentOptions.Center;
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 0.85f);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.offsetMin = new Vector2(20, 0);
        titleRect.offsetMax = new Vector2(-20, -20);

        // Create progress text
        GameObject progressObj = new GameObject("Progress");
        progressObj.transform.SetParent(moduleUI.transform, false);
        progressText = progressObj.AddComponent<TMPro.TextMeshProUGUI>();
        progressText.text = "Exercise 1 of 3";
        progressText.fontSize = 24;
        progressText.color = new Color(0.7f, 0.7f, 0.7f);
        progressText.alignment = TMPro.TextAlignmentOptions.Center;
        RectTransform progressRect = progressObj.GetComponent<RectTransform>();
        progressRect.anchorMin = new Vector2(0, 0.75f);
        progressRect.anchorMax = new Vector2(1, 0.85f);
        progressRect.offsetMin = new Vector2(20, 0);
        progressRect.offsetMax = new Vector2(-20, 0);

        // Create exit button
        GameObject exitObj = new GameObject("ExitButton");
        exitObj.transform.SetParent(moduleUI.transform, false);
        var exitImage = exitObj.AddComponent<UnityEngine.UI.Image>();
        exitImage.color = new Color(0.6f, 0.2f, 0.2f);
        exitButton = exitObj.AddComponent<UnityEngine.UI.Button>();
        exitButton.targetGraphic = exitImage;
        RectTransform exitRect = exitObj.GetComponent<RectTransform>();
        exitRect.anchorMin = new Vector2(0.8f, 0.05f);
        exitRect.anchorMax = new Vector2(0.95f, 0.12f);
        exitRect.offsetMin = Vector2.zero;
        exitRect.offsetMax = Vector2.zero;

        GameObject exitTextObj = new GameObject("Text");
        exitTextObj.transform.SetParent(exitObj.transform, false);
        var exitText = exitTextObj.AddComponent<TMPro.TextMeshProUGUI>();
        exitText.text = "Exit";
        exitText.fontSize = 24;
        exitText.color = Color.white;
        exitText.alignment = TMPro.TextAlignmentOptions.Center;
        RectTransform exitTextRect = exitTextObj.GetComponent<RectTransform>();
        exitTextRect.anchorMin = Vector2.zero;
        exitTextRect.anchorMax = Vector2.one;
        exitTextRect.offsetMin = Vector2.zero;
        exitTextRect.offsetMax = Vector2.zero;

        Debug.Log("[Module1] Created module UI at runtime");

        // Auto-start the module when scene loads (if not in TutorialHub)
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (currentScene == "Tutorial_Module1_Awareness")
        {
            Debug.Log("[Module1] Auto-starting module (dedicated scene)");
            Invoke(nameof(StartModule), 0.5f); // Short delay to let everything initialize
        }
    }

    public override void StartModule()
    {
        base.StartModule();

        // Begin tech verification
        StartCoroutine(VerifyTechShowcase());
    }

    private System.Collections.IEnumerator VerifyTechShowcase()
    {
        yield return new WaitForSeconds(1f);

        // Verify gaze tracking
        gazeTrackingVerified = VerifyGazeTracking();
        OnTechVerified?.Invoke("GazeTracking", gazeTrackingVerified);

        // Verify post-processing
        postProcessingVerified = VerifyPostProcessing();
        OnTechVerified?.Invoke("PostProcessing", postProcessingVerified);

        // Verify world-space UI
        worldSpaceUIVerified = VerifyWorldSpaceUI();
        OnTechVerified?.Invoke("WorldSpaceUI", worldSpaceUIVerified);

        if (IsAllTechVerified)
        {
            Debug.Log("[Module1] All tech showcases verified successfully");
        }
        else
        {
            Debug.LogWarning("[Module1] Some tech showcases failed verification");
        }
    }

    private bool VerifyGazeTracking()
    {
        // Check if gaze/head tracking is available
        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            return true;
        }

        // Fallback to main camera
        return Camera.main != null;
    }

    private bool VerifyPostProcessing()
    {
#if UNITY_URP
        // Check for URP volume or post-processing stack
        var volume = FindAnyObjectByType<UnityEngine.Rendering.Volume>();
        if (volume != null)
        {
            return true;
        }
#endif

        // Check for Cooper Border Renderer
        var cooperBorder = FindAnyObjectByType<CooperIndicator>();
        return cooperBorder != null;
    }

    private bool VerifyWorldSpaceUI()
    {
        // Check for world-space canvases
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
        foreach (var canvas in canvases)
        {
            if (canvas.renderMode == RenderMode.WorldSpace)
            {
                return true;
            }
        }

        return false;
    }

    protected override float CalculateModuleScore()
    {
        float totalScore = 0f;

        if (exerciseScores.Count >= 3)
        {
            totalScore += exerciseScores[0] * cooperWeight;
            totalScore += exerciseScores[1] * oodaWeight;
            totalScore += exerciseScores[2] * leftOfBangWeight;
        }
        else
        {
            // Fallback to average
            totalScore = base.CalculateModuleScore();
        }

        // Small bonus if all tech verified
        if (IsAllTechVerified)
        {
            totalScore = Mathf.Min(100f, totalScore + 5f);
        }

        return totalScore;
    }

    #region Public API

    /// <summary>
    /// Gets the tech verification status.
    /// </summary>
    public (bool gaze, bool postProcess, bool worldUI) GetTechStatus()
    {
        return (gazeTrackingVerified, postProcessingVerified, worldSpaceUIVerified);
    }

    /// <summary>
    /// Gets individual exercise scores.
    /// </summary>
    public (float cooper, float ooda, float leftOfBang) GetExerciseScores()
    {
        float cooper = exerciseScores.Count > 0 ? exerciseScores[0] : 0f;
        float ooda = exerciseScores.Count > 1 ? exerciseScores[1] : 0f;
        float leftOfBang = exerciseScores.Count > 2 ? exerciseScores[2] : 0f;
        return (cooper, ooda, leftOfBang);
    }

    /// <summary>
    /// Manually triggers tech verification (for testing).
    /// </summary>
    public void TriggerTechVerification()
    {
        StartCoroutine(VerifyTechShowcase());
    }

    #endregion
}
