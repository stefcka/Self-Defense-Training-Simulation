using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Manages scanning highlights during the Scanning phase.
/// Applies emissive glow and labels to objects when player gazes at them.
///
/// Per issue #61:
/// "Implement the Scanning Highlight Manager that applies a subtle emissive glow
/// and world-space label to objects/NPCs when the player scans them. Highlights
/// should pulse briefly then fade. Labels identify the object's tactical relevance."
/// </summary>
public class ScanningHighlightManager : MonoBehaviour
{
    private static ScanningHighlightManager _instance;
    public static ScanningHighlightManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<ScanningHighlightManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Gaze Settings")]
    [SerializeField] private float gazeDistance = 20f;
    [SerializeField] private float gazeActivationTime = 0.5f; // Time to gaze before activation
    [SerializeField] private LayerMask scanLayerMask = -1;

    [Header("Highlight Settings")]
    [SerializeField] private float pulseDuration = 2f;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private Color highlightColor = new Color(0.5f, 0.8f, 1f); // Light blue
    [SerializeField] private float maxEmissionIntensity = 2f;

    [Header("Label Settings")]
    [SerializeField] private float labelDistance = 0.5f; // Above object
    [SerializeField] private float labelScale = 0.001f;
    [SerializeField] private GameObject labelPrefab;

    [Header("State")]
    [SerializeField] private bool isActive = false;
    [SerializeField] private int highlightedCount = 0;

    // Currently gazed object
    private GameObject currentGazeTarget = null;
    private float currentGazeTime = 0f;

    // Highlighted objects
    private Dictionary<GameObject, HighlightData> highlightedObjects = new Dictionary<GameObject, HighlightData>();
    private List<GameObject> objectsToRemove = new List<GameObject>();

    // Player reference
    private Transform playerHead;

    private class HighlightData
    {
        public Renderer Renderer;
        public Material OriginalMaterial;
        public Material HighlightMaterial;
        public GameObject Label;
        public float Timer;
        public HighlightPhase Phase;
        public Color OriginalEmission;
    }

    private enum HighlightPhase
    {
        PulseUp,
        PulseDown,
        Fading,
        Complete
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    private void Start()
    {
        playerHead = HandTrackingState.Instance?.HeadTransform;
        if (playerHead == null)
            playerHead = Camera.main?.transform;

        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        ClearAllHighlights();
    }

    private void Update()
    {
        if (!isActive) return;

        UpdateGazeDetection();
        UpdateHighlights();
    }

    #region Gaze Detection

    private void UpdateGazeDetection()
    {
        if (playerHead == null) return;

        Ray gazeRay = new Ray(playerHead.position, playerHead.forward);

        if (Physics.Raycast(gazeRay, out RaycastHit hit, gazeDistance, scanLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;

            // Check if object has scan highlight data
            var highlightData = hitObject.GetComponent<ScanHighlightData>();
            if (highlightData == null)
            {
                // Check parent
                highlightData = hitObject.GetComponentInParent<ScanHighlightData>();
                if (highlightData != null)
                {
                    hitObject = highlightData.gameObject;
                }
            }

            if (highlightData != null && !highlightedObjects.ContainsKey(hitObject))
            {
                if (currentGazeTarget == hitObject)
                {
                    currentGazeTime += Time.deltaTime;

                    if (currentGazeTime >= gazeActivationTime)
                    {
                        ActivateHighlight(hitObject, highlightData);
                        currentGazeTarget = null;
                        currentGazeTime = 0f;
                    }
                }
                else
                {
                    currentGazeTarget = hitObject;
                    currentGazeTime = 0f;
                }
            }
        }
        else
        {
            currentGazeTarget = null;
            currentGazeTime = 0f;
        }
    }

    #endregion

    #region Highlight Management

    private void ActivateHighlight(GameObject obj, ScanHighlightData data)
    {
        var renderer = obj.GetComponent<Renderer>();
        if (renderer == null)
        {
            renderer = obj.GetComponentInChildren<Renderer>();
        }

        if (renderer == null) return;

        // Create highlight data
        var highlight = new HighlightData
        {
            Renderer = renderer,
            OriginalMaterial = renderer.material,
            Timer = 0f,
            Phase = HighlightPhase.PulseUp
        };

        // Store original emission
        if (highlight.OriginalMaterial.HasProperty("_EmissionColor"))
        {
            highlight.OriginalEmission = highlight.OriginalMaterial.GetColor("_EmissionColor");
        }
        else
        {
            highlight.OriginalEmission = Color.black;
        }

        // Create highlight material (clone to avoid modifying original)
        highlight.HighlightMaterial = new Material(highlight.OriginalMaterial);
        highlight.HighlightMaterial.EnableKeyword("_EMISSION");
        renderer.material = highlight.HighlightMaterial;

        // Create label with tactical relevance
        highlight.Label = CreateLabel(obj, data.Label, data.TacticalRelevance);

        highlightedObjects[obj] = highlight;
        highlightedCount = highlightedObjects.Count;

        // Log the scan event
        EventBus.Publish(new ScanningHighlightEvent
        {
            ObjectName = obj.name,
            Label = data.Label,
            TacticalRelevance = data.TacticalRelevance
        });

        Debug.Log($"[ScanningHighlight] Highlighted: {obj.name} - {data.Label}");
    }

    private GameObject CreateLabel(GameObject targetObj, string labelText, string tacticalRelevance = "")
    {
        GameObject labelObj;

        if (labelPrefab != null)
        {
            labelObj = Instantiate(labelPrefab);
        }
        else
        {
            // Create simple label
            labelObj = new GameObject("ScanLabel");

            var canvas = labelObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            labelObj.transform.localScale = Vector3.one * labelScale;

            // Calculate sizes based on whether we have tactical relevance
            bool hasTactical = !string.IsNullOrEmpty(tacticalRelevance);
            float totalHeight = hasTactical ? 120f : 60f;

            // Main label text
            var textObj = new GameObject("Text");
            textObj.transform.SetParent(labelObj.transform, false);

            var text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = labelText;
            text.fontSize = 36;
            text.alignment = TextAlignmentOptions.Center;
            text.color = highlightColor;
            text.fontStyle = FontStyles.Bold;

            var rect = textObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(500, 50);
            rect.anchoredPosition = hasTactical ? new Vector2(0, 30) : Vector2.zero;

            // Add tactical relevance text if provided
            if (hasTactical)
            {
                var tacticalObj = new GameObject("TacticalRelevance");
                tacticalObj.transform.SetParent(labelObj.transform, false);

                var tacticalText = tacticalObj.AddComponent<TextMeshProUGUI>();
                tacticalText.text = tacticalRelevance;
                tacticalText.fontSize = 24;
                tacticalText.alignment = TextAlignmentOptions.Center;
                tacticalText.color = new Color(0.8f, 0.8f, 0.8f); // Light gray
                tacticalText.fontStyle = FontStyles.Italic;

                var tacticalRect = tacticalObj.GetComponent<RectTransform>();
                tacticalRect.sizeDelta = new Vector2(500, 40);
                tacticalRect.anchoredPosition = new Vector2(0, -25);
            }

            // Add background
            var bgObj = new GameObject("Background");
            bgObj.transform.SetParent(labelObj.transform, false);
            bgObj.transform.SetAsFirstSibling();

            var bgImage = bgObj.AddComponent<Image>();
            bgImage.color = new Color(0, 0, 0, 0.6f);

            var bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.sizeDelta = new Vector2(520, totalHeight + 10);
        }

        // Position above object
        Bounds bounds = GetObjectBounds(targetObj);
        labelObj.transform.position = bounds.center + Vector3.up * (bounds.extents.y + labelDistance);

        return labelObj;
    }

    private Bounds GetObjectBounds(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(obj.transform.position, Vector3.one);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    private void UpdateHighlights()
    {
        objectsToRemove.Clear();

        foreach (var kvp in highlightedObjects)
        {
            var highlight = kvp.Value;
            highlight.Timer += Time.deltaTime;

            // Update label to face player
            if (highlight.Label != null && playerHead != null)
            {
                highlight.Label.transform.LookAt(playerHead.position);
                highlight.Label.transform.Rotate(0, 180, 0);
            }

            // Update emission based on phase
            float emission = 0f;

            switch (highlight.Phase)
            {
                case HighlightPhase.PulseUp:
                    emission = Mathf.Lerp(0, maxEmissionIntensity, highlight.Timer / (pulseDuration * 0.5f));
                    if (highlight.Timer >= pulseDuration * 0.5f)
                    {
                        highlight.Timer = 0f;
                        highlight.Phase = HighlightPhase.PulseDown;
                    }
                    break;

                case HighlightPhase.PulseDown:
                    emission = Mathf.Lerp(maxEmissionIntensity, maxEmissionIntensity * 0.3f, highlight.Timer / (pulseDuration * 0.5f));
                    if (highlight.Timer >= pulseDuration * 0.5f)
                    {
                        highlight.Timer = 0f;
                        highlight.Phase = HighlightPhase.Fading;
                    }
                    break;

                case HighlightPhase.Fading:
                    emission = Mathf.Lerp(maxEmissionIntensity * 0.3f, 0f, highlight.Timer / fadeDuration);

                    // Fade label too
                    if (highlight.Label != null)
                    {
                        var texts = highlight.Label.GetComponentsInChildren<TextMeshProUGUI>();
                        var images = highlight.Label.GetComponentsInChildren<Image>();
                        float alpha = 1f - (highlight.Timer / fadeDuration);

                        foreach (var text in texts)
                        {
                            var c = text.color;
                            c.a = alpha;
                            text.color = c;
                        }

                        foreach (var img in images)
                        {
                            var c = img.color;
                            c.a = alpha * 0.6f;
                            img.color = c;
                        }
                    }

                    if (highlight.Timer >= fadeDuration)
                    {
                        highlight.Phase = HighlightPhase.Complete;
                        objectsToRemove.Add(kvp.Key);
                    }
                    break;
            }

            // Apply emission
            if (highlight.HighlightMaterial != null)
            {
                Color emissionColor = highlightColor * emission;
                highlight.HighlightMaterial.SetColor("_EmissionColor", emissionColor);
            }
        }

        // Remove completed highlights
        foreach (var obj in objectsToRemove)
        {
            RemoveHighlight(obj);
        }

        highlightedCount = highlightedObjects.Count;
    }

    private void RemoveHighlight(GameObject obj)
    {
        if (!highlightedObjects.TryGetValue(obj, out var highlight))
            return;

        // Restore original material
        if (highlight.Renderer != null && highlight.OriginalMaterial != null)
        {
            highlight.Renderer.material = highlight.OriginalMaterial;
        }

        // Destroy highlight material
        if (highlight.HighlightMaterial != null)
        {
            Destroy(highlight.HighlightMaterial);
        }

        // Destroy label
        if (highlight.Label != null)
        {
            Destroy(highlight.Label);
        }

        highlightedObjects.Remove(obj);
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Activates the scanning highlight system.
    /// </summary>
    public void Activate()
    {
        isActive = true;
        Debug.Log("[ScanningHighlight] Activated.");
    }

    /// <summary>
    /// Deactivates the scanning highlight system and clears all highlights.
    /// </summary>
    public void Deactivate()
    {
        isActive = false;
        ClearAllHighlights();
        Debug.Log("[ScanningHighlight] Deactivated.");
    }

    /// <summary>
    /// Clears all current highlights immediately.
    /// </summary>
    public void ClearAllHighlights()
    {
        var objects = new List<GameObject>(highlightedObjects.Keys);
        foreach (var obj in objects)
        {
            RemoveHighlight(obj);
        }
        highlightedObjects.Clear();
        highlightedCount = 0;
    }

    /// <summary>
    /// Manually triggers a highlight on a specific object.
    /// </summary>
    public void HighlightObject(GameObject obj)
    {
        var data = obj.GetComponent<ScanHighlightData>();
        if (data != null && !highlightedObjects.ContainsKey(obj))
        {
            ActivateHighlight(obj, data);
        }
    }

    /// <summary>
    /// Marks an object as scanned (removes highlight).
    /// </summary>
    public void MarkAsScanned(GameObject obj)
    {
        if (obj != null && highlightedObjects.ContainsKey(obj))
        {
            RemoveHighlight(obj);
        }
    }

    /// <summary>
    /// Marks an object as scanned by its ScanHighlightData component.
    /// </summary>
    public void MarkAsScanned(ScanHighlightData data)
    {
        if (data != null)
        {
            MarkAsScanned(data.gameObject);
        }
    }

    #endregion

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        if (e.NewState == ScenarioState.Scanning)
        {
            Activate();
        }
        else if (e.PreviousState == ScenarioState.Scanning)
        {
            Deactivate();
        }
    }

    #endregion
}

/// <summary>
/// Event published when an object is highlighted during scanning.
/// </summary>
public struct ScanningHighlightEvent
{
    public string ObjectName;
    public string Label;
    public string TacticalRelevance;
}
