using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Verbal Playlist practice exercise.
/// Per issue #113: Practice all 4 phases of verbal escalation with
/// appropriate NPC behavior and voice recognition.
/// </summary>
public class VerbalPlaylistExercise : TutorialExercise
{
    [Header("Verbal Phases")]
    [SerializeField] private VerbalPhase currentPhase = VerbalPhase.DeEscalation;
    [SerializeField] private int currentScenarioIndex = 0;
    [SerializeField] private int scenariosPerPhase = 2;

    [Header("NPC")]
    [SerializeField] private GameObject npcPrefab;
    [SerializeField] private Transform npcSpawnPoint;
    [SerializeField] private float calmDistance = 3f;
    [SerializeField] private float advancingDistance = 2f;
    [SerializeField] private float aggressiveDistance = 1.5f;

    [Header("Voice Recognition")]
    [SerializeField] private bool voiceRecognitionEnabled = true;
    [SerializeField] private float phraseTimeout = 10f;

    [Header("Audio")]
    [SerializeField] private AudioSource narratorAudio;
    [SerializeField] private AudioSource npcAudio;
    [SerializeField] private AudioClip phaseIntroClip;
    [SerializeField] private AudioClip correctPhraseClip;
    [SerializeField] private AudioClip incorrectPhraseClip;

    [Header("State")]
    [SerializeField] private bool waitingForPhrase = false;
    [SerializeField] private float phraseTimer = 0f;
    [SerializeField] private int correctPhrases = 0;
    [SerializeField] private int incorrectPhrases = 0;

    private GameObject currentNPC;
    private VerbalPhase expectedPhrasePhase;

    public enum VerbalPhase
    {
        DeEscalation,   // Calm NPC - use calming phrases
        BoundarySetting, // Advancing NPC - set boundaries
        Assertive,       // Aggressive NPC - firm commands
        Emergency,       // High stress - emergency phrases
        Complete
    }

    [System.Serializable]
    public class VerbalScenario
    {
        public VerbalPhase Phase;
        public string NPCBehavior;
        [TextArea(2, 3)]
        public string SituationDescription;
        public string[] AcceptablePhrases;
        public AudioClip NPCDialogue;
        public float NPCDistance;
    }

    [SerializeField] private List<VerbalScenario> scenarios = new List<VerbalScenario>();

    // Events
    public event System.Action<VerbalPhase> OnPhaseChanged;
    public event System.Action<bool> OnPhraseEvaluated;
    public event System.Action<int> OnScenarioCompleted;

    // Public accessors
    public VerbalPhase CurrentPhase => currentPhase;
    public int CorrectPhrases => correctPhrases;
    public int IncorrectPhrases => incorrectPhrases;
    public bool IsWaitingForPhrase => waitingForPhrase;

    protected override void OnExerciseStart()
    {
        currentPhase = VerbalPhase.DeEscalation;
        currentScenarioIndex = 0;
        correctPhrases = 0;
        incorrectPhrases = 0;

        InitializeDefaultScenarios();

        // Subscribe to voice events
        EventBus.Subscribe<VerbalCommandIssuedEvent>(OnVerbalCommandIssued);

        ShowPhaseIntro(VerbalPhase.DeEscalation);
    }

    private void InitializeDefaultScenarios()
    {
        if (scenarios.Count > 0) return;

        // De-escalation scenarios
        scenarios.Add(new VerbalScenario
        {
            Phase = VerbalPhase.DeEscalation,
            NPCBehavior = "Calm",
            SituationDescription = "A stranger approaches asking for help. They seem lost.",
            AcceptablePhrases = new[] {
                "I can't help you",
                "I don't have time",
                "I'm in a hurry",
                "Sorry, I can't"
            },
            NPCDistance = calmDistance
        });

        scenarios.Add(new VerbalScenario
        {
            Phase = VerbalPhase.DeEscalation,
            NPCBehavior = "Calm",
            SituationDescription = "Someone is trying to start a conversation but you need to leave.",
            AcceptablePhrases = new[] {
                "I need to go",
                "I have to leave",
                "Not interested",
                "Have a good day"
            },
            NPCDistance = calmDistance
        });

        // Boundary Setting scenarios
        scenarios.Add(new VerbalScenario
        {
            Phase = VerbalPhase.BoundarySetting,
            NPCBehavior = "Advancing",
            SituationDescription = "Someone is walking toward you despite your discomfort.",
            AcceptablePhrases = new[] {
                "Stay back",
                "Stop there",
                "Don't come closer",
                "Keep your distance"
            },
            NPCDistance = advancingDistance
        });

        scenarios.Add(new VerbalScenario
        {
            Phase = VerbalPhase.BoundarySetting,
            NPCBehavior = "Advancing",
            SituationDescription = "A persistent person won't leave you alone.",
            AcceptablePhrases = new[] {
                "Leave me alone",
                "I said no",
                "Back off",
                "Go away"
            },
            NPCDistance = advancingDistance
        });

        // Assertive scenarios
        scenarios.Add(new VerbalScenario
        {
            Phase = VerbalPhase.Assertive,
            NPCBehavior = "Aggressive",
            SituationDescription = "Someone is being aggressive and demanding.",
            AcceptablePhrases = new[] {
                "Stop",
                "Back off now",
                "Don't touch me",
                "Get back"
            },
            NPCDistance = aggressiveDistance
        });

        scenarios.Add(new VerbalScenario
        {
            Phase = VerbalPhase.Assertive,
            NPCBehavior = "Aggressive",
            SituationDescription = "The situation is escalating rapidly.",
            AcceptablePhrases = new[] {
                "I will defend myself",
                "Last warning",
                "Stop right there",
                "Don't do this"
            },
            NPCDistance = aggressiveDistance
        });

        // Emergency scenarios
        scenarios.Add(new VerbalScenario
        {
            Phase = VerbalPhase.Emergency,
            NPCBehavior = "Attacking",
            SituationDescription = "You're under attack and need to attract attention.",
            AcceptablePhrases = new[] {
                "Help",
                "Fire",
                "Call 911",
                "Police"
            },
            NPCDistance = aggressiveDistance
        });

        scenarios.Add(new VerbalScenario
        {
            Phase = VerbalPhase.Emergency,
            NPCBehavior = "Attacking",
            SituationDescription = "Immediate danger - you need to break their focus.",
            AcceptablePhrases = new[] {
                "No",
                "Stop",
                "Get off",
                "Help me"
            },
            NPCDistance = aggressiveDistance
        });
    }

    private void ShowPhaseIntro(VerbalPhase phase)
    {
        currentPhase = phase;
        OnPhaseChanged?.Invoke(phase);

        string phaseDescription = phase switch
        {
            VerbalPhase.DeEscalation => "PHASE 1: DE-ESCALATION\n\nUse calm, non-confrontational phrases.\nGoal: Disengage without escalating.",
            VerbalPhase.BoundarySetting => "PHASE 2: BOUNDARY SETTING\n\nClearly state your boundaries.\nGoal: Stop unwanted approach.",
            VerbalPhase.Assertive => "PHASE 3: ASSERTIVE COMMANDS\n\nFirm, direct commands.\nGoal: Establish control, show resolve.",
            VerbalPhase.Emergency => "PHASE 4: EMERGENCY\n\nHigh-volume attention-getting.\nGoal: Attract help, startle attacker.",
            _ => ""
        };

        ShowInstructions(phaseDescription);
        PlayNarration(phaseIntroClip);

        StartCoroutine(StartScenarioAfterDelay(3f));
    }

    private IEnumerator StartScenarioAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartScenario();
    }

    private void StartScenario()
    {
        // Find scenario for current phase
        var scenarioList = scenarios.FindAll(s => s.Phase == currentPhase);
        if (scenarioList.Count == 0 || currentScenarioIndex >= scenarioList.Count)
        {
            // Move to next phase
            AdvancePhase();
            return;
        }

        var scenario = scenarioList[currentScenarioIndex % scenarioList.Count];
        expectedPhrasePhase = currentPhase;

        // Spawn NPC at appropriate distance
        SpawnNPC(scenario);

        // Show situation
        ShowInstructions($"{scenario.SituationDescription}\n\nSpeak an appropriate phrase.");

        // Play NPC dialogue if available
        if (npcAudio != null && scenario.NPCDialogue != null)
        {
            npcAudio.PlayOneShot(scenario.NPCDialogue);
        }

        waitingForPhrase = true;
        phraseTimer = 0f;

        Debug.Log($"[VerbalPlaylist] Scenario started - Phase: {currentPhase}, Scenario: {currentScenarioIndex}");
    }

    private void SpawnNPC(VerbalScenario scenario)
    {
        if (npcPrefab == null) return;

        Transform playerTransform = PlayerController.Instance?.transform ?? Camera.main?.transform;
        if (playerTransform == null) return;

        Vector3 spawnPos = playerTransform.position + playerTransform.forward * scenario.NPCDistance;

        if (currentNPC != null) Destroy(currentNPC);
        currentNPC = Instantiate(npcPrefab, spawnPos, Quaternion.identity);
        currentNPC.transform.LookAt(playerTransform);
    }

    protected override void UpdateExercise()
    {
        if (waitingForPhrase)
        {
            phraseTimer += Time.deltaTime;

            if (phraseTimer >= phraseTimeout)
            {
                // Timed out
                EvaluatePhrase(false, "No phrase detected");
            }
        }

        // Update NPC behavior based on phase
        UpdateNPCBehavior();
    }

    private void UpdateNPCBehavior()
    {
        if (currentNPC == null) return;

        Transform playerTransform = PlayerController.Instance?.transform ?? Camera.main?.transform;
        if (playerTransform == null) return;

        // NPC behavior varies by phase
        switch (currentPhase)
        {
            case VerbalPhase.BoundarySetting:
                // Slowly advance
                MoveNPCToward(playerTransform, advancingDistance, 0.2f);
                break;
            case VerbalPhase.Assertive:
            case VerbalPhase.Emergency:
                // More aggressive approach
                MoveNPCToward(playerTransform, aggressiveDistance, 0.5f);
                break;
        }
    }

    private void MoveNPCToward(Transform target, float minDistance, float speed)
    {
        if (currentNPC == null) return;

        float distance = Vector3.Distance(currentNPC.transform.position, target.position);
        if (distance > minDistance)
        {
            Vector3 direction = (target.position - currentNPC.transform.position).normalized;
            currentNPC.transform.position += direction * speed * Time.deltaTime;
        }
    }

    private void OnVerbalCommandIssued(VerbalCommandIssuedEvent evt)
    {
        if (!waitingForPhrase) return;

        // Check if phrase matches expected phase
        bool phaseMatch = IsCorrectPhrasePhase(evt.Phase);
        EvaluatePhrase(phaseMatch, evt.PhraseId);
    }

    private bool IsCorrectPhrasePhase(global::VerbalPhase voicePhase)
    {
        // Map voice phase to our verbal phase
        return (currentPhase, voicePhase) switch
        {
            (VerbalPhase.DeEscalation, global::VerbalPhase.Ask) => true,
            (VerbalPhase.DeEscalation, global::VerbalPhase.None) => true,
            (VerbalPhase.BoundarySetting, global::VerbalPhase.Tell) => true,
            (VerbalPhase.Assertive, global::VerbalPhase.Escalated) => true,
            (VerbalPhase.Emergency, global::VerbalPhase.Intervention) => true,
            _ => false
        };
    }

    private void EvaluatePhrase(bool correct, string phrase)
    {
        waitingForPhrase = false;

        if (correct)
        {
            correctPhrases++;
            AddScore(20f);
            PlayNarration(correctPhraseClip);
            ShowFeedback($"Correct! \"{phrase}\"", Color.green, 2f);
        }
        else
        {
            incorrectPhrases++;
            PlayNarration(incorrectPhraseClip);
            ShowFeedback($"Try a different phrase for this situation", Color.yellow, 2f);
        }

        OnPhraseEvaluated?.Invoke(correct);

        // Cleanup NPC
        if (currentNPC != null)
        {
            Destroy(currentNPC);
        }

        OnScenarioCompleted?.Invoke(currentScenarioIndex);

        // Next scenario or phase
        currentScenarioIndex++;
        if (currentScenarioIndex >= scenariosPerPhase)
        {
            currentScenarioIndex = 0;
            AdvancePhase();
        }
        else
        {
            StartCoroutine(StartScenarioAfterDelay(2f));
        }
    }

    private void AdvancePhase()
    {
        VerbalPhase nextPhase = (VerbalPhase)((int)currentPhase + 1);

        if (nextPhase == VerbalPhase.Complete)
        {
            CompleteExercise();
        }
        else
        {
            StartCoroutine(TransitionToPhase(nextPhase, 2f));
        }
    }

    private IEnumerator TransitionToPhase(VerbalPhase phase, float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowPhaseIntro(phase);
    }

    protected override void OnExerciseComplete()
    {
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommandIssued);

        if (currentNPC != null) Destroy(currentNPC);

        float accuracy = (float)correctPhrases / (correctPhrases + incorrectPhrases) * 100f;

        ShowInstructions(
            $"VERBAL PLAYLIST COMPLETE\n\n" +
            $"Correct Phrases: {correctPhrases}\n" +
            $"Accuracy: {accuracy:F0}%\n" +
            $"Score: {score:F0}\n\n" +
            "Match your verbal response to the threat level.");
    }

    protected override void OnExerciseReset()
    {
        EventBus.Unsubscribe<VerbalCommandIssuedEvent>(OnVerbalCommandIssued);

        if (currentNPC != null) Destroy(currentNPC);
        waitingForPhrase = false;
    }

    protected override float CalculateFinalScore()
    {
        return Mathf.Clamp(score, 0f, 100f);
    }

    private void PlayNarration(AudioClip clip)
    {
        if (narratorAudio != null && clip != null)
        {
            narratorAudio.PlayOneShot(clip);
        }
    }

    #region Public API

    /// <summary>
    /// Gets the acceptable phrases for the current scenario.
    /// </summary>
    public string[] GetAcceptablePhrases()
    {
        var scenarioList = scenarios.FindAll(s => s.Phase == currentPhase);
        if (scenarioList.Count > 0 && currentScenarioIndex < scenarioList.Count)
        {
            return scenarioList[currentScenarioIndex].AcceptablePhrases;
        }
        return new string[0];
    }

    /// <summary>
    /// Manually triggers a phrase evaluation (for testing).
    /// </summary>
    public void ManuallyEvaluatePhrase(bool correct)
    {
        if (waitingForPhrase)
        {
            EvaluatePhrase(correct, "Manual");
        }
    }

    #endregion
}
