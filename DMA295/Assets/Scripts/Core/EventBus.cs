using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static event bus for decoupled communication between systems.
///
/// Per TDD Section 1.3:
/// "Systems communicate primarily through C# events (System.Action delegates
/// or UnityEvent wrappers). This keeps coupling loose: the NPC Manager does
/// not reference the Scoring System directly; instead, it publishes NPC
/// interaction events that the Scoring System subscribes to at initialization."
///
/// Usage:
///   // Subscribe
///   EventBus.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
///
///   // Publish
///   EventBus.Publish(new PlayerDamagedEvent { Damage = 10 });
///
///   // Unsubscribe (important for cleanup!)
///   EventBus.Unsubscribe<PlayerDamagedEvent>(OnPlayerDamaged);
/// </summary>
public static class EventBus
{
    // Dictionary mapping event types to their subscribers
    private static readonly Dictionary<Type, List<Delegate>> subscribers = new Dictionary<Type, List<Delegate>>();

    // Lock for thread safety (though Unity is mostly single-threaded)
    private static readonly object lockObject = new object();

    /// <summary>
    /// Subscribe to an event type.
    /// </summary>
    public static void Subscribe<T>(Action<T> handler) where T : struct
    {
        lock (lockObject)
        {
            Type eventType = typeof(T);

            if (!subscribers.ContainsKey(eventType))
            {
                subscribers[eventType] = new List<Delegate>();
            }

            if (!subscribers[eventType].Contains(handler))
            {
                subscribers[eventType].Add(handler);
            }
        }
    }

    /// <summary>
    /// Unsubscribe from an event type.
    /// </summary>
    public static void Unsubscribe<T>(Action<T> handler) where T : struct
    {
        lock (lockObject)
        {
            Type eventType = typeof(T);

            if (subscribers.ContainsKey(eventType))
            {
                subscribers[eventType].Remove(handler);
            }
        }
    }

    /// <summary>
    /// Publish an event to all subscribers.
    /// </summary>
    public static void Publish<T>(T eventData) where T : struct
    {
        List<Delegate> handlers = null;

        lock (lockObject)
        {
            Type eventType = typeof(T);

            if (subscribers.ContainsKey(eventType))
            {
                // Create a copy to avoid modification during iteration
                handlers = new List<Delegate>(subscribers[eventType]);
            }
        }

        if (handlers != null)
        {
            foreach (var handler in handlers)
            {
                try
                {
                    ((Action<T>)handler)?.Invoke(eventData);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventBus] Error invoking handler for {typeof(T).Name}: {ex}");
                }
            }
        }
    }

    /// <summary>
    /// Clear all subscribers. Useful for testing or scene cleanup.
    /// </summary>
    public static void Clear()
    {
        lock (lockObject)
        {
            subscribers.Clear();
        }
    }

    /// <summary>
    /// Clear subscribers for a specific event type.
    /// </summary>
    public static void Clear<T>() where T : struct
    {
        lock (lockObject)
        {
            Type eventType = typeof(T);
            if (subscribers.ContainsKey(eventType))
            {
                subscribers[eventType].Clear();
            }
        }
    }

    /// <summary>
    /// Get the number of subscribers for an event type.
    /// Useful for debugging.
    /// </summary>
    public static int GetSubscriberCount<T>() where T : struct
    {
        lock (lockObject)
        {
            Type eventType = typeof(T);
            if (subscribers.ContainsKey(eventType))
            {
                return subscribers[eventType].Count;
            }
            return 0;
        }
    }
}

// ============================================================================
// CORE GAME EVENTS
// ============================================================================

// --- Cooper State Events ---
public struct CooperStateChangedEvent
{
    public CooperState PreviousState;
    public CooperState NewState;
    public float Timestamp;
}

public enum CooperState
{
    White,  // Unaware
    Yellow, // Alert, scanning
    Orange, // Focused on potential threat
    Red,    // Alert, focused, prepared (fence up)
    Black   // Fight or flight (triggered by scenario)
}

// --- Fence Position Events ---
public struct FenceStateChangedEvent
{
    public FenceQuality PreviousQuality;
    public FenceQuality NewQuality;
    public float Timestamp;
}

public enum FenceQuality
{
    Absent,  // Hands at sides
    Partial, // Hands raised but criteria marginal
    Good     // Proper fence position
}

// --- Gesture Events ---
public struct GestureDetectedEvent
{
    public GestureType Gesture;
    public OVRPlugin.Hand Hand;
    public Vector3 Position;
    public float Timestamp;
}

public enum GestureType
{
    PhonePinch,
    Pointing,
    Beckoning,
    Push
}

// --- Verbal Command Events ---
public struct VerbalCommandIssuedEvent
{
    public string PhraseId;
    public VerbalPhase Phase;
    public InputSource Source; // Voice or Panel
    public float Timestamp;
}

public enum VerbalPhase
{
    None,
    Ask,
    Tell,
    QualifiedCooperation,
    Escalated,
    CrisisDeEscalation,
    Intervention,
    BystanderSupport
}

public enum InputSource
{
    Voice,
    Panel
}

// --- NPC Events ---
public struct NPCSpawnedEvent
{
    public string NPCId;
    public NPCType Type;
    public Vector3 Position;
}

public struct NPCDespawnedEvent
{
    public string NPCId;
    public NPCType Type;
}

public struct NPCStateChangedEvent
{
    public string NPCId;
    public string PreviousState;
    public string NewState;
    public float Timestamp;
}

public struct NPCInteractionEvent
{
    public string NPCId;
    public string InteractionType;
    public float Timestamp;
}

public enum NPCType
{
    Pedestrian,
    OldLady,
    Homeless,
    Criminal,
    BusDriver
}

// --- Scenario Events ---
public struct ScenarioStateChangedEvent
{
    public ScenarioState PreviousState;
    public ScenarioState NewState;
    public float Timestamp;
}

public enum ScenarioState
{
    None,
    Arrival,
    Scanning,
    PedestrianInstructions,
    Pedestrian,
    OldLadyArrival,
    Phase1Instructions,
    Phase1_SocialViolence,
    Phase1_Resolution,
    Phase2Instructions,
    Phase2_CriminalEntry,
    Phase2_Interview,
    Phase2_Approach,
    Phase2_Resolution,
    Phase3Instructions,         // Physical defense tutorial
    Phase3_PhysicalDefense,     // Criminal returns aggressively, player must push and escape
    Phase3_Escape,              // Player must reach exit
    PostIncident,
    BusArrival,
    Debrief
}

// --- Player Events ---
public struct PlayerDodgedEvent
{
    public Vector3 Direction;
    public float Distance;
    public float Timestamp;
}

public struct StrikeDetectedEvent
{
    public string TargetZone;
    public float Velocity;
    public OVRPlugin.Hand Hand;
    public float Timestamp;
}

public struct PushDetectedEvent
{
    public Vector3 Direction;       // Direction of push
    public float Force;             // Velocity/force of push
    public bool BothHands;          // True if both hands pushed together
    public float Timestamp;
}

public struct PlayerReachedExitEvent
{
    public float Timestamp;
}

public struct PlayerPositionSnapshotEvent
{
    public Vector3 HeadPosition;
    public Quaternion HeadRotation;
    public float Timestamp;
}

// --- Scoring Events ---
public struct ScoringEventRecordedEvent
{
    public string Category;
    public int PointsAwarded;
    public string Description;
}

// --- UI Events ---
public struct InstructionalPauseStartedEvent
{
    public string PauseId;
    public string Message;
}

public struct InstructionalPauseEndedEvent { }

// --- Bus Events ---
public struct BusApproachingEvent
{
    public float Timestamp;
}

public struct BusArrivedEvent
{
    public float Timestamp;
}

public struct BusDoorsOpenedEvent
{
    public float Timestamp;
}

public struct BusDepartedEvent
{
    public float Timestamp;
}
