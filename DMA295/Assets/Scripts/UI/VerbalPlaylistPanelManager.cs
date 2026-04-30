using UnityEngine;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Manages the floating verbal phrase panels.
///
/// Per TDD Section 7.2:
/// "The Verbal Playlist Panel Manager controls the floating text panels
/// that display available verbal phrases. Panels are organized by phase
/// (Ask, Tell, Qualified Cooperation, Escalated Command) and by scenario context."
/// </summary>
public class VerbalPlaylistPanelManager : MonoBehaviour
{
    public static VerbalPlaylistPanelManager Instance { get; private set; }

    [Header("Panel Settings")]
    [SerializeField] private float panelDistance = 0.8f;
    [SerializeField] private float panelHeight = -0.3f; // Below eye level
    [SerializeField] private float lazyFollowSpeed = 2f;
    [SerializeField] private float followAngleThreshold = 90f;

    [Header("Visual Settings")]
    [SerializeField] private Color askColor = new Color(0.3f, 0.7f, 1f);
    [SerializeField] private Color tellColor = new Color(1f, 0.7f, 0.3f);
    [SerializeField] private Color escalatedColor = new Color(1f, 0.3f, 0.3f);

    [Header("Current Context")]
    [SerializeField] private VerbalContext currentContext = VerbalContext.GeneralMUC;
    [SerializeField] private List<string> visiblePhrases = new List<string>();

    [Header("References")]
    [SerializeField] private GameObject panelPrefab;
    [SerializeField] private Transform panelContainer;

    // Active panels
    private List<VerbalPanel> activePanels = new List<VerbalPanel>();
    private Vector3 targetPosition;
    private Transform playerHead;

    // Phrase database
    private Dictionary<VerbalContext, List<PhraseData>> phraseDatabase = new Dictionary<VerbalContext, List<PhraseData>>();

    public enum VerbalContext
    {
        GeneralMUC,
        CrisisDeEscalation,
        Intervention,
        BystanderSupport
    }

    [System.Serializable]
    public class PhraseData
    {
        public string Id;
        public string DisplayText;
        public VerbalPhase Phase;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializePhraseDatabase();
    }

    private void Start()
    {
        playerHead = HandTrackingState.Instance?.HeadTransform;
        if (playerHead == null)
            playerHead = Camera.main?.transform;

        // Create panel container
        if (panelContainer == null)
        {
            GameObject container = new GameObject("VerbalPanelContainer");
            panelContainer = container.transform;
        }

        // Hide by default - shown when needed
        panelContainer.gameObject.SetActive(false);

        // Subscribe to scenario events
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void InitializePhraseDatabase()
    {
        // General MUC phrases
        phraseDatabase[VerbalContext.GeneralMUC] = new List<PhraseData>
        {
            // Ask phase
            new PhraseData { Id = "ask_holdup", DisplayText = "Hey, can you hold up right there?", Phase = VerbalPhase.Ask },
            new PhraseData { Id = "ask_imgood", DisplayText = "I'm good, thanks.", Phase = VerbalPhase.Ask },
            new PhraseData { Id = "ask_space", DisplayText = "Could you give me some space?", Phase = VerbalPhase.Ask },

            // Tell phase
            new PhraseData { Id = "tell_stop", DisplayText = "Stop right there!", Phase = VerbalPhase.Tell },
            new PhraseData { Id = "tell_backup", DisplayText = "Back up!", Phase = VerbalPhase.Tell },
            new PhraseData { Id = "tell_stayaway", DisplayText = "Stay away from me!", Phase = VerbalPhase.Tell },

            // Qualified Cooperation
            new PhraseData { Id = "qual_talk", DisplayText = "I can talk if you stay over there.", Phase = VerbalPhase.QualifiedCooperation },
            new PhraseData { Id = "qual_help", DisplayText = "I want to help, but stay where you are.", Phase = VerbalPhase.QualifiedCooperation },

            // Escalated
            new PhraseData { Id = "esc_backup", DisplayText = "I said back up! Now!", Phase = VerbalPhase.Escalated },
            new PhraseData { Id = "esc_nocloser", DisplayText = "Do not come any closer!", Phase = VerbalPhase.Escalated }
        };

        // Crisis De-Escalation phrases
        phraseDatabase[VerbalContext.CrisisDeEscalation] = new List<PhraseData>
        {
            new PhraseData { Id = "crisis_okay", DisplayText = "Hey, are you doing okay?", Phase = VerbalPhase.CrisisDeEscalation },
            new PhraseData { Id = "crisis_need", DisplayText = "Do you need something?", Phase = VerbalPhase.CrisisDeEscalation },
            new PhraseData { Id = "crisis_nomoney", DisplayText = "I don't have any money.", Phase = VerbalPhase.QualifiedCooperation },
            new PhraseData { Id = "crisis_busstop", DisplayText = "Excuse me, is this the stop for the 242?", Phase = VerbalPhase.CrisisDeEscalation }
        };

        // Intervention phrases
        phraseDatabase[VerbalContext.Intervention] = new List<PhraseData>
        {
            new PhraseData { Id = "int_stepaway", DisplayText = "Hey! Step away from her!", Phase = VerbalPhase.Intervention },
            new PhraseData { Id = "int_leavealone", DisplayText = "Leave her alone!", Phase = VerbalPhase.Intervention },
            new PhraseData { Id = "int_seeyou", DisplayText = "I see what you're doing. Back away.", Phase = VerbalPhase.Intervention }
        };

        // Bystander Support phrases
        phraseDatabase[VerbalContext.BystanderSupport] = new List<PhraseData>
        {
            new PhraseData { Id = "support_okay", DisplayText = "Are you okay? Are you hurt?", Phase = VerbalPhase.BystanderSupport },
            new PhraseData { Id = "support_safe", DisplayText = "You're safe now. I'm staying with you.", Phase = VerbalPhase.BystanderSupport },
            new PhraseData { Id = "support_call", DisplayText = "Can I call someone for you?", Phase = VerbalPhase.BystanderSupport }
        };
    }

    private void Update()
    {
        UpdatePanelPositions();
    }

    private void UpdatePanelPositions()
    {
        if (playerHead == null) return;

        // Calculate target position (lazy follow)
        Vector3 forward = playerHead.forward;
        forward.y = 0;
        forward.Normalize();

        Vector3 idealPos = playerHead.position + forward * panelDistance + Vector3.up * panelHeight;

        // Check if player turned significantly
        float angle = Vector3.Angle(panelContainer.position - playerHead.position, forward);

        if (angle > followAngleThreshold)
        {
            targetPosition = idealPos;
        }

        // Smooth follow
        panelContainer.position = Vector3.Lerp(panelContainer.position, targetPosition, Time.deltaTime * lazyFollowSpeed);

        // Face player
        panelContainer.LookAt(playerHead.position);
        panelContainer.Rotate(0, 180, 0);
    }

    /// <summary>
    /// Sets the active verbal context.
    /// </summary>
    public void SetContext(VerbalContext context)
    {
        currentContext = context;
        RefreshPanels();
    }

    /// <summary>
    /// Refreshes visible panels based on current context.
    /// </summary>
    public void RefreshPanels()
    {
        // Clear existing panels
        foreach (var panel in activePanels)
        {
            if (panel != null)
                Destroy(panel.gameObject);
        }
        activePanels.Clear();
        visiblePhrases.Clear();

        // Create new panels
        if (phraseDatabase.TryGetValue(currentContext, out var phrases))
        {
            float yOffset = 0;
            foreach (var phrase in phrases)
            {
                CreatePanel(phrase, yOffset);
                visiblePhrases.Add(phrase.DisplayText);
                yOffset -= 0.08f; // Stack vertically
            }
        }
    }

    private void CreatePanel(PhraseData phrase, float yOffset)
    {
        // Simple text panel creation
        GameObject panelObj = new GameObject(phrase.Id);
        panelObj.transform.SetParent(panelContainer, false);
        panelObj.transform.localPosition = new Vector3(0, yOffset, 0);
        panelObj.transform.localRotation = Quaternion.identity;
        panelObj.transform.localScale = Vector3.one * 0.01f;

        // Add TextMeshPro if available, otherwise use simple text
        var textMesh = panelObj.AddComponent<TextMesh>();
        textMesh.text = phrase.DisplayText;
        textMesh.fontSize = 24;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;

        // Color based on phase
        textMesh.color = phrase.Phase switch
        {
            VerbalPhase.Ask => askColor,
            VerbalPhase.Tell => tellColor,
            VerbalPhase.Escalated => escalatedColor,
            _ => Color.white
        };

        // Add interaction component
        var panel = panelObj.AddComponent<VerbalPanel>();
        panel.PhraseData = phrase;

        // Add collider for pointing interaction
        var collider = panelObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(phrase.DisplayText.Length * 10f, 20f, 1f);
        collider.isTrigger = true;

        activePanels.Add(panel);
    }

    /// <summary>
    /// Called when a phrase is selected (via pointing or voice).
    /// </summary>
    public void SelectPhrase(string phraseId)
    {
        // Find phrase data
        PhraseData selectedPhrase = null;
        foreach (var context in phraseDatabase.Values)
        {
            selectedPhrase = context.Find(p => p.Id == phraseId);
            if (selectedPhrase != null)
                break;
        }

        if (selectedPhrase == null)
            return;

        // Flash the panel
        var panel = activePanels.Find(p => p.PhraseData.Id == phraseId);
        if (panel != null)
        {
            panel.Flash();
        }

        // Publish event
        EventBus.Publish(new VerbalCommandIssuedEvent
        {
            PhraseId = phraseId,
            Phase = selectedPhrase.Phase,
            Source = InputSource.Panel,
            Timestamp = Time.time
        });

        Debug.Log($"[VerbalPlaylist] Phrase selected: {selectedPhrase.DisplayText}");
    }

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        // Change context based on scenario state
        switch (e.NewState)
        {
            case ScenarioState.Phase1_SocialViolence:
                SetContext(VerbalContext.CrisisDeEscalation);
                break;

            case ScenarioState.Phase2_Approach:
                SetContext(VerbalContext.Intervention);
                break;

            case ScenarioState.PostIncident:
                SetContext(VerbalContext.BystanderSupport);
                break;

            default:
                SetContext(VerbalContext.GeneralMUC);
                break;
        }
    }

    /// <summary>
    /// Hides all panels.
    /// </summary>
    public void HidePanels()
    {
        panelContainer.gameObject.SetActive(false);
    }

    /// <summary>
    /// Shows panels.
    /// </summary>
    public void ShowPanels()
    {
        panelContainer.gameObject.SetActive(true);
    }
}

/// <summary>
/// Individual verbal phrase panel.
/// </summary>
public class VerbalPanel : MonoBehaviour
{
    public VerbalPlaylistPanelManager.PhraseData PhraseData;

    private TextMesh textMesh;
    private Color originalColor;
    private float flashTimer = 0f;

    private void Awake()
    {
        textMesh = GetComponent<TextMesh>();
        if (textMesh != null)
            originalColor = textMesh.color;
    }

    private void Update()
    {
        if (flashTimer > 0)
        {
            flashTimer -= Time.deltaTime;
            float t = flashTimer / 0.3f;
            if (textMesh != null)
            {
                textMesh.color = Color.Lerp(originalColor, Color.white, t);
            }
        }
    }

    public void Flash()
    {
        flashTimer = 0.3f;
    }

    /// <summary>
    /// Called when player points at this panel and pinches.
    /// </summary>
    public void OnSelect()
    {
        if (VerbalPlaylistPanelManager.Instance != null)
        {
            VerbalPlaylistPanelManager.Instance.SelectPhrase(PhraseData.Id);
        }
    }
}
