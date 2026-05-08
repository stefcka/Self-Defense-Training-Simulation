# BusStopScenario Developer Guide
**For: Stef (Junior Developer)**
**Project: StandGuard VR**

---

## Overview

BusStopScenario is a VR training simulation for de-escalation and bystander intervention. The player waits at a bus stop and encounters escalating social conflicts, learning to manage distance, set verbal boundaries, and (if necessary) defend themselves physically.

---

## 1. The Big Picture: State Machine Flow

The entire scenario is controlled by `ScenarioStateMachine.cs`. Think of it as a timeline that moves through phases:

```
Arrival → Scanning → Pedestrian → OldLadyArrival → Phase1 (Social Violence)
→ Phase2 (Criminal/Boundary Setting) → Phase3 (Physical Defense) → BusArrival → Debrief
```

Each state:
- Spawns specific NPCs
- Shows instructional pauses
- Waits for player to complete objectives
- Then advances to the next state

**Key file:** `Assets/Scripts/Core/ScenarioStateMachine.cs`

---

## 2. How NPCs Work

### NPCManager
`NPCManager.cs` listens for state changes and spawns the right NPC:

| State | NPC Spawned |
|-------|-------------|
| `Pedestrian` | PedestrianNPC |
| `OldLadyArrival` | OldLadyNPC |
| `Phase1_SocialViolence` | HomelessNPC |
| `Phase2_CriminalEntry` | CriminalNPC |
| `Phase3_PhysicalDefense` | CriminalNPC (aggressive) |
| `BusArrival` | BusDriverNPC |

### NPCBase
All NPCs inherit from `NPCBase.cs` which provides:
- Distance tracking to player
- Audio playback (`Speak()`)
- State change notifications
- Common properties (IsActive, CurrentState, etc.)

### NPC Behaviors (Quick Summary)

| NPC | What They Do |
|-----|--------------|
| **Pedestrian** | Walks past player toward exit. Player should step aside. |
| **OldLady** | Walks to bench, sits. Gets harassed in Phase 1, targeted in Phase 2. |
| **Homeless** | Harasses old lady. Player can de-escalate or let it self-resolve. |
| **Criminal** | Tests player's boundaries (Phase 2), attacks player (Phase 3). |
| **BusDriver** | Arrives at end. Player can delegate tasks or board bus. |

---

## 3. The Event System

We use a pub/sub EventBus (`EventBus.cs`) so systems don't need direct references to each other.

### Common Pattern
```csharp
// Subscribe (usually in Start or OnEnable)
EventBus.Subscribe<ScenarioStateChangedEvent>(OnStateChanged);

// Publish (when something happens)
EventBus.Publish(new PlayerDodgedEvent { Direction = dir });

// Unsubscribe (in OnDestroy)
EventBus.Unsubscribe<ScenarioStateChangedEvent>(OnStateChanged);
```

### Key Events
- `ScenarioStateChangedEvent` - State machine moved to new state
- `NPCStateChangedEvent` - An NPC changed internal state
- `VoicePhraseRecognizedEvent` - Player said something
- `PlayerDodgedEvent` - Player sidestepped
- `PushDetectedEvent` - Player pushed (Phase 3)

---

## 4. Player Interactions

### Distance Zones (Cooper Color Code)
NPCs track how close the player is:

| Zone | Distance | Meaning |
|------|----------|---------|
| Red | < 1.5m | Danger zone |
| Yellow | 1.5-3m | Reactionary gap |
| Green | 3-4.5m | Safe conversation |
| Outside | > 4.5m | Too far to interact |

Visual rings show these zones via `DistanceRingRenderer.cs`.

### Fence Position (Phase 2)
When the criminal approaches, player must:
1. Raise hands into "fence" position (shown by box guides)
2. Say a boundary phrase ("stay back", "stop right there", etc.)

If both conditions met, criminal backs off.

### Push Gesture (Phase 3)
When criminal gets in player's face:
1. Player pushes with both hands
2. `PushGestureDetector` detects the motion
3. Criminal staggers and flees

---

## 5. Navigation (NavMesh)

NPCs use Unity's NavMeshAgent to walk around:

- **PlayerNavMeshObstacle** carves a hole where the player stands
- NPCs automatically path around the player
- If NavMesh isn't baked, NPCs can't move!

**To bake NavMesh:** Window > AI > Navigation > Bake

---

## 6. Voice Commands

Players can speak commands that NPCs respond to:

| Phrase | Effect |
|--------|--------|
| "stay back", "stop", "back off" | Criminal backs off (if in fence position) |
| "restart" | Resets scenario |
| "skip scenario" | Jumps to Phase 2 |
| "skip phase three" | Jumps to Phase 3 |

Voice is processed by `VoiceInputManager` and published via EventBus.

---

## 7. Scoring

Scoring happens **retroactively** in the Debrief scene:

1. `EventLogger` records all events during gameplay
2. After scenario ends, `ScoringSystem.ComputeScores()` analyzes the log
3. Player gets scores in 7 categories (Awareness, Distance Management, etc.)
4. Tier assigned: Proficient (80+), Developing (40-79), Beginning (<40)

This design lets us tweak scoring rules without affecting live gameplay.

---

## 8. Key Files to Know

| File | Purpose |
|------|---------|
| `Core/ScenarioStateMachine.cs` | Controls scenario flow |
| `Core/GameManager.cs` | Scene loading, pause/resume |
| `Core/EventBus.cs` | Pub/sub messaging |
| `NPC/NPCManager.cs` | Spawns/despawns NPCs |
| `NPC/NPCBase.cs` | Base class for all NPCs |
| `NPC/PedestrianNPC.cs` | Pedestrian behavior |
| `NPC/CriminalNPC.cs` | Criminal behavior (Phase 2 & 3) |
| `Scoring/ScoringSystem.cs` | Retroactive scoring |

---

## 9. Common Tasks

### "How do I add a new NPC state?"
1. Add to the NPC's state enum
2. Add case in `UpdateBehavior()` switch
3. Call `SetState(NewState)` to transition
4. State change auto-publishes via `ChangeState()`

### "How do I make something happen when player says X?"
```csharp
void Start() {
    EventBus.Subscribe<VoicePhraseRecognizedEvent>(OnVoice);
}

void OnVoice(VoicePhraseRecognizedEvent e) {
    if (e.Phrase.ToLower().Contains("hello")) {
        // Do something
    }
}
```

### "NPC isn't moving - what's wrong?"
1. Check if NavMesh is baked (Window > AI > Navigation)
2. Check `navAgent.isOnNavMesh` in logs
3. Check spawn point is on NavMesh
4. Check exit point exists and is assigned

### "How do I skip to a specific phase for testing?"
- In Unity: Right-click ScenarioStateMachine > "Skip to Phase 2"
- Or say "skip scenario" in VR
- Or call `ScenarioStateMachine.Instance.TransitionTo(ScenarioState.Phase2_CriminalEntry)`

---

## 10. Debug Tips

### Useful Logs to Watch
```
[ScenarioStateMachine] State: X -> Y     // State transitions
[NPCManager] Spawned Pedestrian at...    // NPC spawns
[PedestrianNPC] HEARTBEAT: state=...     // NPC still running
[CriminalNPC] Player set boundary        // Player did the right thing
```

### Voice Commands for Testing
- "restart" - Full reset
- "skip scenario" - Jump to Phase 2
- "skip phase three" - Jump to Phase 3

---

## Questions?

Check the code comments or ask the team. The codebase uses clear naming:
- `UpdateWalking()`, `UpdateApproaching()` - State update methods
- `SetState(newState)` - Transition to new state
- `SignalStateComplete()` - Tell state machine objective done

Good luck!
