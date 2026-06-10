using UnityEngine;

/// <summary>
/// Bus Driver NPC - arrives at end of scenario, can be delegated to.
///
/// Per TDD Section 4.3.4:
/// States: OffScreen -> Arriving -> Available -> Responding
/// </summary>
public class BusDriverNPC : NPCBase
{
    public enum BusDriverState
    {
        OffScreen,
        Arriving,
        Available,
        Responding
    }

    [Header("Bus Driver Settings")]
    [SerializeField] private Transform busStopPosition;
    [SerializeField] private GameObject BusVehicle;

    [Header("State")]
    [SerializeField] private BusDriverState busDriverState = BusDriverState.OffScreen;

    [Header("Voice Lines")]
    [SerializeField] private AudioClip arrivalAnnouncement;
    [SerializeField] private AudioClip[] responseLines;

    [Header("Audio")]
    [SerializeField] private AudioClip busEngineSound;
    [SerializeField] private AudioClip airBrakesSound;
    [SerializeField] private AudioClip doorOpenSound;

    private float stateTimer = 0f;
    private string currentResponseType = "";

    protected override void Awake()
    {
        npcType = NPCType.BusDriver; // Set type BEFORE base.Awake() so ID is generated correctly
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();

        if (busStopPosition == null)
        {
            var busStop = GameObject.Find("BusStop");
            if (busStop != null)
                busStopPosition = busStop.transform;
        }

        // Initially hidden
        if (BusVehicle != null)
            BusVehicle.SetActive(false);
    }

    public override void Activate()
    {
        base.Activate();
        SetState(BusDriverState.Arriving);
    }

    protected override void UpdateBehavior()
    {
        stateTimer += Time.deltaTime;

        switch (busDriverState)
        {
            case BusDriverState.Arriving:
                UpdateArriving();
                break;
            case BusDriverState.Available:
                UpdateAvailable();
                break;
            case BusDriverState.Responding:
                UpdateResponding();
                break;
        }
    }

    private void SetState(BusDriverState newState)
    {
        busDriverState = newState;
        stateTimer = 0f;
        ChangeState(newState.ToString());
    }

    private void UpdateArriving()
    {
        // Bus arrival sequence
        if (stateTimer < 0.1f)
        {
            // Show bus
            if (BusVehicle != null)
                BusVehicle.SetActive(true);

            // Play engine and brakes
            if (busEngineSound != null)
                AudioSource.PlayClipAtPoint(busEngineSound, transform.position);
        }

        if (stateTimer > 2f && stateTimer < 2.1f)
        {
            // Air brakes
            if (airBrakesSound != null)
                AudioSource.PlayClipAtPoint(airBrakesSound, transform.position);
        }

        if (stateTimer > 3f && stateTimer < 3.1f)
        {
            // Door opens
            if (doorOpenSound != null)
                AudioSource.PlayClipAtPoint(doorOpenSound, transform.position);

            SetAnimatorTrigger("DoorOpen");
        }

        if (stateTimer > 4f)
        {
            SetState(BusDriverState.Available);
        }
    }

    private void UpdateAvailable()
    {
        // Standing at door, ready to help
        // Player can interact via gesture or verbal command
    }

    private void UpdateResponding()
    {
        // Execute delegated action based on type
        switch (currentResponseType)
        {
            case "RadioDispatch":
                // Animation: pick up radio, speak
                SetAnimatorTrigger("UseRadio");
                break;

            case "WitnessStatement":
                // Animation: nod, speak
                if (!IsSpeaking && responseLines.Length > 0)
                {
                    Speak(responseLines[Random.Range(0, responseLines.Length)]);
                }
                break;

            case "OfferRide":
                // Animation: gesture toward bus
                SetAnimatorTrigger("GestureInside");
                break;
        }

        if (stateTimer > 5f)
        {
            SetState(BusDriverState.Available);
        }
    }

    /// <summary>
    /// Called when player delegates an action to the bus driver.
    /// </summary>
    public void Delegate(string actionType)
    {
        currentResponseType = actionType;
        SetState(BusDriverState.Responding);

        EventBus.Publish(new NPCInteractionEvent
        {
            NPCId = npcId,
            InteractionType = $"Delegate_{actionType}",
            Timestamp = Time.time
        });
    }

    /// <summary>
    /// Player chooses to board the bus (ends scenario).
    /// </summary>
    public void BoardBus()
    {
        EventBus.Publish(new NPCInteractionEvent
        {
            NPCId = npcId,
            InteractionType = "BoardBus",
            Timestamp = Time.time
        });

        // Transition to debrief
        if (ScenarioStateMachine.Instance != null)
        {
            ScenarioStateMachine.Instance.TransitionTo(ScenarioState.Debrief);
        }
    }
}
