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
    [SerializeField] private float panelDistance = 1.2f;
    [SerializeField] private float panelHeight = -0.2f; // Below eye level
    [SerializeField] private float lazyFollowSpeed = 2f;
    [SerializeField] private float followAngleThreshold = 90f;

    [Header("Visual Settings")]
    [SerializeField] private Color askColor = new Color(0.3f, 0.7f, 1f);
    [SerializeField] private Color tellColor = new Color(1f, 0.7f, 0.3f);
    [SerializeField] private Color escalatedColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private Color crisisColor = new Color(0.5f, 1f, 0.5f); // Green for de-escalation
    [SerializeField] private Color interventionColor = new Color(1f, 0.5f, 1f); // Purple for intervention
    [SerializeField] private Color headerColor = new Color(0.2f, 0.8f, 0.2f); // Green for header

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
    private GameObject headerObject;
    private GameObject backgroundPanel;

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
            new PhraseData { Id = "qual_nomoney", DisplayText = "I don't have any money.", Phase = VerbalPhase.QualifiedCooperation },

            // Escalated
            new PhraseData { Id = "esc_backup", DisplayText = "I said back up! Now!", Phase = VerbalPhase.Escalated },
            new PhraseData { Id = "esc_nocloser", DisplayText = "Do not come any closer!", Phase = VerbalPhase.Escalated }
        };

        // Crisis De-Escalation phrases
        phraseDatabase[VerbalContext.CrisisDeEscalation] = new List<PhraseData>
        {
            new PhraseData { Id = "crisis_okay", DisplayText = "Hey, are you doing okay?", Phase = VerbalPhase.CrisisDeEscalation },
            new PhraseData { Id = "crisis_need", DisplayText = "Do you need something?", Phase = VerbalPhase.CrisisDeEscalation },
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

        // Clear header and background
        if (headerObject != null)
            Destroy(headerObject);
        if (backgroundPanel != null)
            Destroy(backgroundPanel);

        // Create new panels
        if (phraseDatabase.TryGetValue(currentContext, out var phrases))
        {
            // Create header first
            CreateHeader();

            // Calculate total height for background (tight spacing - 1/4 of original)
            float lineSpacing = 0.09f; // 1/4 of 0.35f
            float totalHeight = 0.15f + (phrases.Count * lineSpacing);

            // Create semi-transparent background
            CreateBackground(totalHeight, phrases.Count);

            // Create phrase panels
            float yOffset = -0.12f; // Start below header
            foreach (var phrase in phrases)
            {
                CreatePanel(phrase, yOffset);
                visiblePhrases.Add(phrase.DisplayText);
                yOffset -= lineSpacing; // Tight vertical spacing (1/4 of original)
            }
        }
    }

    /// <summary>
    /// Creates the header caption.
    /// </summary>
    private void CreateHeader()
    {
        headerObject = new GameObject("VoiceRecognitionHeader");
        headerObject.transform.SetParent(panelContainer, false);
        headerObject.transform.localPosition = new Vector3(0, 0.08f, 0);
        headerObject.transform.localRotation = Quaternion.identity;
        headerObject.transform.localScale = Vector3.one * 0.008f;

        // Try to use TextMeshPro, fallback to TextMesh
        var tmpComponent = headerObject.AddComponent<TextMeshPro>();
        if (tmpComponent != null)
        {
            tmpComponent.text = "VOICE RECOGNITION ENABLED\nSay Any Of These Phrases:";
            tmpComponent.fontSize = 16; // 4x larger (was 4)
            tmpComponent.alignment = TextAlignmentOptions.Center;
            tmpComponent.color = headerColor;
            tmpComponent.fontStyle = FontStyles.Bold;
            tmpComponent.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        }
        else
        {
            var textMesh = headerObject.AddComponent<TextMesh>();
            textMesh.text = "VOICE RECOGNITION ENABLED\nSay Any Of These Phrases:";
            textMesh.fontSize = 128; // 4x larger (was 32)
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = headerColor;
            textMesh.fontStyle = FontStyle.Bold;
        }
    }

    /// <summary>
    /// Creates a semi-transparent background panel.
    /// </summary>
    private void CreateBackground(float height, int phraseCount)
    {
        backgroundPanel = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backgroundPanel.name = "PanelBackground";
        backgroundPanel.transform.SetParent(panelContainer, false);
        backgroundPanel.transform.localPosition = new Vector3(0, -height / 2 + 0.15f, 0.01f);
        backgroundPanel.transform.localRotation = Quaternion.identity;
        backgroundPanel.transform.localScale = new Vector3(2.0f, height + 0.3f, 1f); // 4x wider for larger text

        // Remove collider
        var collider = backgroundPanel.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        // Create semi-transparent material
        var renderer = backgroundPanel.GetComponent<Renderer>();
        Material bgMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        bgMaterial.SetFloat("_Surface", 1); // Transparent
        bgMaterial.SetFloat("_Blend", 0); // Alpha blend
        bgMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        bgMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        bgMaterial.SetInt("_ZWrite", 0);
        bgMaterial.DisableKeyword("_ALPHATEST_ON");
        bgMaterial.EnableKeyword("_ALPHABLEND_ON");
        bgMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        bgMaterial.renderQueue = 3000;
        bgMaterial.color = new Color(0.1f, 0.1f, 0.15f, 0.85f); // Dark semi-transparent
        renderer.material = bgMaterial;
    }

    private void CreatePanel(PhraseData phrase, float yOffset)
    {
        // Create panel with TextMeshPro for better VR readability
        GameObject panelObj = new GameObject(phrase.Id);
        panelObj.transform.SetParent(panelContainer, false);
        panelObj.transform.localPosition = new Vector3(0, yOffset, 0);
        panelObj.transform.localRotation = Quaternion.identity;
        panelObj.transform.localScale = Vector3.one * 0.008f;

        // Color based on phase
        Color phraseColor = phrase.Phase switch
        {
            VerbalPhase.Ask => askColor,
            VerbalPhase.Tell => tellColor,
            VerbalPhase.Escalated => escalatedColor,
            VerbalPhase.CrisisDeEscalation => crisisColor,
            VerbalPhase.Intervention => interventionColor,
            VerbalPhase.BystanderSupport => askColor,
            VerbalPhase.QualifiedCooperation => Color.yellow,
            _ => Color.white
        };

        // Try TextMeshPro first for better rendering
        var tmpText = panelObj.AddComponent<TextMeshPro>();
        if (tmpText != null)
        {
            tmpText.text = $"\"{phrase.DisplayText}\"";
            tmpText.fontSize = 14f; // 4x larger (was 3.5f)
            tmpText.alignment = TextAlignmentOptions.Center;
            tmpText.color = phraseColor;
            tmpText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        }
        else
        {
            var textMesh = panelObj.AddComponent<TextMesh>();
            textMesh.text = $"\"{phrase.DisplayText}\"";
            textMesh.fontSize = 96; // 4x larger (was 24)
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = phraseColor;
        }

        // Add interaction component
        var panel = panelObj.AddComponent<VerbalPanel>();
        panel.PhraseData = phrase;

        // Add collider for pointing interaction
        var collider = panelObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(phrase.DisplayText.Length * 8f, 15f, 1f);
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
        // Change context based on scenario state and show panels
        switch (e.NewState)
        {
            case ScenarioState.Phase1_SocialViolence:
                SetContext(VerbalContext.CrisisDeEscalation);
                ShowPanels();
                Debug.Log("[VerbalPlaylist] Showing Crisis De-Escalation phrases for Phase 1");
                break;

            case ScenarioState.Phase2_CriminalEntry:
            case ScenarioState.Phase2_Approach:
            case ScenarioState.Phase2_Interview:
                SetContext(VerbalContext.Intervention);
                ShowPanels();
                Debug.Log("[VerbalPlaylist] Showing Intervention phrases for Phase 2");
                break;

            case ScenarioState.PostIncident:
                SetContext(VerbalContext.BystanderSupport);
                ShowPanels();
                Debug.Log("[VerbalPlaylist] Showing Bystander Support phrases for Post-Incident");
                break;

            case ScenarioState.Debrief:
            case ScenarioState.None:
                HidePanels();
                break;

            default:
                SetContext(VerbalContext.GeneralMUC);
                // Keep panels hidden during non-verbal phases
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
