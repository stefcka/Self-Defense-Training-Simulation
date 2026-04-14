using UnityEngine;

/// <summary>
/// Exercise teaching Cooper Color Code states.
/// Player experiences each state with visual feedback via Cooper Border Renderer.
/// </summary>
public class CooperColorCodeExercise : TutorialExercise
{
    [Header("Cooper States")]
    [SerializeField] private CooperState[] statesToTeach = {
        CooperState.White,
        CooperState.Yellow,
        CooperState.Orange,
        CooperState.Red,
        CooperState.Black
    };

    [Header("Teaching")]
    [SerializeField] private float stateDisplayTime = 8f;
    [SerializeField] private AudioClip[] stateNarrationClips;
    [SerializeField] private string[] stateDescriptions;

    [Header("Practice")]
    [SerializeField] private int practiceRounds = 3;
    [SerializeField] private float responseTimeLimit = 5f;

    private int currentStateIndex = 0;
    private int currentPracticeRound = 0;
    private bool isTeaching = true;
    private bool waitingForResponse = false;
    private CooperState targetState;
    private float responseTimer = 0f;
    private int correctResponses = 0;

    private AudioSource audioSource;

    protected override void OnExerciseStart()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        currentStateIndex = 0;
        currentPracticeRound = 0;
        isTeaching = true;
        correctResponses = 0;

        ShowNextState();
    }

    protected override void UpdateExercise()
    {
        if (isTeaching)
        {
            // Teaching phase - auto advance after narration
            if (!audioSource.isPlaying && currentStateIndex < statesToTeach.Length)
            {
                // Wait a bit then advance
                elapsedTime += Time.deltaTime;
                if (elapsedTime > stateDisplayTime)
                {
                    elapsedTime = 0f;
                    currentStateIndex++;
                    ShowNextState();
                }
            }
        }
        else if (waitingForResponse)
        {
            // Practice phase - wait for player response
            responseTimer += Time.deltaTime;

            if (responseTimer >= responseTimeLimit)
            {
                // Time up - wrong answer
                OnResponse(false);
            }
            else
            {
                // Check player's current Cooper state
                if (CooperStateTracker.Instance != null)
                {
                    CooperState playerState = CooperStateTracker.Instance.CurrentState;
                    if (playerState == targetState)
                    {
                        OnResponse(true);
                    }
                }
            }
        }
    }

    private void ShowNextState()
    {
        if (currentStateIndex >= statesToTeach.Length)
        {
            // Done teaching, start practice
            StartPractice();
            return;
        }

        CooperState state = statesToTeach[currentStateIndex];

        // Set the border color via CooperBorderRenderer
        if (CooperBorderRenderer.Instance != null)
        {
            // Force display this state
            CooperBorderRenderer.Instance.SetDemoState(state);
        }

        // Show description
        if (stateDescriptions != null && currentStateIndex < stateDescriptions.Length)
        {
            ShowInstructions(stateDescriptions[currentStateIndex]);
        }

        // Play narration
        if (stateNarrationClips != null && currentStateIndex < stateNarrationClips.Length)
        {
            audioSource.clip = stateNarrationClips[currentStateIndex];
            audioSource.Play();
        }
    }

    private void StartPractice()
    {
        isTeaching = false;
        currentPracticeRound = 0;
        ShowInstructions("Practice: Match your awareness to the prompted state.\nScan the environment to raise awareness.\nRelax to lower it.");

        Invoke(nameof(StartPracticeRound), 3f);
    }

    private void StartPracticeRound()
    {
        if (currentPracticeRound >= practiceRounds)
        {
            CompleteExercise();
            return;
        }

        // Pick a random state to match (Yellow, Orange, or Red - achievable states)
        CooperState[] practiceStates = { CooperState.Yellow, CooperState.Orange, CooperState.Red };
        targetState = practiceStates[Random.Range(0, practiceStates.Length)];

        waitingForResponse = true;
        responseTimer = 0f;

        ShowInstructions($"Match state: {targetState}\nTime: {responseTimeLimit:F0}s");

        // Flash the target color (3 times to draw attention)
        if (CooperBorderRenderer.Instance != null)
        {
            CooperBorderRenderer.Instance.FlashState(targetState, 3);
        }
    }

    private void OnResponse(bool correct)
    {
        waitingForResponse = false;

        if (correct)
        {
            correctResponses++;
            ShowFeedback("Correct!", Color.green, 1.5f);
            AddScore(100f / practiceRounds);
        }
        else
        {
            ShowFeedback($"The correct state was {targetState}", Color.red, 2f);
        }

        currentPracticeRound++;
        Invoke(nameof(StartPracticeRound), 2f);
    }

    protected override void OnExerciseComplete()
    {
        // Reset demo state
        if (CooperBorderRenderer.Instance != null)
        {
            CooperBorderRenderer.Instance.ClearDemoState();
        }
    }

    protected override float CalculateFinalScore()
    {
        return score;
    }
}
