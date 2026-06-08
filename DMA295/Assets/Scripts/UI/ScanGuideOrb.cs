using UnityEngine;

/// <summary>
/// Visual guide orb that rotates around the player during the scanning tutorial.
/// Spawns 2m in front of player at eye height and continuously rotates 360 degrees.
/// Disappears when scanning state ends or when player says "start scenario".
/// </summary>
public class ScanGuideOrb : MonoBehaviour
{
    public static ScanGuideOrb Instance { get; private set; }

    /// <summary>
    /// Ensures an instance exists, creating one if necessary.
    /// Called when scanning_start pause begins.
    /// </summary>
    public static void EnsureInstance()
    {
        Debug.Log($"[ScanGuideOrb] EnsureInstance called, Instance={(Instance != null ? "exists" : "null")}");
        if (Instance == null)
        {
            var go = new GameObject("ScanGuideOrb");
            var orb = go.AddComponent<ScanGuideOrb>();
            Debug.Log($"[ScanGuideOrb] Created instance at runtime, component added: {orb != null}");
        }

        // Trigger rotation directly (don't rely on event timing)
        if (Instance != null)
        {
            Debug.Log("[ScanGuideOrb] EnsureInstance - triggering rotation directly");
            Instance.StartRotation();
        }
    }

    [Header("Orb Settings")]
    [SerializeField] private float orbDiameter = 0.3f;
    [SerializeField] private float orbitDistance = 2f;
    [SerializeField] private float rotationDuration = 4f; // Time to complete one 360-degree rotation

    [Header("References")]
    [SerializeField] private Transform playerHead;

    private GameObject orbObject;
    private MeshRenderer orbRenderer;
    private bool isRotating = false;
    private float currentAngle = 0f;
    private Vector3 orbitCenter;
    private float orbitHeight;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Subscribe to events in Awake so we don't miss events
        EventBus.Subscribe<InstructionalPauseStartedEvent>(OnPauseStarted);
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);

        // Create orb but keep it hidden initially
        CreateOrb();
        HideOrb();

        Debug.Log("[ScanGuideOrb] Awake - subscribed to events and created orb");
    }

    private void Start()
    {
        // Find player head
        FindPlayerHead();
        Debug.Log($"[ScanGuideOrb] Start - playerHead={(playerHead != null ? playerHead.name : "NULL")}");
    }

    private void FindPlayerHead()
    {
        if (playerHead != null) return;

        if (HandTrackingState.Instance?.HeadTransform != null)
            playerHead = HandTrackingState.Instance.HeadTransform;
        else if (Camera.main != null)
            playerHead = Camera.main.transform;
        else
        {
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null)
                playerHead = cameraRig.centerEyeAnchor;
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<InstructionalPauseStartedEvent>(OnPauseStarted);
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);

        if (orbObject != null)
        {
            Destroy(orbObject);
        }
    }

    private void CreateOrb()
    {
        // Create sphere primitive
        orbObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orbObject.name = "ScanGuideOrb_Visual";
        orbObject.transform.SetParent(transform);
        orbObject.transform.localScale = Vector3.one * orbDiameter;

        // Remove collider (we don't need physics)
        var collider = orbObject.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        // Set up material - use URP Unlit for reliable color
        orbRenderer = orbObject.GetComponent<MeshRenderer>();
        if (orbRenderer != null)
        {
            // Try URP Unlit first, then fallback options
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            if (shader == null)
                shader = Shader.Find("Standard");

            Material mat = new Material(shader);

            // Bright green color
            Color brightGreen = new Color(0f, 1f, 0f, 1f);

            // Set color using multiple property names for compatibility
            mat.SetColor("_BaseColor", brightGreen);  // URP
            mat.SetColor("_Color", brightGreen);      // Standard/Legacy
            mat.color = brightGreen;

            orbRenderer.material = mat;
            Debug.Log($"[ScanGuideOrb] Created orb with shader: {shader?.name}, color: {brightGreen}");
        }
        else
        {
            Debug.LogError("[ScanGuideOrb] orbRenderer is NULL after CreatePrimitive!");
        }

        Debug.Log($"[ScanGuideOrb] Created orb object, diameter={orbDiameter}, scale={orbObject.transform.localScale}");
    }

    private void OnPauseStarted(InstructionalPauseStartedEvent e)
    {
        Debug.Log($"[ScanGuideOrb] OnPauseStarted received: PauseId={e.PauseId}");
        if (e.PauseId == "scanning_start")
        {
            Debug.Log("[ScanGuideOrb] scanning_start pause detected - starting rotation");
            StartRotation();
        }
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // Hide orb when scanning state ends (scanning complete)
        if (e.PreviousState == ScenarioState.Scanning)
        {
            Debug.Log("[ScanGuideOrb] Scanning complete - hiding orb");
            HideOrb();
        }
    }

    private void OnVoicePhraseRecognized(VoicePhraseRecognizedEvent e)
    {
        if (string.IsNullOrEmpty(e.Phrase)) return;

        string lower = e.Phrase.ToLower();
        if (lower.Contains("start scenario") || lower.Contains("start the scenario"))
        {
            Debug.Log("[ScanGuideOrb] 'start scenario' detected - hiding orb");
            HideOrb();
        }
    }

    public void StartRotation()
    {
        // Try to find player head if null
        FindPlayerHead();

        if (playerHead == null)
        {
            Debug.LogError("[ScanGuideOrb] Cannot start rotation - playerHead is null! Camera.main=" + (Camera.main != null));
            return;
        }

        // Set orbit center at player position, eye height
        orbitCenter = playerHead.position;
        orbitHeight = playerHead.position.y;

        // Start angle based on where player is looking
        Vector3 forward = playerHead.forward;
        forward.y = 0;
        forward.Normalize();
        currentAngle = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

        // Show and start continuous rotating
        ShowOrb();
        isRotating = true;
        lastUpdateTime = Time.realtimeSinceStartup;

        // Position at start
        UpdateOrbPosition();

        Debug.Log($"[ScanGuideOrb] Starting continuous rotation - playerHead={playerHead.name}, orbitCenter={orbitCenter}, startAngle={currentAngle:F1}");
    }

    private void Update()
    {
        if (!isRotating || orbObject == null || playerHead == null) return;

        // Use real time for smooth motion (works even when Time.timeScale = 0)
        float deltaTime = Time.realtimeSinceStartup - lastUpdateTime;
        lastUpdateTime = Time.realtimeSinceStartup;

        // Clamp delta to avoid jumps
        deltaTime = Mathf.Min(deltaTime, 0.1f);

        // Continuous rotation - 360 degrees per rotationDuration seconds
        float degreesPerSecond = 360f / rotationDuration;
        currentAngle += degreesPerSecond * deltaTime;

        // Keep angle in 0-360 range
        while (currentAngle >= 360f)
            currentAngle -= 360f;

        // Update orbit center to follow player position (but keep original height)
        orbitCenter = new Vector3(playerHead.position.x, orbitHeight, playerHead.position.z);

        UpdateOrbPosition();
    }

    private float lastUpdateTime;

    private void UpdateOrbPosition()
    {
        if (orbObject == null) return;

        float radians = currentAngle * Mathf.Deg2Rad;

        // Calculate position on circle around player
        orbObject.transform.position = orbitCenter + new Vector3(
            Mathf.Sin(radians) * orbitDistance,
            0f,
            Mathf.Cos(radians) * orbitDistance
        );
    }

    private void ShowOrb()
    {
        if (orbObject != null)
        {
            orbObject.SetActive(true);
            Debug.Log("[ScanGuideOrb] Orb shown");
        }
    }

    public void HideOrb()
    {
        if (orbObject != null)
        {
            orbObject.SetActive(false);
            isRotating = false;
            Debug.Log("[ScanGuideOrb] Orb hidden");
        }
    }

    /// <summary>
    /// Manually trigger the rotation (for testing).
    /// </summary>
    [ContextMenu("Test Rotation")]
    public void TestRotation()
    {
        StartRotation();
    }
}
