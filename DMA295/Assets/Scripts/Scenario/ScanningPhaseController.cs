using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Controls the scanning phase of the scenario where players identify
/// key environmental features (exits, obstacles, witnesses, cover).
///
/// Per issue #90:
/// "Implement the scanning phase early in the scenario where the player is
/// prompted to look around and identify key environmental features.
/// Use the Scanning Highlight Manager to glow and label scanned objects."
/// </summary>
public class ScanningPhaseController : MonoBehaviour
{
    private static ScanningPhaseController _instance;
    public static ScanningPhaseController Instance
    {
        get
        {
            // Support EditMode tests where Awake isn't called
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<ScanningPhaseController>();
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Scanning Configuration")]
    [SerializeField] private float scanningPhaseDuration = 10f; // Max time for scanning phase
    [SerializeField] private float minimumScanTime = 0f; // No delay - spawn pedestrian immediately after scans complete
    [SerializeField] private int minimumObjectsToScan = 4; // Require 4 objects before pedestrian spawns
    [SerializeField] private float gazeActivationTime = 0.5f;

    // Optional UI (not required for core functionality)
    private GameObject scanningPromptUI;
    [SerializeField]  private TMPro.TextMeshProUGUI progressText;
    private TMPro.TextMeshProUGUI instructionText;
    

    // Optional Audio (not required for core functionality)
    private AudioSource audioSource;
    private AudioClip scanCompleteSound;
    private AudioClip allScannedSound;
    private AudioClip phaseCompleteSound;

    [Header("State")]
    [SerializeField] private bool isActive = false;
    [SerializeField] private bool waitingForInstruction = false; // Wait for player to dismiss instruction before scanning
    [SerializeField] private float phaseStartTime = 0f;
    [SerializeField] private int objectsScanned = 0;
    [SerializeField] private List<string> scannedObjectIds = new List<string>();

    // Scannable objects in scene
    private List<ScanHighlightData> scannableObjects = new List<ScanHighlightData>();
    private ScanHighlightData currentGazedObject = null;
    private float gazeTimer = 0f;

    // Events
    public event System.Action<ScanHighlightData> OnObjectScanned;
    public event System.Action<int, int> OnProgressUpdated;
    public event System.Action<float> OnPhaseComplete;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning("[ScanningPhaseController] Duplicate found, destroying this component only");
            Destroy(this);
            return;
        }
        _instance = this;
    }

    private void Start()
    {
        Debug.Log("[ScanningPhase] Controller starting...");
        EventBus.Subscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Subscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);

        // Find all scannable objects in scene
        RefreshScannableObjects();

        // Log each scannable object
        foreach (var obj in scannableObjects)
        {
            Debug.Log($"[ScanningPhase] Scannable object: {obj.Label} at {obj.transform.position}");
        }

        // Initially hide UI
        if (scanningPromptUI != null)
        {
            scanningPromptUI.SetActive(false);
        }

        Debug.Log($"[ScanningPhase] Controller ready. {scannableObjects.Count} scannable objects found.");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnScenarioStateChanged);
        EventBus.Unsubscribe<InstructionalPauseEndedEvent>(OnInstructionalPauseEnded);
    }

    private void Update()
    {
        if (!isActive) return;

        // NOTE: Gaze detection is handled by ScanningHighlightManager, which calls
        // RegisterScannedObject() when objects are scanned. This avoids duplicate
        // gaze detection and ensures the cooldown timer works properly.
        // UpdateGazeDetection(); // Disabled - ScanningHighlightManager handles this

        UpdateProgress();
        CheckPhaseCompletion();
    }

    #region Event Handlers

    private void OnScenarioStateChanged(ScenarioStateChangedEvent e)
    {
        Debug.Log($"[ScanningPhase] State changed: {e.PreviousState} -> {e.NewState}");

        if (e.NewState == ScenarioState.Scanning)
        {
            // Don't start scanning immediately - wait for player to dismiss instruction
            waitingForInstruction = true;
            Debug.Log("[ScanningPhase] Waiting for player to dismiss instruction before starting scan...");
        }
        else if (e.PreviousState == ScenarioState.Scanning)
        {
            EndScanningPhase();
        }
    }

    private void OnInstructionalPauseEnded(InstructionalPauseEndedEvent e)
    {
        // If we're waiting for instruction in Scanning state, now start the actual scanning
        if (waitingForInstruction && ScenarioStateMachine.Instance != null &&
            ScenarioStateMachine.Instance.CurrentState == ScenarioState.Scanning)
        {
            Debug.Log("[ScanningPhase] Instruction dismissed - starting scanning phase");
            waitingForInstruction = false;
            StartScanningPhase();
        }
    }

    #endregion

    #region Phase Control

    /// <summary>
    /// Starts the scanning phase.
    /// </summary>
    public void StartScanningPhase()
    {
        isActive = true;
        phaseStartTime = Time.time;
        objectsScanned = 0;
        scannedObjectIds.Clear();
        gazeTimer = 0f;
        currentGazedObject = null;
        _hasSignaledComplete = false; // Reset for new phase

        // Refresh scannable objects
        RefreshScannableObjects();

        // Activate scanning highlight manager
        if (ScanningHighlightManager.Instance != null)
        {
            ScanningHighlightManager.Instance.Activate();
        }

        // Show UI
        if (scanningPromptUI != null)
        {
            scanningPromptUI.SetActive(true);
        }

        UpdateInstructionText("Look around and identify key features of your environment.");
        UpdateProgressDisplay();

        // Log start
        LogScanningEvent("ScanningPhaseStarted", "");

        Debug.Log("[ScanningPhase] Phase started");
    }

    /// <summary>
    /// Ends the scanning phase.
    /// </summary>
    public void EndScanningPhase()
    {
        if (!isActive) return;

        isActive = false;

        // Calculate score
        float awarenessScore = CalculateAwarenessScore();

        // Deactivate scanning highlight manager
        if (ScanningHighlightManager.Instance != null)
        {
            ScanningHighlightManager.Instance.Deactivate();
        }

        // Hide UI
        if (scanningPromptUI != null)
        {
            scanningPromptUI.SetActive(false);
        }

        // Play completion sound
        PlaySound(phaseCompleteSound);

        // Log completion
        LogScanningEvent("ScanningPhaseCompleted", $"Score:{awarenessScore:F0}");

        // Fire event
        OnPhaseComplete?.Invoke(awarenessScore);

        Debug.Log($"[ScanningPhase] Phase ended. Score: {awarenessScore}");
    }

    #endregion

    #region Gaze Detection

    private void UpdateGazeDetection()
    {
        // Get player head transform
        Transform headTransform = GetPlayerHeadTransform();
        if (headTransform == null) return;

        // Raycast from head
        Ray gazeRay = new Ray(headTransform.position, headTransform.forward);
        RaycastHit hit;

        if (Physics.Raycast(gazeRay, out hit, 20f))
        {
            // Check if hit object has ScanHighlightData
            var scanData = hit.collider.GetComponent<ScanHighlightData>();
            if (scanData == null)
            {
                scanData = hit.collider.GetComponentInParent<ScanHighlightData>();
            }

            if (scanData != null && !IsObjectScanned(scanData))
            {
                if (currentGazedObject == scanData)
                {
                    // Continue gazing at same object
                    gazeTimer += Time.deltaTime;

                    // Check if gaze time threshold met
                    if (gazeTimer >= gazeActivationTime)
                    {
                        ScanObject(scanData);
                    }
                }
                else
                {
                    // Started gazing at new object
                    currentGazedObject = scanData;
                    gazeTimer = 0f;

                    // Highlight the object being gazed at
                    if (ScanningHighlightManager.Instance != null)
                    {
                        ScanningHighlightManager.Instance.HighlightObject(scanData.gameObject);
                    }
                }
            }
            else
            {
                ClearGaze();
            }
        }
        else
        {
            ClearGaze();
        }
    }

    private void ClearGaze()
    {
        if (currentGazedObject != null)
        {
            currentGazedObject = null;
            gazeTimer = 0f;
        }
    }

    private bool IsObjectScanned(ScanHighlightData obj)
    {
        return scannedObjectIds.Contains(obj.GetHashCode().ToString());
    }

    private void ScanObject(ScanHighlightData obj)
    {
        if (IsObjectScanned(obj)) return;

        // Mark as scanned
        string objId = obj.GetHashCode().ToString();
        scannedObjectIds.Add(objId);
        objectsScanned++;

        // Note: Don't call MarkAsScanned here - the highlight system handles its own
        // fade-out via phase transitions (PulseUp -> PulseDown -> Fading -> Complete)

        // Play sound
        PlaySound(scanCompleteSound);

        // Log scan
        LogScanningEvent("ObjectScanned", obj.Label);

        // Fire event
        OnObjectScanned?.Invoke(obj);

        // Update progress
        UpdateProgressDisplay(obj.Label);

        // Check if all objects scanned
        if (objectsScanned >= scannableObjects.Count)
        {
            PlaySound(allScannedSound);
            UpdateInstructionText("Excellent! You've identified all key features.");
        }

        Debug.Log($"[ScanningPhase] ({objectsScanned}/{minimumObjectsToScan}) Scanned: {obj.Label}");

        // Check completion immediately after scanning
        CheckPhaseCompletion();

        // Clear gaze for next object
        ClearGaze();
    }

    #endregion

    #region Progress & Scoring

    private void UpdateProgress()
    {
        OnProgressUpdated?.Invoke(objectsScanned, scannableObjects.Count);
    }

    private void UpdateProgressDisplay(string objectLabel = "")
    {
        if (progressText != null)
        {
            progressText.text =
                $"Scanned: {objectsScanned} / {minimumObjectsToScan}";

            if (!string.IsNullOrEmpty(objectLabel))
            {
                progressText.text += $"\nObject: {objectLabel}";
            }
        }
    }

    private void UpdateInstructionText(string text)
    {
        if (instructionText != null)
        {
            instructionText.text = text;
        }

        // Also show via subtitle manager
        if (SubtitleManager.Instance != null)
        {
            SubtitleManager.Instance.ShowSubtitle("Narrator", "Narrator", text, 4f);
        }
    }

    private bool _hasSignaledComplete = false;
    private void CheckPhaseCompletion()
    {
        if (_hasSignaledComplete) return; // Only signal once

        // Guard: Only check completion if we're actually in Scanning state
        if (ScenarioStateMachine.Instance != null &&
            ScenarioStateMachine.Instance.CurrentState != ScenarioState.Scanning)
        {
            return;
        }

        float elapsed = Time.time - phaseStartTime;

        // Phase can complete if:
        // 1. Minimum time has passed AND minimum objects scanned
        // 2. OR maximum duration reached
        bool minRequirementsMet = elapsed >= minimumScanTime && objectsScanned >= minimumObjectsToScan;
        bool maxTimeReached = elapsed >= scanningPhaseDuration;

        // Debug logging
        if (objectsScanned >= minimumObjectsToScan && !_hasSignaledComplete)
        {
            Debug.Log($"[ScanningPhase] 4+ objects scanned! objectsScanned={objectsScanned}, elapsed={elapsed:F1}s, minTime={minimumScanTime}, minRequirementsMet={minRequirementsMet}");
        }

        if (minRequirementsMet || maxTimeReached)
        {
            _hasSignaledComplete = true;
            Debug.Log($"[ScanningPhase] Phase complete! Signaling state machine. Reason: {(minRequirementsMet ? "requirements met" : "max time reached")}");

            // Signal state machine to advance
            if (ScenarioStateMachine.Instance != null)
            {
                ScenarioStateMachine.Instance.SignalStateComplete();
            }
            else
            {
                Debug.LogError("[ScanningPhase] ScenarioStateMachine.Instance is NULL!");
            }
        }
    }

    /// <summary>
    /// Calculates the awareness score based on scanning performance.
    /// </summary>
    public float CalculateAwarenessScore()
    {
        if (scannableObjects.Count == 0) return 100f;

        // Base score from percentage of objects scanned
        float completionScore = (float)objectsScanned / scannableObjects.Count * 100f;

        // Bonus for scanning critical objects
        float criticalBonus = 0f;
        foreach (var id in scannedObjectIds)
        {
            var obj = scannableObjects.Find(s => s.GetHashCode().ToString() == id);
            if (obj != null && IsCriticalObject(obj))
            {
                criticalBonus += 5f;
            }
        }

        // Time penalty if took too long
        float elapsed = Time.time - phaseStartTime;
        float timePenalty = elapsed > scanningPhaseDuration ? 10f : 0f;

        return Mathf.Clamp(completionScore + criticalBonus - timePenalty, 0f, 100f);
    }

    private bool IsCriticalObject(ScanHighlightData obj)
    {
        // Critical objects: exits, threats, witnesses
        string label = obj.Label.ToLower();
        return label.Contains("exit") || label.Contains("threat") ||
               label.Contains("witness") || label.Contains("escape");
    }

    #endregion

    #region Helpers

    private void RefreshScannableObjects()
    {
        scannableObjects.Clear();
        var allScannable = FindObjectsByType<ScanHighlightData>(FindObjectsInactive.Exclude);
        scannableObjects.AddRange(allScannable);

        Debug.Log($"[ScanningPhase] Found {scannableObjects.Count} scannable objects");
    }

    private Transform GetPlayerHeadTransform()
    {
        if (PlayerController.Instance != null)
        {
            return PlayerController.Instance.transform;
        }

        if (HandTrackingState.Instance?.HeadTransform != null)
        {
            return HandTrackingState.Instance.HeadTransform;
        }

        return Camera.main?.transform;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private void LogScanningEvent(string eventType, string details)
    {
        if (EventLogger.Instance != null)
        {
            EventLogger.Instance.LogEvent(PlayerEventType.Custom, $"Scanning: {eventType}",
                new Dictionary<string, string>
                {
                    { "EventType", eventType },
                    { "Details", details },
                    { "ObjectsScanned", objectsScanned.ToString() },
                    { "ElapsedTime", (Time.time - phaseStartTime).ToString("F1") }
                });
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Gets the number of objects scanned.
    /// </summary>
    public int ObjectsScanned => objectsScanned;

    /// <summary>
    /// Gets the total number of scannable objects.
    /// </summary>
    public int TotalScannableObjects => scannableObjects.Count;

    /// <summary>
    /// Gets whether the scanning phase is active.
    /// </summary>
    public bool IsActive => isActive;

    /// <summary>
    /// Gets the list of scanned object labels.
    /// </summary>
    public List<string> GetScannedObjectLabels()
    {
        var labels = new List<string>();
        foreach (var id in scannedObjectIds)
        {
            var obj = scannableObjects.Find(s => s.GetHashCode().ToString() == id);
            if (obj != null)
            {
                labels.Add(obj.Label);
            }
        }
        return labels;
    }

    /// <summary>
    /// Manually registers a scanned object (for testing or alternative input).
    /// </summary>
    public void RegisterScannedObject(ScanHighlightData obj)
    {
        if (obj != null && !IsObjectScanned(obj))
        {
            ScanObject(obj);
        }
    }

    #endregion
}
