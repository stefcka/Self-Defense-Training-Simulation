using UnityEngine;
using System.Collections;

/// <summary>
/// Exercise teaching Cooper Color Code states.
/// Player experiences each state with visual feedback via Cooper Border Renderer.
/// Practice phase fades into a bus stop environment for realistic scanning practice.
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
    [Tooltip("Optional: Audio narration for each Cooper state. If empty, text descriptions are shown instead.")]
    [SerializeField] private AudioClip[] stateNarrationClips;
    [Tooltip("Text descriptions for each state. Auto-populated with defaults if empty.")]
    [SerializeField] private string[] stateDescriptions;

    [Header("Practice")]
    [SerializeField] private int practiceRounds = 3;
    [SerializeField] private float responseTimeLimit = 5f;
    [SerializeField] private float fadeDuration = 1.5f;

    [Header("Practice Environment (Auto-Created)")]
    [Tooltip("Auto-created at runtime. Leave empty.")]
    [SerializeField] private GameObject practiceEnvironment;
    [Tooltip("Auto-created at runtime if empty.")]
    [SerializeField] private Material streetMaterial;
    [SerializeField] private Material sidewalkMaterial;
    [SerializeField] private Material hedgeMaterial;
    [SerializeField] private Material benchMaterial;

    private int currentStateIndex = 0;
    private int currentPracticeRound = 0;
    private bool isTeaching = true;
    private bool waitingForResponse = false;
    private CooperState targetState;
    private float responseTimer = 0f;
    private int correctResponses = 0;

    private AudioSource audioSource;
    private GameObject fadeOverlay;
    private CanvasGroup fadeCanvasGroup;

    protected override void OnExerciseStart()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        // Create UI if not assigned
        CreateUIIfNeeded();

        // Set up default state descriptions if not assigned
        if (stateDescriptions == null || stateDescriptions.Length == 0)
        {
            stateDescriptions = new string[]
            {
                "WHITE: Unaware\n\nRelaxed, not paying attention to surroundings.\nVulnerable to surprise attacks.\nMost victims are selected while in White.",
                "YELLOW: Lifeguard Scan\n\nRelaxed but alert. Do a full 360° scan every 2-3 seconds.\nLook for anything out of place - someone watching you,\nsomeone approaching, obstacles, exits.\nThis is your default state in public.",
                "ORANGE: Specific Alert\n\nYou've identified a potential threat.\n\"That person is watching me.\"\nYou're now developing a response plan.\nIf X happens, I will do Y.",
                "RED: Action\n\nThreat confirmed. Execute your pre-planned response.\nFight, flight, or verbally de-escalate.\nNo time to think - act on your plan.",
                "BLACK: Panic\n\nOverwhelmed. Cognitive shutdown. Freezing.\nTraining and mental rehearsal help prevent this.\nGoal: Go from White → Yellow → Orange → Red,\nskipping Black entirely."
            };
        }

        currentStateIndex = 0;
        currentPracticeRound = 0;
        isTeaching = true;
        correctResponses = 0;

        // Log configuration status
        bool hasNarration = stateNarrationClips != null && stateNarrationClips.Length >= statesToTeach.Length;
        Debug.Log($"[CooperExercise] Starting Cooper Color Code exercise");
        Debug.Log($"[CooperExercise] States to teach: {statesToTeach.Length}");
        Debug.Log($"[CooperExercise] Narration clips: {(hasNarration ? "Available" : "Not available - using text only")}");
        Debug.Log($"[CooperExercise] State display time: {stateDisplayTime}s per state");

        ShowNextState();
    }

    /// <summary>
    /// Creates exercise UI at runtime if not assigned.
    /// </summary>
    private void CreateUIIfNeeded()
    {
        if (instructionPanel != null) return;

        // Find parent module's canvas or create one
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null)
        {
            // Find camera
            Transform cameraTransform = Camera.main?.transform;
            if (cameraTransform == null)
            {
                var cameraRig = FindAnyObjectByType<OVRCameraRig>();
                if (cameraRig != null)
                    cameraTransform = cameraRig.centerEyeAnchor;
            }

            if (cameraTransform == null) return;

            // Create canvas
            GameObject canvasObj = new GameObject("ExerciseCanvas");
            canvasObj.transform.SetParent(transform);
            parentCanvas = canvasObj.AddComponent<Canvas>();
            parentCanvas.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            canvasObj.transform.position = cameraTransform.position + cameraTransform.forward * 1.5f;
            canvasObj.transform.rotation = Quaternion.LookRotation(canvasObj.transform.position - cameraTransform.position);
            canvasObj.transform.localScale = Vector3.one * 0.001f;

            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1000, 400);
        }

        // Create instruction panel
        instructionPanel = new GameObject("InstructionPanel");
        instructionPanel.transform.SetParent(parentCanvas.transform, false);
        var panelImage = instructionPanel.AddComponent<UnityEngine.UI.Image>();
        panelImage.color = new Color(0.05f, 0.1f, 0.2f, 0.95f);

        RectTransform panelRect = instructionPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.1f, 0.2f);
        panelRect.anchorMax = new Vector2(0.9f, 0.8f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // Create instruction text
        GameObject textObj = new GameObject("InstructionText");
        textObj.transform.SetParent(instructionPanel.transform, false);
        instructionText = textObj.AddComponent<TMPro.TextMeshProUGUI>();
        instructionText.text = "";
        instructionText.fontSize = 32;
        instructionText.color = Color.white;
        instructionText.alignment = TMPro.TextAlignmentOptions.Center;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.05f, 0.1f);
        textRect.anchorMax = new Vector2(0.95f, 0.9f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Debug.Log("[CooperExercise] Created exercise UI at runtime");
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

        // Set the border color via CooperIndicator
        if (CooperIndicator.Instance != null)
        {
            // Force display this state
            CooperIndicator.Instance.SetDemoState(state);
        }

        // Show description
        if (stateDescriptions != null && currentStateIndex < stateDescriptions.Length)
        {
            ShowInstructions(stateDescriptions[currentStateIndex]);
        }

        // Play narration if available
        if (stateNarrationClips != null &&
            currentStateIndex < stateNarrationClips.Length &&
            stateNarrationClips[currentStateIndex] != null)
        {
            audioSource.clip = stateNarrationClips[currentStateIndex];
            audioSource.Play();
            Debug.Log($"[CooperExercise] Playing narration for {state}");
        }
        else
        {
            Debug.Log($"[CooperExercise] No narration for {state}, showing text for {stateDisplayTime}s");
        }
    }

    private void StartPractice()
    {
        isTeaching = false;
        currentPracticeRound = 0;

        // Start fade transition to practice environment
        StartCoroutine(TransitionToPracticeEnvironment());
    }

    /// <summary>
    /// Fades to black, spawns the practice environment, then fades back in.
    /// </summary>
    private IEnumerator TransitionToPracticeEnvironment()
    {
        // Create fade overlay if needed
        CreateFadeOverlay();

        // Fade to black
        yield return StartCoroutine(Fade(0f, 1f, fadeDuration));

        // Spawn the practice environment (street, sidewalk, bench, hedge, cars)
        SpawnPracticeEnvironment();

        // Update instructions
        ShowInstructions("PRACTICE: Lifeguard Scan\n\nDo a 360° scan every 2-3 seconds.\nLook for anything out of place.\nYour Cooper state will update based on your scanning.");

        // Fade back in
        yield return StartCoroutine(Fade(1f, 0f, fadeDuration));

        // Wait a moment then start practice rounds
        yield return new WaitForSeconds(2f);

        StartPracticeRound();
    }

    /// <summary>
    /// Creates the fade overlay for transitions.
    /// </summary>
    private void CreateFadeOverlay()
    {
        if (fadeOverlay != null) return;

        // Find camera
        Transform cameraTransform = Camera.main?.transform;
        if (cameraTransform == null)
        {
            var cameraRig = FindAnyObjectByType<OVRCameraRig>();
            if (cameraRig != null)
                cameraTransform = cameraRig.centerEyeAnchor;
        }
        if (cameraTransform == null) return;

        // Create screen-space overlay canvas
        fadeOverlay = new GameObject("FadeOverlay");
        fadeOverlay.transform.SetParent(cameraTransform);
        fadeOverlay.transform.localPosition = Vector3.forward * 0.5f;
        fadeOverlay.transform.localRotation = Quaternion.identity;
        fadeOverlay.transform.localScale = Vector3.one;

        Canvas canvas = fadeOverlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 9999;

        RectTransform canvasRect = fadeOverlay.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(2f, 2f);

        fadeCanvasGroup = fadeOverlay.AddComponent<CanvasGroup>();
        fadeCanvasGroup.alpha = 0f;

        // Black panel
        GameObject panel = new GameObject("BlackPanel");
        panel.transform.SetParent(fadeOverlay.transform, false);
        var image = panel.AddComponent<UnityEngine.UI.Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Fades the overlay from one alpha to another.
    /// </summary>
    private IEnumerator Fade(float from, float to, float duration)
    {
        if (fadeCanvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        fadeCanvasGroup.alpha = to;
    }

    /// <summary>
    /// Spawns the practice environment similar to BusStopScenario.
    /// </summary>
    private void SpawnPracticeEnvironment()
    {
        if (practiceEnvironment != null) return; // Already spawned

        practiceEnvironment = new GameObject("PracticeEnvironment");
        practiceEnvironment.transform.position = Vector3.zero;

        // Get URP Lit shader for materials
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Standard");

        // Create materials if not assigned
        if (streetMaterial == null)
        {
            streetMaterial = new Material(urpLit);
            streetMaterial.color = new Color(0.2f, 0.2f, 0.2f); // Dark gray asphalt
        }
        if (sidewalkMaterial == null)
        {
            sidewalkMaterial = new Material(urpLit);
            sidewalkMaterial.color = new Color(0.7f, 0.7f, 0.65f); // Light gray concrete
        }
        if (hedgeMaterial == null)
        {
            hedgeMaterial = new Material(urpLit);
            hedgeMaterial.color = new Color(0.15f, 0.4f, 0.15f); // Green hedge
        }
        if (benchMaterial == null)
        {
            benchMaterial = new Material(urpLit);
            benchMaterial.color = new Color(0.4f, 0.25f, 0.1f); // Brown wood
        }

        // STREET - long flat plane
        GameObject street = GameObject.CreatePrimitive(PrimitiveType.Cube);
        street.name = "Street";
        street.transform.SetParent(practiceEnvironment.transform);
        street.transform.position = new Vector3(0f, -0.05f, 0f);
        street.transform.localScale = new Vector3(30f, 0.1f, 8f);
        street.GetComponent<Renderer>().material = streetMaterial;

        // SIDEWALK - elevated next to street
        GameObject sidewalk = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sidewalk.name = "Sidewalk";
        sidewalk.transform.SetParent(practiceEnvironment.transform);
        sidewalk.transform.position = new Vector3(0f, 0.05f, 5.5f);
        sidewalk.transform.localScale = new Vector3(30f, 0.15f, 3f);
        sidewalk.GetComponent<Renderer>().material = sidewalkMaterial;

        // HEDGE - behind sidewalk
        GameObject hedge = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hedge.name = "Hedge";
        hedge.transform.SetParent(practiceEnvironment.transform);
        hedge.transform.position = new Vector3(0f, 0.6f, 8f);
        hedge.transform.localScale = new Vector3(25f, 1.2f, 1f);
        hedge.GetComponent<Renderer>().material = hedgeMaterial;

        // BENCH - on sidewalk
        CreateBench(new Vector3(2f, 0.12f, 5f));

        // PARKED CARS - along street
        CreateCar(new Vector3(-8f, 0.5f, 1.5f), Color.red);
        CreateCar(new Vector3(-4f, 0.5f, 1.5f), Color.blue);
        CreateCar(new Vector3(6f, 0.5f, -1.5f), new Color(0.3f, 0.3f, 0.3f)); // Dark gray
        CreateCar(new Vector3(10f, 0.5f, -1.5f), Color.white);

        // BUS STOP SIGN
        CreateBusStopSign(new Vector3(-2f, 0f, 6f));

        // STREET LAMP
        CreateStreetLamp(new Vector3(5f, 0f, 6.5f));

        Debug.Log("[CooperExercise] Spawned practice environment");
    }

    private void CreateBench(Vector3 position)
    {
        GameObject bench = new GameObject("Bench");
        bench.transform.SetParent(practiceEnvironment.transform);
        bench.transform.position = position;

        // Seat
        GameObject seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seat.name = "Seat";
        seat.transform.SetParent(bench.transform);
        seat.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        seat.transform.localScale = new Vector3(1.5f, 0.08f, 0.45f);
        seat.GetComponent<Renderer>().material = benchMaterial;

        // Backrest
        GameObject back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.name = "Backrest";
        back.transform.SetParent(bench.transform);
        back.transform.localPosition = new Vector3(0f, 0.5f, -0.18f);
        back.transform.localScale = new Vector3(1.5f, 0.5f, 0.05f);
        back.GetComponent<Renderer>().material = benchMaterial;

        // Legs
        for (int i = -1; i <= 1; i += 2)
        {
            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = "Leg";
            leg.transform.SetParent(bench.transform);
            leg.transform.localPosition = new Vector3(i * 0.6f, 0.12f, 0f);
            leg.transform.localScale = new Vector3(0.05f, 0.25f, 0.4f);
            leg.GetComponent<Renderer>().material = benchMaterial;
        }
    }

    private void CreateCar(Vector3 position, Color color)
    {
        GameObject car = new GameObject("Car");
        car.transform.SetParent(practiceEnvironment.transform);
        car.transform.position = position;

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Standard");
        Material carMaterial = new Material(urpLit);
        carMaterial.color = color;

        // Body
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(car.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(2f, 0.6f, 1.2f);
        body.GetComponent<Renderer>().material = carMaterial;

        // Cabin
        GameObject cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cabin.name = "Cabin";
        cabin.transform.SetParent(car.transform);
        cabin.transform.localPosition = new Vector3(-0.1f, 0.45f, 0f);
        cabin.transform.localScale = new Vector3(1.1f, 0.5f, 1.1f);
        cabin.GetComponent<Renderer>().material = carMaterial;

        // Wheels
        Material wheelMat = new Material(urpLit);
        wheelMat.color = Color.black;
        float[] wheelX = { -0.6f, 0.6f };
        float[] wheelZ = { -0.5f, 0.5f };
        foreach (float x in wheelX)
        {
            foreach (float z in wheelZ)
            {
                GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Wheel";
                wheel.transform.SetParent(car.transform);
                wheel.transform.localPosition = new Vector3(x, -0.2f, z);
                wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                wheel.transform.localScale = new Vector3(0.3f, 0.1f, 0.3f);
                wheel.GetComponent<Renderer>().material = wheelMat;
            }
        }
    }

    private void CreateBusStopSign(Vector3 position)
    {
        GameObject sign = new GameObject("BusStopSign");
        sign.transform.SetParent(practiceEnvironment.transform);
        sign.transform.position = position;

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Standard");

        // Pole
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(sign.transform);
        pole.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        pole.transform.localScale = new Vector3(0.08f, 1.2f, 0.08f);
        Material poleMat = new Material(urpLit);
        poleMat.color = new Color(0.5f, 0.5f, 0.5f);
        pole.GetComponent<Renderer>().material = poleMat;

        // Sign
        GameObject signPlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        signPlate.name = "SignPlate";
        signPlate.transform.SetParent(sign.transform);
        signPlate.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        signPlate.transform.localScale = new Vector3(0.4f, 0.4f, 0.05f);
        Material signMat = new Material(urpLit);
        signMat.color = new Color(0.2f, 0.4f, 0.8f); // Blue
        signPlate.GetComponent<Renderer>().material = signMat;
    }

    private void CreateStreetLamp(Vector3 position)
    {
        GameObject lamp = new GameObject("StreetLamp");
        lamp.transform.SetParent(practiceEnvironment.transform);
        lamp.transform.position = position;

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Standard");
        Material metalMat = new Material(urpLit);
        metalMat.color = new Color(0.3f, 0.3f, 0.35f);

        // Pole
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(lamp.transform);
        pole.transform.localPosition = new Vector3(0f, 2f, 0f);
        pole.transform.localScale = new Vector3(0.1f, 2f, 0.1f);
        pole.GetComponent<Renderer>().material = metalMat;

        // Lamp head
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "LampHead";
        head.transform.SetParent(lamp.transform);
        head.transform.localPosition = new Vector3(0f, 4f, 0.3f);
        head.transform.localScale = new Vector3(0.3f, 0.2f, 0.6f);
        head.GetComponent<Renderer>().material = metalMat;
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

        // State-specific instructions
        string instruction = targetState switch
        {
            CooperState.Yellow => $"YELLOW: Lifeguard Scan\n\nDo a 360° scan - look all around you.\nCheck for exits, obstacles, people.\nTime: {responseTimeLimit:F0}s",
            CooperState.Orange => $"ORANGE: Specific Alert\n\nFocus on a potential threat.\nLook directly at one of the parked cars\nas if someone suspicious is inside.\nTime: {responseTimeLimit:F0}s",
            CooperState.Red => $"RED: Action Ready\n\nA threat is confirmed!\nLook rapidly between threat and exit.\nPrepare to move.\nTime: {responseTimeLimit:F0}s",
            _ => $"Match state: {targetState}\nTime: {responseTimeLimit:F0}s"
        };

        ShowInstructions(instruction);

        // Flash the target color (3 times to draw attention)
        if (CooperIndicator.Instance != null)
        {
            CooperIndicator.Instance.FlashState(targetState, 3);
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
        if (CooperIndicator.Instance != null)
        {
            CooperIndicator.Instance.ClearDemoState();
        }

        // Clean up practice environment
        if (practiceEnvironment != null)
        {
            Destroy(practiceEnvironment);
            practiceEnvironment = null;
        }

        // Clean up fade overlay
        if (fadeOverlay != null)
        {
            Destroy(fadeOverlay);
            fadeOverlay = null;
        }

        Debug.Log("[CooperExercise] Exercise complete - cleaned up environment");
    }

    protected override float CalculateFinalScore()
    {
        return score;
    }
}
