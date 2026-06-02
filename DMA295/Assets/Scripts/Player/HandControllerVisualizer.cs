using UnityEngine;

/// <summary>
/// Manages hand tracking visuals and controller fallback.
/// Instantiates OVRHandPrefab and OVRControllerPrefab at runtime if not found in scene.
/// </summary>
public class HandControllerVisualizer : MonoBehaviour
{
    public static HandControllerVisualizer Instance { get; private set; }

    [Header("Prefabs (loaded from Resources if null)")]
    [SerializeField] private GameObject handPrefab;
    [SerializeField] private GameObject controllerPrefab;

    [Header("Runtime References")]
    [SerializeField] private GameObject leftHandInstance;
    [SerializeField] private GameObject rightHandInstance;
    [SerializeField] private GameObject leftControllerInstance;
    [SerializeField] private GameObject rightControllerInstance;

    [Header("Settings")]
    [SerializeField] private bool preferControllers = false;

    private OVRCameraRig cameraRig;
    private Transform trackingSpaceTransform;
    private OVRHand leftOVRHand;
    private OVRHand rightOVRHand;
    private bool initialized = false;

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
        Debug.Log("[HandControllerVisualizer] Start() called");
        preferControllers = PlayerPrefs.GetInt("PreferControllers", 0) == 1;
        Initialize();
    }

    private void Initialize()
    {
        cameraRig = FindAnyObjectByType<OVRCameraRig>();

        if (cameraRig != null)
        {
            trackingSpaceTransform = cameraRig.transform.Find("TrackingSpace");
            Debug.Log("[HandControllerVisualizer] Found OVRCameraRig.");
        }
        else
        {
            // Try to find Building Blocks camera rig
            var bbRig = GameObject.Find("[BuildingBlock] Camera Rig");
            if (bbRig != null)
            {
                // Building Blocks uses a different hierarchy - find TrackingSpace
                trackingSpaceTransform = bbRig.transform.Find("TrackingSpace");
                if (trackingSpaceTransform == null)
                {
                    // Try to find it as a child anywhere in the hierarchy
                    trackingSpaceTransform = bbRig.GetComponentInChildren<Transform>()?.Find("TrackingSpace");
                }
                Debug.Log($"[HandControllerVisualizer] Found Building Blocks Camera Rig. TrackingSpace: {trackingSpaceTransform != null}");
            }
            else
            {
                Debug.LogWarning("[HandControllerVisualizer] No camera rig found. Will retry...");
                Invoke(nameof(Initialize), 0.5f); // Retry after delay
                return;
            }
        }

        // Load prefabs from Resources
        if (handPrefab == null)
        {
            handPrefab = Resources.Load<GameObject>("Prefabs/OVRHandPrefab");
            if (handPrefab == null)
            {
                Debug.LogWarning("[HandControllerVisualizer] Failed to load hand prefab from Resources/Prefabs/OVRHandPrefab");
            }
            else
            {
                Debug.Log("[HandControllerVisualizer] Hand prefab loaded successfully");
            }
        }
        if (controllerPrefab == null)
        {
            controllerPrefab = Resources.Load<GameObject>("Prefabs/OVRControllerPrefab");
            if (controllerPrefab == null)
            {
                Debug.LogWarning("[HandControllerVisualizer] Failed to load controller prefab from Resources/Prefabs/OVRControllerPrefab");
            }
            else
            {
                Debug.Log("[HandControllerVisualizer] Controller prefab loaded successfully");
            }
        }

        SetupHands();
        SetupControllers();

        initialized = true;
        Debug.Log($"[HandControllerVisualizer] Initialized. Hands: {leftHandInstance != null}/{rightHandInstance != null}, Controllers: {leftControllerInstance != null}/{rightControllerInstance != null}");
    }

    private void SetupHands()
    {
        // Try to find hand anchors - support both OVRCameraRig and Building Blocks
        Transform leftAnchor = null;
        Transform rightAnchor = null;

        if (trackingSpaceTransform != null)
        {
            leftAnchor = trackingSpaceTransform.Find("LeftHandAnchor");
            rightAnchor = trackingSpaceTransform.Find("RightHandAnchor");
        }

        // Fallback: search entire scene for hand anchors
        if (leftAnchor == null)
        {
            var leftObj = GameObject.Find("LeftHandAnchor");
            if (leftObj != null) leftAnchor = leftObj.transform;
        }
        if (rightAnchor == null)
        {
            var rightObj = GameObject.Find("RightHandAnchor");
            if (rightObj != null) rightAnchor = rightObj.transform;
        }

        Debug.Log($"[HandControllerVisualizer] Hand anchors found - Left: {leftAnchor != null}, Right: {rightAnchor != null}");

        // Check for existing hands
        if (leftAnchor != null)
        {
            leftOVRHand = leftAnchor.GetComponentInChildren<OVRHand>();
            if (leftOVRHand == null && handPrefab != null)
            {
                //leftHandInstance = Instantiate(handPrefab, leftAnchor);
                //leftHandInstance.name = "LeftHandVisual";
                //leftOVRHand = leftHandInstance.GetComponent<OVRHand>();
                //if (leftOVRHand != null)
                //{
                //    // Set to left hand via reflection or public field if available
                //    SetHandType(leftOVRHand, OVRHand.Hand.HandLeft);
                //}
                //var skeleton = leftHandInstance.GetComponent<OVRSkeleton>();
                //if (skeleton != null)
                //{
                //    SetSkeletonType(skeleton, OVRSkeleton.SkeletonType.HandLeft);
                //}
                Debug.Log("[HandControllerVisualizer] Instantiated left hand prefab.");
            }
            else if (leftOVRHand != null)
            {
                leftHandInstance = leftOVRHand.gameObject;
            }
        }

        if (rightAnchor != null)
        {
            rightOVRHand = rightAnchor.GetComponentInChildren<OVRHand>();
            if (rightOVRHand == null && handPrefab != null)
            {
                //rightHandInstance = Instantiate(handPrefab, rightAnchor);
                //rightHandInstance.name = "RightHandVisual";
                //rightOVRHand = rightHandInstance.GetComponent<OVRHand>();
                //if (rightOVRHand != null)
                //{
                //    SetHandType(rightOVRHand, OVRHand.Hand.HandRight);
                //}
                //var skeleton = rightHandInstance.GetComponent<OVRSkeleton>();
                //if (skeleton != null)
                //{
                //    SetSkeletonType(skeleton, OVRSkeleton.SkeletonType.HandRight);
                //}
                Debug.Log("[HandControllerVisualizer] Instantiated right hand prefab.");
            }
            else if (rightOVRHand != null)
            {
                rightHandInstance = rightOVRHand.gameObject;
            }
        }
    }

    private void SetHandType(OVRHand hand, OVRHand.Hand handType)
    {
        // Use reflection to set the hand type field
        var field = typeof(OVRHand).GetField("HandType", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(hand, handType);
        }
    }

    private void SetSkeletonType(OVRSkeleton skeleton, OVRSkeleton.SkeletonType skeletonType)
    {
        // Use reflection to set the skeleton type
        var field = typeof(OVRSkeleton).GetField("_skeletonType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(skeleton, skeletonType);
        }
    }

    private void SetupControllers()
    {
        Debug.Log("[HandControllerVisualizer] SetupControllers() called");

        if (trackingSpaceTransform == null)
        {
            Debug.LogWarning("[HandControllerVisualizer] No tracking space found, cannot setup controllers.");
            return;
        }

        // Find or create controller anchors
        Transform leftControllerAnchor = FindControllerAnchor(trackingSpaceTransform, "Left");
        Transform rightControllerAnchor = FindControllerAnchor(trackingSpaceTransform, "Right");

        Debug.Log($"[HandControllerVisualizer] Controller anchors - Left: {leftControllerAnchor?.name ?? "null"}, Right: {rightControllerAnchor?.name ?? "null"}");

        if (leftControllerAnchor != null)
        {
            var existingHelper = leftControllerAnchor.GetComponentInChildren<OVRControllerHelper>();
            if (existingHelper == null && controllerPrefab != null)
            {
                leftControllerInstance = Instantiate(controllerPrefab, leftControllerAnchor);
                leftControllerInstance.name = "LeftControllerVisual";
                var helper = leftControllerInstance.GetComponent<OVRControllerHelper>();
                if (helper != null)
                {
                    helper.m_controller = OVRInput.Controller.LTouch;
                }
                Debug.Log("[HandControllerVisualizer] Instantiated left controller prefab.");
            }
            else if (existingHelper != null)
            {
                leftControllerInstance = existingHelper.gameObject;
            }
        }

        if (rightControllerAnchor != null)
        {
            var existingHelper = rightControllerAnchor.GetComponentInChildren<OVRControllerHelper>();
            if (existingHelper == null && controllerPrefab != null)
            {
                rightControllerInstance = Instantiate(controllerPrefab, rightControllerAnchor);
                rightControllerInstance.name = "RightControllerVisual";
                var helper = rightControllerInstance.GetComponent<OVRControllerHelper>();
                if (helper != null)
                {
                    helper.m_controller = OVRInput.Controller.RTouch;
                }
                Debug.Log("[HandControllerVisualizer] Instantiated right controller prefab.");
            }
            else if (existingHelper != null)
            {
                rightControllerInstance = existingHelper.gameObject;
            }
        }
    }

    private Transform FindControllerAnchor(Transform trackingSpace, string side)
    {
        // Try various naming conventions
        string[] possibleNames = {
            $"{side}ControllerAnchor",
            $"{side}HandAnchor/{side}ControllerAnchor",
            $"{side}HandAnchor/{side}ControllerInHandAnchor",
            $"{side}ControllerInHandAnchor"
        };

        foreach (var name in possibleNames)
        {
            var anchor = trackingSpace.Find(name);
            if (anchor != null) return anchor;
        }

        // Fallback to hand anchor
        return trackingSpace.Find($"{side}HandAnchor");
    }

    private void Update()
    {
        if (!initialized) return;
        UpdateVisibility();
    }

    private void UpdateVisibility()
    {
        bool leftHandTracked = leftOVRHand != null && leftOVRHand.IsTracked;
        bool rightHandTracked = rightOVRHand != null && rightOVRHand.IsTracked;
        bool handsTracked = leftHandTracked || rightHandTracked;

        bool leftControllerConnected = OVRInput.IsControllerConnected(OVRInput.Controller.LTouch);
        bool rightControllerConnected = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);
        bool controllersConnected = leftControllerConnected || rightControllerConnected;

        // In Editor without Link, show controllers as fallback for testing
        #if UNITY_EDITOR
        bool inEditorWithoutTracking = !handsTracked && !controllersConnected;
        if (inEditorWithoutTracking)
        {
            // Show controllers in Editor when nothing is tracked (for testing UI)
            if (leftControllerInstance != null)
            {
                if (!leftControllerInstance.activeSelf)
                    Debug.Log("[HandControllerVisualizer] Editor fallback: Activating left controller");
                leftControllerInstance.SetActive(true);
            }
            if (rightControllerInstance != null)
            {
                if (!rightControllerInstance.activeSelf)
                    Debug.Log("[HandControllerVisualizer] Editor fallback: Activating right controller");
                rightControllerInstance.SetActive(true);
            }
            if (leftHandInstance != null)
                leftHandInstance.SetActive(false);
            if (rightHandInstance != null)
                rightHandInstance.SetActive(false);
            return;
        }
        #endif

        bool showHands = handsTracked && !preferControllers;
        bool showControllers = controllersConnected && (preferControllers || !handsTracked);

        // Update visibility
        if (leftHandInstance != null)
            leftHandInstance.SetActive(showHands && leftHandTracked);
        if (rightHandInstance != null)
            rightHandInstance.SetActive(showHands && rightHandTracked);
        if (leftControllerInstance != null)
            leftControllerInstance.SetActive(showControllers && leftControllerConnected);
        if (rightControllerInstance != null)
            rightControllerInstance.SetActive(showControllers && rightControllerConnected);
    }

    public void SetPreferControllers(bool prefer)
    {
        preferControllers = prefer;
        PlayerPrefs.SetInt("PreferControllers", prefer ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log("[HandControllerVisualizer] Prefer controllers: " + prefer);
    }

    public bool AreHandsTracked => (leftOVRHand != null && leftOVRHand.IsTracked) ||
                                   (rightOVRHand != null && rightOVRHand.IsTracked);

    public bool AreControllersConnected => OVRInput.IsControllerConnected(OVRInput.Controller.LTouch) ||
                                           OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);

    public bool PreferControllers
    {
        get => preferControllers;
        set => SetPreferControllers(value);
    }
}
