# StandGuard VR - Software Architecture

## Core Design Patterns

| Pattern | Where Used |
|---------|------------|
| **Event Bus (Pub/Sub)** | `EventBus.cs` - all systems communicate through published events |
| **State Machine** | `ScenarioStateMachine.cs` for scenario flow; NPCs have internal state machines |
| **Singleton** | GameManager, NPCManager, CooperStateTracker, ScenarioStateMachine |
| **Behavior Tree** | CriminalNPC decision-making based on player state |
| **Strategy** | RetroactivePathClassifier analyzes which 5D strategy player used |

---

## System Layers

```
┌─────────────────────────────────────────────────┐
│  UI (Debrief, Menus, HUD)                       │
├─────────────────────────────────────────────────┤
│  Scenario Control (ScenarioStateMachine)        │
├─────────────────────────────────────────────────┤
│  Game Systems (Scoring, EventLogger, Voice)     │
├─────────────────────────────────────────────────┤
│  Player Systems (CooperTracker, FenceDetector)  │
├─────────────────────────────────────────────────┤
│  NPC Systems (NPCManager, NPC behaviors)        │
├─────────────────────────────────────────────────┤
│  Core (EventBus, GameManager, Meta XR SDK)      │
└─────────────────────────────────────────────────┘
```

---

## Data Flow

### Player Awareness Affects NPC Behavior

```
Head movement → CooperStateTracker → CooperStateChangedEvent
                                          ↓
Hand position → FencePositionDetector → FenceStateChangedEvent
                                          ↓
                                    CriminalNPC.EvaluateBehaviorTree()
                                          ↓
                              Red state + fence? → Abort crime
                              Orange state? → Hesitate
                              White/Yellow? → Continue to theft
```

### Voice Commands

```
Pointing gesture detected → VoiceInputManager activates
                                ↓
                         Speech recognized
                                ↓
                         VerbalCommandIssuedEvent published
                                ↓
                    NPC reacts + EventLogger records for scoring
```

---

## Key Components

| Component | File | Responsibility |
|-----------|------|----------------|
| `GameManager` | `GameManager.cs` | Scene lifecycle, pause/resume, VR init |
| `ScenarioStateMachine` | `ScenarioStateMachine.cs` | 12-state flow with min durations, countdown timer |
| `EventBus` | `EventBus.cs` | Static pub/sub - `Subscribe<T>`, `Publish<T>`, `Unsubscribe<T>` |
| `NPCManager` | `NPCManager.cs` | Spawns/despawns NPCs based on scenario state |
| `NPCBase` | `NPCBase.cs` | Abstract base class for all NPCs (state machine, proximity, audio) |
| `CriminalNPC` | `CriminalNPC.cs` | Behavior tree that reads player Cooper state to decide abort/execute |
| `CooperStateTracker` | `CooperStateTracker.cs` | Evaluates head scanning + NPC focus → White/Yellow/Orange/Red/Black |
| `FencePositionDetector` | `FencePositionDetector.cs` | Evaluates hand position → Absent/Partial/Good fence |
| `EventLogger` | `EventLogger.cs` | Records all events with timestamps during gameplay |
| `ScoringSystem` | `ScoringSystem.cs` | Retroactively analyzes EventLog → 7 categories → 0-100 score |

---

## NPC Inheritance

```
NPCBase (abstract)
  ├── CriminalNPC (behavior tree, boundary tests)
  ├── HomelessNPC (social violence antagonist)
  ├── OldLadyNPC (victim)
  ├── PedestrianNPC (ambient)
  └── BusDriverNPC (scenario end)
```

### NPCBase Key Features
- State machine with `ChangeState()` and `OnStateChanged` event
- Proximity detection: `GetDistanceToPlayer()`, `GetPlayerDistanceZone()`
- Player attention detection: `IsPlayerLookingAt()`
- Lifecycle: `Activate()`, `Deactivate()`, `ResetState()`
- Abstract `UpdateBehavior()` for derived classes

### Distance Zones
- **Green** (6-10 feet): Conversation distance
- **Yellow** (4-6 feet): Reactionary gap
- **Red** (<4 feet): Danger zone

---

## Scenario State Flow

```
Arrival → Scanning → Pedestrian → OldLadyArrival
    → Phase1_SocialViolence → Phase1_Resolution
    → Phase2_CriminalEntry → Phase2_Interview → Phase2_Approach
    → Phase2_Resolution → PostIncident → BusArrival → Debrief
```

### State Minimum Durations
| State | Min Duration |
|-------|--------------|
| Arrival | 15s |
| Scanning | 15s |
| Pedestrian | 10s |
| OldLadyArrival | 10s |
| Phase1_SocialViolence | 30s |
| Phase1_Resolution | 10s |
| Phase2_CriminalEntry | 10s |
| Phase2_Interview | 5s |
| Phase2_Approach | 15s |
| Phase2_Resolution | 5s |
| PostIncident | 30s |
| BusArrival | 10s |

---

## EventBus Events

### Player State Events
- `CooperStateChangedEvent` - White/Yellow/Orange/Red/Black transitions
- `FenceStateChangedEvent` - Absent/Partial/Good fence quality
- `GestureDetectedEvent` - PhonePinch, Pointing, Beckoning, Push

### Player Action Events
- `VerbalCommandIssuedEvent` - Ask/Tell/Escalated/Intervention phrases
- `PlayerDodgedEvent` - Sidestep detection
- `StrikeDetectedEvent` - Combat (if it occurs)
- `PlayerPositionSnapshotEvent` - Position logging

### NPC Events
- `NPCSpawnedEvent` / `NPCDespawnedEvent`
- `NPCStateChangedEvent`
- `NPCInteractionEvent`

### Scenario Events
- `ScenarioStateChangedEvent` - State transitions
- `BusApproachingEvent` / `BusArrivedEvent` / `BusDepartedEvent`

### System Events
- `PauseMenuOpenedEvent` / `PauseMenuClosedEvent`
- `GamePausedEvent` / `GameResumedEvent`
- `SceneLoadStartedEvent` / `SceneLoadedEvent`

---

## Scoring System

### 7 Categories (Weights)

1. **Situational Awareness (15%)** - Yellow/Orange/Red state achievement, early scanning
2. **Violence Classification (15%)** - Correct response per threat type
3. **5D Strategy & Verbal (20%)** - Command usage, proper escalation ladder
4. **Distance Management (15%)** - Dodge success, fence maintenance
5. **Verbal De-Escalation (15%)** - Crisis de-escalation phrases
6. **Post-Incident Response (10%)** - Victim support, not chasing criminal
7. **Physical Technique (10%)** - Target zones if combat occurs

### Tier System
- **Tier 3 (Proficient)**: 80+ points
- **Tier 2 (Developing)**: 40-79 points
- **Tier 1 (Needs Practice)**: <40 points

---

## Cooper Color Code System

| State | Trigger | Meaning |
|-------|---------|---------|
| **White** | Default | Unaware, not scanning |
| **Yellow** | 3+ distinct head directions in 10s | Alert, scanning environment |
| **Orange** | 3s sustained focus on NPC | Focused on specific threat |
| **Red** | Orange + fence raised | Full alert, defensive posture |
| **Black** | Threat event (e.g., criminal shove) | Fight-or-flight triggered |

---

## Criminal Boundary Testing Sequence

If player intervenes during Phase2_Approach:

1. **Verbal Probe (3s)**: "I'm just trying to help"
   - Fence maintained → advance to test 2
   - Fence drops → execute theft

2. **Half-Step (3s)**: Takes 0.5m step closer
   - Fence + focus maintained → advance to test 3
   - Fence drops → execute theft

3. **Purse Glance (3s)**: Looks at victim's purse
   - Fence maintained throughout → **ABORT** (walks away)
   - Fence drops → execute theft

---

## Extension Points

### Add New NPC
1. Derive from `NPCBase`
2. Override `UpdateBehavior()`
3. Implement state machine in `ChangeState()`
4. Register prefab with `NPCManager`

### Add Scenario Phase
1. Add state to `ScenarioState` enum
2. Add minimum duration in `GetMinDuration()`
3. Add transition in `InitializeTransitions()`
4. Implement entry logic in `OnEnterState()`
5. Set up NPC spawn/despawn in `NPCManager.OnScenarioStateChanged()`

### Add Scoring Category
1. Add `ComputeXXX()` method to `ScoringSystem`
2. Call from `ComputeScores()`
3. Filter `EventLog` for relevant `PlayerEventType`
4. Return weighted score contribution

### Add Player Action
1. Create event struct in `EventBus.cs`
2. Publish from detector (e.g., `GestureRecognizer`)
3. Subscribe in `EventLogger` to capture
4. Use in `ScoringSystem` or NPC behaviors

---

## Dependencies

### Required
- Meta XR SDK (OVRManager, OVRHand, OVRSkeleton)
- Unity 6 (6000.4.2f1)
- Mecanim Animator (NPC animations)
- NavMesh (Criminal pathfinding)

### Optional
- Porcupine / Wit.ai (voice backends)
- Meta Spatializer (audio)
- TextMesh Pro (UI)
