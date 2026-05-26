using UnityEngine;
using System.Collections;

/// <summary>
/// Manages the bus arrival sequence and scenario conclusion.
/// Handles bus approach, boarding detection, and ending variations.
///
/// Per issue #56:
/// "Implement the bus arrival sequence: bus approaches and stops, doors open,
/// driver beckons. Player can board (triggering scenario end) or remain.
/// If the player boards, fade to debrief. If the player remains, the bus
/// departs after a timeout, and the scenario concludes with a different ending logged."
/// </summary>
public class BusArrivalManager : MonoBehaviour
{
    private static BusArrivalManager _instance;
    public static BusArrivalManager Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<BusArrivalManager>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Bus References")]
    [SerializeField] private Transform busTransform;
    [SerializeField] private Transform busStartPosition;
    [SerializeField] private Transform busStopPosition;
    [SerializeField] private Transform busDepartPosition;
    [SerializeField] private Transform boardingZone;
    [SerializeField] private float boardingZoneRadius = 1.5f;

    [Header("Timing")]
    [SerializeField] private float approachDuration = 8f;
    [SerializeField] private float doorOpenDelay = 1f;
    [SerializeField] private float waitTimeout = 15f;
    [SerializeField] private float departDuration = 5f;

    [Header("Audio")]
    [SerializeField] private AudioSource busAudioSource;
    [SerializeField] private AudioClip engineApproachClip;
    [SerializeField] private AudioClip brakesClip;
    [SerializeField] private AudioClip doorOpenClip;
    [SerializeField] private AudioClip doorCloseClip;
    [SerializeField] private AudioClip engineDepartClip;

    [Header("Animation")]
    [SerializeField] private Animator busAnimator;
    [SerializeField] private string doorOpenTrigger = "OpenDoors";
    [SerializeField] private string doorCloseTrigger = "CloseDoors";

    [Header("State")]
    [SerializeField] private BusArrivalPhase currentPhase = BusArrivalPhase.None;
    [SerializeField] private bool playerBoarded = false;
    [SerializeField] private float waitTimer = 0f;

    public enum BusArrivalPhase
    {
        None,
        Approaching,
        Stopped,
        DoorsOpen,
        Waiting,
        Departing,
        Complete
    }

    private Transform playerHead;
    private bool isActive = false;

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
        playerHead = HandTrackingState.Instance?.HeadTransform ?? Camera.main?.transform;

        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);

        // Initialize bus at start position (hidden or off-screen)
        if (busTransform != null && busStartPosition != null)
        {
            busTransform.position = busStartPosition.position;
            busTransform.rotation = busStartPosition.rotation;
        }
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
    }

    private void Update()
    {
        if (!isActive) return;

        if (currentPhase == BusArrivalPhase.Waiting)
        {
            CheckForBoarding();
            UpdateWaitTimer();
        }
    }

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        if (e.NewState == ScenarioState.BusArrival)
        {
            StartBusArrival();
        }
    }

    #endregion

    #region Bus Sequence

    private void StartBusArrival()
    {
        isActive = true;
        playerBoarded = false;

        StartCoroutine(BusArrivalSequence());

        Debug.Log("[BusArrival] Sequence started.");
    }

    /// <summary>
    /// Public method to start the bus sequence.
    /// </summary>
    public void StartBusSequence()
    {
        StartBusArrival();
    }

    /// <summary>
    /// Manually marks the player as boarded (for testing or trigger zones).
    /// </summary>
    public void PlayerBoardedBus()
    {
        if (currentPhase == BusArrivalPhase.Waiting || currentPhase == BusArrivalPhase.DoorsOpen)
        {
            playerBoarded = true;
            LogBusEvent("PlayerBoarded");
            Debug.Log("[BusArrival] Player manually boarded.");
        }
    }

    private IEnumerator BusArrivalSequence()
    {
        // Phase 1: Bus approaches
        yield return ApproachSequence();

        // Phase 2: Doors open
        yield return DoorsOpenSequence();

        // Phase 3: Wait for player
        yield return WaitForPlayerSequence();

        // Phase 4: Depart or transition
        if (playerBoarded)
        {
            yield return BoardedSequence();
        }
        else
        {
            yield return DepartSequence();
        }
    }

    private IEnumerator ApproachSequence()
    {
        currentPhase = BusArrivalPhase.Approaching;

        // Play engine sound
        PlaySound(engineApproachClip);

        // Publish event
        EventBus.Publish(new BusApproachingEvent { Timestamp = Time.time });

        // Log approach
        LogBusEvent("BusApproaching");

        // Animate bus approach
        if (busTransform != null && busStopPosition != null)
        {
            Vector3 startPos = busTransform.position;
            Quaternion startRot = busTransform.rotation;
            float elapsed = 0f;

            while (elapsed < approachDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / approachDuration;

                // Ease out for natural stopping
                t = 1f - Mathf.Pow(1f - t, 2f);

                busTransform.position = Vector3.Lerp(startPos, busStopPosition.position, t);
                busTransform.rotation = Quaternion.Slerp(startRot, busStopPosition.rotation, t);

                yield return null;
            }

            busTransform.position = busStopPosition.position;
            busTransform.rotation = busStopPosition.rotation;
        }

        // Play brakes
        PlaySound(brakesClip);

        currentPhase = BusArrivalPhase.Stopped;
        LogBusEvent("BusStopped");

        Debug.Log("[BusArrival] Bus stopped.");
    }

    private IEnumerator DoorsOpenSequence()
    {
        yield return new WaitForSeconds(doorOpenDelay);

        currentPhase = BusArrivalPhase.DoorsOpen;

        // Play door sound
        PlaySound(doorOpenClip);

        // Trigger door animation
        if (busAnimator != null)
        {
            busAnimator.SetTrigger(doorOpenTrigger);
        }

        LogBusEvent("DoorsOpened");

        // Bus driver beckons
        yield return new WaitForSeconds(1f);

        if (SubtitleManager.Instance != null)
        {
            SubtitleManager.Instance.ShowSubtitle("BusDriver", "Bus Driver",
                "This is the 242. Coming aboard?", 3f);
        }

        Debug.Log("[BusArrival] Doors opened, driver beckoned.");
    }

    private IEnumerator WaitForPlayerSequence()
    {
        currentPhase = BusArrivalPhase.Waiting;
        waitTimer = 0f;

        LogBusEvent("WaitingForPlayer");

        // Wait until player boards or timeout
        while (!playerBoarded && waitTimer < waitTimeout)
        {
            waitTimer += Time.deltaTime;

            // Periodic driver prompts
            if (Mathf.Approximately(waitTimer, 5f))
            {
                SubtitleManager.Instance?.ShowSubtitle("BusDriver", "Bus Driver",
                    "Bus is leaving soon.", 2f);
            }
            else if (Mathf.Approximately(waitTimer, 10f))
            {
                SubtitleManager.Instance?.ShowSubtitle("BusDriver", "Bus Driver",
                    "Last call.", 2f);
            }

            yield return null;
        }

        Debug.Log($"[BusArrival] Wait ended. Boarded: {playerBoarded}");
    }

    private void CheckForBoarding()
    {
        if (playerBoarded || boardingZone == null || playerHead == null) return;

        float distance = Vector3.Distance(
            new Vector3(playerHead.position.x, 0, playerHead.position.z),
            new Vector3(boardingZone.position.x, 0, boardingZone.position.z)
        );

        if (distance <= boardingZoneRadius)
        {
            playerBoarded = true;
            LogBusEvent("PlayerBoarded");
            Debug.Log("[BusArrival] Player boarded the bus.");
        }
    }

    private void UpdateWaitTimer()
    {
        // Timer update happens in WaitForPlayerSequence coroutine
    }

    private IEnumerator BoardedSequence()
    {
        currentPhase = BusArrivalPhase.Complete;

        // Close doors
        PlaySound(doorCloseClip);
        if (busAnimator != null)
        {
            busAnimator.SetTrigger(doorCloseTrigger);
        }

        yield return new WaitForSeconds(0.5f);

        // Friendly driver
        SubtitleManager.Instance?.ShowSubtitle("BusDriver", "Bus Driver",
            "Welcome aboard. Have a seat.", 2f);

        LogBusEvent("ScenarioEndBoarded");

        yield return new WaitForSeconds(2f);

        // Transition to debrief
        TransitionToDebrief("Boarded");
    }

    private IEnumerator DepartSequence()
    {
        currentPhase = BusArrivalPhase.Departing;

        // Close doors
        PlaySound(doorCloseClip);
        if (busAnimator != null)
        {
            busAnimator.SetTrigger(doorCloseTrigger);
        }

        LogBusEvent("PlayerRemained");

        yield return new WaitForSeconds(1f);

        // Bus departs
        PlaySound(engineDepartClip);

        if (busTransform != null && busDepartPosition != null)
        {
            Vector3 startPos = busTransform.position;
            float elapsed = 0f;

            while (elapsed < departDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / departDuration;

                // Ease in for natural acceleration
                t = t * t;

                busTransform.position = Vector3.Lerp(startPos, busDepartPosition.position, t);
                yield return null;
            }
        }

        LogBusEvent("BusDeparted");

        currentPhase = BusArrivalPhase.Complete;

        yield return new WaitForSeconds(2f);

        // Different ending for staying
        SubtitleManager.Instance?.ShowSubtitle("Narrator", "Narrator",
            "You chose to stay behind. Let's review what happened.", 4f);

        LogBusEvent("ScenarioEndRemained");

        yield return new WaitForSeconds(4f);

        // Transition to debrief with different context
        TransitionToDebrief("Remained");
    }

    #endregion

    #region Helpers

    private void PlaySound(AudioClip clip)
    {
        if (busAudioSource != null && clip != null)
        {
            busAudioSource.PlayOneShot(clip);
        }
    }

    private void LogBusEvent(string eventType)
    {
        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.LogEvent(PlayerEventType.ScenarioStateChange,
                $"Bus: {eventType}",
                new System.Collections.Generic.Dictionary<string, string>
                {
                    { "BusEvent", eventType },
                    { "Phase", currentPhase.ToString() },
                    { "WaitTime", waitTimer.ToString("F1") }
                });
        }
    }

    private void TransitionToDebrief(string endingType)
    {
        isActive = false;

        // Store ending type for debrief
        PlayerPrefs.SetString("ScenarioEnding", endingType);

        // Signal scenario state machine
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.TransitionTo(ScenarioState.Debrief);
        }

        // Load debrief scene
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadDebrief();
        }
    }

    #endregion

    #region Public Methods

    public BusArrivalPhase CurrentPhase => currentPhase;
    public bool HasPlayerBoarded => playerBoarded;
    public float TimeWaiting => waitTimer;

    /// <summary>
    /// Forces the player to board (for testing).
    /// </summary>
    [ContextMenu("Force Board")]
    public void ForceBoard()
    {
        if (currentPhase == BusArrivalPhase.Waiting)
        {
            playerBoarded = true;
        }
    }

    #endregion
}
