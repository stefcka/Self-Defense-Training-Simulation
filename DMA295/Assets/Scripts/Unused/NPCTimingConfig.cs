using UnityEngine;
using System;

/// <summary>
/// ScriptableObject configuration for NPC timing, pacing, and spawn positions.
/// Allows designers to tune all NPC timing parameters without code changes.
///
/// Per issue #89:
/// "Tune all NPC appearance timing, walking speeds, and spawn/despawn positions
/// for optimal pacing. Ensure encounters have breathing room."
/// </summary>
[CreateAssetMenu(fileName = "NPCTimingConfig", menuName = "StandGuard/NPC Timing Config")]
public class NPCTimingConfig : ScriptableObject
{
    [Header("Pedestrian Timing")]
    [Tooltip("Delay after scenario start before pedestrian appears")]
    public float pedestrianSpawnDelay = 20f;
    [Tooltip("How long pedestrian walks through before exiting")]
    public float pedestrianWalkDuration = 15f;
    [Tooltip("Pedestrian walking speed (m/s)")]
    public float pedestrianWalkSpeed = 1.2f;
    [Tooltip("Delay between pedestrian exit and old lady arrival")]
    public float pedestrianToOldLadyGap = 5f;

    [Header("Old Lady Timing")]
    [Tooltip("Old lady walking speed (slower than pedestrian)")]
    public float oldLadyWalkSpeed = 0.8f;
    [Tooltip("Time old lady spends settling at bus stop")]
    public float oldLadySettleTime = 8f;
    [Tooltip("Delay after old lady settles before homeless appears")]
    public float oldLadyToHomelessGap = 10f;

    [Header("Homeless Encounter Timing")]
    [Tooltip("Homeless approach speed")]
    public float homelessApproachSpeed = 0.6f;
    [Tooltip("Minimum duration for homeless encounter to develop")]
    public float homelessEncounterMinDuration = 45f;
    [Tooltip("Delay after homeless exits before criminal appears")]
    public float homelessToCriminalGap = 15f;
    [Tooltip("Homeless exit speed (if they leave)")]
    public float homelessExitSpeed = 1.0f;

    [Header("Criminal Timing")]
    [Tooltip("Criminal initial approach speed (observing)")]
    public float criminalObserveSpeed = 0.4f;
    [Tooltip("Criminal interview approach speed")]
    public float criminalInterviewSpeed = 0.8f;
    [Tooltip("Criminal aggressive approach speed")]
    public float criminalAggressiveSpeed = 1.5f;
    [Tooltip("Duration of interview phase before escalation")]
    public float criminalInterviewDuration = 20f;
    [Tooltip("Criminal exit speed (if they flee)")]
    public float criminalExitSpeed = 2.0f;

    [Header("Bus Arrival Timing")]
    [Tooltip("Time before scenario end when bus appears")]
    public float busArrivalCountdown = 30f;
    [Tooltip("Bus approach duration")]
    public float busApproachDuration = 8f;
    [Tooltip("Time bus waits with doors open")]
    public float busWaitDuration = 15f;

    [Header("Encounter Spacing")]
    [Tooltip("Minimum breathing room between encounters (seconds)")]
    public float minimumEncounterGap = 8f;
    [Tooltip("Allow encounters to overlap slightly for realism")]
    public bool allowEncounterOverlap = false;
    [Tooltip("Maximum overlap duration if allowed")]
    public float maxOverlapDuration = 3f;

    [Header("Ambient NPC Settings")]
    [Tooltip("Whether ambient NPCs can appear during key encounters")]
    public bool allowAmbientDuringEncounters = false;
    [Tooltip("Ambient NPC spawn interval range")]
    public Vector2 ambientSpawnInterval = new Vector2(30f, 60f);
    [Tooltip("Maximum concurrent ambient NPCs")]
    public int maxAmbientNPCs = 2;

    /// <summary>
    /// Gets the walk speed for an NPC type.
    /// </summary>
    public float GetWalkSpeed(NPCType type, NPCMovementState state = NPCMovementState.Normal)
    {
        float baseSpeed = type switch
        {
            NPCType.Pedestrian => pedestrianWalkSpeed,
            NPCType.OldLady => oldLadyWalkSpeed,
            NPCType.Homeless => state == NPCMovementState.Approaching ? homelessApproachSpeed : homelessExitSpeed,
            NPCType.Criminal => state switch
            {
                NPCMovementState.Observing => criminalObserveSpeed,
                NPCMovementState.Approaching => criminalInterviewSpeed,
                NPCMovementState.Aggressive => criminalAggressiveSpeed,
                NPCMovementState.Fleeing => criminalExitSpeed,
                _ => criminalObserveSpeed
            },
            NPCType.BusDriver => 0f, // Bus driver doesn't walk
            _ => 1.0f
        };

        return baseSpeed;
    }

    /// <summary>
    /// Gets the spawn delay for an NPC type relative to scenario start.
    /// </summary>
    public float GetSpawnDelay(NPCType type)
    {
        return type switch
        {
            NPCType.Pedestrian => pedestrianSpawnDelay,
            NPCType.OldLady => pedestrianSpawnDelay + pedestrianWalkDuration + pedestrianToOldLadyGap,
            NPCType.Homeless => pedestrianSpawnDelay + pedestrianWalkDuration + pedestrianToOldLadyGap +
                               oldLadySettleTime + oldLadyToHomelessGap,
            NPCType.Criminal => pedestrianSpawnDelay + pedestrianWalkDuration + pedestrianToOldLadyGap +
                               oldLadySettleTime + oldLadyToHomelessGap + homelessEncounterMinDuration + homelessToCriminalGap,
            _ => 0f
        };
    }
}

/// <summary>
/// NPC movement state for speed lookup.
/// </summary>
public enum NPCMovementState
{
    Normal,
    Observing,
    Approaching,
    Aggressive,
    Fleeing
}
