using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Unified system for all instructional pauses in the scenario.
/// Handles intro screens (state transitions), tutorial slides, and post-event followups.
/// Uses InstructionPanel as the display component.
/// </summary>
public class InstructionalPauseManager : MonoBehaviour
{
    private static InstructionalPauseManager _instance;
    public static InstructionalPauseManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<InstructionalPauseManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Settings")]
    [SerializeField] private bool pausesEnabled = true;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    [Header("State")]
    [SerializeField] private bool isPaused = false;
    [SerializeField] private string currentPauseId = "";

    // Pause definitions
    private Dictionary<string, InstructionalPause> pauseDefinitions = new Dictionary<string, InstructionalPause>();
    private HashSet<string> triggeredPauses = new HashSet<string>();

    // Events
    public event System.Action<string> OnPauseTriggered;
    public event System.Action<string> OnPauseResumed;

    [System.Serializable]
    public class InstructionalPause
    {
        public string Id;
        public string Title;
        [TextArea(3, 10)]
        public string Content;
        public string Tip;
        public AudioClip NarrationClip;
        public ScenarioState TriggerState;
        public string TriggerEvent;
        public bool CanSkip;
        public bool FreezeTime; // If true, freeze time until resumed
        public string NextPauseId; // ID of next pause in sequence (triggered by "next slide")
        public PausePhase Phase; // Tutorial, Start, or Followup
        public bool AdvancesStateMachine; // If true, advances state machine when dismissed
        public bool RequiresFencePosition; // If true, requires fence position hold before dismissal
        public float RequiredFenceHoldTime = 3f; // How long to hold fence position
    }

    public enum PausePhase
    {
        Intro,      // Scenario intro - advances state machine when dismissed
        Tutorial,   // Teaching content - say "next slide" to continue
        Start,      // Ready to begin - say "start scenario" to continue
        Followup,   // Post-event reflection
        GameEnd     // End of game - say "restart" to try again
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        InitializePauseDefinitions();
    }

    private void Start()
    {
        pausesEnabled = PlayerPrefs.GetInt("InstructionalPausesEnabled", 1) == 1;

        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<NPCStateChangedEvent>(OnNPCStateChanged);
        EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);

        // Setup audio source if not assigned
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 2f; // 2x louder for narrator
        }
        else
        {
            // Ensure existing audio source is loud enough
            audioSource.volume = Mathf.Max(audioSource.volume, 2f);
        }
        // Narration should play even when AudioListener is paused (during time freeze)
        audioSource.ignoreListenerPause = true;

        Debug.Log("[InstructionalPause] Started and subscribed to events");
    }

    // Note: Input handling for tutorial pauses is now done by InstructionPanel
    // which handles both voice commands and controller buttons

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<NPCStateChangedEvent>(OnNPCStateChanged);
        EventBus.Unsubscribe<VoicePhraseRecognizedEvent>(OnVoicePhraseRecognized);
    }

    private void OnVoicePhraseRecognized(VoicePhraseRecognizedEvent e)
    {
        // Note: "start scenario" is handled by InstructionPanel's keyword detection,
        // which properly calls DismissPanel() and triggers OnPauseDismissed().
        // We don't handle it here to avoid bypassing the callback chain.
        Debug.Log($"[InstructionalPause] Voice phrase: '{e.Phrase}'");
    }

    #region Pause Definitions

    private void InitializePauseDefinitions()
    {
        // Load narration audio clips from Resources
        var narrationClips = LoadNarrationClips();

        // Pauses are defined in scenario order:
        // Arrival → Scanning → PedestrianInstructions → Pedestrian →
        // Phase1Instructions → Phase1 → Phase2Instructions → Phase2 → PostIncident

        // =====================================================================
        // 1. ARRIVAL STATE
        //    arrival_intro → scanning_tutorial → scanning_start → advances to Scanning
        // =====================================================================

        AddPauseDefinition(new InstructionalPause
        {
            Id = "arrival_intro",
            NarrationClip = narrationClips.GetValueOrDefault("arrival_intro"),
            Title = "Welcome to StandGuard VR",
            Content = "You've just arrived at a bus stop to wait for your ride.\n\n" +
                      "In this training, you'll practice situational awareness and de-escalation techniques.\n\n",
                      //"SKIP OPTIONS:\n" +
                      //"Say 'skip scenario' to skip to Phase 2 (Verbal Defense)\n" +
                      //"Say 'skip phase three' to skip to Phase 3 (Physical Defense)",
            Tip = "Say 'next slide' to continue.",
            TriggerState = ScenarioState.Arrival,
            Phase = PausePhase.Tutorial,
            NextPauseId = "scanning_start",
            AdvancesStateMachine = true, // If user skips with "start scenario", advance state
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "scanning_tutorial",
            NarrationClip = narrationClips.GetValueOrDefault("scanning_tutorial"),
            Title = "Cooper Color Code",
            Content = "Your awareness level determines your readiness:\n\n" +
                      "WHITE = Unaware, looking at your phone (dangerous)\n" +
                      "YELLOW = Scanning and alert (ideal baseline)\n" +
                      "ORANGE = Specific threat identified\n" +
                      "RED = Fight or flight activated",
            Tip = "Stay ALERT, stay in YELLOW.",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Tutorial,
            NextPauseId = "scanning_start",
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "scanning_start",
            NarrationClip = narrationClips.GetValueOrDefault("scanning_start"),
            Title = "Lifeguard Scan",
            Content = "Do a 360-degree scan in 3 seconds - like a lifeguard scanning a pool.\n\n" +
                      //"Establish a BASELINE of normal activity, then watch for ANOMALIES.\n\n" +
                      "Look for: exits, cover, witnesses, and anyone acting unusually.",
            Tip = "Do a 3 second 360-degree scan",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Start,
            AdvancesStateMachine = true, // Advances to Scanning state
            FreezeTime = true,
            CanSkip = true
        });

        // =====================================================================
        // 2. PEDESTRIAN INSTRUCTIONS STATE
        //    pedestrian_review → pedestrian_intro → pedestrian_tutorial → pedestrian_start → advances to Pedestrian
        // =====================================================================

        AddPauseDefinition(new InstructionalPause
        {
            Id = "pedestrian_review",
            NarrationClip = narrationClips.GetValueOrDefault("pedestrian_review"),
            Title = "Scanning Complete",
            Content = "Situational awareness is about noticing changes early, before they become threats.",
            Tip = "Scan often. Patterns matter.",


            TriggerState = ScenarioState.PedestrianInstructions,
            Phase = PausePhase.Tutorial,
            NextPauseId = "pedestrian_intro",
            AdvancesStateMachine = true,
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "pedestrian_intro",
            NarrationClip = narrationClips.GetValueOrDefault("pedestrian_intro"),
            Title = "Reactionary Gap",
            Content = "The colored rings show distance zones:\n\n" +
                      "<color=green>• (6-10 ft) = Safe conversation distance</color>\n" +
                      "<color=yellow>• (4-6 ft) = Reactionary gap - you can still respond</color>\n" +
                      "<color=red>• (under 4 ft) = Danger zone - too close for safety",
            Tip = "An average person can close 21 feet in 1.5 seconds.</color>",
            TriggerState = ScenarioState.None, // Triggered via chain from pedestrian_review
            Phase = PausePhase.Tutorial,
            NextPauseId = "pedestrian_tutorial",
            AdvancesStateMachine = true, // If user skips with "start scenario", advance state
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "pedestrian_tutorial",
            NarrationClip = narrationClips.GetValueOrDefault("pedestrian_tutorial"),
            Title = "Distance Management",
            Content = "<color=green>Maintain 6 - 10 ft from strangers.</color>\n\n" +
                      "<color=yellow> prepare to move or set boundaries inside 10 ft.</color>\n\n" +
                      "<color=red>Never let someone you don't trust closer than 4 ft.</color>",
            Tip = "Sidestep to maintain distance.",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Tutorial,
            NextPauseId = "pedestrian_start",
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "pedestrian_start",
            NarrationClip = narrationClips.GetValueOrDefault("pedestrian_start"),
            Title = "Pedestrian Approaching",
            Content = "A pedestrian is about to walk by.\n\n" +
                      "Practice maintaining awareness without staring.\n\n",
                     
                      
                      
            Tip = "Stay outside their green ring.",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Start,
            AdvancesStateMachine = true, // Advances to Pedestrian state
            FreezeTime = true,
            CanSkip = true
        });

        // =====================================================================
        // 3. PHASE 1 INSTRUCTIONS STATE
        //    phase1_review → phase1_intro → phase1_tutorial → phase1_start → advances to Phase1_SocialViolence
        // =====================================================================

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase1_review",
            NarrationClip = narrationClips.GetValueOrDefault("phase1_review"),
            Title = "Pedestrian Distance Review",
            Content = "Notice how distance changes as people move around you.\n" +
            "Your goal is to stay aware early and avoid letting strangers <color=red>closer than 10 ft</color> unexpectedly.\n\n" +
              "Small movements — like sidestepping or adjusting your path — can help maintain a safer reactionary gap.",

            Tip = "Manage distance before it becomes a problem.",

            TriggerState = ScenarioState.Phase1Instructions,
            Phase = PausePhase.Tutorial,
            NextPauseId = "phase1_intro",
            AdvancesStateMachine = true,
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase1_intro",
            NarrationClip = narrationClips.GetValueOrDefault("phase1_intro"),
            Title = "Phase 1: Social Violence",
            Content = "Someone is approaching who may need help - or may be testing boundaries.\n\n" +
                      "Use these phrases:\n\n" +
                      " <color=orange>• I don't have any money</color>\n" +
                      " <color=orange>• I don't know what time it is.</color>\n" +
                      " <color=orange>• I'm not from around here.</color>",
            Tip = "Practice verbal boundaries.",
            TriggerState = ScenarioState.None, // Triggered via chain from phase1_review
            Phase = PausePhase.Tutorial,
            NextPauseId = "phase1_start",
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase1_tutorial",
            NarrationClip = narrationClips.GetValueOrDefault("phase1_tutorial"),
            Title = "Verbal De-Escalation",
            Content = "Use the verbal playlist to intervene:\n\n" +
                      "ASK - 'Can I help you?' / 'Is everything okay?'\n" +
                      "TELL - 'Please leave her alone' / 'That's enough'\n" +
                      "QUALIFIED - 'I don't have any money' (redirect attention)",
            Tip = "Speak calmly but firmly. Give them a face-saving way to disengage.",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Tutorial,
            NextPauseId = "phase1_start",
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase1_start",
            NarrationClip = narrationClips.GetValueOrDefault("phase1_start"),
            Title = "The 21-Foot Rule",
            Content = "An attacker can cover 21 feet (6.4 meters) in about 1.5 seconds - faster than most people can react.\n\n",


            Tip = "If someone is approaching aggressively, you must already be prepared to respond.",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Start,
            AdvancesStateMachine = true, // Advances to Phase1_SocialViolence
            FreezeTime = true,
            CanSkip = true
        });

        // =====================================================================
        // 4. PHASE 2 INSTRUCTIONS STATE
        //    phase2_review → phase2_intro → phase2_tutorial → phase2_start → advances to Phase2_CriminalEntry
        // =====================================================================

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase2_review",
            NarrationClip = narrationClips.GetValueOrDefault("phase2_review"),
            Title = "Social Boundary Review",
            Content = "You gave a clear verbal response and created a boundary.\n" +
                      "Confident communication can discourage unwanted approaches before they escalate.\n\n" +
                      "The goal is not to argue or threaten — it's to stay calm, create space, and disengage safely.\n",
            Tip = "Clear boundaries + distance = more control.",
            TriggerState = ScenarioState.Phase2Instructions,
            Phase = PausePhase.Tutorial,
            NextPauseId = "phase2_tutorial",
            AdvancesStateMachine = true,
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase2_intro",
            NarrationClip = narrationClips.GetValueOrDefault("phase2_intro"),
            Title = "The 21-Foot Rule",
            Content = "An attacker can cover 21 feet (6.4 meters) in about 1.5 seconds - faster than most people can react.\n\n" +
                      "When someone enters this range with hostile intent, you must already be prepared.",

            TriggerState = ScenarioState.None, // Triggered via chain from phase2_review
            Phase = PausePhase.Tutorial,
            NextPauseId = "phase2_tutorial",
            AdvancesStateMachine = true, // If user skips with "start scenario", advance state
            RequiresFencePosition = false,
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase2_tutorial",
            NarrationClip = narrationClips.GetValueOrDefault("phase2_tutorial"),
            Title = "Phase 2: Predatory Violence",
            Content = "A AGGRESSOR will approach next. FENCE POSITION helps you stay non-threatening while still being prepared to react.\n\n" +
            "Hold hands up at shoulder level, palms out in the boxes.\n\n",
            Tip = "Practice Fence Position",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Tutorial,
            RequiresFencePosition = true,
            RequiredFenceHoldTime = 4f,
            NextPauseId = "phase2_start",
            FreezeTime = true,
            CanSkip = true,
            AdvancesStateMachine = true, // If user skips with "start scenario", advance state
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase2_start",
            NarrationClip = narrationClips.GetValueOrDefault("phase2_start"),
            Title = "The Interview",
            Content = "Aggressors 'interview' potential targets, testing for vulnerability.\n" +
                      "They look for: distraction, compliance, isolation, and fear.\n" +
                      "Use these phrases:\n\n" +
                      " <color=orange>• BACK OFF!</color>\n" +
                      " <color=orange>• Stay back.</color>\n" +
                      " <color=orange>• Go away.</color>",
            Tip = "Practice Fence Position and verbal boundaries.",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Start,
            AdvancesStateMachine = true, // Advances to Phase2_CriminalEntry
            FreezeTime = true,
            CanSkip = true
        });

        // =====================================================================
        // 5. PHASE 2 APPROACH STATE
        //    approach_tutorial → approach_start
        // =====================================================================

        //AddPauseDefinition(new InstructionalPause
        //{
        //    Id = "approach_tutorial",
        //    Title = "Boundary Testing",
        //    Content = "They're testing your boundaries - moving closer, making demands.\n\n" +
        //              "- Hands up (fence position)\n" +
        //              "- Voice firm and clear\n" +
        //              "- Body language confident",
        //    Tip = "Incongruence (weak voice + strong stance) signals vulnerability.",
        //    TriggerState = ScenarioState.Phase2_Approach,
        //    Phase = PausePhase.Tutorial,
        //    NextPauseId = "approach_start",
        //    FreezeTime = true,
        //    CanSkip = true
        //});

        //AddPauseDefinition(new InstructionalPause
        //{
        //    Id = "approach_start",
        //    Title = "Setting Boundaries",
        //    Content = "Use clear, direct commands:\n\n" +
        //              "\"STAY BACK\"\n" +
        //              "\"STOP RIGHT THERE\"\n" +
        //              "\"GIVE ME SPACE\"\n\n",
        //    Tip = "Say your boundary phrase NOW while maintaining fence position.",
        //    TriggerState = ScenarioState.None, // Triggered via chain
        //    Phase = PausePhase.Start,
        //    FreezeTime = true,
        //    CanSkip = true
        //});

        // =====================================================================
        // 6. PHASE 3 INSTRUCTIONS STATE - Physical Defense
        //    phase3_review → phase3_intro → phase3_start → advances to Phase3_PhysicalDefense
        // =====================================================================

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase3_review",
            NarrationClip = narrationClips.GetValueOrDefault("phase3_review"),
            Title = "Boundary Reinforced",
            Content = "Good work. You used a fence position while giving a clear verbal command.\n\n" +
              "Your hands stayed in a protective position without appearing immediately aggressive.\n\n" +
              "Creating space, staying balanced, and communicating clearly can help de-escalate situations before they become physical.",
            TriggerState = ScenarioState.Phase3Instructions,
            Phase = PausePhase.Tutorial,
            NextPauseId = "phase3_intro",
            AdvancesStateMachine = true,
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase3_intro",
            NarrationClip = narrationClips.GetValueOrDefault("phase3_intro"),
            Title = "Last Resort: Physical Defense",
            Content = "Sometimes verbal boundaries aren't enough.\n\n" +
                      "Physical defense is your LAST RESORT when:\n" +
                      "<color=red> Verbal commands have failed</color>\n" +
                      "<color=red> Escape routes are blocked</color>\n" +
                      "<color=red> You are in immediate danger</color>\n\n",

            Tip = "The goal is NOT to fight - it's to CREATE SPACE TO ESCAPE.",
            TriggerState = ScenarioState.None, // Triggered via chain from phase3_review
            Phase = PausePhase.Tutorial,
            NextPauseId = "phase3_start",
            AdvancesStateMachine = true,
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "phase3_start",
            NarrationClip = narrationClips.GetValueOrDefault("phase3_start"),
            Title = "Practice: Palm Strike and Escape",
            Content = "The aggressor has returned and approaching threateningly.\n\n" +
                      "1. Maintain fence position\n" +
                      "2. When they get too close, PALM STRIKE to their face\n\n" +
                      "Your strike will create distance and the attacker will flee.\n\n" +
                      "Ready?",
            Tip = "Palm strike to their face when they get too close!",
            TriggerState = ScenarioState.None,
            Phase = PausePhase.Start,
            AdvancesStateMachine = true,
            FreezeTime = true,
            CanSkip = true
        });

        // =====================================================================
        // 7. POST-INCIDENT STATE
        //    postincident_tutorial → postincident_followup
        // =====================================================================

        AddPauseDefinition(new InstructionalPause
        {
            Id = "postincident_tutorial",
            NarrationClip = narrationClips.GetValueOrDefault("postincident_tutorial"),
            Title = "After Action",
            Content = "The threat has passed, but you're still in an elevated state.\n\n" +
                      "Adrenaline affects:\n" +
                      "• Judgment and decision-making\n" +
                      "• Memory (tunnel memory)\n" +
                      "• Fine motor control\n" +
                      "• Time perception",
            Tip = "Take time to recover before making important decisions.",
            TriggerState = ScenarioState.PostIncident,
            Phase = PausePhase.Tutorial,
            NextPauseId = "postincident_followup",
            FreezeTime = true,
            CanSkip = true
        });

        AddPauseDefinition(new InstructionalPause
        {
            Id = "postincident_followup",
            NarrationClip = narrationClips.GetValueOrDefault("postincident_followup"),
            Title = "Recovery Checklist",
            Content = "1. BREATHE - Slow, deep breaths to calm your system\n\n" +
                      "2. CHECK YOURSELF - Any injuries you didn't notice?\n\n" +
                      "3. SCAN - Are there additional threats?\n\n" +
                      "4. DECIDE - What are your next steps? (Leave, call for help, report)",
            Tip = "You handled this situation. Take a moment to process.",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.Tutorial, // Changed to Tutorial to show "next slide"
            NextPauseId = "game_end",
            FreezeTime = true,
            CanSkip = true
        });

        // =====================================================================
        // 8. GAME END
        // =====================================================================

        AddPauseDefinition(new InstructionalPause
        {
            Id = "game_end",
            Title = "Good Work",
            Content = "You practiced the core skills of personal safety:\n\n" +
                      "• Awareness - Scanning your environment\n" +
                      "• Verbal boundaries - Using your voice to set limits\n" +
                      "• Physical defense - Protecting yourself when necessary\n\n" +
                      "Remember: The best fight is the one you avoid. But when avoidance fails, you have the right to protect yourself.\n\n" +
                      "These skills improve with practice. Practice builds confidence. Confidence enables action.",
            TriggerState = ScenarioState.None, // Triggered via chain
            Phase = PausePhase.GameEnd,
            FreezeTime = true,
            CanSkip = false
        });
    }

    private void AddPauseDefinition(InstructionalPause pause)
    {
        pauseDefinitions[pause.Id] = pause;
    }

    /// <summary>
    /// Loads narration audio clips from Resources/Audio/Narration/Instructions.
    /// Maps pause IDs to their corresponding audio clips.
    /// </summary>
    private Dictionary<string, AudioClip> LoadNarrationClips()
    {
        var clips = new Dictionary<string, AudioClip>();
        string basePath = "Audio/Narration/Instructions/";

        // Map pause IDs to audio file names (without extension)
        var mapping = new Dictionary<string, string>
        {
            { "arrival_intro", "N_ArrivalIntro" },
            { "scanning_tutorial", "N_ScanninTutorial" }, // Note: filename has typo
            { "scanning_start", "N_ScanningStart" },
            { "pedestrian_review", "N_PedestrianReview" },
            { "pedestrian_intro", "N_PedestrianIntro" },
            { "pedestrian_tutorial", "N_PedestrianTutorial" },
            { "pedestrian_start", "N_PedestrianStart" },
            { "phase1_review", "N_PedestrianDistanceReview" }, // Issue #242: Pedestrian distance review audio
            { "phase1_intro", "N_Phase1Intro" },
            { "phase1_tutorial", "N_Phase1Tutorial" },
            { "phase1_start", "N_Phase1Start" },
            { "phase2_review", "N_Phase2Review" },
            { "phase2_intro", "N_Phase2Intro" },
            { "phase2_tutorial", "N_Phase2Tutorial" },
            { "phase2_start", "N_Phase2Start" },
            { "phase3_review", "N_Phase3Review" },
            { "phase3_intro", "N_Phase3Intro" },
            { "phase3_start", "N_Phase3Start" },
            { "postincident_tutorial", "N_PostIncidentTutorial" },
            { "postincident_followup", "N_PostIncidentFollowUp" }
        };

        foreach (var kvp in mapping)
        {
            var clip = Resources.Load<AudioClip>(basePath + kvp.Value);
            if (clip != null)
            {
                clips[kvp.Key] = clip;
                Debug.Log($"[InstructionalPause] Loaded narration: {kvp.Key}");
            }
            else
            {
                Debug.LogWarning($"[InstructionalPause] Narration not found: {basePath}{kvp.Value}");
            }
        }

        Debug.Log($"[InstructionalPause] Loaded {clips.Count} narration clips");
        return clips;
    }

    #endregion

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        Debug.Log($"[TRACE1][InstructionalPause] OnScenarioStateChanged: {e.PreviousState} -> {e.NewState}, pausesEnabled={pausesEnabled}, isPaused={isPaused}");

        if (!pausesEnabled)
        {
            Debug.Log("[TRACE1][InstructionalPause] Pauses disabled, skipping");
            return;
        }

        foreach (var pause in pauseDefinitions.Values)
        {
            if (pause.TriggerState == e.NewState && !triggeredPauses.Contains(pause.Id))
            {
                Debug.Log($"[TRACE1][InstructionalPause] Found matching pause: {pause.Id} for state {e.NewState}");
                TriggerPause(pause.Id);
                break;
            }
        }
    }

    private void OnNPCStateChanged(NPCStateChangedEvent e)
    {
        if (!pausesEnabled) return;

        foreach (var pause in pauseDefinitions.Values)
        {
            if (!string.IsNullOrEmpty(pause.TriggerEvent) &&
                e.NewState.Contains(pause.TriggerEvent) &&
                !triggeredPauses.Contains(pause.Id))
            {
                TriggerPause(pause.Id);
                break;
            }
        }
    }

    #endregion

    #region Pause Control

    public void TriggerPause(string pauseId)
    {
        Debug.Log($"[TRACE1][InstructionalPause] TriggerPause: {pauseId}, pausesEnabled={pausesEnabled}, isPaused={isPaused}");

        if (!pausesEnabled)
        {
            Debug.Log($"[TRACE1][InstructionalPause] TriggerPause BLOCKED: pauses disabled");
            return;
        }
        if (isPaused)
        {
            Debug.Log($"[TRACE1][InstructionalPause] TriggerPause BLOCKED: already paused (currentPauseId={currentPauseId})");
            return;
        }
        if (triggeredPauses.Contains(pauseId))
        {
            Debug.Log($"[TRACE1][InstructionalPause] TriggerPause BLOCKED: already triggered");
            return;
        }
        if (!pauseDefinitions.TryGetValue(pauseId, out InstructionalPause pause))
        {
            Debug.Log($"[TRACE1][InstructionalPause] TriggerPause BLOCKED: definition not found");
            return;
        }

        Debug.Log($"[TRACE1][InstructionalPause] TriggerPause SHOWING: {pauseId}");
        StartCoroutine(ExecutePause(pause));
    }

    private IEnumerator ExecutePause(InstructionalPause pause)
    {
        isPaused = true;
        currentPauseId = pause.Id;
        triggeredPauses.Add(pause.Id);

        // Ensure ScanGuideOrb exists for scanning tutorial (must be before event publish)
        if (pause.Id == "scanning_start")
        {
            ScanGuideOrb.EnsureInstance();
        }

        // Publish pause started event
        EventBus.Publish(new InstructionalPauseStartedEvent
        {
            PauseId = pause.Id,
            Message = pause.Title
        });

        // Freeze time if specified (before showing panel)
        if (pause.FreezeTime)
        {
            //Time.timeScale = 0f;
            AudioListener.pause = true;

            // Activate voice input
            if (VoiceInputManager.Instance != null && !VoiceInputManager.Instance.IsActivated)
            {
                VoiceInputManager.Instance.ActivateVoice();
            }
        }

        // Play narration immediately (before panel appears for better sync)
        if (pause.NarrationClip != null && audioSource != null)
        {
            audioSource.clip = pause.NarrationClip;
            audioSource.Play();
        }

        // Determine prompt based on phase and whether there's a next pause
        string promptOverride = null;
        bool hasNextPause = !string.IsNullOrEmpty(pause.NextPauseId) && pauseDefinitions.ContainsKey(pause.NextPauseId);

        if (pause.RequiresFencePosition)
        {
            promptOverride = "Hold FENCE POSITION for 3 seconds";
        }
        else if (pause.Phase == PausePhase.Intro)
        {
            promptOverride = "Say \"START SCENARIO\" to continue";
        }
        else if (pause.Phase == PausePhase.Tutorial && hasNextPause)
        {
            promptOverride = "Say \"NEXT SLIDE\" to continue";
        }
        else if (pause.Phase == PausePhase.Start)
        {
            promptOverride = "Say \"START SCENARIO\" to begin";
        }
        else if (pause.Phase == PausePhase.Followup)
        {
            promptOverride = "Say \"CONTINUE\"";
        }
        else if (pause.Phase == PausePhase.GameEnd)
        {
            promptOverride = "Say \"RESTART\" to try again";
        }

        // Show pause via InstructionPanel
        if (InstructionPanel.Instance != null)
        {
            System.Action onNextSlide = null;
            if (hasNextPause)
            {
                onNextSlide = () => OnNextSlideRequested(pause);
            }

            InstructionPanel.Instance.ShowPause(
                pause.Title,
                pause.Content,
                pause.Tip,
                promptOverride,
                onNextSlide,
                () => OnPauseDismissed(pause),
                pause.RequiresFencePosition,
                pause.RequiredFenceHoldTime
            );
        }
        else
        {
            // Fallback to HeadsUpDisplay if InstructionPanel not available
            Debug.LogWarning("[InstructionalPause] InstructionPanel not found, using HeadsUpDisplay fallback");
            if (HeadsUpDisplay.Instance != null)
            {
                string tipText = !string.IsNullOrEmpty(pause.Tip) ? pause.Tip : pause.Content;
                HeadsUpDisplay.Instance.ShowTip($"{pause.Title}: {tipText}");
            }
        }

        OnPauseTriggered?.Invoke(pause.Id);
        LogPauseEvent("PauseTriggered", pause.Id);

        // If not freezing time, auto-resume after a short delay
        if (!pause.FreezeTime)
        {
            yield return new WaitForSeconds(5f);

            // Hide the panel if still showing
            if (InstructionPanel.Instance != null && InstructionPanel.Instance.IsShowing)
            {
                InstructionPanel.Instance.HidePanel();
            }

            isPaused = false;
            currentPauseId = "";
            OnPauseResumed?.Invoke(pause.Id);
            EventBus.Publish(new InstructionalPauseEndedEvent());
        }
        // If freezing time, the panel dismissal callback handles resume
    }

    /// <summary>
    /// Called when user says "next slide" to advance to the next pause in sequence.
    /// </summary>
    private void OnNextSlideRequested(InstructionalPause currentPause)
    {
        // Stop narration if playing
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        OnPauseResumed?.Invoke(currentPause.Id);
        LogPauseEvent("NextSlide", currentPause.Id);

        // Don't unfreeze time - next pause will continue frozen
        // Don't publish InstructionalPauseEndedEvent - we're continuing the sequence

        isPaused = false;
        currentPauseId = "";

        // Trigger the next pause in sequence
        if (!string.IsNullOrEmpty(currentPause.NextPauseId) && pauseDefinitions.TryGetValue(currentPause.NextPauseId, out var nextPause))
        {
            StartCoroutine(ExecutePause(nextPause));
        }
        else
        {
            Debug.LogWarning($"[InstructionalPause] NextPauseId '{currentPause.NextPauseId}' not found");
            Time.timeScale = 1f;
            AudioListener.pause = false;
            EventBus.Publish(new InstructionalPauseEndedEvent());
        }
    }

    /// <summary>
    /// Called when a pause is dismissed via InstructionPanel (final dismissal).
    /// </summary>
    private void OnPauseDismissed(InstructionalPause pause)
    {
        Debug.Log($"[TRACE1][InstructionalPause] OnPauseDismissed: '{pause.Id}', AdvancesStateMachine={pause.AdvancesStateMachine}");

        // Stop narration if playing
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        // Unfreeze time if it was frozen
        if (pause.FreezeTime)
        {
            Debug.Log($"[TRACE1][InstructionalPause] Unfreezing time (was frozen by '{pause.Id}')");
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        OnPauseResumed?.Invoke(pause.Id);
        LogPauseEvent("PauseResumed", pause.Id);

        isPaused = false;
        currentPauseId = "";

        // Advance state machine if this pause type requires it
        if (pause.AdvancesStateMachine && ScenarioStateMachine.Instance != null)
        {
            Debug.Log($"[TRACE1][InstructionalPause] '{pause.Id}' -> AdvanceToNextState()");
            ScenarioStateMachine.Instance.AdvanceToNextState();
        }

        EventBus.Publish(new InstructionalPauseEndedEvent());
    }

    public void ResumePause()
    {
        Debug.Log($"[TRACE1][InstructionalPause] ResumePause called, isPaused={isPaused}, currentPauseId={currentPauseId}");

        if (!isPaused)
        {
            Debug.Log("[TRACE1][InstructionalPause] ResumePause: not paused, returning early");
            return;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        // Hide the InstructionPanel if it's showing a tutorial pause
        if (InstructionPanel.Instance != null && InstructionPanel.Instance.IsShowing)
        {
            Debug.Log("[TRACE1][InstructionalPause] ResumePause: hiding InstructionPanel");
            InstructionPanel.Instance.HidePanel();
        }

        // Unfreeze time
        Time.timeScale = 1f;
        AudioListener.pause = false;

        OnPauseResumed?.Invoke(currentPauseId);
        LogPauseEvent("PauseResumed", currentPauseId);

        Debug.Log("[TRACE1][InstructionalPause] ResumePause: setting isPaused=false");
        isPaused = false;
        currentPauseId = "";

        Debug.Log("[TRACE1][InstructionalPause] ResumePause: publishing InstructionalPauseEndedEvent");
        EventBus.Publish(new InstructionalPauseEndedEvent());
    }

    #endregion

    #region Helpers

    private void LogPauseEvent(string eventType, string pauseId)
    {
        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.LogEvent(PlayerEventType.Custom, $"InstructionalPause: {eventType}",
                new Dictionary<string, string>
                {
                    { "EventType", eventType },
                    { "PauseId", pauseId }
                });
        }
    }

    #endregion

    #region Public API

    public bool PausesEnabled
    {
        get => pausesEnabled;
        set
        {
            pausesEnabled = value;
            PlayerPrefs.SetInt("InstructionalPausesEnabled", value ? 1 : 0);
        }
    }

    public bool IsPaused => isPaused;

    public void ResetTriggeredPauses()
    {
        triggeredPauses.Clear();
    }

    /// <summary>
    /// Clears triggered pauses for a specific state so they can re-trigger.
    /// Used when skipping to a phase to ensure instruction screens show.
    /// </summary>
    public void ClearPausesForState(ScenarioState state)
    {
        var pausesToClear = new List<string>();
        foreach (var pause in pauseDefinitions.Values)
        {
            if (pause.TriggerState == state)
            {
                pausesToClear.Add(pause.Id);
            }
        }

        foreach (var id in pausesToClear)
        {
            triggeredPauses.Remove(id);
            Debug.Log($"[TRACE1][InstructionalPause] Cleared triggered pause: {id}");
        }
    }

    public void TriggerCustomPause(string id, string title, string content, string tip = "")
    {
        var pause = new InstructionalPause
        {
            Id = id,
            Title = title,
            Content = content,
            Tip = tip,
            CanSkip = true
        };

        if (!pauseDefinitions.ContainsKey(id))
        {
            pauseDefinitions[id] = pause;
        }

        TriggerPause(id);
    }

    #endregion
}
