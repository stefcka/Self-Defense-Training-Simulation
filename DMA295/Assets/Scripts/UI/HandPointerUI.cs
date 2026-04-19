using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Enables hand tracking and controller pointer interaction with Unity UI.
/// Point with index finger to aim, pinch to click (hand tracking).
/// Or use controller trigger to click (controllers).
/// </summary>
public class HandPointerUI : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool enableHandPointer = true;
    [SerializeField] private bool enableControllerPointer = true;
    [SerializeField] private float raycastDistance = 10f;
    [SerializeField] private float pinchThreshold = 0.02f; // 2cm

    [Header("Visual Feedback")]
    [SerializeField] private bool showPointerRay = true;
    [SerializeField] private Color rayColor = new Color(1f, 1f, 1f, 0.5f);
    [SerializeField] private Color rayHitColor = new Color(0f, 1f, 0.5f, 0.8f);

    [Header("Debug")]
    [SerializeField] private bool debugMode = false;

    // Dual pointer support - one for each controller
    private LineRenderer leftLineRenderer;
    private LineRenderer rightLineRenderer;
    private GameObject currentHovered;
    private bool wasPinching = false;
    private bool wasLeftTrigger = false;
    private bool wasRightTrigger = false;
    private HandTrackingState handState;

    // Reusable lists for raycasting
    private List<RaycastResult> raycastResults = new List<RaycastResult>();
    private PointerEventData pointerEventData;

    // Controller tracking
    private OVRCameraRig cameraRig;
    private bool useController = false;

    // for slider
    private Slider activeSlider = null;
    private bool isDraggingSlider = false;
    private Camera uiCamera;
    private Vector3 lastHitPoint;

    private void Start()
    {
        SetupLineRenderer();

        // Create event data for UI raycasting
        pointerEventData = new PointerEventData(EventSystem.current);

        // Find camera rig for controller pointers
        cameraRig = FindAnyObjectByType<OVRCameraRig>();

        Debug.Log("[HandPointerUI] Initialized. Controller support enabled.");
        Debug.Log($"[HandPointerUI] CameraRig found: {cameraRig != null}");
        if (cameraRig != null)
        {
            Debug.Log($"[HandPointerUI] CameraRig position: {cameraRig.transform.position}");
            Debug.Log($"[HandPointerUI] LeftControllerAnchor: {(cameraRig.leftControllerAnchor != null ? cameraRig.leftControllerAnchor.name : "null")}");
            Debug.Log($"[HandPointerUI] RightControllerAnchor: {(cameraRig.rightControllerAnchor != null ? cameraRig.rightControllerAnchor.name : "null")}");
        }

        uiCamera = Camera.main;
    }

    private void SetupLineRenderer()
    {
        if (!showPointerRay) return;

        // Create left controller line renderer
        GameObject leftPointerObj = new GameObject("LeftPointer");
        leftPointerObj.transform.SetParent(transform);
        leftLineRenderer = leftPointerObj.AddComponent<LineRenderer>();
        leftLineRenderer.startWidth = 0.005f;
        leftLineRenderer.endWidth = 0.002f;
        leftLineRenderer.positionCount = 2;
        leftLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        leftLineRenderer.startColor = rayColor;
        leftLineRenderer.endColor = rayColor;
        leftLineRenderer.enabled = false;

        // Create right controller line renderer
        GameObject rightPointerObj = new GameObject("RightPointer");
        rightPointerObj.transform.SetParent(transform);
        rightLineRenderer = rightPointerObj.AddComponent<LineRenderer>();
        rightLineRenderer.startWidth = 0.005f;
        rightLineRenderer.endWidth = 0.002f;
        rightLineRenderer.positionCount = 2;
        rightLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        rightLineRenderer.startColor = rayColor;
        rightLineRenderer.endColor = rayColor;
        rightLineRenderer.enabled = false;
    }

    private void Update()
    {
        // Try hand tracking first
        bool handTracked = TryHandTracking();

        // Fall back to controller if hands not tracked
        if (!handTracked && enableControllerPointer)
        {
            TryControllerPointing();
        }
        else if (!handTracked)
        {
            HidePointer();
        }

        // ✅ CONTINUOUS DRAGGING
        if (isDraggingSlider && activeSlider != null)
        {
            UpdateSliderValueFromWorldHit();
        }

    }

    private bool TryHandTracking()
    {
        if (!enableHandPointer) return false;

        // Get hand tracking state
        if (handState == null)
        {
            handState = HandTrackingState.Instance;
        }

        if (handState == null) return false;

        // Use right hand for pointing (or dominant hand)
        HandState hand = handState.Right;
        if (!hand.IsTracked)
        {
            hand = handState.Left;
        }

        if (!hand.IsTracked || !hand.IsPointing)
        {
            return false;
        }

        useController = false;

        // Get pointing ray from index finger
        Vector3 rayOrigin = hand.IndexTipPosition;
        Vector3 rayDirection = hand.IndexPointingDirection;

        // Show pointer ray (use right line renderer for hand tracking)
        UpdatePointerRayHand(rayOrigin, rayDirection, raycastDistance);

        // Raycast against UI
        GameObject hitObject = RaycastUIForController(rightLineRenderer, rayOrigin, rayDirection);

        // Handle hover state
        HandleHover(hitObject);

        // Check for pinch gesture
        bool isPinching = hand.IsPinching;

        if (isPinching && !wasPinching)
        {
            OnPinchStart(hitObject);
        }
        else if (!isPinching && wasPinching)
        {
            OnPinchEnd(hitObject);
        }

        wasPinching = isPinching;
        return true;
    }

    private void TryControllerPointing()
    {
        // Check if controllers are connected
        bool rightConnected = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);
        bool leftConnected = OVRInput.IsControllerConnected(OVRInput.Controller.LTouch);

        if (!rightConnected && !leftConnected)
        {
            HidePointer();
            return;
        }

        useController = true;
        GameObject hitObjectRight = null;
        GameObject hitObjectLeft = null;

        // Process RIGHT controller - use anchor transform for proper world space position
        if (rightConnected)
        {
            Vector3 rayOrigin;
            Vector3 rayDirection;

            // Use the actual controller anchor from OVRCameraRig for accurate world position
            if (cameraRig != null && cameraRig.rightControllerAnchor != null)
            {
                rayOrigin = cameraRig.rightControllerAnchor.position;
                rayDirection = cameraRig.rightControllerAnchor.forward;
            }
            else
            {
                // Fallback to OVRInput with manual transform
                rayOrigin = OVRInput.GetLocalControllerPosition(OVRInput.Controller.RTouch);
                Quaternion rayRotation = OVRInput.GetLocalControllerRotation(OVRInput.Controller.RTouch);

                if (cameraRig != null)
                {
                    rayOrigin = cameraRig.transform.TransformPoint(rayOrigin);
                    rayRotation = cameraRig.transform.rotation * rayRotation;
                }
                rayDirection = rayRotation * Vector3.forward;
            }

            UpdatePointerRay(rightLineRenderer, rayOrigin, rayDirection, raycastDistance);
            hitObjectRight = RaycastUIForController(rightLineRenderer, rayOrigin, rayDirection);
        }
        else
        {
            if (rightLineRenderer != null) rightLineRenderer.enabled = false;
        }

        // Process LEFT controller - use anchor transform for proper world space position
        if (leftConnected)
        {
            Vector3 rayOrigin;
            Vector3 rayDirection;

            // Use the actual controller anchor from OVRCameraRig for accurate world position
            if (cameraRig != null && cameraRig.leftControllerAnchor != null)
            {
                rayOrigin = cameraRig.leftControllerAnchor.position;
                rayDirection = cameraRig.leftControllerAnchor.forward;
            }
            else
            {
                // Fallback to OVRInput with manual transform
                rayOrigin = OVRInput.GetLocalControllerPosition(OVRInput.Controller.LTouch);
                Quaternion rayRotation = OVRInput.GetLocalControllerRotation(OVRInput.Controller.LTouch);

                if (cameraRig != null)
                {
                    rayOrigin = cameraRig.transform.TransformPoint(rayOrigin);
                    rayRotation = cameraRig.transform.rotation * rayRotation;
                }
                rayDirection = rayRotation * Vector3.forward;
            }

            UpdatePointerRay(leftLineRenderer, rayOrigin, rayDirection, raycastDistance);
            hitObjectLeft = RaycastUIForController(leftLineRenderer, rayOrigin, rayDirection);
        }
        else
        {
            if (leftLineRenderer != null) leftLineRenderer.enabled = false;
        }

        // Determine which hit object to use for hover (prefer right)
        GameObject hitObject = hitObjectRight ?? hitObjectLeft;
        HandleHover(hitObject);

        // Check RIGHT trigger
        bool isRightTrigger = rightConnected && OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        if (isRightTrigger && !wasRightTrigger)
        {
            if (debugMode)
            {
                Debug.Log($"[HandPointerUI] RIGHT trigger pressed on: {hitObjectRight?.name ?? "nothing"}");
            }
            if (hitObjectRight != null)
            {
                OnPinchStart(hitObjectRight);
            }
        }
        else if (!isRightTrigger && wasRightTrigger)
        {
            OnPinchEnd(hitObjectRight);
        }
        wasRightTrigger = isRightTrigger;

        // Check LEFT trigger
        bool isLeftTrigger = leftConnected && OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch);
        if (isLeftTrigger && !wasLeftTrigger)
        {
            if (debugMode)
            {
                Debug.Log($"[HandPointerUI] LEFT trigger pressed on: {hitObjectLeft?.name ?? "nothing"}");
            }
            if (hitObjectLeft != null)
            {
                OnPinchStart(hitObjectLeft);
            }
        }
        else if (!isLeftTrigger && wasLeftTrigger)
        {
            OnPinchEnd(hitObjectLeft);
        }
        wasLeftTrigger = isLeftTrigger;
    }

    private void UpdatePointerRay(LineRenderer lineRenderer, Vector3 origin, Vector3 direction, float distance)
    {
        if (lineRenderer == null) return;

        lineRenderer.enabled = true;
        lineRenderer.SetPosition(0, origin);
        lineRenderer.SetPosition(1, origin + direction * distance);
    }

    private GameObject RaycastUIForController(LineRenderer lineRenderer, Vector3 origin, Vector3 direction)
    {
        Ray ray = new Ray(origin, direction);
        RaycastHit hit;



        // Try raycast against ALL layers
        if (Physics.Raycast(ray, out hit, raycastDistance, Physics.AllLayers))
        {
            var button = hit.collider.GetComponent<Button>();
            var selectable = hit.collider.GetComponent<Selectable>();

            if (debugMode)
            {
                Debug.Log($"[HandPointerUI] Raycast hit: {hit.collider.gameObject.name}, " +
                          $"hasButton: {button != null}, hasSelectable: {selectable != null}, " +
                          $"distance: {hit.distance:F2}, layer: {hit.collider.gameObject.layer}, " +
                          $"colliderType: {hit.collider.GetType().Name}");
            }

            if (button != null || selectable != null)
            {
                if (uiCamera != null)
                {
                    pointerEventData.position = uiCamera.WorldToScreenPoint(hit.point);
                    pointerEventData.delta = Vector2.zero;
                }


                if (lineRenderer != null)
                {
                    lineRenderer.SetPosition(1, hit.point);
                    lineRenderer.startColor = rayHitColor;
                    lineRenderer.endColor = rayHitColor;
                }

                lastHitPoint = hit.point;

                return hit.collider.gameObject;
            }
        }
        else if (debugMode)
        {
            //Log when raycast hits nothing - show ray info
            Debug.Log($"[HandPointerUI] Raycast MISS - origin: {origin:F2}, dir: {direction:F2}");
        }

        // Reset ray color if no UI hit
        if (lineRenderer != null)
        {
            lineRenderer.startColor = rayColor;
            lineRenderer.endColor = rayColor;
        }

        return null;
    }

    private void UpdatePointerRayHand(Vector3 origin, Vector3 direction, float distance)
    {
        // For hand tracking, use right line renderer
        if (rightLineRenderer == null) return;

        rightLineRenderer.enabled = true;
        rightLineRenderer.SetPosition(0, origin);
        rightLineRenderer.SetPosition(1, origin + direction * distance);
    }

    private void HidePointer()
    {
        if (leftLineRenderer != null)
        {
            leftLineRenderer.enabled = false;
        }
        if (rightLineRenderer != null)
        {
            rightLineRenderer.enabled = false;
        }

        if (currentHovered != null)
        {
            ExecutePointerExit(currentHovered);
            currentHovered = null;
        }
    }

    private void HandleHover(GameObject hitObject)
    {
        if (hitObject != currentHovered)
        {
            // Exit previous
            if (currentHovered != null)
            {
                ExecutePointerExit(currentHovered);
            }

            // Enter new
            if (hitObject != null)
            {
                ExecutePointerEnter(hitObject);
            }

            currentHovered = hitObject;
        }
    }

    private void OnPinchStart(GameObject hitObject)
    {
        if (hitObject == null)
        {
            Debug.Log("[HandPointerUI] OnPinchStart: hitObject is NULL");
            return;
        }

        Debug.Log($"[HandPointerUI] OnPinchStart on: {hitObject.name}");

        // Try to click button - check on this object and parents
        var button = hitObject.GetComponent<Button>();
        if (button == null)
        {
            // Try parent (in case we hit a child like Label)
            button = hitObject.GetComponentInParent<Button>();
            if (button != null)
            {
                Debug.Log($"[HandPointerUI] Found button in parent: {button.gameObject.name}");
            }
        }

        if (button != null)
        {
            Debug.Log($"[HandPointerUI] Button found: {button.name}, interactable: {button.interactable}, listeners: {button.onClick.GetPersistentEventCount()}");

            if (button.interactable)
            {
                Debug.Log($"[HandPointerUI] INVOKING onClick for: {button.name}");
                button.onClick.Invoke();

                // Visual feedback
                var colors = button.colors;
                button.targetGraphic?.CrossFadeColor(colors.pressedColor, 0.1f, true, true);
                return;
            }
            else
            {
                Debug.LogWarning($"[HandPointerUI] Button {button.name} is NOT interactable!");
            }
        }
        else
        {
            Debug.Log($"[HandPointerUI] No Button component on {hitObject.name} or its parents");
        }

        // Try toggle
        var toggle = hitObject.GetComponent<Toggle>();
        if (toggle == null)
        {
            toggle = hitObject.GetComponentInParent<Toggle>();
        }
        if (toggle != null && toggle.interactable)
        {
            Debug.Log($"[HandPointerUI] Toggle clicked: {toggle.name}");
            toggle.isOn = !toggle.isOn;
            return;
        }

        // Try slider
        var slider = hitObject.GetComponent<Slider>();
        if (slider == null)
        {
            slider = hitObject.GetComponentInParent<Slider>();
        }
        if (slider != null && slider.interactable)
        {
            Debug.Log($"[HandPointerUI] Slider interaction: {slider.name}");

            activeSlider = slider;
            isDraggingSlider = true;



            return;
        }

        // Execute pointer down event
        ExecutePointerDown(hitObject);
    }

    private void OnPinchEnd(GameObject hitObject)
    {
        if (isDraggingSlider && activeSlider != null)
        {
            Debug.Log("slider Pinch has ended.");

            activeSlider = null;
            isDraggingSlider = false;
            return;
        }


        if (currentHovered != null)
        {
            ExecutePointerUp(currentHovered);
        }
    }

    private void ExecutePointerEnter(GameObject target)
    {
        var selectable = target.GetComponent<Selectable>();
        if (selectable != null)
        {
            selectable.OnPointerEnter(pointerEventData);
        }

        var eventTrigger = target.GetComponent<EventTrigger>();
        if (eventTrigger != null)
        {
            ExecuteEvents.Execute(target, pointerEventData, ExecuteEvents.pointerEnterHandler);
        }
    }

    private void ExecutePointerExit(GameObject target)
    {
        var selectable = target.GetComponent<Selectable>();
        if (selectable != null)
        {
            selectable.OnPointerExit(pointerEventData);
        }

        var eventTrigger = target.GetComponent<EventTrigger>();
        if (eventTrigger != null)
        {
            ExecuteEvents.Execute(target, pointerEventData, ExecuteEvents.pointerExitHandler);
        }
    }

    private void ExecutePointerDown(GameObject target)
    {
        ExecuteEvents.Execute(target, pointerEventData, ExecuteEvents.pointerDownHandler);
    }

    private void ExecutePointerUp(GameObject target)
    {
        ExecuteEvents.Execute(target, pointerEventData, ExecuteEvents.pointerUpHandler);
    }

    private void OnDisable()
    {
        HidePointer();
    }
    private void UpdateSliderValueFromWorldHit()
    {
        if (activeSlider == null) return;

        RectTransform sliderRect = activeSlider.GetComponent<RectTransform>();

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            sliderRect,
            uiCamera.WorldToScreenPoint(lastHitPoint),
            uiCamera,
            out localPoint);

        float width = sliderRect.rect.width;

        float normalized = Mathf.InverseLerp(
            -width / 2f,
            width / 2f,
            localPoint.x
        );

        activeSlider.SetValueWithoutNotify(normalized);
    }
}




