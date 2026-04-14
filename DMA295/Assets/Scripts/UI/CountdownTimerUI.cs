using UnityEngine;
using TMPro;

/// <summary>
/// Displays the 5-minute countdown timer on the bus stop sign.
///
/// Per TDD Section 5.1:
/// "The 5-minute countdown timer on the bus stop sign runs independently
/// of the state machine. It is an atmospheric element that creates urgency
/// but does not rigidly trigger events."
/// </summary>
public class CountdownTimerUI : MonoBehaviour
{
    public static CountdownTimerUI Instance { get; private set; }

    [Header("Display Settings")]
    [SerializeField] private TextMesh displayText;
    [SerializeField] private TextMeshPro displayTextTMP;
    [SerializeField] private Color normalColor = new Color(1f, 0.5f, 0f);
    [SerializeField] private Color urgentColor = new Color(1f, 0.2f, 0.2f);
    [SerializeField] private float urgentThreshold = 60f; // Last minute

    [Header("Emission")]
    [SerializeField] private Renderer displayRenderer;
    [SerializeField] private float emissionIntensity = 2f;

    [Header("Current Value")]
    [SerializeField] private float displayedTime = 300f;
    [SerializeField] private bool isPulsing = false;

    private Material displayMaterial;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Cache material
        if (displayRenderer != null)
        {
            displayMaterial = displayRenderer.material;
        }
    }

    private void Start()
    {
        // Subscribe to scenario state machine
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.OnCountdownTick += OnCountdownTick;
            ScenarioStateMachine.Instance.OnCountdownComplete += OnCountdownComplete;
        }

        UpdateDisplay(300f);
    }

    private void OnDestroy()
    {
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.OnCountdownTick -= OnCountdownTick;
            ScenarioStateMachine.Instance.OnCountdownComplete -= OnCountdownComplete;
        }
    }

    private void Update()
    {
        // Pulse effect when urgent
        if (isPulsing)
        {
            float pulse = (Mathf.Sin(Time.time * 4f) + 1f) / 2f;
            Color pulseColor = Color.Lerp(urgentColor, normalColor, pulse);
            SetDisplayColor(pulseColor);
        }
    }

    private void OnCountdownTick(float remaining)
    {
        displayedTime = remaining;
        UpdateDisplay(remaining);

        // Start pulsing in last minute
        if (remaining <= urgentThreshold && !isPulsing)
        {
            isPulsing = true;
        }
    }

    private void OnCountdownComplete()
    {
        isPulsing = false;
        UpdateDisplay(0f);
        SetDisplayColor(urgentColor);
    }

    private void UpdateDisplay(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        string timeStr = $"{minutes}:{secs:00}";

        if (displayText != null)
        {
            displayText.text = timeStr;
        }

        if (displayTextTMP != null)
        {
            displayTextTMP.text = timeStr;
        }

        // Update color based on time
        if (!isPulsing)
        {
            SetDisplayColor(seconds <= urgentThreshold ? urgentColor : normalColor);
        }
    }

    private void SetDisplayColor(Color color)
    {
        if (displayText != null)
        {
            displayText.color = color;
        }

        if (displayTextTMP != null)
        {
            displayTextTMP.color = color;
        }

        if (displayMaterial != null)
        {
            displayMaterial.SetColor("_EmissionColor", color * emissionIntensity);
        }
    }

    /// <summary>
    /// Manually sets the displayed time (for testing).
    /// </summary>
    public void SetTime(float seconds)
    {
        displayedTime = seconds;
        UpdateDisplay(seconds);
    }
}
