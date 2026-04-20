using UnityEngine;

/// <summary>
/// Visual guide showing the player where to place their hands for the fence position.
/// Displays translucent cubes that change color based on hand placement quality.
/// </summary>
public class FencePositionGuide : MonoBehaviour
{
    public static FencePositionGuide Instance { get; private set; }

    [Header("Guide Settings")]
    [SerializeField] private bool showGuide = false;
    [SerializeField] private float guideOpacity = 0.3f;

    [Header("Zone Dimensions (matching FencePositionDetector)")]
    [SerializeField] private float minHeightBelowHead = -0.5f; // Chest level
    [SerializeField] private float maxHeightBelowHead = -0.1f; // Chin level
    [SerializeField] private float maxLateralDistance = 0.3f;
    [SerializeField] private float minForwardDistance = 0.1f;
    [SerializeField] private float maxForwardDistance = 0.5f;

    [Header("Colors")]
    [SerializeField] private Color goodColor = new Color(0f, 1f, 0f, 0.3f);
    [SerializeField] private Color partialColor = new Color(1f, 1f, 0f, 0.3f);
    [SerializeField] private Color absentColor = new Color(1f, 0f, 0f, 0.2f);
    [SerializeField] private Color guideColor = new Color(0.5f, 0.5f, 1f, 0.15f);

    [Header("References")]
    private GameObject leftHandGuide;
    private GameObject rightHandGuide;
    private GameObject instructionText;
    private Transform playerHead;

    private Material leftGuideMaterial;
    private Material rightGuideMaterial;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Get player head reference
        if (HandTrackingState.Instance != null)
            playerHead = HandTrackingState.Instance.HeadTransform;
        if (playerHead == null)
            playerHead = Camera.main?.transform;

        // Create the guide visuals
        CreateGuideVisuals();

        // Subscribe to events
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);

        if (FencePositionDetector.Instance != null)
        {
            FencePositionDetector.Instance.OnFenceQualityChanged += OnFenceQualityChanged;
        }

        // Hide by default
        SetGuideVisible(false);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);

        if (FencePositionDetector.Instance != null)
        {
            FencePositionDetector.Instance.OnFenceQualityChanged -= OnFenceQualityChanged;
        }
    }

    private void CreateGuideVisuals()
    {
        // Calculate zone dimensions
        float zoneHeight = Mathf.Abs(maxHeightBelowHead - minHeightBelowHead);
        float zoneWidth = maxLateralDistance * 0.8f; // Slightly smaller than max
        float zoneDepth = maxForwardDistance - minForwardDistance;

        // Create left hand guide
        leftHandGuide = CreateGuideBox("LeftHandGuide", zoneWidth, zoneHeight, zoneDepth);
        leftGuideMaterial = leftHandGuide.GetComponent<Renderer>().material;

        // Create right hand guide
        rightHandGuide = CreateGuideBox("RightHandGuide", zoneWidth, zoneHeight, zoneDepth);
        rightGuideMaterial = rightHandGuide.GetComponent<Renderer>().material;

        // Create instruction text
        CreateInstructionText();
    }

    private GameObject CreateGuideBox(string name, float width, float height, float depth)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(transform);
        box.transform.localScale = new Vector3(width, height, depth);

        // Remove collider
        var collider = box.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        // Create transparent material
        var renderer = box.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        SetupTransparentMaterial(mat, guideColor);
        renderer.material = mat;

        return box;
    }

    private void SetupTransparentMaterial(Material mat, Color color)
    {
        mat.SetFloat("_Surface", 1); // Transparent
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
        mat.color = color;
    }

    private void CreateInstructionText()
    {
        instructionText = new GameObject("FenceInstructionText");
        instructionText.transform.SetParent(transform);

        // Try TextMeshPro
        var tmp = instructionText.AddComponent<TMPro.TextMeshPro>();
        if (tmp != null)
        {
            tmp.text = "FENCE POSITION\nPlace hands in the highlighted zones\nPalms facing forward";
            tmp.fontSize = 0.15f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Color.white;
        }
    }

    private void Update()
    {
        if (!showGuide || playerHead == null) return;

        UpdateGuidePositions();
        UpdateGuideColors();
    }

    private void UpdateGuidePositions()
    {
        Vector3 headPos = playerHead.position;
        Vector3 headForward = playerHead.forward;
        headForward.y = 0;
        headForward.Normalize();
        Vector3 headRight = playerHead.right;

        // Center height of the fence zone
        float centerHeight = (minHeightBelowHead + maxHeightBelowHead) / 2f;
        float centerForward = (minForwardDistance + maxForwardDistance) / 2f;

        // Left hand guide position (to the left of center)
        Vector3 leftPos = headPos +
                          Vector3.up * centerHeight +
                          headForward * centerForward -
                          headRight * (maxLateralDistance * 0.5f);
        leftHandGuide.transform.position = leftPos;
        leftHandGuide.transform.rotation = Quaternion.LookRotation(headForward);

        // Right hand guide position (to the right of center)
        Vector3 rightPos = headPos +
                           Vector3.up * centerHeight +
                           headForward * centerForward +
                           headRight * (maxLateralDistance * 0.5f);
        rightHandGuide.transform.position = rightPos;
        rightHandGuide.transform.rotation = Quaternion.LookRotation(headForward);

        // Instruction text position (above the guides)
        Vector3 textPos = headPos +
                          Vector3.up * (maxHeightBelowHead + 0.15f) +
                          headForward * centerForward;
        instructionText.transform.position = textPos;
        instructionText.transform.rotation = Quaternion.LookRotation(headForward);
    }

    private void UpdateGuideColors()
    {
        if (FencePositionDetector.Instance == null) return;

        // Update left hand guide color
        Color leftColor = FencePositionDetector.Instance.LeftHandQuality switch
        {
            FenceQuality.Good => goodColor,
            FenceQuality.Partial => partialColor,
            _ => absentColor
        };
        leftColor.a = guideOpacity;
        leftGuideMaterial.color = leftColor;

        // Update right hand guide color
        Color rightColor = FencePositionDetector.Instance.RightHandQuality switch
        {
            FenceQuality.Good => goodColor,
            FenceQuality.Partial => partialColor,
            _ => absentColor
        };
        rightColor.a = guideOpacity;
        rightGuideMaterial.color = rightColor;
    }

    /// <summary>
    /// Shows or hides the fence position guide.
    /// </summary>
    public void SetGuideVisible(bool visible)
    {
        showGuide = visible;

        if (leftHandGuide != null)
            leftHandGuide.SetActive(visible);
        if (rightHandGuide != null)
            rightHandGuide.SetActive(visible);
        if (instructionText != null)
            instructionText.SetActive(visible);

        if (visible)
        {
            Debug.Log("[FencePositionGuide] Guide shown - place hands in highlighted zones");
        }
    }

    /// <summary>
    /// Toggles the guide visibility.
    /// </summary>
    public void ToggleGuide()
    {
        SetGuideVisible(!showGuide);
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // Show guide during Phase 2 when player needs to maintain fence position
        switch (e.NewState)
        {
            case ScenarioState.Phase2_CriminalEntry:
            case ScenarioState.Phase2_Interview:
            case ScenarioState.Phase2_Approach:
                // Show guide during all Phase 2 states where fence position matters
                SetGuideVisible(true);
                break;

            case ScenarioState.Phase2_Resolution:
            case ScenarioState.PostIncident:
            case ScenarioState.Debrief:
            case ScenarioState.BusArrival:
                SetGuideVisible(false);
                break;
        }
    }

    private void OnFenceQualityChanged(FenceQuality previous, FenceQuality current)
    {
        // Provide haptic feedback when achieving good fence
        if (current == FenceQuality.Good && previous != FenceQuality.Good)
        {
            Debug.Log("[FencePositionGuide] Good fence position achieved!");
            // Could trigger haptic feedback here
        }
    }

    /// <summary>
    /// Call this from tutorial or when player needs guidance on fence position.
    /// </summary>
    public void ShowTemporaryGuide(float duration)
    {
        SetGuideVisible(true);
        Invoke(nameof(HideGuide), duration);
    }

    private void HideGuide()
    {
        SetGuideVisible(false);
    }
}
