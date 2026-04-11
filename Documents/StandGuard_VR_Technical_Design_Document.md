

StandGuard VR

## Technical Design Document

Platform: Meta Quest 3 (Standalone)

Engine: Unity 6.3 LTS (Universal Render Pipeline)

Input: Hand Tracking Only (No Controllers)

Play Space: Roomscale, 10' x 10' Minimum

Version: 1.0

Date: April 2026

# Table of Contents

1. Architecture Overview

2. Scene Architecture

3. Player Systems

4. NPC Systems

5. Scenario State Machine

6. Scoring System

7. UI System

8. Audio System

9. Rendering and Performance

10. Guardian and Play Space

11. Data Persistence

12. Third-Party Dependencies

13. Build and Deployment

# 1. Architecture Overview

## 1.1 Unity Project Structure

The project follows a feature-oriented folder structure that groups related assets, scripts, and configuration together. This layout minimizes cross-folder dependencies and makes it straightforward for developers to locate every asset related to a particular system. All runtime scripts reside under Scripts/, while art, audio, and prefab assets are organized by functional domain.

## 1.2 Core Systems Diagram

StandGuard VR is composed of ten core systems that communicate through a central event bus and direct references managed by Unity's dependency injection (or a lightweight service locator initialized at scene load). The following text diagram describes how these systems interact during gameplay.

Game Manager: The singleton orchestrator. Owns the Scenario State Machine and coordinates scene lifecycle. On scene load, it initializes all subsystems, subscribes to state transitions, and manages the global pause/resume flow triggered by the Pause Menu. The Game Manager persists across scene loads via DontDestroyOnLoad.

Scenario State Machine: Drives the timeline of the bus stop scenario. Holds the current ScenarioState enum and publishes state-change events that other systems subscribe to. State transitions are triggered by NPC Manager events (e.g., homeless NPC exits), Player State Tracker signals (e.g., Cooper state reached Red), and timer-based soft minimums. The state machine does not own the 5-minute countdown clock; the clock is a separate atmospheric timer that runs independently.

NPC Manager: Responsible for spawning, despawning, and lifecycle management of all NPC instances. Subscribes to Scenario State Machine transitions to know when to instantiate or destroy NPCs. Maintains the active NPC registry (max 3-4 visible simultaneously) and delegates per-NPC AI updates to the individual NPC behavior components (behavior tree for Criminal, state machines for others).

Player State Tracker: Aggregates input from Hand Tracking, Gesture Recognizer, Dodge Detector, and head orientation to compute the player's current Cooper Color Code state. Publishes Cooper state changes that the NPC Manager forwards to NPC AI components and the UI Manager uses to update the screen border.

Verbal Playlist Manager: Controls which verbal phrases are available in the current scenario phase. Listens to Scenario State Machine transitions to swap the active phrase set (General MUC, Crisis De-Escalation, Intervention, Bystander Support). Receives selection events from both the UI panel interaction and the Voice Recognition Manager, and publishes a unified VerbalCommandIssued event consumed by the NPC Manager and Scoring System.

Scoring System: Accumulates raw metrics throughout gameplay by subscribing to events from the Player State Tracker, NPC Manager, Verbal Playlist Manager, and Event Logger. Does not compute final scores during gameplay. In the Debrief scene, the RetroactivePathClassifier analyzes the full event log to determine primary/supplementary 5D strategies, and the scoring engine computes weighted category scores.

Event Logger: Records every significant player and NPC action as a timestamped PlayerEvent struct. The log is held in memory for the duration of the session and passed to the Scoring System during debrief. It is not persisted between sessions in v1.

UI Manager: Owns all world-space UI elements: Verbal Playlist panels, subtitles, distance rings, Cooper border post-processing, scanning highlights, and the pause menu. Subscribes to events from the Scenario State Machine (to show/hide phase-appropriate UI), the Player State Tracker (to update Cooper border and fence hand outlines), and the Audio Manager (to sync subtitle brightness with the currently-speaking NPC).

Audio Manager: Wraps the Unity Audio Mixer and the Meta Spatializer. Owns the Audio Priority Manager that enforces the rule that at most one NPC speaks at a time. Manages audio ducking during voice recognition listen windows. Provides the heartbeat audio controller tied to Cooper state.

Voice Recognition Manager: Coordinates Picovoice Porcupine (on-device keyword spotting) and Meta Voice SDK (cloud intent matching). Activated by the index-finger-raise gesture from the Gesture Recognizer. On activation, requests audio ducking from the Audio Manager, starts the microphone pipeline, and publishes recognized phrase events to the Verbal Playlist Manager.

## 1.3 System Communication

Systems communicate primarily through C# events (System.Action delegates or UnityEvent wrappers). This keeps coupling loose: the NPC Manager does not reference the Scoring System directly; instead, it publishes NPC interaction events that the Scoring System subscribes to at initialization. For high-frequency data (player position, head orientation), systems read shared state from the Player State Tracker rather than receiving per-frame events, to avoid allocation pressure on the Quest 3's garbage collector.

# 2. Scene Architecture

## 2.1 Scene Inventory

The application consists of nine distinct scenes. Each scene is a self-contained Unity scene file that can be loaded independently, with the exception of Tutorial Module scenes that load additively into the Tutorial Hub. The Game Manager scene is loaded first and persists across all other scene loads.

## 2.2 Scene Loading Strategy

Scene transitions use Unity's SceneManager.LoadSceneAsync with LoadSceneMode.Single for standalone scenes and LoadSceneMode.Additive for tutorial modules. A loading screen with a simple progress bar displays during transitions. The Game Manager scene is exempt from unloading because it is marked DontDestroyOnLoad at startup.

Tutorial module scenes are loaded additively into the TutorialHub scene. When the player opens a door in the hub, the corresponding module scene loads additively, replacing the hub's interior with the module's training environment. When the module completes, it is unloaded and the hub scene's interior is restored. This approach avoids reloading the hub scene and preserves the door state (checkmarks, progress bar).

## 2.3 Addressable Assets

NPC models are configured as Addressable Assets and loaded on demand when the NPC Manager spawns them. This reduces the initial scene load size and memory footprint. Each NPC prefab (with its Animator Controller, materials, and audio clips) is a separate Addressable group. When the Scenario State Machine signals that an NPC should enter the scene, the NPC Manager calls Addressables.InstantiateAsync, and a placeholder object occupies the spawn point until the prefab loads (typically <500ms from local storage). NPC prefabs are released via Addressables.ReleaseInstance when the NPC exits the scene.

Environment assets for the bus stop scene are bundled with the scene itself (not Addressable) because they are all needed at scene load time. Tutorial module environments are loaded with their additive scenes.

# 3. Player Systems

## 3.1 Hand Tracking Integration

### 3.1.1 Meta XR SDK Setup

Hand tracking uses the Meta XR SDK (com.meta.xr.sdk.all), which provides OVRHand and OVRSkeleton components. Two OVRHand instances (left and right) are children of the OVRCameraRig prefab. OVRSkeleton provides per-bone transforms for all 24 hand joints. The project does not use OVRControllerHands (controller-driven hand models) because StandGuard VR is hand-tracking-only. The OVRManager component on the camera rig is configured with HandTrackingSupport set to HandsOnly (no controller fallback) and HandTrackingFrequency set to HIGH for reduced latency.

All hand-tracking detection systems read from a shared HandTrackingState class that caches per-frame snapshots of both hands' joint positions, velocities, confidence values, and tracking status. This avoids redundant SDK queries across multiple detector components.

### 3.1.2 Fence Position Detector

The Fence Position Detector evaluates whether the player's hands are in a defensive posture. The fence is defined as: both hands between chin height and chest height relative to the headset, palms facing generally forward (palm normal within 60 degrees of the headset's forward vector), and within 30cm of the body's forward axis (preventing arms spread wide). All measurements are headset-relative, which means the detector works regardless of the player's physical height.

The detector uses generous tolerance to accommodate natural hand-tracking jitter and the inherent imprecision of Quest 3's camera-based tracking. The output is a FenceQuality enum with three values:

The Fence Position Detector publishes a FenceStateChanged event whenever the quality transitions between states. The NPC Manager's Criminal AI reads the current fence state as an input to its behavior tree, and the UI Manager drives the hand outline renderer from this state. The detector runs every frame but only publishes events on transitions, not on every evaluation.

### 3.1.3 Strike Detector

The Strike Detector handles physical defense interactions (palm strikes on the training dummy in Module 4, and defensive pushes in the scenario). Quest 3's hand tracking loses accuracy during fast hand movements, so the detector uses a last-known-velocity approach: it continuously records hand velocity from the OVRSkeleton wrist joint, and when tracking confidence drops below a threshold (indicating the hand is moving too fast for the cameras to track), it uses the last reliable velocity vector to determine strike direction and force.

Strike targets have collision volumes (trigger colliders) on specific body zones of the training dummy. A strike is registered when the hand's projected trajectory (based on last-known velocity) intersects a target volume and the velocity exceeds a minimum threshold (to distinguish intentional strikes from casual hand movements). The detector does not attempt precise anatomical hit detection; it relies on volume-based intersection because the hand tracking resolution is insufficient for millimeter-level precision.

Each detected strike produces a StrikeEvent containing: target zone (nose, chin, throat, groin proxy, knee proxy, ears), velocity magnitude, hand pose at moment of contact (compared against a reference pose for form evaluation), and the striking hand (left or right, compared against the player's configured hand dominance).

### 3.1.4 Gesture Recognizer

The Gesture Recognizer detects four specific hand gestures used for gameplay interactions. Each gesture is defined by a set of conditions on finger joint angles and hand position, evaluated against the OVRSkeleton data every frame.

### 3.1.5 Dodge and Sidestep Detector

The Dodge/Sidestep Detector monitors the headset's world-space position over time to detect lateral movement. It is not a hand gesture; it tracks the player's physical body movement via the headset transform. The detector maintains a rolling buffer of headset positions sampled at 90 Hz (matching the Quest 3 display refresh rate).

A sidestep is detected when the headset moves laterally (perpendicular to the headset's forward direction) by more than 30cm within a 1-second window. The detector reports the direction (left or right), magnitude, and timing of the sidestep. For the Get Off the Line drills in Module 3, the detector also computes the arc angle relative to the approaching NPC's trajectory, scoring the quality of the player's flanking movement toward the 3:00 or 9:00 position.

## 3.2 Cooper State Tracker

The Cooper State Tracker computes the player's situational awareness level using a simple heuristic based on observable behavior. It does not use eye tracking (Quest 3 does not have eye tracking); instead, it uses headset orientation as a proxy for gaze direction. The tracker runs every frame and publishes a CooperStateChanged event when the state transitions.

### 3.2.1 State Definitions

### 3.2.2 Implementation Details

The head rotation tracking uses a circular buffer of headset forward vectors sampled once per second over a 10-second window. Each new sample is compared against all previous samples in the buffer using Vector3.Angle. If the new sample is more than 30 degrees from all existing cluster centroids, it forms a new cluster. The cluster count is the number of distinct directions. When the buffer rolls over (oldest sample drops off), clusters are recomputed. This approach is intentionally simple and robust; it does not require calibration and handles natural head movement noise by using the 30-degree threshold as a dead zone.

The NPC focus detection uses a cone test: the angle between the headset's forward vector and the direction to each NPC's head bone is computed every frame. If any NPC is within a 45-degree half-angle cone for more than 3 consecutive seconds, the tracker transitions to Orange. Brief look-aways (under 2 seconds) do not reset the focus timer, because natural head movement creates momentary look-aways that should not be penalized.

The Cooper state is exposed as a read-only property on the Player State Tracker. The Criminal NPC's behavior tree reads this property every evaluation tick. The UI Manager reads it every frame to drive the screen border post-processing effect. The Scoring System reads it via the Event Logger, which records every state transition with a timestamp.

## 3.3 Voice Recognition Manager

### 3.3.1 Architecture

The Voice Recognition Manager implements a hybrid approach using two recognition engines in parallel. Picovoice Porcupine handles short, time-critical keywords entirely on-device with approximately 100ms latency. Meta Voice SDK (backed by Wit.ai) handles longer phrases via cloud-based natural language understanding with 500ms to 2-second latency. Both engines share the same microphone input from the Quest 3's built-in microphone array.

### 3.3.2 Activation Flow

Voice recognition is not always-on. It activates when the player raises their index finger (the Gesture Recognizer's Pointing gesture, sustained for 0.5 seconds). This prevents false positives from game audio, ambient conversation, or the narrator's speech being picked up by the microphone. The activation flow is:

- Player raises index finger. Gesture Recognizer detects the pointing gesture and holds for 0.5s.

- Voice Recognition Manager receives the activation signal and requests audio ducking from the Audio Manager.

- Audio Manager reduces all game audio channels to 50% volume (audio ducking) to minimize microphone interference from the Quest 3's speakers.

- Porcupine and Wit.ai microphone pipelines start listening.

- A small floating microphone icon appears near the player's raised hand, indicating that voice recognition is active.

- The player speaks a command.

- If Porcupine detects a keyword match, it fires immediately (~100ms). The corresponding Verbal Playlist panel auto-selects and the command is executed.

- If Porcupine does not match, audio is forwarded to Wit.ai for intent matching. Result arrives in 500ms-2s.

- After a recognized command or after 5 seconds of silence, the listen window closes, audio ducking is restored, and the microphone icon disappears.

### 3.3.3 Tueller Drill Exception

During the Tueller Drill in Module 3, only Porcupine is active. The 1.5-second reaction window cannot tolerate the 500ms+ latency of cloud-based recognition. If the player speaks 'Stop!' during the drill, it must be recognized within approximately 100ms for the NPC to halt at a realistic distance. Wit.ai is explicitly disabled for this drill.

### 3.3.4 Fallback: Panel Selection

The floating Verbal Playlist panels are always functional, regardless of voice recognition status. Voice recognition augments the panels; it does not replace them. If voice recognition fails (no internet for Wit.ai, microphone blocked by a silicone face cover, player does not wish to speak aloud), the player selects a panel by pointing at it and pinching. Panel selection publishes the same VerbalCommandIssued event as voice recognition, so downstream systems (NPC AI, Scoring) treat both input methods identically.

### 3.3.5 Vocabulary

The full vocabulary consists of 27 phrases organized into six categories. Each phrase has a unique intent identifier used by both Porcupine keyword models and Wit.ai intent definitions.

## 3.4 Event Logger

The Event Logger captures all significant player and NPC actions as timestamped events during gameplay. The log serves two purposes: it feeds the Scoring System's retroactive analysis in the Debrief scene, and it provides data for the instructional pause system to describe what the player just did.

### 3.4.1 Data Structure

Each event is stored as a PlayerEvent struct. The log is a List<PlayerEvent> held in memory for the duration of the session. In v1, the log is not persisted between sessions; it is cleared when the player returns to the Main Menu.

### 3.4.2 Logging Policy

The Event Logger records events on state transitions, not on every frame. Cooper state changes are logged when the state transitions (not every frame the state is held). Position snapshots are logged once per second as a low-frequency background stream for spatial analysis in the debrief. Verbal commands, gestures, strikes, and NPC interactions are logged at the moment they occur. This keeps the log size manageable (estimated 200-500 events per 5-minute scenario) while providing sufficient granularity for retroactive path classification.

# 4. NPC Systems

## 4.1 NPC Manager

The NPC Manager is responsible for the lifecycle of all NPC instances in the scene. It subscribes to the Scenario State Machine's state-change events and spawns or despawns NPCs according to the scenario timeline. NPCs are instantiated from Addressable Asset prefabs, which are loaded on demand when the NPC is about to enter the scene and released when the NPC exits.

The manager enforces the hard limit of 3-4 visible NPCs simultaneously. If a new NPC needs to spawn while the maximum is reached, the manager first despawns the lowest-priority NPC that has completed its role in the current scenario phase (e.g., the Pedestrian after the dodge sequence). Off-screen NPCs have their Animator components set to CullingMode.CullCompletely, which stops animation evaluation entirely when the NPC is outside the camera frustum.

Each NPC prefab contains: a skinned mesh renderer with LOD (though LOD is not critical given the small play space), a Mecanim Animator Controller, an AudioSource configured for the Meta Spatializer, a collision volume for player proximity detection, and a behavior component (either a behavior tree for the Criminal or a state machine for other NPCs). The NPC Manager maintains a registry of active NPCs and provides lookup methods used by the Player State Tracker (for focus detection) and the Distance Ring Renderer (for ring placement).

## 4.2 Criminal NPC Behavior Tree

The Criminal NPC is the only NPC with a full behavior tree. All other NPCs use simpler state machines. The behavior tree is the most computationally expensive AI in the game, budgeted at less than 0.5ms per frame on the Quest 3's Snapdragon XR2 Gen 2 processor. The tree evaluates once per frame during the Criminal's active phase (approximately 2:15 to scenario end).

### 4.2.1 Tree Structure

The behavior tree is a Selector-Sequence hierarchy. The root Selector evaluates child sequences in priority order; the first sequence whose conditions are met executes. This means higher-awareness player states short-circuit the tree early, preventing the Criminal from progressing to later stages.

Root: Selector (evaluates children in order, executes first success)

- Sequence 1 - Abort: Assess Player (read Cooper state from Player State Tracker) -> if Red state: play Disengage animation -> walk away calmly -> exit scene. This is the highest-priority branch. A player who maintains Red state (fence + sustained focus) causes the Criminal to abandon the attempt entirely.

- Sequence 2 - Hesitate: if Orange state: pause current action -> reposition (move to a different angle relative to the victim) -> wait 3-5 seconds -> reassess (re-read Cooper state). If the player is still Orange or has escalated to Red, fall through to Sequence 1 on next evaluation. If the player has dropped to Yellow or White, continue to Sequence 3.

- Sequence 3 - Full Approach: if Yellow state: Interview Player (walk past player, deliver probe question using de Becker forced teaming dialogue) -> wait for player response (2-3 second window) -> Approach Victim (walk to bench, deliver pretext using loan sharking dialogue to Old Lady) -> Position (move within arm's reach of purse, align body for grab) -> if player intervenes with Tell-phase command: enter Boundary Test subsequence -> if player holds through all 3 probes: Abort (same as Sequence 1) -> if player wavers at any probe: Execute Theft (shove-grab-flee).

- Sequence 4 - Fast Track: if White state: skip the Interview phase entirely -> Approach Victim directly -> Position quickly -> Execute Theft without boundary testing. The unaware player gets no warning probes because the Criminal reads the player's body language as non-threatening.

### 4.2.2 Boundary Testing Subsequence

The boundary testing subsequence runs when the player confronts the Criminal with Tell-phase verbal commands and/or fence position. It consists of three sequential probes, each followed by a response evaluation window:

### 4.2.3 Behavior Tree Inputs

## 4.3 State Machines for Other NPCs

All non-Criminal NPCs use finite state machines implemented as MonoBehaviour components with an enum for the current state and a switch-based Update method. These are simpler than the behavior tree because their decision logic is linear and deterministic.

### 4.3.1 Pedestrian State Machine

### 4.3.2 Homeless NPC State Machine

### 4.3.3 Old Lady State Machine

### 4.3.4 Bus Driver State Machine

## 4.4 NPC Animation

Each NPC type has a Mecanim Animator Controller with multiple layers. The base layer handles locomotion (idle, walk, run) using blend trees parameterized by speed. An upper-body layer handles gestures and talking animations using Animation Layer Masking (mask set to upper body bones only), allowing the NPC to gesture while walking without requiring separate full-body animations for every combination.

Key animation implementation notes: the Criminal NPC's 'scanning eyes' behavior is implemented as a blend tree on a separate head layer, blending between forward-looking and lateral-glance poses. The shove-grab-flee animation for the Criminal is a single animation clip (< 1 second) that blends into the run animation at the grab frame. The Homeless NPC's erratic movements are implemented as a blend tree with randomized weights, cycling between different agitated poses. Animation transitions use 0.1-0.2 second crossfade durations for natural-looking blends.

# 5. Scenario State Machine

## 5.1 Overview

The Scenario State Machine is the top-level controller for the bus stop scenario. It defines the sequence of scenario phases, manages transitions between them, and publishes state-change events that other systems (NPC Manager, UI Manager, Verbal Playlist Manager) subscribe to. The state machine is event-driven with soft minimum delays: transitions are triggered by game events (NPC exits, player actions, timers), but each state has a minimum duration to prevent the scenario from rushing through phases if the player acts quickly.

The 5-minute countdown timer on the bus stop sign runs independently of the state machine. It is an atmospheric element that creates urgency but does not rigidly trigger events. The state machine uses the timer as a soft reference (e.g., 'do not start Phase 2 before the 2:15 mark') but events can shift earlier or later based on player behavior.

## 5.2 State Definitions and Transitions

## 5.3 Transition Logic

Transitions between states follow an event-driven model. Each state registers one or more exit conditions when it activates. These conditions are checked against incoming events from the NPC Manager, Player State Tracker, and internal timers. A transition fires when all required conditions for that transition are met AND the state's minimum duration has elapsed. If conditions are met before the minimum duration, the state waits. If the minimum duration passes without conditions being met, the state may use a fallback transition (e.g., Phase1_SocialViolence has a timeout fallback where the Homeless NPC self-resolves after 30 seconds of no player interaction).

# 6. Scoring System

## 6.1 Overview

The scoring system evaluates the player's performance across seven categories, each with a configurable weight. Scores are not computed during gameplay; the system accumulates raw event data through the Event Logger, and final scores are computed retroactively in the Debrief scene by analyzing the complete event stream. This retroactive approach is a deliberate design decision: NPCs respond to individual player actions (proximity, gaze, verbal command, posture), not to a running score or a classified 'path.' The path classification happens only in the debrief.

## 6.2 Scoring Categories

## 6.3 ScoreCategory Data Structure

Each scoring category is represented by a ScoreCategory class instance that holds the category name, weight (float, 0.0-1.0, summing to 1.0 across all categories), a raw score (integer, 0-100), and a tier rating (1-3). The raw score is computed by the scoring engine from the event log metrics. The tier is derived from the raw score using configurable thresholds.

## 6.4 Retroactive Path Classifier

The RetroactivePathClassifier analyzes the complete event stream from the Event Logger to determine which of the 5D strategies the player primarily employed during each phase. It does this by counting and weighting events associated with each strategy:

- Distract: counted when the player selects Distract-phase verbal commands or approaches the Old Lady with a pretext during Phase 1.

- Delegate: counted when the player uses the virtual phone to call 911 or 988, or interacts with the Bus Driver.

- Document: counted when the player uses the phone camera gesture to photograph NPCs.

- Delay: inferred from inaction; if the player does not issue verbal commands or approach during a phase, Delay is the default classification.

- Direct Intervention: counted when the player uses Tell/Escalated verbal commands, maintains fence position while focused on an NPC, or moves to counter-position.

The classifier determines a primary strategy (highest weighted count) and zero or more supplementary strategies (any other strategy with a count exceeding 20% of the primary). The debrief narrator reports: 'Your primary approach was [X], supplemented by [Y].'

# 7. UI System

## 7.1 Overview

All UI in StandGuard VR is world-space. There are no screen-space overlays (except for the Cooper border, which is implemented as a post-processing effect). UI elements are rendered using TextMeshPro on world-space Canvas components attached to GameObjects in the scene. This approach integrates UI into the VR environment, maintaining immersion. UI elements use the URP's default rendering for transparent materials.

## 7.2 Verbal Playlist Panel Manager

The Verbal Playlist Panel Manager controls the floating text panels that display available verbal phrases. Panels are organized by Verbal Playlist phase (Ask, Tell, Qualified Cooperation, Escalated Command) and by scenario context (General MUC, Crisis De-Escalation, Intervention, Bystander Support). The manager subscribes to Scenario State Machine transitions and shows only the phrases appropriate to the current phase, reducing visual clutter and guiding the player toward proportional response.

Panel positioning uses a lazy-follow behavior: panels are anchored at a world-space position at waist-to-chest height, slightly below the player's center of view. If the player turns more than 90 degrees away from the panels, the panels smoothly drift toward the player's new facing direction over 1-2 seconds. The panels do not snap to the player's view (which would cause motion sickness); they slide through world space at a comfortable speed. The drift uses a DOTween or similar easing curve (ease-in-out) to feel natural.

The player selects a panel by pointing at it (index finger raycast) and pinching (thumb-to-index gesture). Selected panels flash briefly to provide visual confirmation, then the corresponding VerbalCommandIssued event is published. If voice recognition detects a spoken command, the corresponding panel auto-selects (flashes and highlights) to provide visual feedback that the voice command was recognized.

## 7.3 Subtitle Manager

Subtitles display in a floating panel in the lower field of view. The panel uses lazy-follow behavior with a 100ms delay (slightly lagging the player's head movement to avoid jitter). The subtitle panel has a semi-transparent dark background for readability against the bus stop's dark environment.

The currently-speaking NPC's subtitle is displayed brighter and in a larger font size than other NPCs' subtitles. This is synchronized with the Audio Priority Manager: when the Audio Priority Manager switches the active speaker, the Subtitle Manager updates the highlight. Subtitle color coding follows the NPC type: narrator text is white, critical NPC text is yellow, ambient NPC text is gray.

## 7.4 Distance Ring Renderer

Distance rings are emissive ground-projected circles rendered around each NPC within 15 feet of the player. The rings define three zones, each with a distinct color and (for accessibility) a distinct pattern:

The rings are implemented as a custom shader that projects a circle texture onto the ground plane. The shader samples the distance between the NPC's world-space XZ position and the fragment's XZ position, then selects the ring color based on predefined distance thresholds. The emissive property ensures visibility on the dark wet pavement. Ring radii update every frame based on the NPC's current position.

## 7.5 Cooper Border Renderer

The Cooper Color Code screen border is a full-screen post-processing effect implemented as a custom URP Renderer Feature (CooperBorderFeature). It draws a colored vignette around the screen edges that changes based on the player's Cooper state. The effect is intentionally subtle at lower states to avoid distraction.

At startup, the system checks whether the Quest 3's system comfort vignette is enabled. If it is, a warning panel appears explaining that the system vignette may conflict with the Cooper border effect. During the Tunnel Vision demonstration in Module 5, the Cooper border is disabled because the tunnel vision effect uses the same screen region and because the tunnel vision IS the Red/Black state experience.

## 7.6 Scanning Highlight Manager

Active during the scanning phase (5:00-4:45 on the countdown), the Scanning Highlight Manager applies emissive glow effects and floating text labels to environmental elements when the player looks at them. Elements include: the bus stop sign, the bench, the parked cars, the hedge, the streetlight, and the darkness beyond the light pool. The manager tracks which elements the player has scanned (using the Player State Tracker's head orientation cone test against element positions) and marks them as discovered. The narrator calls out each element as it is discovered.

## 7.7 Pause Menu

The pause menu activates when the player looks at their open palm for 2 seconds. A radial progress ring fills around the palm during the 2-second gaze, preventing accidental activation. When the ring completes, the game pauses (Time.timeScale = 0, audio paused), and a floating panel appears with options: Resume, Restart, Return to Tutorials, Settings (volume sliders, subtitle toggle, racial content toggle, hand dominance), and Quit. The pause menu panel uses the same world-space Canvas approach as other UI elements, positioned at arm's length in front of the player's current facing direction.

# 8. Audio System

## 8.1 Spatial Audio Configuration

All 3D audio in StandGuard VR uses the Meta Spatializer (part of the Meta XR SDK) for accurate spatial positioning. This is critical for gameplay: the player must be able to locate NPCs by sound before seeing them. The Homeless NPC is heard arguing before they are visible, and the Criminal's quiet footsteps contrast with the Homeless NPC's loud approach. Every NPC prefab has an AudioSource component configured with the Meta Spatializer as its spatializer plugin, 3D spatial blend set to 1.0, and appropriate distance attenuation curves (rolloff starting at 1m, fading to silence at 20m).

## 8.2 Audio Priority Manager

The Audio Priority Manager enforces the rule that at most one NPC speaks at a time. Simultaneous NPC dialogue is prohibited because it creates confusion in spatial audio and makes subtitles unreadable. The priority hierarchy is:

The Audio Priority Manager maintains a priority queue of pending audio requests. When a higher-priority source begins playing, lower-priority sources are duck-faded (volume reduced to 20% over 200ms). When the higher-priority source ends, lower-priority sources are restored (volume increased over 200ms). The currently-speaking NPC's identifier is published to the Subtitle Manager for highlight synchronization.

## 8.3 Audio Ducking for Voice Recognition

When the Voice Recognition Manager activates (player raises index finger), the Audio Manager reduces all game audio channels to 50% volume. This is separate from the NPC priority ducking; it applies to ALL audio (environment, NPC, feedback) to minimize microphone interference from the Quest 3's speakers. The ducking is applied via a Unity Audio Mixer snapshot transition (the 'VoiceRecognitionDuck' snapshot) with a 100ms fade time. When the listen window closes, the mixer transitions back to the normal snapshot.

## 8.4 Environmental Audio

The bus stop environment uses a set of ambient audio loops and event-triggered one-shots to create the Pacific Northwest fall evening atmosphere. There is explicitly no rain audio or rain particle effects; the damp atmosphere is conveyed through the wet quality of footstep sounds on pavement and the specular texture of the pavement material.

## 8.5 Feedback Audio

Feedback audio provides real-time cues for the player's state and actions. The heartbeat audio is tied to the Cooper state: barely audible at Yellow, subtle at Orange, prominent at Red/Black. It uses a real heartbeat recording (not synthesized) positioned at the player's location (non-spatialized, head-locked). A calming chime plays when de-escalation succeeds. A sharp warning tone plays when the player enters the red zone (< 4 feet) without a fence position. A positive chime plays on correct technique execution (successful dodge, appropriate verbal command, fence achieved).

# 9. Rendering and Performance

## 9.1 Performance Targets

StandGuard VR must maintain 90 frames per second on the Meta Quest 3 at all times. The Quest 3 uses a Qualcomm Snapdragon XR2 Gen 2 processor with no external GPU, no active cooling, and no PC tethering. This means every rendering and computation budget decision is constrained by mobile hardware. The frame time budget is 11.1ms per frame (1000ms / 90 FPS), but the practical target is under 9ms to leave headroom for operating system overhead, tracking computation, and thermal throttling.

## 9.2 URP Configuration

## 9.3 NPC Rendering Budget

The maximum of 3-4 NPCs visible simultaneously is a hard performance constraint. Each visible NPC requires: skinned mesh rendering (GPU draws the deformed mesh based on bone transforms), animation evaluation (CPU evaluates the Mecanim state machine and computes bone transforms), and AI processing (CPU runs the behavior tree or state machine). Off-screen NPCs have their Animator components set to CullingMode.CullCompletely, which suspends all bone evaluation when the NPC is outside the camera frustum. This saves significant CPU time because skinned mesh animation evaluation is one of the most expensive per-frame operations on mobile.

## 9.4 Emissive Materials

Distance zone rings, scanning highlights, the bus stop countdown display, and Cooper border effects all use emissive (self-illuminating) URP materials. Emissive materials are visible regardless of scene lighting, which is essential because the bus stop scene is a dark evening environment. Emissive materials do not cast light on other surfaces (they are not light sources in URP); they simply appear bright. The emissive intensity is tuned to be clearly visible on the dark wet pavement without being blindingly bright in VR (which can cause discomfort).

## 9.5 Addressable Asset Loading

NPC prefabs are loaded on demand using Unity's Addressable Asset System. When the Scenario State Machine signals that an NPC should enter the scene, the NPC Manager calls Addressables.InstantiateAsync with the NPC's Addressable key. The prefab loads from local storage (not network) in typically under 500ms. During the load, a placeholder object (invisible or a simple silhouette) holds the spawn position. When the prefab is loaded, the NPC is activated and begins its entrance animation. When the NPC exits the scene, its instance is released via Addressables.ReleaseInstance to free memory.

## 9.6 Occlusion Culling

Unity's built-in occlusion culling is enabled for the bus stop scene. The primary benefit is culling background geometry (house facades, trees, far sidewalk sections) that is occluded by the parked cars. Because the play space is small (3m x 3m) and the player's viewpoint is always within this space, the occlusion culling provides modest but worthwhile GPU savings by skipping draw calls for geometry that the parked cars completely block.

# 10. Guardian and Play Space

## 10.1 Play Space Verification

StandGuard VR requires a minimum play space of 10 feet by 10 feet (approximately 3 meters by 3 meters). At application startup, the system uses OVRManager.boundary.GetDimensions(OVRBoundary.BoundaryType.PlayArea) to query the Guardian boundary dimensions. If either dimension is below 3 meters, the application displays a warning screen explaining the minimum requirement and refuses to start the bus stop scenario. Tutorial modules may be accessible in smaller spaces (with a warning) because they have simpler spatial requirements.

## 10.2 Guardian-Aware Level Layout

The virtual bus stop environment is designed so that environmental features serve as implicit boundaries aligned with the physical Guardian boundary. The player feels contained by the game world rather than by an artificial barrier. Parked cars line one side of the sidewalk (corresponding to one Guardian edge), a low hedge borders the opposite side (the other edge), the bench and bus stop sign anchor the center, and the streetlight's warm light pool covers the play area. Beyond the light pool, the environment falls into darkness, which psychologically discourages the player from walking toward the Guardian boundary edges.

At startup, the game checks the known Guardian dimensions and may subtly adjust asset positions (car placement, hedge offset) to match the player's specific boundary shape. NPC movement paths are constrained to remain within the play area. The Criminal exits around the corner of parked cars or into darkness, not by walking to the far edge of the space.

## 10.3 System Vignette Conflict Check

The Quest 3 has a built-in comfort vignette (darkened screen edges during quick movement) that can conflict with StandGuard VR's Cooper Color Code screen border effect, because both systems modify the screen edges. At startup, the application checks whether the system vignette is enabled and, if so, displays a warning explaining the potential conflict and recommending that the player disable the system vignette in Quest Settings for the best experience.

## 10.4 Tutorial Floor Border

In the training room (Tutorial Hub and all tutorial modules), a visible glowing border is rendered on the floor that corresponds to the Guardian boundary. This border serves as a spatial reference for the player, showing them the limits of their movement area. The border is absent in the bus stop scenario, where environmental features (cars, hedge, darkness) serve this purpose diegetically.

# 11. Data Persistence

## 11.1 Saved Data

StandGuard VR persists a small amount of data locally on the Quest 3's internal storage. No cloud save is required for version 1. Persistence uses Unity's PlayerPrefs for simple key-value data or a local JSON file written to Application.persistentDataPath for structured data.

## 11.2 Session-Only Data

The Event Logger's player event stream is held in memory for the duration of the current session only. It is not persisted between sessions. When the player returns to the Main Menu after a debrief, the event log is cleared. In future versions, persisting event logs could enable cross-session analytics (improvement over time), but this is out of scope for v1.

# 12. Third-Party Dependencies

StandGuard VR relies on the following third-party packages and SDKs. All packages must be compatible with Unity 6.3 LTS, the Universal Render Pipeline, IL2CPP scripting backend, and the ARM64 Android target architecture required by Quest 3.

# 13. Build and Deployment

## 13.1 Build Configuration

## 13.2 Signing

The APK must be signed with a release keystore for Quest Store submission. The keystore file, alias, and passwords are configured in Unity's Player Settings > Publishing Settings. The keystore should be stored securely (not in version control) and referenced via a CI/CD environment variable or a local developer configuration file excluded from the repository.

## 13.3 Quest Store Submission Requirements

For Meta Quest Store submission, the build must meet Meta's Technical Requirements Checklist (TRC). Key TRC items relevant to StandGuard VR include:

- 90 FPS sustained throughout the experience (no dropped frames during normal gameplay).

- MSAA 4x anti-aliasing enabled.

- Fixed Foveated Rendering enabled at Medium or High.

- Application properly handles focus loss (pause on headset removal, resume on return).

- Guardian boundary is respected (application does not disable or override Guardian).

- Content advisory and IARC rating applied (expected: Teen for themes of racial harassment and physical assault).

- Privacy policy URL provided if any data is collected (Wit.ai cloud processing requires disclosure).

- Application starts within 4 seconds of launch.

## 13.4 Development Build Flags

A set of development-only flags are available for testing and iteration. These flags are compiled out of release builds using Unity's preprocessor directives (#if DEVELOPMENT_BUILD or a custom STANDGUARD_DEV define).

