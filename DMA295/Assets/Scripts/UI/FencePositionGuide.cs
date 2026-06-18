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
    [SerializeField] private float guideOpacity = 0.5f; // Increased for better visibility

    [Header("Zone Dimensions (matching FencePositionDetector)")]
    [SerializeField] private float minHeightBelowHead = -0.5f; // Chest level
    [SerializeField] private float maxHeightBelowHead = -0.1f; // Chin level
    [SerializeField] private float maxLateralDistance = 0.3f;
    [SerializeField] private float minForwardDistance = 0.1f;
    [SerializeField] private float maxForwardDistance = 0.5f;

    [Header("Colors")]
    [SerializeField] private Color goodColor = new Color(0f, 1f, 0f, 0.5f);
    [SerializeField] private Color partialColor = new Color(1f, 1f, 0f, 0.5f);
    [SerializeField] private Color absentColor = new Color(1f, 0f, 0f, 0.4f);
    [SerializeField] private Color guideColor = new Color(0.3f, 0.6f, 1f, 0.4f); // Brighter blue, higher alpha

    [Header("Smoothing")]
    [SerializeField] private float positionSmoothTime = 0.1f; // Time to smooth position changes
    [SerializeField] private float rotationSmoothSpeed = 10f; // Speed of rotation smoothing

    [Header("References")]
    private GameObject leftHandGuide;
    private GameObject rightHandGuide;
    private Transform playerHead;

    private Material leftGuideMaterial;
    private Material rightGuideMaterial;

    // Smoothing state
    private Vector3 leftTargetPos;
    private Vector3 rightTargetPos;
    private Vector3 leftVelocity;
    private Vector3 rightVelocity;
    private Quaternion leftTargetRot;
    private Quaternion rightTargetRot;
    private bool smoothingInitialized = false;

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

        // Don't create visuals here - SetGuideVisible will create them when needed
        // Don't call SetGuideVisible(false) here - it may override InstructionPanel showing it

        // Subscribe to events
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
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
        // Destroy existing guides first to prevent duplicates
        if (leftHandGuide != null)
        {
            Destroy(leftHandGuide);
            leftHandGuide = null;
        }
        if (rightHandGuide != null)
        {
            Destroy(rightHandGuide);
            rightHandGuide = null;
        }

        // Hand-sized guide boxes (roughly palm size)
        float boxSize = 0.12f; // 12cm cube - roughly hand/palm size

        // Create left hand guide
        leftHandGuide = CreateGuideBox("LeftHandGuide", boxSize, boxSize, boxSize);
        leftGuideMaterial = leftHandGuide.GetComponent<Renderer>().material;

        // Create right hand guide
        rightHandGuide = CreateGuideBox("RightHandGuide", boxSize, boxSize, boxSize);
        rightGuideMaterial = rightHandGuide.GetComponent<Renderer>().material;

        // No instruction text - the InstructionPanel already shows instructions

        Debug.Log("[FencePositionGuide] Created 2 guide boxes");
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

        // Create transparent material with fallback shader support
        // Start with red (absentColor) since hands aren't in position initially
        var renderer = box.GetComponent<Renderer>();
        Material mat = CreateTransparentMaterial(absentColor);
        renderer.material = mat;

        Debug.Log($"[FencePositionGuide] Created guide box '{name}' with scale ({width}, {height}, {depth})");

        return box;
    }

    private Material CreateTransparentMaterial(Color color)
    {
        // Try URP shader first, then fallback options
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Unlit/Transparent");
        if (shader == null)
            shader = Shader.Find("Standard");

        if (shader == null)
        {
            Debug.LogError("[FencePositionGuide] Could not find any shader!");
            return null;
        }

        Debug.Log($"[FencePositionGuide] Using shader: {shader.name}");

        Material mat = new Material(shader);

        // URP Unlit transparent setup
        if (shader.name.Contains("Unlit"))
        {
            mat.SetFloat("_Surface", 1); // Transparent
            mat.SetFloat("_Blend", 0); // Alpha blend
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            else
                mat.color = color;
        }
        // URP Lit transparent setup
        else if (shader.name.Contains("Lit"))
        {
            mat.SetFloat("_Surface", 1); // Transparent
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            else
                mat.color = color;
        }
        // Standard shader fallback
        else
        {
            mat.SetFloat("_Mode", 3); // Transparent mode
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            mat.color = color;
        }

        return mat;
    }

    private void Update()
    {
        if (!showGuide) return;

        // Try to acquire playerHead if we don't have it
        if (playerHead == null)
        {
            if (HandTrackingState.Instance != null)
                playerHead = HandTrackingState.Instance.HeadTransform;
            if (playerHead == null)
                playerHead = Camera.main?.transform;

            if (playerHead != null)
            {
                Debug.Log($"[FencePositionGuide] Acquired playerHead in Update: {playerHead.name}");
                // Force update positions now that we have head
                UpdateGuidePositions();
            }
            else
            {
                return; // Still no head, can't update
            }
        }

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

        // Position relative to player head:
        // - Height: between shoulder and eye height
        // - Forward: 10-20cm in front of face
        // - Lateral: close to midline
        float heightOffset = -0.05f; // 5cm below head (upper chest/chin level)
        float forwardOffset = 0.2f;  // 20cm forward
        float lateralOffset = 0.10f; // 10cm to each side

        // Calculate target positions
        Vector3 newLeftTarget = headPos +
                          Vector3.up * heightOffset +
                          headForward * forwardOffset -
                          headRight * lateralOffset;

        Vector3 newRightTarget = headPos +
                           Vector3.up * heightOffset +
                           headForward * forwardOffset +
                           headRight * lateralOffset;

        Quaternion newTargetRot = Quaternion.LookRotation(headForward);

        // Initialize smoothing on first frame or after re-showing
        if (!smoothingInitialized)
        {
            leftTargetPos = newLeftTarget;
            rightTargetPos = newRightTarget;
            leftTargetRot = newTargetRot;
            rightTargetRot = newTargetRot;
            leftHandGuide.transform.position = newLeftTarget;
            rightHandGuide.transform.position = newRightTarget;
            leftHandGuide.transform.rotation = newTargetRot;
            rightHandGuide.transform.rotation = newTargetRot;
            smoothingInitialized = true;
            return;
        }

        // Update targets
        leftTargetPos = newLeftTarget;
        rightTargetPos = newRightTarget;
        leftTargetRot = newTargetRot;
        rightTargetRot = newTargetRot;

        // Smooth position using SmoothDamp (works with unscaled time for paused state)
        float dt = Time.unscaledDeltaTime;
        leftHandGuide.transform.position = Vector3.SmoothDamp(
            leftHandGuide.transform.position, leftTargetPos, ref leftVelocity, positionSmoothTime, Mathf.Infinity, dt);
        rightHandGuide.transform.position = Vector3.SmoothDamp(
            rightHandGuide.transform.position, rightTargetPos, ref rightVelocity, positionSmoothTime, Mathf.Infinity, dt);

        // Smooth rotation using Slerp
        float rotLerp = 1f - Mathf.Exp(-rotationSmoothSpeed * dt);
        leftHandGuide.transform.rotation = Quaternion.Slerp(leftHandGuide.transform.rotation, leftTargetRot, rotLerp);
        rightHandGuide.transform.rotation = Quaternion.Slerp(rightHandGuide.transform.rotation, rightTargetRot, rotLerp);
    }

    private float lastColorLogTime = 0f;
    private const float boxDetectionRadius = 0.25f; // 25cm radius for comfortable detection

    // Track if hands are in boxes (for external use)
    public bool LeftHandInBox { get; private set; }
    public bool RightHandInBox { get; private set; }
    public bool BothHandsInBoxes => LeftHandInBox && RightHandInBox;

    private void UpdateGuideColors()
    {
        if (leftGuideMaterial == null || rightGuideMaterial == null)
        {
            if (Time.time - lastColorLogTime > 1f)
            {
                Debug.LogWarning($"[FencePositionGuide] Materials null - left: {leftGuideMaterial == null}, right: {rightGuideMaterial == null}");
            }
            return;
        }
        if (leftHandGuide == null || rightHandGuide == null)
        {
            if (Time.time - lastColorLogTime > 1f)
            {
                Debug.LogWarning($"[FencePositionGuide] Guides null - left: {leftHandGuide == null}, right: {rightHandGuide == null}");
            }
            return;
        }

        // Get hand positions from HandTrackingState
        bool leftInBox = false;
        bool rightInBox = false;
        float leftDist = -1f;
        float rightDist = -1f;
        Vector3 leftWristPos = Vector3.zero;
        Vector3 rightWristPos = Vector3.zero;
        bool leftTracked = false;
        bool rightTracked = false;

        if (HandTrackingState.Instance != null)
        {
            var leftHand = HandTrackingState.Instance.Left;
            var rightHand = HandTrackingState.Instance.Right;

            leftTracked = leftHand.IsTracked;
            rightTracked = rightHand.IsTracked;

            // Check if left hand is in left box
            if (leftTracked)
            {
                leftWristPos = leftHand.WristPosition;
                leftDist = Vector3.Distance(leftWristPos, leftHandGuide.transform.position);
                leftInBox = leftDist < boxDetectionRadius;
            }

            // Check if right hand is in right box
            if (rightTracked)
            {
                rightWristPos = rightHand.WristPosition;
                rightDist = Vector3.Distance(rightWristPos, rightHandGuide.transform.position);
                rightInBox = rightDist < boxDetectionRadius;
            }
        }
        else
        {
            if (Time.time - lastColorLogTime > 1f)
            {
                Debug.LogWarning("[FencePositionGuide] HandTrackingState.Instance is NULL!");
            }
        }

        LeftHandInBox = leftInBox;
        RightHandInBox = rightInBox;

        // Left hand: red when not in box, green when in box
        Color leftColor = leftInBox ? goodColor : absentColor;
        leftColor.a = guideOpacity;
        SetMaterialColor(leftGuideMaterial, leftColor);

        // Right hand: red when not in box, green when in box
        Color rightColor = rightInBox ? goodColor : absentColor;
        rightColor.a = guideOpacity;
        SetMaterialColor(rightGuideMaterial, rightColor);

        // Detailed debug log every 0.5 seconds
        if (Time.time - lastColorLogTime > 0.5f)
        {
            lastColorLogTime = Time.time;

            string handTrackingStatus = HandTrackingState.Instance != null ? "EXISTS" : "NULL";

            Debug.Log($"[FencePositionGuide] === HAND DETECTION DEBUG ===");
            Debug.Log($"[FencePositionGuide] HandTrackingState: {handTrackingStatus}");
            Debug.Log($"[FencePositionGuide] Left tracked: {leftTracked}, Right tracked: {rightTracked}");
            Debug.Log($"[FencePositionGuide] Left box pos: {leftHandGuide.transform.position}");
            Debug.Log($"[FencePositionGuide] Right box pos: {rightHandGuide.transform.position}");

            if (leftTracked)
                Debug.Log($"[FencePositionGuide] Left wrist: {leftWristPos}, dist: {leftDist:F3}m, inBox: {leftInBox} (threshold: {boxDetectionRadius}m)");
            else
                Debug.Log($"[FencePositionGuide] Left hand NOT TRACKED");

            if (rightTracked)
                Debug.Log($"[FencePositionGuide] Right wrist: {rightWristPos}, dist: {rightDist:F3}m, inBox: {rightInBox} (threshold: {boxDetectionRadius}m)");
            else
                Debug.Log($"[FencePositionGuide] Right hand NOT TRACKED");

            Debug.Log($"[FencePositionGuide] Result - LeftInBox: {LeftHandInBox}, RightInBox: {RightHandInBox}, BothInBoxes: {BothHandsInBoxes}");
        }
    }

    private void SetMaterialColor(Material mat, Color color)
    {
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        mat.color = color;
    }

    /// <summary>
    /// Shows or hides the fence position guide.
    /// </summary>
    public void SetGuideVisible(bool visible)
    {
        Debug.Log($"[FencePositionGuide] SetGuideVisible({visible}) called");
        showGuide = visible;

        // Ensure guides are created if they don't exist
        if (visible && (leftHandGuide == null || rightHandGuide == null))
        {
            Debug.Log("[FencePositionGuide] Guides not created yet - creating now");
            CreateGuideVisuals();
        }

        // Try multiple ways to get player head reference
        if (visible && playerHead == null)
        {
            // Try HandTrackingState
            if (HandTrackingState.Instance != null)
                playerHead = HandTrackingState.Instance.HeadTransform;

            // Try Camera.main
            if (playerHead == null)
                playerHead = Camera.main?.transform;

            // Try finding OVRCameraRig center eye
            if (playerHead == null)
            {
                var cameraRig = FindAnyObjectByType<OVRCameraRig>();
                if (cameraRig != null)
                    playerHead = cameraRig.centerEyeAnchor;
            }

            Debug.Log($"[FencePositionGuide] PlayerHead search result: {(playerHead != null ? playerHead.name : "NULL")}");
        }

        // Reset smoothing state when showing so guides snap to correct initial position
        if (visible)
        {
            smoothingInitialized = false;
            leftVelocity = Vector3.zero;
            rightVelocity = Vector3.zero;
        }

        if (leftHandGuide != null)
        {
            leftHandGuide.SetActive(visible);
            Debug.Log($"[FencePositionGuide] leftHandGuide active={visible}, pos={leftHandGuide.transform.position}");
        }
        else
            Debug.LogWarning("[FencePositionGuide] leftHandGuide is NULL!");

        if (rightHandGuide != null)
        {
            rightHandGuide.SetActive(visible);
            Debug.Log($"[FencePositionGuide] rightHandGuide active={visible}, pos={rightHandGuide.transform.position}");
        }
        else
            Debug.LogWarning("[FencePositionGuide] rightHandGuide is NULL!");

        if (visible)
        {
            Debug.Log($"[FencePositionGuide] Guide shown - leftGuide={leftHandGuide != null}, rightGuide={rightHandGuide != null}, playerHead={playerHead != null}");

            // Force update positions immediately
            if (playerHead != null)
            {
                UpdateGuidePositions();
                Debug.Log($"[FencePositionGuide] After positioning - left={leftHandGuide?.transform.position}, right={rightHandGuide?.transform.position}");
            }
            else
            {
                Debug.LogWarning("[FencePositionGuide] Cannot position guides - playerHead is NULL. Will retry in Update.");
            }
        }
        else
        {
            Debug.Log("[FencePositionGuide] Guide hidden");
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
        // Hide guide when leaving Phase2Instructions - criminal will show it when approaching
        switch (e.NewState)
        {
            case ScenarioState.Phase2_CriminalEntry:
            case ScenarioState.Phase2_Interview:
            case ScenarioState.Phase2_Resolution:
            case ScenarioState.PostIncident:
            case ScenarioState.Debrief:
            case ScenarioState.BusArrival:
                // Hide guide - CriminalNPC will show it when reaching 3m distance
                SetGuideVisible(false);
                break;

            // Note: Phase2_Approach does NOT auto-show - CriminalNPC controls visibility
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
