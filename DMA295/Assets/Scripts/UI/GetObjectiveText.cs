using UnityEngine;
using TMPro;


public class GetObjectiveText : MonoBehaviour
{
    private ScenarioStateMachine scenarioStateMachine;
    private string objectiveTextString;

    [SerializeField] private ScenarioState currentState = ScenarioState.None;
    [SerializeField] private TextMeshProUGUI objectiveText;

    void Awake()
    {
        scenarioStateMachine = FindAnyObjectByType<ScenarioStateMachine>();
    }

    void Start()
    {
        // Subscribe to state changes
        scenarioStateMachine.OnStateChanged += OnScenarioStateChanged;

        // Get initial state
        currentState = scenarioStateMachine.CurrentState;

        Debug.Log(currentState.ToString());
    }

    private void OnScenarioStateChanged(ScenarioState previousState, ScenarioState newState)
    {
        currentState = newState;

        string text = currentState.ToString();
        
        switch (text) 
        {
            case "None":
                objectiveTextString = "";
                break;
            case "Pedestrian":
                objectiveTextString = "Stay out of the green circle";
                break;
            case "Phase1_SocialViolence":
                objectiveTextString = "Say \"I don't have any money\"";
                break;
            case "Phase2_CriminalEntry":
                objectiveTextString = "Stay in Fence Position\n"+
                    "say \"Back off!\"";
                break;

            case "Phase3_PhysicalDefense":
                objectiveTextString = "Stay in Fence Position and defend!";
                break;

            case "BusArrival":
                objectiveTextString = "Reflect and Readjust";
                break;
            default:
                objectiveTextString = "";
                break;
        }
            
        
        objectiveText.text = objectiveTextString;

        Debug.Log("New State: " + text);
    }

    private void OnDestroy()
    {
        // Always unsubscribe
        if (scenarioStateMachine != null)
        {
            scenarioStateMachine.OnStateChanged -= OnScenarioStateChanged;
        }
    }
}