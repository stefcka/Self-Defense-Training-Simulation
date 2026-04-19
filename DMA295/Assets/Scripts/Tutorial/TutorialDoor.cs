using UnityEngine;
using TMPro;

/// <summary>
/// Interactive door in the tutorial hub that leads to a specific module.
/// Color-coded and shows completion status.
///
/// Per issue #96: "Create 5 distinct door models or door-frame markers in the
/// training room, each color-coded for a tutorial module."
///
/// Supports both gaze and hand poke/pinch interaction.
/// </summary>
public class TutorialDoor : MonoBehaviour
{
    [Header("Module Info")]
    [SerializeField] private int moduleIndex;
    [SerializeField] private string moduleName;

    [Header("Visual References")]
    [SerializeField] private Renderer doorRenderer;
    [SerializeField] private Renderer frameRenderer;
    [SerializeField] private TextMeshPro titleText;
    [SerializeField] private TextMeshPro statusText;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private GameObject checkmarkIcon;
    [SerializeField] private GameObject[] starIcons;
    [SerializeField] private GameObject highlightEffect;
    [SerializeField] private ParticleSystem doorParticles;

    [Header("Colors")]
    [SerializeField] private Color moduleColor = Color.white;
    [SerializeField] private Color lockedColor = new Color(0.3f, 0.3f, 0.3f);
    [SerializeField] private Color highlightColor = Color.white;

    [Header("State")]
    [SerializeField] private bool isUnlocked = false;
    [SerializeField] private bool isCompleted = false;
    [SerializeField] private float score = 0f;

    [Header("Interaction - Gaze")]
    [SerializeField] private float interactionDistance = 1.5f;
    [SerializeField] private float gazeTime = 1f;

    [Header("Interaction - Hand")]
    [SerializeField] private bool enableHandInteraction = true;
    [SerializeField] private float pokeActivationDepth = 0.05f;
    [SerializeField] private Collider doorCollider;

    [Header("Interaction - Controller")]
    [SerializeField] private bool enableControllerInteraction = true;
    [SerializeField] private float controllerRayDistance = 10f;

    [Header("Audio")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip activateSound;
    [SerializeField] private AudioClip lockedSound;
    private AudioSource audioSource;

    private float gazeTimer = 0f;
    private bool isGazed = false;
    private bool isHandHovering = false;
    private bool isPoked = false;
    private Vector3 pokeStartPosition;
    private Material doorMaterial;
    private Material frameMaterial;

    // Controller interaction state
    private bool isControllerHovering = false;
    private bool wasLeftTriggerPressed = false;
    private bool wasRightTriggerPressed = false;
    private OVRCameraRig cameraRig;

    private void Awake()
    {
        // Setup audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
        }

        // Ensure collider exists for hand interaction
        if (doorCollider == null)
        {
            doorCollider = GetComponent<Collider>();
            if (doorCollider == null)
            {
                doorCollider = gameObject.AddComponent<BoxCollider>();
            }
        }
    }

    private void Start()
    {
        // Get or create materials
        if (doorRenderer != null)
        {
            doorMaterial = doorRenderer.material;
        }

        if (frameRenderer != null)
        {
            frameMaterial = frameRenderer.material;
        }

        // Set module color from TutorialManager
        if (TutorialManager.Instance != null)
        {
            moduleColor = TutorialManager.Instance.GetModuleColor(moduleIndex);
            moduleName = TutorialManager.Instance.GetModuleName(moduleIndex);
            TutorialManager.Instance.RegisterDoor(this, moduleIndex);
        }

        // Find camera rig for controller interaction
        cameraRig = FindAnyObjectByType<OVRCameraRig>();

        highlightColor = moduleColor * 1.5f;
        UpdateVisuals();
    }

    private void Update()
    {
        CheckGaze();

        if (enableHandInteraction)
        {
            CheckHandInteraction();
        }

        if (enableControllerInteraction)
        {
            CheckControllerInteraction();
        }
    }

    private void CheckGaze()
    {
        Transform playerHead = HandTrackingState.Instance?.HeadTransform;
        if (playerHead == null)
        {
            playerHead = Camera.main?.transform;
            if (playerHead == null) return;
        }

        float distance = Vector3.Distance(transform.position, playerHead.position);
        if (distance > interactionDistance)
        {
            ResetGaze();
            return;
        }

        // Check if player is looking at door
        Vector3 toDoor = (transform.position - playerHead.position).normalized;
        float angle = Vector3.Angle(playerHead.forward, toDoor);

        if (angle < 30f)
        {
            if (!isGazed)
            {
                isGazed = true;
                OnGazeEnter();
            }

            // Only progress gaze timer if unlocked
            if (isUnlocked)
            {
                gazeTimer += Time.deltaTime;

                // Update status text with progress
                if (statusText != null)
                {
                    float progress = gazeTimer / gazeTime;
                    statusText.text = $"Opening... {(progress * 100):F0}%";
                }

                if (gazeTimer >= gazeTime)
                {
                    OnDoorActivated();
                }
            }
            else
            {
                // Show locked message
                if (statusText != null)
                {
                    statusText.text = "Complete previous module first";
                }
            }
        }
        else
        {
            ResetGaze();
        }
    }

    private void OnGazeEnter()
    {
        // Highlight door
        if (doorMaterial != null)
        {
            doorMaterial.SetColor("_EmissionColor", moduleColor * 1.5f);
        }
    }

    private void ResetGaze()
    {
        if (isGazed)
        {
            isGazed = false;
            gazeTimer = 0f;
            UpdateVisuals();
        }
    }

    private void OnDoorActivated()
    {
        gazeTimer = 0f;
        isGazed = false;
        isPoked = false;

        if (!isUnlocked)
        {
            // Play locked sound
            if (lockedSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(lockedSound);
            }

            // Shake effect or visual feedback for locked door
            EventBus.Publish(new TutorialDoorLockedEvent { ModuleIndex = moduleIndex });
            return;
        }

        // Play activation sound
        if (activateSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(activateSound);
        }

        // Play particles if available
        if (doorParticles != null)
        {
            doorParticles.Play();
        }

        // Start the module
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.StartModule(moduleIndex);
        }

        EventBus.Publish(new TutorialDoorActivatedEvent
        {
            ModuleIndex = moduleIndex,
            ModuleName = moduleName
        });
    }

    #region Hand Interaction

    private void CheckHandInteraction()
    {
        if (HandTrackingState.Instance == null)
            return;

        // Check both hands
        bool leftPoking = CheckHandPoke(HandTrackingState.Instance.Left);
        bool rightPoking = CheckHandPoke(HandTrackingState.Instance.Right);

        // Check for pinch gesture when hovering
        if (isHandHovering)
        {
            if (HandTrackingState.Instance.Left.IsPinching ||
                HandTrackingState.Instance.Right.IsPinching)
            {
                OnDoorActivated();
            }
        }
    }

    private bool CheckHandPoke(HandState hand)
    {
        if (!hand.IsTracked)
            return false;

        // Get index finger tip position
        Vector3 fingerTip = hand.IndexTipPosition;

        // Check if finger is near the door
        if (doorCollider != null)
        {
            Vector3 closestPoint = doorCollider.ClosestPoint(fingerTip);
            float distance = Vector3.Distance(fingerTip, closestPoint);

            if (distance < 0.1f) // Within hover range
            {
                if (!isHandHovering)
                {
                    OnHandHoverEnter();
                }

                // Check for poke (finger moving into door)
                if (!isPoked)
                {
                    Vector3 localFinger = transform.InverseTransformPoint(fingerTip);
                    if (localFinger.z < -pokeActivationDepth)
                    {
                        isPoked = true;
                        OnDoorActivated();
                        return true;
                    }
                }
            }
            else if (isHandHovering && distance > 0.15f)
            {
                OnHandHoverExit();
            }
        }

        return false;
    }

    private void OnHandHoverEnter()
    {
        isHandHovering = true;

        // Highlight door
        if (doorMaterial != null && isUnlocked)
        {
            doorMaterial.SetColor("_EmissionColor", highlightColor);
        }

        if (highlightEffect != null)
        {
            highlightEffect.SetActive(true);
        }

        // Play hover sound
        if (hoverSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(hoverSound, 0.5f);
        }

        // Update status text
        if (statusText != null && isUnlocked && !isCompleted)
        {
            statusText.text = "Pinch or Push to Enter";
        }
    }

    private void OnHandHoverExit()
    {
        isHandHovering = false;
        isPoked = false;

        if (highlightEffect != null)
        {
            highlightEffect.SetActive(false);
        }

        UpdateVisuals();
    }

    #endregion

    #region Controller Interaction

    /// <summary>
    /// Checks for controller pointing and trigger input.
    /// Point at door with controller, press trigger to activate.
    /// </summary>
    private void CheckControllerInteraction()
    {
        bool rightConnected = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);
        bool leftConnected = OVRInput.IsControllerConnected(OVRInput.Controller.LTouch);

        if (!rightConnected && !leftConnected)
        {
            if (isControllerHovering)
            {
                OnControllerHoverExit();
            }
            return;
        }

        bool hitByRight = false;
        bool hitByLeft = false;

        // Check right controller raycast
        if (rightConnected && cameraRig != null && cameraRig.rightControllerAnchor != null)
        {
            hitByRight = CheckControllerRaycast(
                cameraRig.rightControllerAnchor.position,
                cameraRig.rightControllerAnchor.forward
            );
        }

        // Check left controller raycast
        if (leftConnected && cameraRig != null && cameraRig.leftControllerAnchor != null)
        {
            hitByLeft = CheckControllerRaycast(
                cameraRig.leftControllerAnchor.position,
                cameraRig.leftControllerAnchor.forward
            );
        }

        bool isHit = hitByRight || hitByLeft;

        // Handle hover state
        if (isHit && !isControllerHovering)
        {
            OnControllerHoverEnter();
        }
        else if (!isHit && isControllerHovering)
        {
            OnControllerHoverExit();
        }

        // Check trigger press (only when hovering this door)
        if (isControllerHovering)
        {
            bool isRightTrigger = rightConnected && OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
            bool isLeftTrigger = leftConnected && OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch);

            // Right trigger pressed this frame
            if (hitByRight && isRightTrigger && !wasRightTriggerPressed)
            {
                Debug.Log($"[TutorialDoor] Right trigger pressed on door {moduleIndex}");
                OnDoorActivated();
            }

            // Left trigger pressed this frame
            if (hitByLeft && isLeftTrigger && !wasLeftTriggerPressed)
            {
                Debug.Log($"[TutorialDoor] Left trigger pressed on door {moduleIndex}");
                OnDoorActivated();
            }

            wasRightTriggerPressed = isRightTrigger;
            wasLeftTriggerPressed = isLeftTrigger;
        }
    }

    /// <summary>
    /// Checks if a controller ray hits this door's collider.
    /// </summary>
    private bool CheckControllerRaycast(Vector3 origin, Vector3 direction)
    {
        Ray ray = new Ray(origin, direction);

        if (Physics.Raycast(ray, out RaycastHit hit, controllerRayDistance))
        {
            // Check if hit this door (or any of its children)
            if (hit.collider == doorCollider ||
                hit.collider.transform.IsChildOf(transform) ||
                hit.transform == transform)
            {
                return true;
            }
        }

        return false;
    }

    private void OnControllerHoverEnter()
    {
        isControllerHovering = true;

        // Highlight door
        if (doorMaterial != null && isUnlocked)
        {
            doorMaterial.SetColor("_EmissionColor", highlightColor);
        }

        if (highlightEffect != null)
        {
            highlightEffect.SetActive(true);
        }

        // Play hover sound
        if (hoverSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(hoverSound, 0.5f);
        }

        // Update status text
        if (statusText != null)
        {
            if (isUnlocked)
            {
                statusText.text = "Pull Trigger to Enter";
                statusText.color = Color.white;
            }
            else
            {
                statusText.text = "LOCKED - Complete previous module";
                statusText.color = Color.red;
            }
        }

        Debug.Log($"[TutorialDoor] Controller hover enter on door {moduleIndex} ({moduleName})");
    }

    private void OnControllerHoverExit()
    {
        isControllerHovering = false;
        wasLeftTriggerPressed = false;
        wasRightTriggerPressed = false;

        if (highlightEffect != null)
        {
            highlightEffect.SetActive(false);
        }

        UpdateVisuals();
    }

    #endregion

    public void SetState(bool unlocked, bool completed, float moduleScore)
    {
        isUnlocked = unlocked;
        isCompleted = completed;
        score = moduleScore;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        // Update door color
        if (doorMaterial != null)
        {
            if (isUnlocked)
            {
                doorMaterial.color = moduleColor;
                doorMaterial.SetColor("_EmissionColor", moduleColor * 0.5f);
            }
            else
            {
                doorMaterial.color = lockedColor;
                doorMaterial.SetColor("_EmissionColor", Color.black);
            }
        }

        // Update frame color
        if (frameMaterial != null)
        {
            frameMaterial.color = isUnlocked ? moduleColor : lockedColor;
        }

        // Update title
        if (titleText != null)
        {
            titleText.text = moduleName;
            titleText.color = isUnlocked ? Color.white : Color.gray;
        }

        // Update status
        if (statusText != null)
        {
            if (!isUnlocked)
            {
                statusText.text = "LOCKED";
                statusText.color = Color.red;
            }
            else if (isCompleted)
            {
                statusText.text = $"Completed - {score:F0}%";
                statusText.color = Color.green;
            }
            else
            {
                statusText.text = "Look to Enter";
                statusText.color = Color.white;
            }
        }

        // Update icons
        if (lockIcon != null)
            lockIcon.SetActive(!isUnlocked);

        if (checkmarkIcon != null)
            checkmarkIcon.SetActive(isCompleted);

        // Update stars based on score
        if (starIcons != null)
        {
            int stars = GetStarRating(score);
            for (int i = 0; i < starIcons.Length; i++)
            {
                if (starIcons[i] != null)
                    starIcons[i].SetActive(isCompleted && i < stars);
            }
        }
    }

    private int GetStarRating(float score)
    {
        if (score >= 90) return 3;
        if (score >= 70) return 2;
        if (score >= 50) return 1;
        return 0;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = moduleColor;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }

    #region Public Properties

    public int ModuleIndex => moduleIndex;
    public string ModuleName => moduleName;
    public Color ModuleColor => moduleColor;
    public bool IsUnlocked => isUnlocked;
    public bool IsCompleted => isCompleted;
    public float Score => score;
    public bool IsGazed => isGazed;
    public bool IsHandHovering => isHandHovering;
    public bool IsControllerHovering => isControllerHovering;

    /// <summary>
    /// Sets the module index (for runtime configuration).
    /// </summary>
    public void SetModuleIndex(int index)
    {
        moduleIndex = index;

        if (TutorialManager.Instance != null)
        {
            moduleColor = TutorialManager.Instance.GetModuleColor(moduleIndex);
            moduleName = TutorialManager.Instance.GetModuleName(moduleIndex);
        }

        UpdateVisuals();
    }

    #endregion
}

#region Tutorial Door Events

public struct TutorialDoorActivatedEvent
{
    public int ModuleIndex;
    public string ModuleName;
}

public struct TutorialDoorLockedEvent
{
    public int ModuleIndex;
}

public struct TutorialDoorHoverEvent
{
    public int ModuleIndex;
    public bool IsHovering;
}

#endregion
