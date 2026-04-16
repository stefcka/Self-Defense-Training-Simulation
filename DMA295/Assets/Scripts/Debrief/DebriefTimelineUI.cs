using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Interactive timeline visualization for the debrief scene.
/// Displays all logged events on a horizontal axis with color coding.
///
/// Per issue #64:
/// "The timeline displays all logged events on a horizontal axis, color-coded
/// by category. The player can scrub through the timeline and see a description
/// of each event."
/// </summary>
public class DebriefTimelineUI : MonoBehaviour
{
    public static DebriefTimelineUI Instance { get; private set; }

    [Header("Timeline Settings")]
    [SerializeField] private float timelineWidth = 800f;
    [SerializeField] private float timelineHeight = 100f;
    [SerializeField] private float markerSize = 15f;

    [Header("Colors")]
    [SerializeField] private Color playerActionColor = new Color(0.3f, 0.5f, 1f);    // Blue
    [SerializeField] private Color npcActionColor = new Color(0.3f, 0.8f, 0.3f);     // Green
    [SerializeField] private Color cooperStateColor = new Color(1f, 0.8f, 0.2f);     // Yellow
    [SerializeField] private Color phaseTransitionColor = new Color(0.7f, 0.3f, 0.9f); // Purple
    [SerializeField] private Color criticalMomentColor = new Color(1f, 0.3f, 0.3f);  // Red

    [Header("UI References")]
    [SerializeField] private RectTransform timelineContainer;
    [SerializeField] private RectTransform markersContainer;
    [SerializeField] private RectTransform scrubHandle;
    [SerializeField] private Image timelineBackground;
    [SerializeField] private TextMeshProUGUI timeLabel;
    [SerializeField] private TextMeshProUGUI eventDescriptionText;
    [SerializeField] private GameObject eventDescriptionPanel;

    [Header("Prefabs")]
    [SerializeField] private GameObject markerPrefab;

    [Header("State")]
    [SerializeField] private float currentTime = 0f;
    [SerializeField] private float totalDuration = 300f;
    [SerializeField] private int selectedEventIndex = -1;

    // Event data
    private List<TimelineEvent> timelineEvents = new List<TimelineEvent>();
    private List<GameObject> markerObjects = new List<GameObject>();

    // Scrubbing
    private bool isDragging = false;
    private Transform playerHead;

    private class TimelineEvent
    {
        public float Timestamp;
        public TimelineMarkerType Type;
        public string Description;
        public Color MarkerColor;
        public PlayerEvent SourceEvent;
    }

    public enum TimelineMarkerType
    {
        PlayerAction,
        NPCAction,
        CooperState,
        PhaseTransition,
        CriticalMoment
    }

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
        playerHead = HandTrackingState.Instance?.HeadTransform ?? Camera.main?.transform;

        CreateTimelineUI();
        PopulateTimeline();
    }

    private void Update()
    {
        HandleScrubbing();
        UpdateTimeLabel();
    }

    #region UI Creation

    private void CreateTimelineUI()
    {
        if (timelineContainer != null) return;

        // Create main container
        GameObject containerObj = new GameObject("TimelineContainer");
        containerObj.transform.SetParent(transform, false);

        timelineContainer = containerObj.AddComponent<RectTransform>();
        timelineContainer.sizeDelta = new Vector2(timelineWidth, timelineHeight);

        // Create background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(containerObj.transform, false);

        timelineBackground = bgObj.AddComponent<Image>();
        timelineBackground.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

        var bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(timelineWidth, timelineHeight * 0.3f);
        bgRect.anchoredPosition = Vector2.zero;

        // Create markers container
        GameObject markersObj = new GameObject("Markers");
        markersObj.transform.SetParent(containerObj.transform, false);

        markersContainer = markersObj.AddComponent<RectTransform>();
        markersContainer.sizeDelta = new Vector2(timelineWidth, timelineHeight);

        // Create scrub handle
        GameObject handleObj = new GameObject("ScrubHandle");
        handleObj.transform.SetParent(containerObj.transform, false);

        var handleImage = handleObj.AddComponent<Image>();
        handleImage.color = Color.white;

        scrubHandle = handleObj.GetComponent<RectTransform>();
        scrubHandle.sizeDelta = new Vector2(4f, timelineHeight * 0.5f);

        // Add collider for VR interaction
        var handleCollider = handleObj.AddComponent<BoxCollider>();
        handleCollider.size = new Vector3(20f, timelineHeight * 0.5f, 10f);
        handleCollider.isTrigger = true;

        // Create time label
        GameObject labelObj = new GameObject("TimeLabel");
        labelObj.transform.SetParent(containerObj.transform, false);

        timeLabel = labelObj.AddComponent<TextMeshProUGUI>();
        timeLabel.text = "0:00";
        timeLabel.fontSize = 24;
        timeLabel.alignment = TextAlignmentOptions.Center;
        timeLabel.color = Color.white;

        var labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.sizeDelta = new Vector2(100f, 30f);
        labelRect.anchoredPosition = new Vector2(0, -timelineHeight * 0.4f);

        // Create event description panel
        eventDescriptionPanel = new GameObject("EventDescription");
        eventDescriptionPanel.transform.SetParent(containerObj.transform, false);

        var descBg = eventDescriptionPanel.AddComponent<Image>();
        descBg.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

        var descRect = eventDescriptionPanel.GetComponent<RectTransform>();
        descRect.sizeDelta = new Vector2(300f, 80f);
        descRect.anchoredPosition = new Vector2(0, timelineHeight * 0.5f);

        GameObject descTextObj = new GameObject("Text");
        descTextObj.transform.SetParent(eventDescriptionPanel.transform, false);

        eventDescriptionText = descTextObj.AddComponent<TextMeshProUGUI>();
        eventDescriptionText.text = "";
        eventDescriptionText.fontSize = 20;
        eventDescriptionText.alignment = TextAlignmentOptions.Center;
        eventDescriptionText.color = Color.white;
        eventDescriptionText.textWrappingMode = TMPro.TextWrappingModes.Normal;

        var descTextRect = descTextObj.GetComponent<RectTransform>();
        descTextRect.sizeDelta = new Vector2(280f, 70f);

        eventDescriptionPanel.SetActive(false);
    }

    #endregion

    #region Timeline Population

    /// <summary>
    /// Populates the timeline with events from the EventLogger.
    /// </summary>
    public void PopulateTimeline()
    {
        ClearMarkers();
        timelineEvents.Clear();

        if (EventLogger.Instance == null)
        {
            Debug.LogWarning("[DebriefTimeline] No EventLogger available.");
            return;
        }

        var events = EventLogger.Instance.EventLog;

        // Find total duration
        if (events.Count > 0)
        {
            totalDuration = events.Max(e => e.Timestamp);
            if (totalDuration < 1f) totalDuration = 300f; // Default 5 minutes
        }

        // Convert events to timeline events
        foreach (var e in events)
        {
            var timelineEvent = ConvertToTimelineEvent(e);
            if (timelineEvent != null)
            {
                timelineEvents.Add(timelineEvent);
            }
        }

        // Create markers
        foreach (var te in timelineEvents)
        {
            CreateMarker(te);
        }

        Debug.Log($"[DebriefTimeline] Populated with {timelineEvents.Count} events.");
    }

    private TimelineEvent ConvertToTimelineEvent(PlayerEvent e)
    {
        TimelineMarkerType type;
        Color color;
        string description = e.Description;

        switch (e.EventType)
        {
            case PlayerEventType.VerbalCommand:
            case PlayerEventType.GestureDetected:
            case PlayerEventType.DodgeDetected:
            case PlayerEventType.StrikeDetected:
                type = TimelineMarkerType.PlayerAction;
                color = playerActionColor;
                break;

            case PlayerEventType.NPCSpawned:
            case PlayerEventType.NPCDespawned:
            case PlayerEventType.NPCStateChange:
            case PlayerEventType.NPCInteraction:
                type = TimelineMarkerType.NPCAction;
                color = npcActionColor;
                break;

            case PlayerEventType.CooperStateChange:
                type = TimelineMarkerType.CooperState;
                color = cooperStateColor;
                break;

            case PlayerEventType.ScenarioStateChange:
                type = TimelineMarkerType.PhaseTransition;
                color = phaseTransitionColor;
                break;

            default:
                return null; // Skip session events and misc
        }

        // Mark critical moments
        if (e.EventType == PlayerEventType.StrikeDetected ||
            (e.Metadata.TryGetValue("NewState", out string state) &&
             (state == "Attacking" || state == "Phase2_Resolution")))
        {
            type = TimelineMarkerType.CriticalMoment;
            color = criticalMomentColor;
        }

        return new TimelineEvent
        {
            Timestamp = e.Timestamp,
            Type = type,
            Description = description,
            MarkerColor = color,
            SourceEvent = e
        };
    }

    private void CreateMarker(TimelineEvent te)
    {
        GameObject markerObj;

        if (markerPrefab != null)
        {
            markerObj = Instantiate(markerPrefab, markersContainer);
        }
        else
        {
            markerObj = new GameObject($"Marker_{te.Timestamp:F1}");
            markerObj.transform.SetParent(markersContainer, false);

            var image = markerObj.AddComponent<Image>();
            image.color = te.MarkerColor;

            var rect = markerObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(markerSize, markerSize);

            // Add collider for selection
            var collider = markerObj.AddComponent<BoxCollider>();
            collider.size = new Vector3(markerSize * 2, markerSize * 2, 10f);
            collider.isTrigger = true;
        }

        // Position marker on timeline
        float normalizedTime = te.Timestamp / totalDuration;
        float xPos = (normalizedTime - 0.5f) * timelineWidth;

        var markerRect = markerObj.GetComponent<RectTransform>();
        markerRect.anchoredPosition = new Vector2(xPos, 0);

        // Store reference
        var markerData = markerObj.AddComponent<TimelineMarkerData>();
        markerData.EventIndex = timelineEvents.IndexOf(te);

        markerObjects.Add(markerObj);
    }

    private void ClearMarkers()
    {
        foreach (var marker in markerObjects)
        {
            if (marker != null)
            {
                Destroy(marker);
            }
        }
        markerObjects.Clear();
    }

    #endregion

    #region Scrubbing

    private void HandleScrubbing()
    {
        // VR interaction
        if (GestureRecognizer.Instance != null && GestureRecognizer.Instance.IsPointing)
        {
            Ray pointRay = GestureRecognizer.Instance.GetPointingRay();

            if (Physics.Raycast(pointRay, out RaycastHit hit, 5f))
            {
                // Check if hit scrub handle
                if (hit.transform == scrubHandle)
                {
                    var handState = HandTrackingState.Instance;
                    if (handState != null && (handState.Left.IsPinching || handState.Right.IsPinching))
                    {
                        isDragging = true;
                    }
                }

                // Check if hit a marker
                var markerData = hit.collider.GetComponent<TimelineMarkerData>();
                if (markerData != null)
                {
                    SelectEvent(markerData.EventIndex);
                }
            }

            if (isDragging)
            {
                UpdateScrubPosition(pointRay);
            }
        }
        else
        {
            isDragging = false;
        }

        // Update scrub handle position
        UpdateScrubHandlePosition();
    }

    private void UpdateScrubPosition(Ray ray)
    {
        // Project ray onto timeline plane
        Plane timelinePlane = new Plane(timelineContainer.forward, timelineContainer.position);

        if (timelinePlane.Raycast(ray, out float distance))
        {
            Vector3 hitPoint = ray.GetPoint(distance);
            Vector3 localPoint = timelineContainer.InverseTransformPoint(hitPoint);

            // Convert to time
            float normalizedX = (localPoint.x / timelineWidth) + 0.5f;
            currentTime = Mathf.Clamp(normalizedX * totalDuration, 0, totalDuration);
        }
    }

    private void UpdateScrubHandlePosition()
    {
        if (scrubHandle != null)
        {
            float normalizedTime = currentTime / totalDuration;
            float xPos = (normalizedTime - 0.5f) * timelineWidth;
            scrubHandle.anchoredPosition = new Vector2(xPos, 0);
        }
    }

    private void UpdateTimeLabel()
    {
        if (timeLabel != null)
        {
            int minutes = Mathf.FloorToInt(currentTime / 60f);
            int seconds = Mathf.FloorToInt(currentTime % 60f);
            timeLabel.text = $"{minutes}:{seconds:00}";
        }
    }

    #endregion

    #region Event Selection

    /// <summary>
    /// Selects an event and shows its description.
    /// </summary>
    public void SelectEvent(int index)
    {
        if (index < 0 || index >= timelineEvents.Count)
        {
            selectedEventIndex = -1;
            if (eventDescriptionPanel != null)
            {
                eventDescriptionPanel.SetActive(false);
            }
            return;
        }

        selectedEventIndex = index;
        var te = timelineEvents[index];

        // Update scrub position
        currentTime = te.Timestamp;

        // Show description
        if (eventDescriptionPanel != null && eventDescriptionText != null)
        {
            eventDescriptionPanel.SetActive(true);
            eventDescriptionText.text = te.Description;

            // Position description near marker
            float normalizedTime = te.Timestamp / totalDuration;
            float xPos = (normalizedTime - 0.5f) * timelineWidth;

            var descRect = eventDescriptionPanel.GetComponent<RectTransform>();
            descRect.anchoredPosition = new Vector2(
                Mathf.Clamp(xPos, -timelineWidth * 0.3f, timelineWidth * 0.3f),
                timelineHeight * 0.5f
            );
        }
    }

    /// <summary>
    /// Clears the current selection.
    /// </summary>
    public void ClearSelection()
    {
        selectedEventIndex = -1;
        if (eventDescriptionPanel != null)
        {
            eventDescriptionPanel.SetActive(false);
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Sets the scrub position to a specific time.
    /// </summary>
    public void SetTime(float time)
    {
        currentTime = Mathf.Clamp(time, 0, totalDuration);
    }

    /// <summary>
    /// Gets the currently selected event.
    /// </summary>
    public PlayerEvent GetSelectedEvent()
    {
        if (selectedEventIndex >= 0 && selectedEventIndex < timelineEvents.Count)
        {
            return timelineEvents[selectedEventIndex].SourceEvent;
        }
        return default;
    }

    /// <summary>
    /// Gets count of events at or near a specific time.
    /// </summary>
    public int GetEventCountAtTime(float time, float tolerance = 1f)
    {
        return timelineEvents.Count(e =>
            Mathf.Abs(e.Timestamp - time) <= tolerance
        );
    }

    public float CurrentTime => currentTime;
    public float TotalDuration => totalDuration;
    public int EventCount => timelineEvents.Count;

    #endregion
}

/// <summary>
/// Helper component attached to timeline markers.
/// </summary>
public class TimelineMarkerData : MonoBehaviour
{
    public int EventIndex;
}
