using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Computes the player's situational awareness level using Cooper Color Codes.
///
/// Per TDD Section 3.2:
/// "The Cooper State Tracker computes the player's situational awareness level
/// using a simple heuristic based on observable behavior. It does not use eye
/// tracking (Quest 3 does not have eye tracking); instead, it uses headset
/// orientation as a proxy for gaze direction."
///
/// States:
/// - White: Unaware (no scanning)
/// - Yellow: Alert and scanning (3+ directions in 10s)
/// - Orange: Focused on potential threat (3s sustained focus on NPC)
/// - Red: Alert, focused, and prepared (Orange + fence position)
/// - Black: Fight or flight (triggered by scenario events)
/// </summary>
public class CooperStateTracker : MonoBehaviour
{
    public static CooperStateTracker Instance { get; private set; }

    [Header("Scanning Detection")]
    [Tooltip("Time window for scanning analysis")]
    [SerializeField] private float scanningWindowSeconds = 10f;

    [Tooltip("Minimum angle between distinct head directions")]
    [SerializeField] private float distinctDirectionAngle = 30f;

    [Tooltip("Minimum distinct directions for Yellow state")]
    [SerializeField] private int minDirectionsForYellow = 3;

    [Tooltip("Sample rate for head direction recording")]
    [SerializeField] private float headSampleInterval = 1f;

    [Header("Focus Detection")]
    [Tooltip("Half-angle of focus cone")]
    [SerializeField] private float focusConeAngle = 45f;

    [Tooltip("Time required to register focus on NPC")]
    [SerializeField] private float focusTimeThreshold = 3f;

    [Tooltip("Brief look-away tolerance")]
    [SerializeField] private float lookAwayTolerance = 2f;

    [Header("Current State")]
    [SerializeField] private CooperState currentState = CooperState.White;
    [SerializeField] private int currentScanCount = 0;
    [SerializeField] private string focusedNPCId = null;
    private float stateEnterTime = 0f;

    public CooperState CurrentState => currentState;
    public float TimeInCurrentState => Time.time - stateEnterTime;
    public string FocusedNPCId => focusedNPCId;
    public int ScanCount => currentScanCount;

    // Events
    public event System.Action<CooperState, CooperState> OnStateChanged;

    // Head tracking history
    private List<HeadSample> headSamples = new List<HeadSample>();
    private float lastSampleTime = 0f;

    // Focus tracking
    private Dictionary<string, float> npcFocusTimes = new Dictionary<string, float>();
    private Dictionary<string, float> npcLookAwayTimes = new Dictionary<string, float>();

    // Black state override
    private bool blackStateOverride = false;

    private struct HeadSample
    {
        public Vector3 Forward;
        public float Time;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        if (HandTrackingState.Instance?.HeadTransform == null)
            return;

        // Sample head direction periodically
        if (Time.time - lastSampleTime >= headSampleInterval)
        {
            SampleHeadDirection();
            lastSampleTime = Time.time;
        }

        // Evaluate state
        CooperState newState = EvaluateState();

        if (newState != currentState)
        {
            var previousState = currentState;
            currentState = newState;
            stateEnterTime = Time.time;

            OnStateChanged?.Invoke(previousState, newState);

            EventBus.Publish(new CooperStateChangedEvent
            {
                PreviousState = previousState,
                NewState = newState,
                Timestamp = Time.time
            });
        }
    }

    private void SampleHeadDirection()
    {
        var headTransform = HandTrackingState.Instance.HeadTransform;
        if (headTransform == null) return;

        // Add new sample
        headSamples.Add(new HeadSample
        {
            Forward = headTransform.forward,
            Time = Time.time
        });

        // Remove old samples outside the window
        float cutoffTime = Time.time - scanningWindowSeconds;
        headSamples.RemoveAll(s => s.Time < cutoffTime);

        // Count distinct directions
        currentScanCount = CountDistinctDirections();
    }

    private int CountDistinctDirections()
    {
        if (headSamples.Count == 0) return 0;

        List<Vector3> clusters = new List<Vector3>();

        foreach (var sample in headSamples)
        {
            bool isDistinct = true;

            foreach (var cluster in clusters)
            {
                if (Vector3.Angle(sample.Forward, cluster) < distinctDirectionAngle)
                {
                    isDistinct = false;
                    break;
                }
            }

            if (isDistinct)
            {
                clusters.Add(sample.Forward);
            }
        }

        return clusters.Count;
    }

    private CooperState EvaluateState()
    {
        // Black state override takes priority
        if (blackStateOverride)
        {
            return CooperState.Black;
        }

        // Check for Red state (Orange + fence)
        if (IsInOrangeState() && IsFenceActive())
        {
            return CooperState.Red;
        }

        // Check for Orange state (focused on NPC)
        if (IsInOrangeState())
        {
            return CooperState.Orange;
        }

        // Check for Yellow state (scanning)
        if (currentScanCount >= minDirectionsForYellow)
        {
            return CooperState.Yellow;
        }

        // Default to White
        return CooperState.White;
    }

    private bool IsInOrangeState()
    {
        // Check if player is focused on any NPC
        var headTransform = HandTrackingState.Instance?.HeadTransform;
        if (headTransform == null) return false;

        // Get NPCs from manager to avoid race conditions with FindObjectsByType
        var npcList = NPCManager.Instance?.ActiveNPCs;
        if (npcList == null || npcList.Count == 0) return false;

        foreach (var npc in npcList)
        {
            if (npc == null) continue;

            // Get NPC head position (or center if no head)
            Vector3 npcPosition = npc.GetHeadPosition();
            Vector3 toNPC = (npcPosition - headTransform.position).normalized;
            float angle = Vector3.Angle(headTransform.forward, toNPC);

            string npcId = npc.NPCId;

            if (angle <= focusConeAngle)
            {
                // Looking at NPC
                if (!npcFocusTimes.ContainsKey(npcId))
                {
                    npcFocusTimes[npcId] = 0f;
                }

                npcFocusTimes[npcId] += Time.deltaTime;
                npcLookAwayTimes[npcId] = 0f;

                if (npcFocusTimes[npcId] >= focusTimeThreshold)
                {
                    focusedNPCId = npcId;
                    return true;
                }
            }
            else
            {
                // Not looking at this NPC
                if (npcFocusTimes.ContainsKey(npcId) && npcFocusTimes[npcId] > 0)
                {
                    if (!npcLookAwayTimes.ContainsKey(npcId))
                    {
                        npcLookAwayTimes[npcId] = 0f;
                    }

                    npcLookAwayTimes[npcId] += Time.deltaTime;

                    // If look-away exceeds tolerance, reset focus
                    if (npcLookAwayTimes[npcId] >= lookAwayTolerance)
                    {
                        npcFocusTimes[npcId] = 0f;

                        if (focusedNPCId == npcId)
                        {
                            focusedNPCId = null;
                        }
                    }
                }
            }
        }

        return false;
    }

    private bool IsFenceActive()
    {
        if (FencePositionDetector.Instance == null)
            return false;

        return FencePositionDetector.Instance.CurrentQuality >= FenceQuality.Partial;
    }

    #region Public Methods

    /// <summary>
    /// Triggers Black state (fight or flight).
    /// Called by scenario events.
    /// </summary>
    public void TriggerBlackState()
    {
        blackStateOverride = true;
    }

    /// <summary>
    /// Clears Black state override.
    /// </summary>
    public void ClearBlackState()
    {
        blackStateOverride = false;
    }

    /// <summary>
    /// Forces a specific state (for testing/tutorials).
    /// </summary>
    public void ForceState(CooperState state)
    {
        if (state == CooperState.Black)
        {
            TriggerBlackState();
        }
        else
        {
            blackStateOverride = false;
            // Note: Other states are computed dynamically
        }
    }

    /// <summary>
    /// Resets all tracking data.
    /// </summary>
    public void Reset()
    {
        headSamples.Clear();
        npcFocusTimes.Clear();
        npcLookAwayTimes.Clear();
        focusedNPCId = null;
        blackStateOverride = false;
        currentState = CooperState.White;
        currentScanCount = 0;
    }

    /// <summary>
    /// Checks if the player has been in a state for a minimum duration.
    /// </summary>
    public bool HasBeenInStateFor(CooperState state, float duration)
    {
        return currentState == state && TimeInCurrentState >= duration;
    }

    #endregion
}
