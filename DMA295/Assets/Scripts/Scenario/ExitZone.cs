using UnityEngine;

/// <summary>
/// Marks an area as an exit zone for Phase 3 escape objective.
/// When the player enters this zone during Phase3_Escape, the objective is complete.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ExitZone : MonoBehaviour
{
    public static ExitZone Instance { get; private set; }

    [Header("Visual Feedback")]
    [SerializeField] private bool showHighlight = true;
    [SerializeField] private Color highlightColor = new Color(0f, 1f, 0f, 0.3f);
    [SerializeField] private GameObject highlightVisual;

    [Header("State")]
    [SerializeField] private bool isActive = false;

    private Collider zoneCollider;
    private MeshRenderer highlightRenderer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        zoneCollider = GetComponent<Collider>();
        zoneCollider.isTrigger = true;

        // Create highlight visual if not assigned
        if (highlightVisual == null && showHighlight)
        {
            CreateHighlightVisual();
        }

        SetActive(false);
    }

    private void Start()
    {
        // Subscribe to scenario state changes
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void CreateHighlightVisual()
    {
        highlightVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        highlightVisual.name = "ExitHighlight";
        highlightVisual.transform.SetParent(transform);
        highlightVisual.transform.localPosition = Vector3.zero;
        highlightVisual.transform.localScale = new Vector3(3f, 0.1f, 3f); // Flat cylinder

        // Remove collider from visual
        var col = highlightVisual.GetComponent<Collider>();
        if (col != null) Destroy(col);

        // Setup material
        highlightRenderer = highlightVisual.GetComponent<MeshRenderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = highlightColor;
        mat.SetFloat("_Surface", 1); // Transparent
        mat.SetFloat("_Blend", 0);   // Alpha
        mat.renderQueue = 3000;
        highlightRenderer.material = mat;

        highlightVisual.SetActive(false);
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // ExitZone is no longer used for Phase3_Escape
        // The criminal fleeing to exit now signals phase completion
        // Keeping this code disabled in case we want to re-enable exit zone requirement later
        /*
        if (e.NewState == ScenarioState.Phase3_Escape)
        {
            SetActive(true);
            Debug.Log("[ExitZone] Activated - player must reach this zone to complete escape");
        }
        else if (e.PreviousState == ScenarioState.Phase3_Escape)
        {
            SetActive(false);
        }
        */
    }

    public void SetActive(bool active)
    {
        isActive = active;

        if (highlightVisual != null)
        {
            highlightVisual.SetActive(active);
        }

        if (active)
        {
            // Pulse animation
            StartCoroutine(PulseHighlight());
        }
    }

    private System.Collections.IEnumerator PulseHighlight()
    {
        while (isActive && highlightVisual != null && highlightRenderer != null)
        {
            float pulse = (Mathf.Sin(Time.time * 3f) + 1f) / 2f; // 0-1 pulsing
            Color c = highlightColor;
            c.a = Mathf.Lerp(0.2f, 0.5f, pulse);
            highlightRenderer.material.color = c;
            yield return null;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isActive) return;

        // Check if player entered
        if (other.CompareTag("Player") || other.GetComponentInParent<OVRCameraRig>() != null)
        {
            Debug.Log("[ExitZone] Player reached exit zone!");

            // Publish event
            EventBus.Publish(new PlayerReachedExitEvent
            {
                Timestamp = Time.time
            });

            // Signal scenario state machine
            if (ScenarioStateMachine.Instance != null)
            {
                ScenarioStateMachine.Instance.SignalStateComplete();
            }

            SetActive(false);
        }
    }
}
