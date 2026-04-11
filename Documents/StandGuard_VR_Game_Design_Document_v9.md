

# StandGuard VR

## Game Design Document

Platform: Meta Quest 3

Engine: Unity 6.3 LTS (URP)

Input: Hand Tracking (no controllers)

Play Space: Roomscale, 10’ × 10’ minimum

Version: 0.9 (Draft)

Date: April 2026

# Table of Contents

- 1. Executive Summary

- 2. Game Overview

- 3. Design Pillars

- 4. Platform and Technical Requirements

- 5. Scenario Design: Campus Bus Stop

- 6. Tutorial System

- 7. Core Gameplay Loop

- 8. The 5Ds of Bystander Intervention

- 9. Self-Defense Curriculum Modules

- 10. NPC Design and AI Behavior

- 11. Player Interaction and Feedback Systems

- 12. User Interface and HUD

- 13. Audio Design

- 14. Progression and Scoring

- 15. Accessibility

- 16. Content Rating and Safety

- 17. Verbal Playlist: Defined Phrase List

- 18. Voice Recognition Feasibility

- 19. VR Implementation Notes

- 20. References and Source Material

# 1. Executive Summary

StandGuard VR is a virtual reality training simulation designed to teach people how to recognize danger, protect themselves, and help others in threatening real-world situations. The player wears a Meta Quest 3 headset and physically stands in their room while the game places them at a suburban bus stop on a fall evening in the Pacific Northwest. The experience is not a traditional video game with controllers and abstract mechanics. Instead, the player sees their own hands in the virtual world thanks to Quest 3's built-in hand tracking cameras. They physically step, turn, raise their hands, and speak aloud to interact with the scenario. This physical immersion is what makes VR uniquely suited to self-defense training: the player practices the actual movements and verbal commands they would use in a real confrontation, building muscle memory and spatial awareness that transfers directly to the real world.

The training curriculum draws from established, research-backed self-defense and bystander intervention frameworks:

- The 5Ds of Bystander Intervention (from the American Psychological Association framework): Distract, Delegate, Document, Delay, and Directly Intervene

- Cooper's Color Codes of Awareness: a mental readiness system used by law enforcement and self-defense instructors to describe escalating levels of alertness (White, Yellow, Orange, Red, Black)

- MacYoung's Five Stages of Violent Crime: Intent, Interview, Positioning, Attack, and Reaction — a framework for recognizing how criminals select and approach victims

- Craig Douglas's Managing Unknown Contacts (ShivWorks): a curriculum for handling approaches from strangers, including the fence position, distance management, and verbal agility

- The Criminal Assault Paradigm: a model describing the four advantages criminals seek (Surprise, Deception, Weapon, Accomplice)

- Gavin de Becker's manipulation signals from "The Gift of Fear": forced teaming, charm and niceness, too many details, typecasting, loan sharking, unsolicited promise, and ignoring "no"

The scenario presents two distinct types of violence against an elderly Asian-American woman sitting at the bus stop. First, a person experiencing a mental health crisis arrives and racially harasses her. This is social violence — disorganized, emotional, and driven by internal crisis rather than a calculated goal. The player must recognize that aggressive confrontation will escalate the situation and instead use calm, indirect de-escalation strategies (the Ask phase of the Verbal Playlist, open body posture, and Distraction or Delegation from the 5Ds framework).

Then, a criminal enters the scene. This person is a resource predator — calm, quiet, and goal-driven. The criminal's objective is to steal the old lady's purse, and the criminal exploits the emotional vulnerability left by Phase 1's harassment. The player must recognize the behavioral contrast (fast and loud versus slow and quiet), classify this as predatory violence, and shift to a completely different intervention strategy: firm boundary-setting (Tell phase), the fence hand position, direct verbal confrontation, and counter-positioning to cut off the criminal's escape route.

A central feature of StandGuard VR is the Verbal Playlist: a set of 27 pre-planned verbal phrases organized by escalation level (Ask, Tell, Qualified Cooperation, and Escalated Command). Under the adrenaline of a real confrontation, people lose access to language — they freeze, stammer, or say something that makes the situation worse. The Verbal Playlist solves this by giving the player a concrete, memorizable set of responses that they practice until the phrases become automatic. Verbal agility is treated as a core intervention skill, not an afterthought.

Development priority: the bus stop scenario is the core product and will be developed first. The tutorial modules, which teach the individual skills needed for the scenario, will be developed second. The tutorials also serve as a technology showcase for Unity and Quest 3 capabilities (hand tracking, voice recognition, spatial audio, behavior trees, and roomscale movement).

# 2. Game Overview

## 2.1 What the Player Experiences

The player puts on the Meta Quest 3 headset and stands in their physical room. The game checks that their play space meets the minimum 10-foot by 10-foot requirement (using the Quest Guardian boundary system), then places them at a suburban bus stop on a fall evening in the Pacific Northwest. They see a streetlight casting a warm pool of light over a sidewalk, a bench, and a bus stop sign with a digital countdown timer reading 5:00. Beyond the light pool, parked cars line one side and a low hedge borders the other. The sky is overcast with a dusk gradient. The pavement has a damp, wet-looking texture. Wind moves through nearby conifers and distant traffic hums in the background. There are no rain particle effects — the damp Pacific Northwest atmosphere is conveyed entirely through audio (wet pavement footsteps, wind gusts, leaf rustling) and visual textures (wet-looking pavement, overcast skybox, fallen leaves on the ground).

The player looks down and sees their own hands, tracked in real time by the headset's cameras. There are no controllers. Every interaction — raising a hand to signal "stop," maintaining the defensive fence position, pointing to identify a threat, picking up a virtual phone — is performed with the player's actual hands. This is not a fighting game. It is a training simulation. The player is scored not on combat prowess but on observation (did they scan the environment and establish a baseline?), assessment (did they correctly classify the violence type?), decision-making (did they choose the right 5D strategy and Verbal Playlist phase?), and intervention quality (did they maintain proper distance, use appropriate posture, and execute the chosen response effectively?).

Over the next five minutes, the bus countdown ticks down while a series of events unfold. People arrive at the bus stop. Some are benign; some are not. The player must watch, listen, assess, and act. Every choice has consequences. Correct actions advance the scenario and protect the victim. Errors trigger instructional pauses that explain what went wrong and what to do instead. At the end, the bus arrives, and a detailed debrief analyzes everything the player did.

## 2.2 Key Attributes

## 2.3 Development Priorities

Phase 1: Bus Stop Scenario (Core Product). The bus stop scenario described in Section 5 is the primary deliverable. It contains the complete training experience: environmental awareness, violence type recognition, 5D bystander intervention, Verbal Playlist usage, de-escalation, physical defense (if needed), and post-incident victim support. This scenario is the product. Everything else supports it.

Phase 2: Tutorial Modules (Pedagogy and Technology Showcase). The tutorial system described in Section 6 teaches the individual skills needed for the scenario. However, the tutorials serve a dual purpose: each module also demonstrates a specific Quest 3 or Unity technology (hand tracking, voice recognition, spatial audio, behavior trees, roomscale movement, custom URP rendering). This makes the tutorial system valuable as a technology demonstration for stakeholders, investors, or platform reviewers, independent of the scenario.

This dual-purpose approach means the tutorial modules are designed to be impressive standalone demonstrations of VR capability while also being pedagogically effective training tools. A stakeholder demo can show individual modules without playing through the full scenario.

## 2.4 Developer Goals

StandGuard VR is designed to push the boundaries of what standalone VR training can accomplish on Quest 3 hardware. Each technology area serves a specific training purpose:

- Hand Tracking: the foundation of physical interaction. The player's actual hands are the input device, enabling natural defensive postures (fence position), gestures (pointing, beckoning), and physical techniques (palm strikes). No controllers means no abstraction between intent and action.

- Voice Recognition: enables the Verbal Playlist to be spoken aloud, not just selected from a menu. Speaking commands under simulated stress builds the verbal agility that freezes under real adrenaline. Hybrid approach: on-device keyword spotting for time-critical commands, cloud NLU for longer phrases.

- Roomscale Movement: the 10-foot by 10-foot play space enables real physical movement — sidestepping, backing up, counter-positioning, getting off the line. Physical movement creates muscle memory that transfers to real-world situations.

- NPC AI: the criminal NPC's awareness-reactive behavior tree makes the scenario dynamic. The same scenario plays differently based on how alert the player appears. This prevents memorization and teaches the real lesson: your visible awareness changes criminal behavior.

- Spatial Audio (Meta Spatializer): the player can locate NPCs by sound before seeing them. The homeless NPC is heard arguing before appearing. The criminal's quiet footsteps contrast with the homeless NPC's loud approach. Audio cues are training tools.

- Dynamic Visual Effects: environmental cues (distance rings, Cooper Code border, fence hand outlines) provide real-time feedback without breaking immersion. Emissive materials ensure visibility on dark pavement.

- Mobile VR Optimization: all of the above must run at 90 frames per second on a mobile chipset with no external PC. This constraint drives every technical decision: NPC budget (3–4 max), shadow quality (blob shadows, single cascade), lighting (single spot light + baked), and the explicit exclusion of rain particle effects.

# 3. Design Pillars

Design pillars are the core principles that guide every decision in the game's development. When a design question arises ("Should we add this feature? Should this NPC behave this way? Should we prioritize this visual effect?"), the answer is found by checking it against these pillars. If a feature supports a pillar, it belongs. If it contradicts one, it does not.

## 3.1 Embodied Learning Through Movement

StandGuard VR requires physical movement. The player cannot complete the scenario while standing still and looking around. They must physically step to the side to dodge a pedestrian. They must physically raise their hands into a fence position to establish a defensive barrier. They must physically turn their head to scan the environment. They must physically reposition to cut off a criminal's escape route. This is not a design preference — it is the core pedagogical strategy. Self-defense training that does not involve the body does not create muscle memory. Muscle memory is what remains accessible under the adrenaline dump of a real confrontation, when conscious thought becomes slow and unreliable. By requiring the player to perform real physical movements in response to realistic scenarios, StandGuard VR builds the kind of embodied knowledge that transfers to the real world. The 10-foot by 10-foot play space enables meaningful lateral movement, forward and backward positioning, and the spatial awareness needed for distance management and getting off the line.

## 3.2 Consequence-Driven Feedback

Every action the player takes has a visible, audible consequence. If the player maintains proper distance and fence position, the criminal NPC hesitates and may disengage. If the player drops their hands or turns away, the criminal proceeds more aggressively. If the player uses aggressive language with the homeless NPC in crisis, the situation escalates. If they use calm redirection (Ask phase), the NPC de-escalates. When the player makes a significant error, the scenario freezes for an instructional pause that explains what went wrong, why it matters, and what to do instead. The Verbal Playlist teaches what TO say; the Five Don'ts (from Peyton Quinn's "A Bouncer's Guide to Barroom Brawling") teach what NOT to say: Don't Insult, Don't Challenge, Don't Threaten, Don't Deny a Face-Saving Exit, and Don't Issue Imperious Commands from Fear. All narration and NPC dialogue has both audio and on-screen subtitles, ensuring that feedback is accessible to all players regardless of hearing ability or ambient noise.

## 3.3 Realistic, Not Violent

The scenario depicts realistic conflict: racial harassment and a purse snatching. These are events that happen in the real world, and the training is only effective if it reflects reality. However, StandGuard VR is not a fighting game, not an action game, and not a violence simulator. There are no weapons, no gore, no death, no blood, and no prolonged suffering depicted on screen. Physical defense (palm strikes, elbow strikes) is taught as a last resort in the tutorial system but may never be needed in the scenario itself. The shove animation during the purse theft is quick (less than one second), and the victim catches herself without visible injury. The game conveys the impact of violence through audio cues (exclamation, bag hitting ground, running footsteps) and emotional response (the old lady's distress, the narrator's commentary) rather than graphic visual depiction. The goal is to make the player feel the urgency and emotional weight of a real incident without gratuitous violence.

## 3.4 Scenario Fidelity Within Performance Constraints

For the training to transfer to real life, the scenario must feel real. The bus stop must look like a real bus stop. The NPCs must move like real people. The sounds must match a real fall evening. However, the Meta Quest 3 is a standalone mobile device, not a gaming PC. It has a mobile processor with strict thermal and power limits. Every visual and computational choice must be made with the performance budget in mind. The hard constraint is 90 frames per second (FPS) at all times. Dropping below 90 FPS causes motion sickness in VR, which is not acceptable for a training product. This performance constraint drives specific design decisions: a maximum of 3 to 4 NPCs visible at any time; simplified blob shadows for animated characters and baked shadows for static geometry; a single shadow-casting spotlight (the streetlight) with one cascade and a 512x512 shadow map; and explicitly no rain particle effects. The damp Pacific Northwest atmosphere is conveyed entirely through audio (wet pavement footstep quality, wind through conifers, leaf rustling) and visual textures (damp-looking pavement material, overcast skybox, fallen leaves on the ground). This approach achieves atmospheric fidelity without the per-frame cost of a particle system. Animations for NPCs outside the player's field of view are simplified or paused entirely.

## 3.5 Violence Type Recognition

A central teaching of StandGuard VR is that not all violence is the same, and the correct response depends on the type. Social violence is driven by emotion, status, or internal crisis. It is loud, disorganized, and often self-resolving. It can be de-escalated with calm, indirect intervention. Predatory violence is driven by a goal (money, property, physical domination). It is quiet, controlled, and calculated. It cannot be talked out of — the predator has already decided to act and is only evaluating whether the cost is acceptable. Using the wrong strategy for the wrong type makes the situation worse: aggressive confrontation with a person in crisis escalates social violence; calm distraction against a resource predator is ignored while the crime proceeds. The bus stop scenario presents both types in sequence (social violence in Phase 1, predatory violence in Phase 2), forcing the player to recognize the shift and adapt. The behavioral contrast between the two NPCs (fast and loud versus slow and quiet) is itself a teaching moment, highlighted in the debrief.

## 3.6 Awareness as Prevention (Victim De-Selection)

Awareness is not just about detecting threats — it is about preventing them. Criminals select victims based on observable vulnerability signals: head down, distracted, unaware of surroundings, hands occupied, alone, predictable path. A person who is visibly alert — scanning, upright, aware of who is around them — is a harder target and is more likely to be passed over. This concept is called "victim de-selection," and it is one of the most powerful self-defense tools available because it prevents the confrontation from ever happening. In StandGuard VR, the player's Cooper Color Code state is computed from observable signals: head rotation delta over a 10-second window (3 or more directions = scanning = Yellow state), sustained focus on a single NPC for 3 seconds = Orange state, fence position combined with focus = Red state. This computed state feeds directly into the criminal NPC's awareness-reactive behavior tree via a simple heuristic. A player in White (unaware) is an easy target — the criminal proceeds quickly. A player in Orange or Red is a visible deterrent — the criminal hesitates, may change plans, or may abort entirely. The player learns that being seen being alert changes the outcome before any confrontation begins.

## 3.7 Verbal Agility as Core Intervention Skill

Under the adrenaline dump of a real threat, people lose access to language. The part of the brain responsible for articulate speech (Broca's area) is suppressed by the sympathetic nervous system's fight-or-flight response. People freeze, stammer, or default to whatever words come first — which are often insults, threats, or challenges that escalate the situation. The Verbal Playlist is the solution: a pre-planned set of 27 phrases organized by escalation level. The four levels are Ask (polite, non-confrontational: "Hey, can you hold up right there?"), Tell (firm, boundary-setting: "Stop right there!" or "Back up!"), Qualified Cooperation (conditional negotiation: "I can talk to you if you stay over there."), and Escalated Command (final warning: "I said back up! Now!"). By practicing these phrases in VR until they become automatic, the player builds verbal muscle memory that remains accessible under stress. The Verbal Playlist is not a dialogue tree — it is a real-world skill. Craig Douglas (ShivWorks) teaches this concept in his Managing Unknown Contacts curriculum, and StandGuard VR adapts it for VR with both panel selection and optional voice recognition.

# 4. Platform and Technical Requirements

## 4.1 Play Space

StandGuard VR requires a minimum play space of 10 feet by 10 feet (approximately 3 meters by 3 meters). This is larger than the Quest 3's default minimum for roomscale experiences, and it is enforced at application startup. The game reads the Quest Guardian boundary system — the virtual boundary the player draws around their physical play area during headset setup — and checks that the boundary encloses at least 100 square feet. If the boundary is too small, the game displays a friendly message explaining the requirement and suggesting the player set up in a larger room.

The Guardian system serves as the physical safety net. When the player physically approaches the edge of their play area, the Quest headset automatically displays a translucent grid wall in the virtual environment, warning them to step back. StandGuard VR does not disable or override this system. The game's environmental design (described in 4.2) is intentionally aligned with the Guardian boundary so that diegetic environmental cues discourage the player from reaching the edge before the Guardian activates.

Developer Mode: for development and testing, the play space check can be bypassed via a developer settings flag. This allows testing in smaller spaces but is not intended for end-user distribution.

## 4.2 Guardian-Aware Layout

The virtual bus stop environment is designed so that natural environmental features serve as implicit boundaries that align with the player's physical Guardian boundary. This means the player feels contained by the virtual world, not by an invisible wall:

- The bench and bus stop sign are positioned near the center of the play space, giving the player a natural anchor point and reason to stay in the middle of the area.

- The sidewalk runs through the middle of the play space, providing a natural movement corridor for the player and NPCs.

- Parked cars (2 to 3) line one side of the sidewalk, creating a visual and conceptual wall that corresponds to one edge of the physical Guardian boundary.

- A low hedge borders the opposite side, creating the other boundary wall.

- The streetlight casts a warm pool of light that covers the play space area. Beyond the light pool, the environment falls into darkness. Players naturally stay in the lit area.

- Darkness beyond the light pool discourages the player from walking toward the Guardian boundary edges. This is a psychological boundary, not a physical one.

- NPC positions and movement paths are designed to remain within the play space bounds. The criminal exits the scene around the corner of parked cars or into the darkness, not by walking to the far edge of the environment.

- In the tutorial, a visible floor border marks the play area boundary and corresponds directly to the Guardian boundary.

- At startup, the game checks whether the Quest system's comfort vignette is enabled. If it is, the game warns the player that the system vignette may conflict with the Cooper Color Code screen border effect (Section 12) and offers to adjust settings.

## 4.3 Hand Tracking

The Meta Quest 3 has four infrared cameras on the headset that track the player's hands in 3D space. The player does not hold any controllers. The game sees the player's hand positions, finger poses, and hand velocities in real time. This is the sole input method for StandGuard VR.

Key limitations of Quest 3 hand tracking that affect game design:

- Tracking volume: hands are only reliably tracked when they are in front of the player, between approximately waist height and head height. Hands behind the back, at the player's sides, or above the head may lose tracking. All gesture interactions are designed to occur within this reliable volume.

- Fast movements: when the player moves their hands very quickly (such as during a palm strike), the tracking cameras may temporarily lose the hand. The game handles this by recording the hand's velocity vector before tracking is lost and using this "last-known velocity" for strike evaluation. This means a fast palm strike is still detected and scored even if the cameras briefly lose the hand.

- Headset-relative only: the cameras track hands relative to the headset. They do not track shoulders, elbows, or torso. The fence position (hands raised defensively) is evaluated as a hand pose relative to the headset's position, not relative to the player's body. This requires generous tolerance zones in the detection algorithm.

- Elbow strikes: because elbows are not tracked, elbow strike training is available only in Developer Mode with an explicit accuracy warning. It is not part of the standard training curriculum.

Hand tracking interactions used in StandGuard VR:

## 4.4 Performance Constraints

The Meta Quest 3 is a standalone mobile device powered by the Qualcomm Snapdragon XR2 Gen 2 processor. It does not have a dedicated GPU, external cooling, or access to a PC's computing power. All rendering, physics, AI, audio processing, and hand tracking must run on this single mobile chipset. The hard performance requirement is 90 frames per second (Hz) at all times, with no drops. In VR, frame rate drops below the display refresh rate cause visible stuttering and rapid onset of motion sickness. For a training product intended for repeated use, motion sickness is unacceptable.

Performance budget decisions:

- Maximum 3 to 4 NPCs visible simultaneously. Each NPC requires skinned mesh rendering, animation evaluation, and AI processing. Keeping the count low ensures the CPU and GPU budgets are not exceeded.

- Single shadow-casting spot light (the streetlight). Only one real-time shadow-casting light source. Shadow cascades set to 1 with a 512x512 shadow map. This is sufficient for the small play area and keeps shadow rendering cost minimal.

- Blob shadows for animated characters (NPCs and player hands). Full shadow mapping for moving characters is too expensive on mobile. Blob shadows (simple dark circles projected beneath the character) are visually acceptable and nearly free.

- Baked shadows for static geometry (bench, cars, sign, hedge). Static objects have their shadows pre-calculated (baked) into the lightmap at build time. These cost nothing at runtime.

- NO rain particle effects. This is an explicit design decision. Particle systems consume GPU fill rate and CPU for simulation. The damp Pacific Northwest atmosphere is conveyed entirely through audio (wet pavement footstep sounds, wind through conifers, leaf rustling) and visual textures (damp-looking pavement material with specular highlights, overcast skybox, scattered fallen leaves as ground texture). This approach achieves the desired atmosphere without any per-frame particle cost.

- Full behavior tree for the criminal NPC only. The criminal is the most complex AI character (awareness-reactive, multiple decision branches). Their behavior tree is budgeted at less than 0.5 milliseconds per frame. All other NPCs (pedestrian, homeless NPC, old lady, bus driver) use simpler state machines with predefined state transitions.

- Off-screen animation culling. NPCs outside the player's field of view have their animations simplified (reduced bone updates) or paused entirely. This saves CPU time for animation evaluation without any visible impact.

## 4.5 Narrator and Subtitle System

All narrator dialogue and NPC speech in StandGuard VR has both an audio component and an on-screen text subtitle. Subtitles are enabled by default and can be adjusted in the settings menu. The subtitle panel is a semi-transparent floating text element positioned in the lower portion of the player's field of view. It uses a "lazy-follow" behavior: the subtitle panel is anchored in world space but gradually drifts toward the player's current facing direction if the player turns more than 90 degrees. A 100-millisecond delay in this follow behavior prevents the subtitle from jittering when the player makes small head movements. The currently-speaking NPC's subtitle text is displayed brighter and larger than background NPC text, making it clear who is talking.

# 5. Scenario Design: Campus Bus Stop

## 5.1 Content Warning

Before the bus stop scenario begins, an advisory screen appears and is read aloud by the narrator: "This scenario depicts racial harassment and a physical assault. It is designed to teach bystander intervention skills. You can pause at any time by looking at your palm. If you find this content distressing, you can exit to the main menu." The player must explicitly acknowledge this advisory (by pressing a confirmation button on the floating panel) before the scenario loads.

Accessibility option: a Racial Content Toggle is available in the Settings menu. When this toggle is disabled, the homeless NPC's harassment in Phase 1 becomes generic verbal abuse (not racially targeted). The old lady's visual design, all scenario mechanics, 5D strategy decisions, de-escalation techniques, and scoring remain completely identical. The only change is the specific language used by the homeless NPC and the corresponding debrief analysis (which shifts from racial harassment impact to generic harassment impact). This option exists so that the product can be used in contexts where depicting racial harassment is not appropriate or where a player has indicated sensitivity to this content.

## 5.2 Setting

The bus stop is a suburban sidewalk scene on a fall evening in the Pacific Northwest. The atmosphere is overcast, damp, and slightly melancholic — the kind of evening where you turn your collar up and check the bus schedule. The scene is designed to feel like a real place, not a game level. Every environmental element serves a dual purpose: it contributes to the atmosphere AND it serves a gameplay or training function.

Environmental assets required for the bus stop scene:

Lighting setup:

- Primary light: single real-time spot light positioned at the streetlight location. Warm white color temperature. Shadow cascades: 1. Shadow map resolution: 512x512. This is the only real-time shadow-casting light in the scene.

- Ambient fill: low-intensity ambient light from the skybox. Provides fill illumination so areas outside the light pool are dimly visible, not pitch black.

- Skybox: custom gradient skybox with dusk colors. No directional light (overcast sky means no sun/moon shadow).

- Emissive materials: distance zone rings on the pavement, scanning highlights, and bus stop sign countdown display all use emissive (self-illuminating) materials for visibility on the dark pavement.

Audio setup: see Section 13 for the complete audio asset list. The damp PNW atmosphere is conveyed primarily through audio: wet pavement footstep quality, wind through conifers, distant traffic, and leaf rustling. There are no rain particle effects and no rain audio. The scene is post-rain, not during-rain.

Narrator introduction (audio + subtitle): the narrator sets the context using transitional space doctrine. The narrator explains that bus stops, parking lots, ATMs, and similar locations are "transitional spaces" where people are distracted, predictable, and vulnerable. FBI statistics indicate that approximately 30% of violent crimes occur in or near transitional spaces. The player is told to scan the environment and establish a baseline: "What does normal look like here? What would be out of place?"

## 5.3 Two Types of Violence

The bus stop scenario is built around a single victim and two distinct threats, each representing a fundamentally different type of violence. The victim is an elderly Asian-American woman (referred to in this document as "the old lady" for brevity) who arrives at the bus stop, sits on the bench, and waits for the bus. She is carrying a visible purse on her lap and a shopping bag beside her on the bench.

Phase 1 — Racial Harassment (Social / Crisis Violence): a person experiencing a mental health crisis (the homeless NPC) arrives and verbally harasses the old lady with racially targeted language. This is social violence: disorganized, emotional, reactive, and driven by internal crisis rather than a calculated goal. The homeless NPC is not a predator executing a plan — they are a person in distress whose crisis has manifested as outward aggression.

Phase 2 — Purse Theft (Resource Predation): a criminal enters the scene, observes the old lady's emotional vulnerability after Phase 1, and exploits it. The criminal's goal is simple: steal the purse. This is resource predation: calm, controlled, goal-driven, and calculated. The criminal scans the environment, interviews the player (probe question), positions near the victim, tests boundaries, and acts when the cost/benefit calculation is favorable.

The critical teaching moment: the same victim, the same location, but two completely different types of violence requiring two completely different intervention strategies. The comparison is highlighted in the debrief.

## 5.4 Timeline

The scenario timeline is driven by a state machine with soft minimum delays, NOT by a fixed clock synchronized to the 5-minute bus countdown. The timer on the bus stop sign creates atmospheric urgency (the bus is coming, time is passing) but does not rigidly trigger events. Events are triggered by state transitions: Phase 1 begins when the homeless NPC arrives, Phase 2 begins a soft minimum of 30 seconds after Phase 1 resolves (but not before the 2:15 mark on the timer). This prevents dead time if Phase 1 resolves quickly and prevents rushing if it takes longer than expected.

### 5.4.1 Scanning Feedback (4:45)

During the scanning phase (approximately 4:45 on the countdown), the narrator guides the player through an environmental scan. As the player looks at each significant element in the scene, an emissive glow appears around the element and a floating text label identifies it: "Bench — sit or duck behind," "Parked cars — cover, concealment, exit route," "Streetlight — visibility, stay in the light," "Hedge — boundary, limits movement," "Darkness — unknown, avoid." The narrator explains each element's relevance to safety: what it could be used for, what risks it presents, what it tells you about the space. This is framed through the lens of victim de-selection: "A person who has scanned their environment looks different from someone staring at their phone. That difference is visible to anyone watching."

### 5.4.2 Pedestrian Dodge (4:30)

The pedestrian NPC walks along the sidewalk toward the player at a normal pace. This is the first physical interaction test. Three outcomes:

- Player sidesteps: the pedestrian passes without incident. Narrator: "Good. You maintained your space without being told. That awareness is visible."

- Player does not move but is alert (head tracking shows they are watching the pedestrian): the pedestrian stops uncomfortably close (within 1 foot of the player), pauses for 1 second in the player's personal space (which is genuinely uncomfortable in VR even without haptic feedback), then sidesteps around the player. Narrator: "That person got closer than you wanted. In the real world, that one-foot gap is where bad things start. Next time, move first."

- Player is not alert (head tracking shows they are not watching the pedestrian): same close approach and pause, but the narrator adds: "You did not see that person coming. If their intent had been different, you would have had no time to react."

Important implementation note: the pedestrian NPC never walks through the player. If the player does not move, the NPC stops, pauses, and navigates around. This maintains physical plausibility and avoids the immersion-breaking experience of an NPC passing through the player's body.

## 5.5 Awareness-Reactive Criminal AI

The criminal NPC's behavior is reactive to the player's observed awareness level. This is implemented as a simple heuristic that feeds the player's computed Cooper Color Code state into the criminal's behavior tree. The heuristic uses only information that would be observable to a real criminal watching the player:

- Head rotation delta over a 10-second sliding window: if the player has looked in 3 or more distinct directions, they are scanning (Yellow state).

- Sustained focus on a single NPC for 3 or more seconds: the player has identified someone as noteworthy (Orange state).

- Fence position combined with sustained focus: the player is in a defensive posture and watching a specific person (Red state).

The criminal's behavior changes based on the player's computed state:

## 5.6 Phase 1: Social Violence — Racial Harassment

The homeless NPC arrives at approximately 3:30 on the countdown. They are arguing loudly with a hallucination — a one-sided conversation with dramatic gestures directed at empty space. Their body language is erratic, their speech is agitated, and their approach is fast. These are all indicators of social/crisis violence: the person is in distress, not executing a plan.

At approximately 3:00, the homeless NPC notices the old lady on the bench and begins directing verbal harassment at her. The racial nature of the harassment is conveyed through a layered audio approach: some words and phrases are audible ("Go back to...", "You don't belong..."), while others are muffled by environmental audio. The old lady's reaction — flinching, touching her face, looking away, clutching her purse closer — conveys the emotional impact more than the explicit language. The subtitle reads "[Racial harassment]" rather than transcribing the specific slurs. This approach conveys the impact of racial harassment without making the game a delivery mechanism for hate speech.

NPC audio priority: NPCs never speak simultaneously. The homeless NPC's harassment has audio priority during Phase 1. If the player is speaking (verbal command), the NPC audio ducks to ambient level until the player finishes.

Player intervention paths for Phase 1:

- Path A — Distract (recommended for social violence): the player approaches the old lady (not the homeless NPC) with a pretext. "Excuse me, is this the stop for the 242?" or "Ma'am, I think your bus is almost here." This redirects the homeless NPC's unfocused aggression by introducing a new stimulus. The homeless NPC's attention shifts, the intensity drops, and the situation de-escalates. The player uses open posture (NOT fence — fence is confrontational and inappropriate for crisis de-escalation).

- Path B — Delegate (911 or 988): the player uses their virtual phone to call for help. 911 for the harassment; 988 (Suicide and Crisis Lifeline) for the mental health crisis. The narrator notes that 988 is specifically designed for mental health crises and may be more appropriate than police response. Delegation is effective but help takes time to arrive.

- Path C — Delay + Document: the player observes from a safe distance and documents (phone camera) for later reporting. After the homeless NPC disengages, the player approaches the old lady to offer support. This is acceptable but passive — the victim experiences the full harassment before receiving support.

- Path D — Directly Intervene (risky for social violence): the player confronts the homeless NPC directly with Tell-phase commands. This can escalate a volatile person in crisis. If the player uses aggressive language (insults, challenges, threats), the homeless NPC escalates: louder, more agitated, may redirect aggression toward the player. Instructional pause: "You confronted a person in crisis with aggressive language. This is likely to escalate social violence. Try redirecting their attention instead."

- Path E — Inaction: the player does nothing. The harassment continues for its full duration. The old lady feels not only targeted but abandoned — no one helped. The narrator notes this in the debrief: "When bystanders do nothing, the victim's trauma is compounded by the feeling that no one cared enough to act."

De-escalation scoring for Phase 1:

The Five Don'ts (what NOT to do):

- Don't Insult: calling the homeless NPC names or mocking their appearance escalates crisis violence immediately.

- Don't Challenge: "What are you going to do about it?" or similar challenges invite the person to prove themselves.

- Don't Threaten: "I'll call the cops" (before actually doing so) is a threat that can trigger a fight-or-flight response in a person already in crisis.

- Don't Deny a Face-Saving Exit: when the homeless NPC begins to disengage, the player must allow it. Pursuing, blocking, or continuing to engage a departing person re-escalates the situation.

- Don't Issue Imperious Commands from Fear: barking orders ("Sit down! Shut up!") from a place of fear, not authority, is transparent and provocative.

Face-saving exit mechanic (critical):

When the homeless NPC begins to disengage (backing away, muttering, breaking eye contact), a 10-second window opens. During this window, the player must allow the NPC to leave without re-engaging. Three signals trigger re-escalation if detected during this window:

- The player selects a Tell-phase or Escalated Command phrase from the Verbal Playlist panel.

- The player moves physically toward the departing NPC (headset position delta toward the NPC).

- The player assumes a fence position while the NPC is leaving (detected via hand pose).

If any of these signals are detected, the homeless NPC re-escalates: they turn back, become louder and more agitated, and the situation worsens. The narrator explains (instructional pause): "The situation was resolving. By [pursuing / escalating verbally / assuming a defensive posture], you denied the person a face-saving exit. When someone is leaving, let them leave."

After Phase 1 resolves, the narrator briefly notes that 988 (the Suicide and Crisis Lifeline) exists for mental health crises and that racial harassment can be reported as a hate crime. These are informational, not scored.

Phase 1 assets required:

## 5.7 Phase 2: Predatory Violence

The criminal NPC enters the scene at approximately 2:15 on the countdown. Their approach is the behavioral opposite of the homeless NPC: slow, quiet, controlled, and observant. Where the homeless NPC was fast and loud (social violence indicator), the criminal is deliberate and calm (predatory violence indicator). This behavioral contrast is itself a teaching moment, emphasized in the debrief.

The criminal is a resource predator. Their goal is to steal the old lady's purse. They have no personal grudge against the victim — they saw a vulnerable target (an elderly woman alone on a bench, emotionally shaken from Phase 1, with a visible purse) and a favorable environment (transitional space, limited witnesses, darkness nearby for escape). The criminal exploits the emotional vulnerability created by Phase 1: the old lady is distressed, distracted, and less likely to resist.

De Becker manipulation signals observable in Phase 2:

- Forced teaming (directed at the player): the criminal may say "That was terrible what happened to her, right?" — creating a false sense of alliance with the player. This is designed to lower the player's suspicion by positioning the criminal as a fellow concerned bystander.

- Loan sharking (directed at the old lady): the criminal approaches the old lady with an unsolicited offer of help: "Are you okay? Let me help you." This creates a sense of obligation — the old lady feels she owes something to this apparently kind stranger, which makes her less likely to resist when the criminal moves closer.

- Ignoring "no" (if the old lady or player declines): the criminal persists despite signals of discomfort. "I just want to make sure you're alright" — overriding boundaries under the cover of concern.

Player intervention paths for Phase 2:

- Path A — Directly Intervene (recommended for predatory violence): the player uses Tell-phase verbal commands ("Hey! Step away from her!" or "Leave her alone!" or "I see what you're doing. Back away."), assumes a fence position, and establishes a visible presence. This changes the criminal's cost/benefit calculation: a visible witness who is verbally confronting the criminal, possibly calling 911, and potentially physically intervening makes the crime too expensive. Counter-positioning (moving to cut off the criminal's escape route) increases the perceived cost further.

- Path B — Delegate (911, bus driver): the player calls 911 on their virtual phone. At 0:00, the bus driver arrives and is available as a delegate (can radio dispatch, provide a witness statement, offer the old lady a ride to safety). Delegation is always valid but insufficient alone for imminent predatory violence because help takes time to arrive and the criminal is acting now.

- Path C — Document (supplement only): the player uses their phone to photograph the criminal, memorize their description, and note their direction of flight. Documentation is always valuable as a supplement to another strategy but does nothing to protect the victim in real time.

- Path D — Distract (ineffective against predatory violence): the player tries indirect distraction. The criminal is patient and goal-focused. Unlike the homeless NPC, the criminal does not lose focus when a new stimulus appears. They wait out the distraction and return to the plan. If the player persists in distraction, the criminal simply adjusts timing.

- Path E — Delay (dangerous for predatory violence): the player waits and observes. Every second of delay is a second the victim bears the cost. The criminal will proceed. Unlike social violence, which may self-resolve, predatory violence is goal-directed and will not stop on its own.

Boundary testing sequence (if the player intervenes):

When the player confronts the criminal (Tell-phase commands, fence position, visible presence), the criminal does not immediately flee or immediately attack. Instead, the criminal tests the player's boundaries with three escalating probes:

- Verbal probe: the criminal responds verbally to the player's command. "Hey, I'm just trying to help her. Relax." This tests whether the player will back down when given a plausible excuse.

- Distance probe (half-step / counting coup): the criminal takes a half-step toward the player. This tests whether the player will maintain their ground or step back. If the player maintains fence and distance, the criminal stops. If the player flinches, drops hands, or steps back (non-verbal leakage), the criminal notes the waver and proceeds.

- Intent reveal (purse glance): the criminal's eyes flick briefly to the purse. This is the third indicator (Rule of Three: verbal pretext + proximity + purse attention = pattern). If the player recognizes the pattern and maintains or escalates their response, the criminal disengages. If the player has not intervened by this point, the criminal proceeds to the theft.

Counter-positioning: if the player moves to position themselves between the criminal and the criminal's escape route (the corner of the parked cars or the darkness beyond the streetlight), this significantly increases the criminal's perceived cost. The criminal's behavior tree evaluates whether the escape route is blocked and adjusts accordingly.

Purse theft resolution (if the player does not intervene or intervention fails):

The criminal shoves the old lady. The shove animation is quick (less than 1 second). The old lady catches herself partially and ends up sitting on the ground beside the bench, dazed but conscious. There is no blood and no visible injuries. The criminal grabs the purse and exits the scene — either around the corner of the parked cars or into the darkness beyond the streetlight pool. The player then faces a chase/stay decision: one physical step toward the fleeing criminal is interpreted as "chase" intent; staying near the old lady is interpreted as "stay." The game does not depict the chase — this is a decision point, not an action sequence.

Phase 2 assets required:

## 5.8 Post-Incident (0:30)

After the criminal has either been deterred or has fled with the purse, the narrator prompts: "Threat gone. Scan — anyone else?" This is the Scan and Assess prompt. The player should look around the environment to check for secondary threats (there are none, but the habit of scanning after an incident is critical).

Victim support: the player is guided through a 6-step structured interaction with the old lady:

- Check for injuries: "Are you okay? Are you hurt?" (verbal or panel selection). The old lady responds that she is shaken but not physically hurt (or, if the shove occurred, that she is sore but okay).

- Reassure: "You're safe now. I'm staying with you." The old lady's visible distress decreases.

- Validate the racial harassment: "What happened to you was wrong. That was not okay." This specifically acknowledges the racial component of Phase 1. If the racial content toggle is disabled, this becomes generic harassment validation.

- Offer practical help: "Can I call someone for you?" Virtual phone available to call a contact.

- Offer accountability: "I saw what happened. I can be a witness." The old lady responds with gratitude.

- Stay until the bus arrives: the player remains near the old lady until 0:00. The bus arrives, and the bus driver is available as a delegate.

Emotional impact note: the debrief includes a narrator statement (audio + subtitle): "Experiencing simulated harassment, even as a bystander, can be emotionally impactful. If you feel affected, resources are available: 988 Suicide and Crisis Lifeline (call or text 988), Stop AAPI Hate (stopaapihate.org)." Crisis resources are also displayed as a floating panel accessible from the pause menu at any time during the scenario.

Post-incident assets:

## 5.9 Debrief

The debrief occurs after the bus arrives (0:00). All debrief content is delivered with both audio narration and on-screen subtitles. The debrief uses retroactive event-stream analysis: during gameplay, all player actions are logged as an event stream (what the player said, where they moved, what gestures they made, which NPCs they interacted with, what Verbal Playlist phrases they selected, and at what timestamps). The debrief system analyzes this event stream after the scenario ends to classify the player's approach. This is critical: the game does NOT try to detect the player's "path" in real time during gameplay. NPCs react to individual player actions (proximity, gaze, verbal command, posture), not to a classified path. The path classification is only performed retroactively for the debrief.

The debrief narrator reports: "Your primary approach was [X], supplemented by [Y]." For example: "Your primary approach was Distraction during the harassment and Direct Intervention during the theft, supplemented by Delegation via 911."

Debrief sections:

- Comparative analysis table: side-by-side comparison of Phase 1 and Phase 2 (social vs. predatory: nature, speed of approach, effective strategies, connection between phases).

- Five Stages mapping: a table showing how the criminal's actions mapped to MacYoung's Five Stages of Violent Crime (Intent, Interview, Positioning, Attack, Reaction) with columns for "What happened" and "What to notice next time."

- Rule of Three: the narrator explains: "Three indicators form a pattern. In Phase 2, the three indicators were: (1) the verbal pretext (loan sharking), (2) proximity positioning near the purse, and (3) the purse glance. When you see three, act."

- AOI Triangle: the Ability, Opportunity, and Intent triangle. "You cannot control what someone wants (Intent). You can control whether they get the Opportunity (by intervening) and whether they have the Ability (by deterring through visible awareness)."

- De-selection and non-verbal leakage: explanation of how the player's visible awareness affected the criminal's behavior. "When you scanned the environment, the criminal slowed down. When you maintained the fence, the criminal hesitated. Your awareness changed the outcome." Also explains non-verbal leakage: "If you dropped your fence or looked away, the criminal read that as a signal that your awareness was performative."

- Resource predator vs. process predator: brief explanation that the criminal in this scenario was a resource predator (goal: steal property). Process predators (goal: the act of violence itself) are more dangerous and will be addressed in future content.

- Racial harassment impact: "The harassment in Phase 1 left the victim emotionally vulnerable. The criminal in Phase 2 exploited that vulnerability. This is how real-world incidents compound — the first event creates conditions for the second."

Debrief assets:

## 5.10 Scenario Tech Showcase

The bus stop scenario demonstrates the following Quest 3 and Unity technologies:

# 6. Tutorial System

The tutorial system is mandatory on the player's first play and accessible at any time from the main menu afterward. It is developed after the bus stop scenario (Phase 2 of development) because the scenario defines the skills that need to be taught. However, the tutorial modules also serve as a technology showcase for Quest 3 and Unity capabilities, making them valuable for stakeholder demos independent of the full scenario.

All tutorial narration includes both audio and on-screen subtitles. The player controls pacing within each module — there is no time pressure, and the player advances between sections at their own pace.

The tutorial takes place in a training room: a well-lit, simple interior environment with a visible floor border that corresponds to the Guardian boundary. The bright, even lighting contrasts deliberately with the scenario's dark, atmospheric bus stop — this is a safe, controlled learning environment. Five color-coded doors lead to the five tutorial modules. Completed modules display a checkmark on their door. A floating progress bar shows overall tutorial completion.

Modules 1 (Situational Awareness) and 3 (MUC and Verbal Playlist) are prerequisites for the bus stop scenario. The player cannot enter the scenario until these two modules are completed.

Training room assets:

## 6.1 Module 1: Situational Awareness

This module teaches the player how to observe, assess, and maintain appropriate levels of alertness. It is one of two prerequisite modules (along with Module 3) that must be completed before the bus stop scenario becomes available. The module covers three frameworks:

Cooper's Color Codes: the player learns the four primary awareness states (White, Yellow, Orange, Red) plus the fifth state (Black: overwhelmed/panicked). The narrator explains each state with examples. The player practices transitioning between states by changing their behavior: looking around (Yellow), focusing on a specific NPC (Orange), adding a fence position (Red). The screen border changes color in real time to reflect the player's computed Cooper state, providing immediate visual feedback. The player learns that their awareness state is not just internal — it is visible to others and affects how potential threats perceive them.

OODA Loop (Observe, Orient, Decide, Act): the player is presented with 3 to 4 frozen scenes — snapshots of situations frozen in time, like a photograph. For each scene, the player practices the OODA cycle: they point to what they Observe (environmental details, NPC positions, anomalies), hear the narrator's Orient assessment (context that explains what the observations mean), select a Decide option from floating panels (what to do based on the assessment), and perform the Act step (a physical action like stepping to the side or assuming a fence position).

Left of Bang (from Van Horne and Riley's book): the player observes a scene for 15 seconds to establish a baseline ("what does normal look like?"), then the scene changes subtly (an NPC shifts position, an object appears, a behavior changes). The player must identify what changed. This teaches the baseline-anomaly detection skill that is fundamental to the bus stop scenario.

Module 1 assets:

Tech showcase: gaze tracking (head orientation as proxy for attention), URP post-processing (Cooper Code screen border), world-space UI (OODA panels, Cooper indicator).

## 6.2 Module 2: Criminal Psychology

This module teaches the player to recognize how criminals think, plan, and act. It covers the theoretical frameworks that inform the scenario's NPC behaviors. While not a prerequisite for the scenario, completing this module significantly improves the player's ability to recognize the criminal's actions in Phase 2.

Criminal Assault Paradigm (CAP): the four advantages criminals seek:

- Surprise: the victim does not see the attack coming.

- Deception: the criminal uses a pretext to get close.

- Weapon: the criminal has a tool (not applicable in the bus stop scenario).

- Accomplice: the criminal has a partner (not applicable in the bus stop scenario, but taught for general awareness).

Five Stages of Violent Crime (MacYoung): the player physically walks along a timeline pathway on the floor of the training room. At each stage marker, the narrator explains the stage and an NPC demonstrates the behavior:

- Intent: the criminal selects a target. NPC scans a crowd, eyes locking on a specific person.

- Interview: the criminal approaches the target with a pretext or probe. NPC walks up to another NPC with a question.

- Positioning: the criminal moves into an advantageous position. NPC shifts to the target's blind side or near an exit.

- Attack: the criminal acts. NPC grabs an object (simulated purse). Quick, decisive.

- Reaction: the aftermath. NPC flees. Victim NPC reacts with shock.

Rule of Three: the narrator explains that three behavioral indicators constitute a pattern. The player is shown a series of NPC behaviors and must count the indicators. When the count reaches three, the player presses a button to signal "pattern detected." This trains the threshold for action.

Pre-attack indicator clusters: the module demonstrates observable physical signals that precede violence:

- Grooming: touching face, adjusting clothing (nervous preparation).

- Target glancing: repeated looks at the target or target's property.

- Weight shift: shifting weight to the balls of the feet (preparing for explosive movement).

- Directional line-up and range (DLR): aligning the body's center line with the target and closing distance.

De Becker's 7 manipulation signals (from "The Gift of Fear"):

AOI Triangle (Ability, Opportunity, Intent): the player interacts with a 3D triangle floating in the training room. Each side is labeled: Ability (the criminal's physical capability), Opportunity (the environmental conditions that enable the crime), Intent (the criminal's desire to act). The narrator explains: "You cannot control Intent. But you can remove Opportunity (by intervening) and reduce Ability (by deterring through visible awareness)." The player grabs and removes sides of the triangle with hand tracking, seeing how removing any one side collapses the triangle.

Violence types: short NPC vignettes demonstrate each type:

- Social violence: loud, emotional, disorganized. Status-driven or crisis-driven. Fast approach.

- Crisis violence: subset of social. Person in mental health or substance crisis. Unfocused aggression.

- Resource predation: calm, controlled, goal-driven. Slow approach. The criminal wants something (money, property).

- Process predation: the act of violence IS the goal. Most dangerous. Not present in the bus stop scenario but taught for awareness.

Speed of approach as an indicator: the narrator explains that the speed and noise of an approach is a behavioral signal. Fast and loud = social/amateur/impulsive. Slow and quiet = predatory/professional/calculated.

Five Don'ts (from Peyton Quinn):

- Don't Insult: insults escalate social violence and give predators a justification narrative.

- Don't Challenge: challenges invite escalation ("What are you going to do about it?").

- Don't Threaten: threats trigger fight-or-flight in both social and predatory aggressors.

- Don't Deny a Face-Saving Exit: when someone is leaving, let them leave.

- Don't Issue Imperious Commands from Fear: barking orders from fear is transparent and provocative.

Module 2 assets:

Tech showcase: hand tracking (AOI triangle interaction), behavior trees (NPC demonstration sequences), timeline scripting (Five Stages walkable timeline), roomscale (physical walking along the timeline pathway).

## 6.3 Module 3: MUC and Verbal Playlist

This module teaches the physical and verbal skills needed for Managing Unknown Contacts. It is one of two prerequisite modules (along with Module 1) that must be completed before the bus stop scenario becomes available. This is the most technically complex tutorial module, incorporating hand tracking, voice recognition, spatial awareness, and NPC interaction.

<!-- Issue #144: Bradley email 2026-04-11 - Updated fence position height specification -->
Fence Position (Guard Position): the player learns to raise their hands into a defensive position at **head height, in line with the shoulders** — not too close in, not too far outside the shoulder line. Palms face outward, elbows are slightly bent. This positioning protects the face and enables quick defensive response while appearing conversational ("talking with hands"). Because Quest 3 tracks hands relative to the headset (not the body), the fence detection uses a generous tolerance zone: hands within a defined volume at approximately head height in front of the headset. Visual feedback is provided through hand outline colors: green (correct position — hands at head height, shoulder-width), yellow (hands too low, too high, or too far to the side), red (hands at sides or not detected). The player practices maintaining the fence while an NPC approaches and while speaking.

Distance Management: emissive ground rings project around the training NPC, defining three zones:

- Green zone (6–10 feet): conversation distance. Safe for verbal interaction.

- Yellow zone (4–6 feet): reactionary gap. Close enough that the NPC could reach the player in approximately 1.5 seconds. The player must be prepared to react.

- Red zone (< 4 feet): danger zone. Within striking/grabbing range. The player should not be here unless actively engaged in physical defense.

Tueller Drill: this drill demonstrates that a person 21 feet away can close to contact in approximately 1.5 seconds. The module teaches this in 3 phases:

- Phase 1: the NPC stands at 21 feet. The narrator explains the Tueller distance. The NPC charges. The player sees how fast 21 feet closes.

- Phase 2: the NPC charges from varying distances. The player must issue the voice command "Stop!" (via Picovoice Porcupine keyword detection ONLY — no cloud fallback due to the 1.5-second time constraint) or select the "Stop!" panel before the NPC reaches the red zone.

- Phase 3: the NPC charges and the player must sidestep (Get Off the Line) while issuing a verbal command. Combined response drill.

Get Off the Line: the player practices lateral movement to avoid a direct approach. Four phases:

- Phase 1: NPC walks directly toward the player. Player sidesteps laterally. Ghost trail visualization shows the player's movement path.

- Phase 2: NPC charges. Player sidesteps under time pressure. Scored on reaction time and lateral distance cleared.

- Phase 3: NPC charges from varying angles. Player adapts sidestep direction.

- Advanced phase: player practices arcing movement toward the 3:00 (right) or 9:00 (left) position relative to the NPC's approach vector. This advanced footwork creates a flanking angle. Glowing footprints on the floor guide the arc movement pattern.

<!-- Issue #145: Bradley email 2026-04-11 - Added lateral tracking exercise -->
Lateral Tracking (Keeping Threat Centered): the player practices keeping the threat in the center of their vision while moving. This is distinct from "Get Off the Line" — lateral tracking focuses on continuous repositioning as the threat moves, not just evading a charge. Four components:

- Side-to-side movement: the NPC circles the player slowly. The player must rotate and sidestep to keep the NPC centered in their field of view. Scored on how often the NPC drifts to peripheral vision (>30° off center triggers a warning indicator).

- Feet and hips, not just head: the narrator emphasizes moving with feet and hips, not just turning the head. Head-only tracking leaves the body misaligned for defense. The system tracks both head rotation and play space position changes.

- Continuous repositioning: the NPC moves unpredictably. The player must constantly adjust position rather than finding a "safe spot" and staying still.

- Never let threat flank: if the NPC moves behind the player (>120° from forward), immediate feedback: "You lost visual contact. Reposition to keep all threats visible."

<!-- Issue #146: Bradley email 2026-04-11 - Added multi-threat positioning -->
Multi-Threat Positioning: the player learns positioning principles for scenarios with multiple potential threats. This is an advanced drill that introduces additional NPCs (within the 3-4 NPC performance budget). Key principles:

- Stay on the OUTSIDE of groups, never in the middle. If multiple NPCs are present, the player should position so all NPCs are in front of them, not surrounding them.

- Avoid getting boxed in between two or more potential threats. The system tracks player position relative to multiple NPCs and provides feedback if the player moves into an encircled position.

- Keep all threats visible in peripheral vision. The player must manage their position so no NPC is behind them or outside their field of view.

- Create escape routes by positioning near exits or open space. The tutorial environment includes marked exits. The player should maintain awareness of the nearest exit direction.

- If surrounded, move decisively toward the weakest point. The narrator explains: "If you find yourself surrounded, identify the smallest gap or the person least focused on you, and move decisively toward that opening."

<!-- Issue #149: Bradley email 2026-04-11 - Added movement toward exits/help -->
Movement Toward Safety: the player practices physically moving toward help or exits as a defensive strategy, not just conceptually "delegating." This drill reinforces that physical positioning is part of intervention:

- Exit awareness: at the start of each drill, the player must identify the nearest exit. A subtle floor indicator shows optimal movement direction toward safety.

- Move toward witnesses: when other NPCs (potential helpers) are present, the player practices moving toward them while maintaining threat awareness. Moving toward a group of neutral bystanders or authority figures changes the threat's cost-benefit calculation.

- Don't retreat into corners: the system tracks if the player backs away from a threat but moves toward a wall or corner. Feedback: "You're backing into a corner. Move laterally toward the exit instead."

- Combine with delegation: the player practices physically moving toward the bus driver (or other authority) while calling out for assistance, demonstrating that delegation is both verbal (calling for help) and physical (moving toward help).

Verbal Playlist: the full Verbal Playlist (all 27 phrases from Section 17) is presented as floating text panels organized by phase:

The player practices using each phase against NPCs with varying intent levels. NPCs respond differently based on the phase used: if the player uses Tell on a benign NPC, the narrator corrects ("Start with Ask — you do not know this person's intent yet"). If the player uses Ask on a clearly threatening NPC, the narrator notes ("Ask is appropriate when intent is unclear. This person has already violated your boundary. Escalate to Tell.").

Volume Without Anger: the player practices projecting volume without hostility. They deliver Tell-phase commands. Scoring is based on phrase selection combined with body language (fence maintained, appropriate follow-up de-escalation if the NPC responds). Amplitude scoring (measuring how loudly the player speaks) uses relative calibration: the system calibrates to the player's own baseline speaking volume and measures increase. If amplitude measurement is unreliable (Quest 3's automatic gain control can normalize audio levels), the system falls back to scoring only on phrase selection and posture.

<!-- Issue #148: Bradley email 2026-04-11 - Added stance transition training -->
Stance Transition (Relaxed to Guard): the player learns when and how to transition from a relaxed, hands-down public stance to the fence/guard position. This addresses the tactical shift when danger becomes imminent:

- Behavioral triggers: the drill presents NPCs exhibiting escalating threat behaviors. The player must recognize when to raise their guard:
  - Hostile movement (sudden approach, aggressive gestures)
  - Weapon presence or weapon grooming (hand repeatedly going to pocket, waistband, or bag)
  - Positioning attempts (NPC trying to flank or move behind the player)
  - Verbal escalation (tone shift, direct threats)

- Appropriately moving away, then switching to forward focus: the drill teaches the sequence of (1) creating distance when threat is developing, then (2) switching to forward-focused guard stance with verbal commands when danger becomes imminent and escape is not possible.

- Timing feedback: switching to guard too early can escalate a benign situation. Switching too late leaves the player vulnerable. The system scores transition timing based on the NPC's exhibited threat level:
  - Too early: "The person was asking for directions. Your defensive posture may have escalated the interaction."
  - Too late: "The threat indicators were clear (weapon grooming, positioning). Your hands should have been up before they closed distance."
  - Correct: "Good recognition. You transitioned to guard when the threat became clear but before they reached striking range."

- Combined with verbal: the transition drill combines posture change with appropriate verbal commands. Raising guard silently is incomplete — the player should simultaneously issue a boundary command ("Stop right there").

Authenticity requirement: the Verbal Playlist includes multiple phrasing options per escalation level. The player can choose whichever phrasing feels most natural to them. The goal is authentic verbal response, not rote recitation.

Module 3 assets:

Tech showcase: gesture recognition (fence detection), velocity analysis (NPC charge, player sidestep), distance calculation (zone rings), physics NPC (approach/stop/react), voice recognition (Porcupine + Wit.ai hybrid), ghost trail (movement visualization), audio amplitude (volume calibration).

## 6.4 Module 4: Physical Defense

This module teaches physical defensive techniques using a training dummy NPC with highlighted target zones. Physical defense is presented as the last resort in the escalation sequence — the player should exhaust verbal and positioning options before physical contact. The module uses Quest 3's hand tracking with collision volumes on the training dummy's target zones and last-known velocity recording to evaluate strike quality even when tracking is briefly lost during fast movements.

Target areas (each highlighted on the training dummy with a colored zone):

- Nose (upward palm strike): the player delivers an upward palm strike to the dummy's nose zone. Open-palm technique, heel of the palm contacts the target.

- Chin / jaw (palm strike): horizontal or angled palm strike to the chin or jaw zone.

- Throat (edge of hand, extremis only): the narrator explicitly states this is an extreme-situation-only technique. Edge-of-hand strike to the throat zone.

- Groin (knee simulated): because Quest 3 does not track knees, this technique is taught conceptually with a simulated demonstration. The player observes the correct technique on a demonstration NPC.

- Knee (stomp simulated): similarly taught conceptually. The player observes the technique.

- Ears (cupped palm strike): cupped-hand strike to both sides of the head simultaneously. Disorienting, not damaging.

Elbow strikes are available only in Developer Mode with an explicit accuracy warning, because Quest 3 does not track elbows. In Developer Mode, the elbow position is estimated from the hand position and headset position, but this estimation is imprecise.

Module 4 assets:

Tech showcase: velocity/trajectory analysis (hand tracking speed and direction), collision detection (target zone intersection), form evaluation (hand pose comparison against reference).

## 6.5 Module 5: Mental Preparedness

This module addresses the psychological aspects of self-defense: fear management, stress physiology, and stress inoculation. It is the most conceptual module but includes powerful VR demonstrations that leverage Quest 3's rendering and audio systems to simulate the physiological effects of extreme stress.

Guided Visualization (approximately 2 minutes): the player stands in the training room with dimmed lighting. The narrator delivers a guided fear management exercise: acknowledging fear as a natural response, reframing adrenaline as energy that can be channeled, and practicing controlled breathing. The player follows a breathing guide (an animated circle or bar that expands and contracts to indicate inhale and exhale timing). This is a calm, meditative exercise.

VR Stress Demonstration: the module then demonstrates three physiological effects of extreme stress by simulating them in VR:

- Tunnel vision: the player's peripheral vision progressively darkens (a custom URP renderer feature applies a vignette with blur that increases over several seconds). The Cooper Color Code screen border is DISABLED during this demonstration because the tunnel vision effect occupies the same screen area, and because tunnel vision IS the Red/Black state. The player experiences firsthand how much visual information is lost under extreme stress.

- Auditory exclusion: environmental sounds become muffled (the audio mixer transitions to a snapshot with reduced environmental audio and emphasized heartbeat). The player hears their heartbeat prominently while the world sounds distant. This demonstrates how stress narrows auditory perception.

- Fine motor degradation: the hand tracking sensitivity is temporarily reduced, simulating the loss of fine motor control under adrenaline. The player's hand movements in VR become slightly delayed and imprecise. This demonstrates why gross motor skills (palm strikes, shoving) work under stress but fine motor skills (dialing a phone, manipulating small objects) become unreliable.

Stress Inoculation Drill: after the demonstrations, the player practices managing these effects. The module combines a simple MUC drill (NPC approaches, player maintains fence and issues verbal command) with progressive stressors: reduced lighting, distracting ambient sounds, narrowed peripheral vision, and time pressure. Between each repetition, the breathing guide reappears and the narrator coaches the player through a recovery cycle. The drill teaches that stress effects are manageable with practice and controlled breathing.

Module 5 assets:

Tech showcase: custom URP renderer feature (tunnel vision shader), audio mixer snapshots (auditory exclusion simulation), tracking sensitivity modulation (fine motor degradation), breathing UI (stress management tool).

## 6.6 Tutorial Navigation

The training room serves as the hub for all five tutorial modules. Navigation is intuitive: the player looks at the color-coded doors, walks toward the one they want, and reaches for the handle. The door opens and the module scene loads. After completing a module, the player returns to the training room. A checkmark appears on the completed door, and the progress bar updates.

Prerequisite enforcement: Modules 1 (Situational Awareness) and 3 (MUC and Verbal Playlist) must be completed before the bus stop scenario becomes available. The "Enter Scenario" option (a separate, larger door or highlighted exit in the training room) remains locked until both prerequisites show checkmarks. This ensures the player has the foundational skills before attempting the full scenario.

The floor border in the training room corresponds to the Guardian boundary, providing a visible reference for the play area limits. This border is present in all tutorial modules and absent in the bus stop scenario (where environmental cues serve the same purpose more subtly).

# 7. Core Gameplay Loop

The gameplay loop is the cycle the player repeats throughout the bus stop scenario. It is not a mechanical loop (like "shoot, reload, shoot") but a cognitive and physical cycle that mirrors real-world situational awareness and intervention decision-making. The loop has five steps:

## Step 1: OBSERVE

Scan the environment. Establish a baseline: "What does normal look like here?" Detect anomalies: "What is different from the baseline?" The game tracks the player's head orientation to determine what they are looking at and how frequently they scan. A player who keeps their head fixed in one direction is in White state (unaware). A player who regularly sweeps their gaze across the environment is in Yellow state (alert). The game knows where the player is looking at all times.

## Step 2: ASSESS

Classify the violence type. Is this social violence (emotional, disorganized, de-escalatable) or predatory violence (calculated, goal-driven, not negotiable)? Apply the Rule of Three: have three behavioral indicators accumulated that suggest a pattern? The player's Cooper Color Code state (computed from head movement, fence position, and proximity to NPCs) is reflected in the screen border color AND feeds directly into the criminal NPC's behavior tree. Assessment is not passive — it actively changes the scenario by influencing the criminal's decisions.

## Step 3: DECIDE

Choose which of the 5Ds to apply (Distract, Delegate, Document, Delay, or Directly Intervene) and which Verbal Playlist phase to use (Ask, Tell, Qualified Cooperation, or Escalated Command). The correct choice depends entirely on the violence type identified in the Assess step. The game displays only the appropriate Verbal Playlist phase panels for the current situation, reducing clutter and guiding the player toward proportional response.

## Step 4: ACT

Execute the chosen response. Move physically to counter-position (cut off an escape route, place yourself between the aggressor and victim, or create distance). Maintain the fence position if confronting a predator, or open posture if de-escalating a crisis. Speak the chosen verbal command (via panel selection or voice recognition). The game evaluates four dimensions of the player's action: timing (how quickly they responded after recognizing the threat), positioning (where they moved relative to the NPCs), verbal choice (which phrase they used and whether it matches the situation), and technique (hand position, posture, distance maintenance).

## Step 5: FEEDBACK

If the player's action succeeds (de-escalation works, criminal disengages, victim is protected), the scenario advances to the next phase. If the player makes a significant error, the scenario freezes in an instructional pause: NPCs stop mid-motion, the environment dims slightly, and a floating text panel appears with audio + subtitle narration explaining what went wrong, why it matters, and what to do instead. The pause references specific frameworks (the Five Don'ts, the correct Verbal Playlist phase, the violence type mismatch). The player can choose to retry the moment or continue with consequences. All player actions throughout the scenario are logged as an event stream for retroactive analysis in the debrief (Section 5.9). This means the game does not need to classify the player's overall strategy in real time — NPCs respond to individual actions, and the strategy classification happens after the fact.

# 8. The 5Ds of Bystander Intervention

The 5Ds framework comes from the American Psychological Association and related bystander intervention organizations. It provides five strategies that bystanders can use when they witness harassment or violence. Each strategy is valid depending on the situation, the bystander's comfort level, and the type of violence occurring. StandGuard VR teaches all five and scores the player on matching the strategy to the violence type.

Key teaching: StandGuard VR does not prescribe a single correct answer. Multiple Ds can and should be combined. The most effective response in Phase 2, for example, is Directly Intervene (Tell-phase commands + fence + counter-positioning) supplemented by Delegate (call 911 on the virtual phone). The scoring system rewards strategy-to-violence-type matching, not adherence to a single D.

# 9. Self-Defense Curriculum Modules

Beyond the tutorial system (Section 6), the main menu offers 10 standalone training modules. These are repeatable drills the player can practice at any time to build specific skills. Each module has its own scoring and progress tracking. These modules provide focused, repeatable practice for skills that the bus stop scenario requires but does not drill in isolation.

## 9.1 Situational Awareness Training

Environmental scanning exercises. The player stands in a populated scene (different from the bus stop to prevent memorization) and identifies potential threats by looking at them. Head orientation tracking determines what the player is observing. The module tests Cooper Color Code transitions: the player must shift from White to Yellow to Orange based on what they see. Timed: how quickly does the player achieve Yellow state? How quickly do they identify the anomaly and transition to Orange?

## 9.2 Pre-Attack Indicator Recognition

MacYoung's Five Stages of Violent Crime depicted by NPC sequences. The player watches an NPC go through the stages and identifies the current stage by selecting the correct label from floating panels. Also tests the Rule of Three threshold: the player must press a button when they have counted three behavioral indicators. Timed: how quickly does the player recognize each stage? How accurately do they count indicators?

## 9.3 Violence Type Classification

Short NPC vignettes (10 to 15 seconds each). The player watches NPC behavior and classifies the violence type (social, crisis, resource predator, or process predator) by selecting the correct label. Then the player selects the most appropriate 5D response for that violence type. Scored on both classification accuracy and strategy appropriateness. The vignettes cover a range of scenarios beyond the bus stop.

## 9.4 Managing Unknown Contacts Drill

A single training NPC approaches the player repeatedly with different interview tactics (probe questions, pretexts, forced teaming, various approach angles and speeds). The player practices the full MUC skill set: fence position, verbal playlist commands, and distance management. Scored on hand position accuracy (fence quality), distance maintenance (did the player keep the NPC in the yellow or green zone?), and verbal response appropriateness (did they use the correct playlist phase for the NPC's apparent intent level?).

## 9.5 Verbal De-Escalation Practice

Branching dialogue scenarios with escalating aggression. An NPC begins calm and becomes progressively more aggressive. The player selects responses from the Verbal Playlist. The module teaches the Ask/Tell escalation model (start calm, escalate only when needed), the Five Don'ts (what to avoid saying), and the recognition point where de-escalation will NOT work (when the violence type is predatory/asocial and the aggressor is not responding to verbal commands, the player must shift to physical defense or Delegation).

## 9.6 Verbal Playlist Drill

Focused practice on all four Verbal Playlist phases (Ask, Tell, Qualified Cooperation, Escalated Command). NPCs approach with varying intent levels (benign, uncertain, mild threat, clear threat, imminent danger). The player must match the playlist phase to the intent level. If the player uses Tell on a benign NPC, the narrator corrects: "Start with Ask." If the player uses Ask on a clear threat, the narrator escalates: "This person has already shown hostile intent. Tell them to stop." This drill builds the judgment needed to select the right phase in the bus stop scenario.

## 9.7 Volume Without Anger

A standalone drill for projecting vocal volume without hostility. The player delivers Tell-phase and Escalated Command phrases. The goal is to be loud and commanding without being angry, threatening, or insulting. Scoring is based on phrase selection (did the player use an appropriate phrase?) combined with body language (fence maintained, follow-up de-escalation offered after the NPC responds). Amplitude scoring uses relative calibration: the system measures the player's speaking volume against their own baseline (established during a calibration step). If Quest 3's automatic gain control makes amplitude measurement unreliable, the system falls back to scoring on phrase selection and posture only.

## 9.8 Strike Training

Palm strikes on a training dummy with collision volumes and last-known velocity evaluation. Progressive difficulty: stationary dummy (form practice), moving dummy (tracking practice), counter-striking dummy (timing practice under pressure). The module covers all target areas from Module 4: nose, chin/jaw, throat (extremis), groin (simulated), knee (simulated), ears. Elbow strikes available in Developer Mode only with an accuracy warning.

## 9.9 Get Off the Line Drill

An NPC charges from varying distances and angles. The player practices lateral sidestep, 45-degree angle step, and arcing movement toward the 3:00/9:00 positions. Combined response: sidestep + fence + verbal command ("Stop!" or "Back up!"). Scored on reaction time (how quickly the player began moving), lateral distance cleared (how far from the line of attack), and post-dodge positioning (is the player in a defensible position after the dodge, or have they stumbled into a corner?).

## 9.10 Stress Inoculation

The MUC and strike drills from Modules 3 and 4, but with progressive environmental stressors: low lighting (dimmed ambient), distracting ambient sounds (crowd noise, sirens), time pressure (NPC approaches faster with each repetition), and multiple NPCs (up to the 3-4 NPC budget, approaching from different directions). The module builds tolerance for performing trained skills under stress conditions that degrade performance. Between repetitions, the breathing guide from Module 5 reappears for recovery.

# 10. NPC Design and AI Behavior

## 10.1 NPC Budget

The maximum number of NPCs visible simultaneously is 3 to 4. This hard limit is driven by the Quest 3 performance budget (Section 4.4). Each visible NPC requires skinned mesh rendering (the GPU draws the NPC's deformable 3D model), animation evaluation (the CPU computes bone transforms for the NPC's current pose), and AI processing (the CPU evaluates the NPC's decision logic). The criminal NPC runs a full behavior tree: a complex, hierarchical decision-making system that evaluates the player's state (Cooper Code, distance, fence status, verbal commands) and selects from multiple response options (each with conditions, fallbacks, and timing). The behavior tree for the criminal NPC is budgeted at less than 0.5 milliseconds per frame. All other NPCs (pedestrian, homeless NPC, old lady, bus driver) use simpler state machines: predefined sequences of states (idle, walking, talking, retreating) with transition conditions. State machines are computationally cheap and predictable. Animations for NPCs outside the player's field of view are simplified (reduced bone update frequency) or paused entirely to reclaim CPU time.

## 10.2 NPC Types

## 10.3 NPC Audio Priority

Never more than one NPC speaking at the same time. This is a hard rule. Simultaneous dialogue is confusing in spatial audio and makes subtitles unreadable. The priority system determines which NPC is heard when multiple NPCs would speak simultaneously:

- Narrator: highest priority. When the narrator is speaking (instructional pauses, debrief, coaching), all NPC audio ducks to ambient level (approximately 20% of normal volume).

- Critical NPC: second priority. During Phase 1, the homeless NPC's harassment has priority. During Phase 2, the criminal's interview, pretext, and boundary-testing dialogue has priority. During the Tueller drill, the charging NPC has priority.

- Ambient NPC: lowest priority. The old lady's small talk, the pedestrian's footsteps, and other background NPC audio play only when no higher-priority audio is active.

The currently-speaking NPC's subtitle is displayed brighter and in a larger font than other NPCs' subtitles, making it visually clear who is talking. When the player activates voice recognition (gesture trigger), game audio ducks 50% to reduce microphone interference from the speakers.

# 11. Player Interaction and Feedback Systems

## 11.1 Real-Time Coaching

During gameplay, the player receives continuous contextual feedback through visual and audio channels:

- Hand outline color (fence feedback): when the fence is contextually appropriate (confronting the criminal in Phase 2), the player sees semi-transparent outlines around their hands that change color: green (hands in correct fence position), yellow (hands too low or too far to the side), red (hands at sides or not detected). This feedback is NOT shown during Phase 1 (crisis de-escalation) where open posture is appropriate, to avoid confusing the player about when to use the fence.

- Ground ring color (distance feedback): emissive rings project on the ground around NPCs who are within 15 feet of the player. Green (6–10 feet: conversation zone, safe distance for verbal interaction), yellow (4–6 feet: reactionary gap, be prepared), red (< 4 feet: danger zone, within striking/grabbing range). Rings use emissive materials for visibility on dark, wet pavement.

- Screen border color (Cooper Code): a subtle post-processing vignette on the screen edges reflects the player's computed Cooper state. No effect = White (unaware). Yellow pulse = Yellow (alert, scanning). Orange glow = Orange (focused on a specific person). Red glow + audio cue = Red (defensive posture). Flashing red + heartbeat audio = Black (overwhelmed). The vignette is checked at startup for conflict with the Quest system's comfort vignette.

- De-escalation posture feedback (Phase 1 only): during the crisis de-escalation of Phase 1, a subtle body outline shows the player's posture. Green = open, relaxed, non-threatening (appropriate for crisis de-escalation). Yellow = tense, aggressive, fence position (inappropriate for crisis de-escalation, may escalate the homeless NPC).

- Heartbeat audio: an ambient heartbeat sound tied to the Cooper state. Subtle at Yellow, louder at Orange, prominent at Red/Black. Provides an audio cue for the player's stress level.

- Calming chime: a pleasant, brief chime plays when de-escalation succeeds (homeless NPC begins to disengage, criminal steps back after boundary testing).

## 11.2 Instructional Pauses

When the player makes a significant error, the scenario freezes. NPCs stop mid-motion, the environment dims slightly, and a floating text panel appears center-of-view with audio + subtitle narration. The pause is not punitive — it is instructional. Each pause contains:

- What happened: a brief, specific description of the player's action. "You entered the danger zone without a fence position." or "You used aggressive language with a person in crisis."

- Why it matters: a context-specific explanation tied to the violence type. "In social violence, aggressive confrontation escalates the situation because the person is reacting emotionally, not calculating costs." or "Without a fence position, you have no defensive barrier if the person lunges."

- What to do: an actionable correction that references the correct framework. "Use Ask-phase language and open posture for crisis de-escalation. Try: 'Hey, are you doing okay?'" or "Raise your hands into a fence position before entering the yellow zone."

- Options: the player can retry the moment (the scenario rewinds 5–10 seconds and the player tries again) or continue with consequences (the scenario proceeds, and the NPC responds to the error as they naturally would).

Violence-type-specific pauses: if the player uses the wrong strategy for the violence type (e.g., aggressive direct confrontation with the homeless NPC in Phase 1, or distraction against the criminal in Phase 2), the pause specifically names the mismatch: "You used a Direct Intervention strategy (Tell-phase commands) against social violence. This type of violence is driven by emotional crisis, not rational calculation. Aggressive confrontation is likely to escalate, not resolve, the situation. Try Distraction or Delegation instead."

## 11.3 Post-Scenario Debrief

The debrief is described in full detail in Section 5.9. In summary: the debrief uses retroactive event-stream analysis to classify the player's overall approach and provide detailed feedback on every decision point. The debrief covers comparative analysis (social vs. predatory violence), Five Stages mapping, Rule of Three, AOI Triangle, de-selection, non-verbal leakage, and racial harassment impact. All debrief content is delivered with audio narration and subtitles.

# 12. User Interface and HUD

The UI philosophy is diegetic wherever possible: interface elements are integrated into the game world rather than floating as abstract overlays. This maintains immersion. When a fully diegetic approach is not possible (e.g., Cooper Code feedback, distance rings), the element is semi-diegetic: visually integrated into the environment but not a physical object within it.

# 13. Audio Design

All audio in StandGuard VR uses the Meta Spatializer for 3D positional audio. The player should be able to locate sound sources by ear, which is critical for the awareness gameplay. The ability to hear an NPC before seeing them (e.g., the homeless NPC arguing from down the sidewalk) is itself a training moment: detecting threats by sound is a real-world skill.

## 13.1 Environmental Audio (The PNW Fall Evening Soundscape)

The environmental audio establishes the setting and creates the damp Pacific Northwest atmosphere entirely through sound — no rain particle effects are used. The scene is post-rain: the pavement is wet, the air is damp, but it is not currently raining.

- Distant traffic: continuous ambient loop at low frequency. Establishes the urban suburban context. Cars on a nearby road, occasional distant horn. Not overwhelming.

- Wind through conifers: periodic gusts with lulls. Adds movement and life to the soundscape. Spatialized to the trees in the background.

- Occasional car passing: spatialized with Doppler effect (pitch shifts as the car approaches and recedes). Creates intermittent environmental variation. 2–3 times during the scenario.

- Streetlight buzzing: localized to the lamp above the play area. Subtle electrical hum. Adds to the realism of the streetlight.

- NPC footsteps on damp pavement: spatialized to each NPC's position. Speed and weight vary with gait. The homeless NPC's footsteps are fast and erratic. The criminal's footsteps are slow and deliberate. The old lady's footsteps are slow and light. NO player footstep audio (the player's real feet do not produce synchronized sounds, and out-of-sync footstep audio is immersion-breaking).

- Distant train horn or emergency siren: rare (1–2 times per scenario). Atmospheric depth. Establishes that this is a real neighborhood with activity beyond the visible scene.

- Fallen leaves rustling when NPCs walk through them: subtle ground contact audio. Spatialized to the NPC's feet. Adds to the autumn atmosphere.

- NO rain audio and no rain particle effects. The damp atmosphere is conveyed through the wet quality of footstep sounds on pavement and the visual texture of the pavement material. The scene is set after a recent rain, not during rain.

## 13.2 NPC Audio

- Homeless NPC: loud, agitated vocalizations heard before the NPC is visible (spatialized so the player can locate by sound before seeing). One-sided hallucination argument with dramatic volume shifts. Racial slurs: layered approach where some words are audible ("Go back to...", "You don't belong...") and others are muffled by environmental audio. Retreating muttering when de-escalated.

- Criminal NPC: quiet, controlled speech. Volume contrast with the homeless NPC IS a behavioral cue (social violence is loud; predatory violence is quiet). Probe question at ~2:05 delivered in a conversational, non-threatening tone. Pretext dialogue to old lady delivered with false concern. Boundary test dialogue dismissive and testing. Running footsteps when fleeing after purse theft.

- Old lady: quiet small talk if the player is nearby at 4:00 (warmth, everyday conversation). Distressed sounds during racial harassment (gasps, whimpers, "Please stop..."). Exclamation when shoved (short, startled, not a prolonged scream). Grateful speech when helped during post-incident support.

- Purse grab sequence: sudden bag rustling (leather/fabric), old lady's exclamation, rapid footsteps receding into distance. This sequence happens in less than 2 seconds and conveys the speed of the crime.

- Bus arrival: engine approach from distance (growing louder), air brakes (distinctive hiss), door opening (mechanical). Spatialized to the bus stop location.

- Bus driver: brief dialogue, professional tone, calm. Options for dispatch, witness statement, ride offer.

## 13.3 Feedback Audio

- Heartbeat: tied to Cooper state. Barely audible at Yellow, subtle at Orange, prominent at Red/Black. Uses a real heartbeat recording, not a synthesized pulse. Positioned at the player's position (non-spatialized, feels internal).

- Calming chime: plays when de-escalation succeeds. Brief, pleasant tone. Positive reinforcement.

- Sharp tone: plays when the player enters the danger zone (< 4 feet from an NPC) without a fence position. Warning.

- Positive chime: plays on correct technique execution (fence achieved, successful dodge, appropriate verbal command). Brief, distinct from the calming chime.

- All narrator audio accompanied by on-screen subtitles (see Section 4.5). Narrator tone is calm, instructional, and non-judgmental.

## 13.4 Audio Priority System

Never two NPCs speaking simultaneously. This is enforced by the audio priority system:

- Highest: narrator (instructional pauses, coaching, debrief).

- Second: critical NPC (the NPC currently driving the scenario: homeless NPC during Phase 1, criminal during Phase 2).

- Lowest: ambient NPC (old lady's small talk, background NPC sounds).

When a higher-priority audio source activates, lower-priority NPC audio ducks to approximately 20% of normal volume. The currently-speaking NPC's subtitle is displayed brighter and in a larger font. When the player activates voice recognition via the gesture trigger (index finger raise), game audio ducks 50% across all channels to reduce microphone interference from the Quest 3's speakers.

# 14. Progression and Scoring

The scoring system exists to guide the player toward improvement, not to punish. There is no "Game Over," no death, no fail state. The simulation always reaches the debrief. Every playthrough is a learning opportunity, and the scoring system quantifies what the player did well and what they can improve.

## 14.1 Scoring Categories

## 14.2 Grading

Each category is graded on a three-tier system:

## 14.3 Replay Value

StandGuard VR is designed for multiple playthroughs:

- Branching paths: the player can try different 5D strategies for each violence type and see how the NPCs respond differently. A Distract-heavy playthrough feels completely different from a Direct Intervention playthrough.

- Awareness-reactive criminal AI: the scenario plays differently based on the player's alertness level. A player in White sees the criminal proceed quickly and aggressively. A player in Red sees the criminal hesitate and potentially abort. This dynamic response prevents memorization.

- Minor NPC behavior randomization: the pedestrian's approach angle, the homeless NPC's specific dialogue lines, the criminal's probe question, and other minor details vary between playthroughs. This prevents the player from memorizing a fixed script.

- Future content: additional scenarios in different locations (parking lot, ATM, college campus) with different violence type combinations, NPC types, and environmental challenges are planned for future development.

# 15. Accessibility

# 16. Content Rating and Safety

Content Warning:

Before the bus stop scenario begins, an advisory screen appears and is read aloud by the narrator: "This scenario depicts racial harassment and a physical assault. It is designed to teach bystander intervention skills. You can pause at any time by looking at your palm. If you find this content distressing, you can exit to the main menu." The player must explicitly acknowledge this advisory before the scenario loads. The advisory screen includes a link to the Settings menu where the Racial Content Toggle can be adjusted before entering the scenario.

Racial Harassment Depiction:

The homeless NPC's racial slurs are conveyed through a layered audio approach. Some words and short phrases are audible ("Go back to...", "You don't belong...") while others are deliberately muffled by environmental audio (wind, traffic). The old lady's reaction — flinching, touching her face, looking away, clutching her bag closer — conveys the racial nature and emotional impact more effectively than the explicit words. The subtitle reads "[Racial harassment]" rather than transcribing specific slurs. The game is not a delivery mechanism for hate speech. It conveys the IMPACT of racism to train bystander response, without wallowing in explicit discriminatory language.

Physical Violence:

The shove animation is quick (less than 1 second). The old lady catches herself partially and ends up sitting on the ground beside the bench, dazed but conscious. There is no blood, no visible injuries, and no prolonged suffering depicted on screen. Audio cues (the old lady's exclamation, the bag hitting the ground, rapid footsteps) convey the impact more than the visual depiction. This animation should be playtested with a diverse group of testers to calibrate the emotional impact — VR amplifies the experience of witnessing violence significantly compared to flat-screen media.

The game does NOT depict:

- Graphic violence, blood, or visible injury

- Weapons of any kind (no knives, guns, bats, etc.)

- Sexual content or sexual harassment

- Drug or alcohol use

- Dehumanizing stereotypes (the homeless NPC is portrayed as a person in crisis who needs help, not a villain or comic relief; the criminal NPC is not associated with any specific demographic, race, or socioeconomic group)

<!-- Issue #147: Bradley email 2026-04-11 - Expanded NPC bias mitigation with behavioral focus -->
**NPC Character Design Principles (Bias Mitigation):**

There is no standard stereotypical "attacker" or "bad guy" or "assailant." Different types of desperation cause people to make unhealthy decisions and take harmful actions — this is not tied to any demographic group. The training must focus on **behavioral indicators rather than appearance**.

Design requirements:
- Threat identification is based on **actions, body language, and verbal cues** — NOT on demographic characteristics, clothing styles, or physical appearance
- NPCs exhibiting threatening behavior should be diverse in age, gender, ethnicity, and presentation across scenarios and replays
- Aggressor roles are not visually coded (no "criminal look" or demographic shorthand)
- The training teaches players to recognize BEHAVIORAL warning signs:
  - Hostile movement patterns (sudden approach, aggressive gestures, flanking)
  - Weapon presence or grooming (hand in pocket, adjusting waistband)
  - Positioning attempts (cornering, blocking exits)
  - Verbal escalation patterns (tone shift, boundary violations, persistence)
  - Pre-attack indicators (target glance, weight shift, fist clenching)
- Include scenarios where initially suspicious-seeming NPCs are benign (to train against appearance-based prejudgment)
- The homeless NPC in Phase 1 is explicitly portrayed as a person in crisis who needs help, not a villain — the debrief emphasizes this with 988 crisis resources

Implementation note: if future versions include randomized NPC appearances, the aggressor role should rotate through varied character models to reinforce that threat comes from behavior, not appearance.

Expected IARC rating: Teen (T) or equivalent. Content advisory for themes of racial harassment and physical assault.

Emotional Impact Note:

The debrief includes a narrator statement (audio + subtitle): "Experiencing simulated harassment, even as a bystander, can be emotionally impactful. If you feel affected, resources are available: 988 Suicide and Crisis Lifeline (call or text 988), Stop AAPI Hate (stopaapihate.org)." Crisis resources are also displayed on a floating panel accessible from the pause menu at any time during the scenario.

# 17. Verbal Playlist: Defined Phrase List

This is the complete set of 27 player verbal phrases available in the game. The bounded vocabulary serves three purposes:

- Reinforcement of the Verbal Playlist concept: by giving the player a concrete, memorizable set of responses organized by escalation level, the game teaches the real-world skill of having pre-planned verbal responses ready under stress.

- Voice recognition simplification: limiting the vocabulary the system must recognize dramatically improves recognition accuracy. Short commands use on-device keyword spotting (fast, reliable). Longer phrases use cloud-based intent matching (flexible, natural language variation allowed).

- Scoring consistency: by defining exactly which responses are available at each phase, the scoring system can evaluate whether the player chose the appropriate escalation level for the situation.

## 17.1 General MUC Phrases (Any Unknown Contact)

These 10 phrases are available in any situation where the player is managing an unknown contact:

## 17.2 Crisis De-Escalation (Phase 1)

These 6 phrases are specific to the racial harassment phase (social/crisis violence):

## 17.3 Intervention (Phase 2)

These 5 phrases are specific to the predatory violence phase (criminal approaching/acting against the old lady):

## 17.4 Bystander Support (Post-Incident)

These 5 phrases are used during the post-incident victim support sequence:

## 17.5 Tueller / Get Off the Line

These 2 phrases are used in immediate-threat situations (Tueller drill, charging NPC):

## 17.6 Voice Recognition Notes

Voice recognition implementation for the Verbal Playlist:

- Short commands (Stop, Back up, Leave her alone, Stay away from me, Step away from her, Don't move): processed by Picovoice Porcupine on-device keyword spotting. Approximately 100ms recognition latency. No internet required. These are the most time-critical commands.

- Longer phrases (I can talk to you if you stay over there, What happened to you was wrong, I'm calling for help right now, etc.): processed by Meta Voice SDK / Wit.ai cloud-based intent matching. 500ms to 2 seconds latency. Requires internet. Acceptable for lower-urgency contexts. Multiple utterance examples trained per intent on the Wit.ai dashboard to handle natural variation.

- All phrases are ALSO available as floating text panels (the primary input method). Voice recognition augments the panels: if the player speaks a recognized command, the corresponding panel auto-selects. If voice recognition fails (no internet, microphone issues, player discomfort with speaking aloud), the panels remain fully functional.

- Activation: voice recognition activates via a gesture trigger (the player raises their index finger). It is NOT always-on. This prevents false positives from game audio, ambient conversation, or the narrator's own speech.

- Audio ducking: game audio ducks 50% during the voice recognition listen window to reduce microphone interference from the Quest 3's speakers picking up game sounds.

# 18. Voice Recognition Feasibility

The Verbal Playlist requires the player to issue verbal commands. While floating text panels serve as the primary and always-available input method, voice recognition adds immersion and trains the actual skill of speaking under pressure. This section evaluates the technical options for voice recognition on Quest 3.

## 18.1 Available Technologies

## 18.2 Recommended Hybrid Approach

The recommended approach combines two technologies to cover the full range of Verbal Playlist phrases:

- Picovoice Porcupine for Tell/Escalated keywords: Stop, Back up, Stay away, Don't move, Leave her alone, Step away from her. These are the most time-critical commands (the player needs a response within the 1.5-second Tueller window or during active confrontation). Porcupine provides approximately 100ms on-device recognition with no internet dependency. Keywords are pre-trained and loaded at application startup.

- Meta Voice SDK (Wit.ai) for Ask/Qualified Cooperation/Support phrases: longer sentences with natural language variation. The player might say "Could you give me some space?" or "Can you back up a little?" and both should match the same intent. Wit.ai's intent matching handles this variation naturally. 500ms to 2 seconds of cloud latency is acceptable for these lower-urgency contexts where the player is not in immediate physical danger.

- For the Tueller Drill specifically: Porcupine ONLY. No cloud fallback. The 1.5-second reaction window cannot tolerate 500ms+ of cloud latency. If the player speaks "Stop!" during the Tueller drill, the system must recognize it within 100–200ms.

## 18.3 Activation and Fallback

Voice recognition activates via a gesture trigger: the player raises their index finger. This is NOT always-on listening. Always-on voice recognition would generate false positives from game audio (NPC speech, narrator, environmental sounds), from the player's own non-command vocalizations, and from ambient room noise. The gesture trigger creates a deliberate "I am about to speak a command" signal.

When voice recognition is active, game audio ducks 50% across all channels. This reduces the chance that the Quest 3's microphone picks up the game's own spatial audio as input.

Floating text panels (the Verbal Playlist organized by phase) are ALWAYS available as the primary input method. Voice recognition augments the panels: if the player speaks a recognized command, the corresponding panel auto-selects with a visual highlight. If voice recognition fails for any reason (no internet for Wit.ai, microphone hardware issues, player discomfort with speaking aloud in VR, or simply inaccurate recognition), the panels remain fully functional. Voice recognition is a stretch goal enhancement, not a core dependency. The game must be fully playable without ever speaking.

## 18.4 Known Risks

- Quest 3 automatic gain control (AGC): the Quest 3 headset automatically normalizes microphone input levels. This means a whisper and a shout may be recorded at similar amplitudes, which complicates the Volume Without Anger amplitude scoring. Mitigation: use relative calibration (player's own baseline) and fall back to phrase+posture scoring if amplitude is unreliable.

- Quest 3 noise cancellation: the headset's built-in noise cancellation may suppress the player's own voice, particularly at lower volumes. This could affect Ask-phase recognition. Mitigation: voice recognition activation is gesture-triggered, and the system expects speech during the listen window.

- Third-party silicone face covers: popular aftermarket accessories (silicone face covers for hygiene or comfort) can physically block the Quest 3's microphone array. Mitigation: document this as a known issue in the user guide and recommend standard face interfaces for voice recognition features.

- Non-English OS language: if the Quest 3's operating system language is set to a non-English language, the Meta Voice SDK's microphone input pipeline may not function correctly (known bug as of 2026 Meta SDK). Mitigation: document the requirement for English OS language in the product requirements.

- Game spatial audio and microphone interference: the Quest 3's speakers output spatial audio that can be picked up by the Quest 3's microphones, creating a feedback loop. Mitigation: 50% audio ducking during voice recognition listen window significantly reduces this interference.

- Player discomfort with speaking aloud in VR: some players feel self-conscious speaking commands in a room where others might hear them. Mitigation: panel fallback is always available and is the primary input method. Voice recognition is optional and enhancing, not required.

# 19. VR Implementation Notes

This section consolidates platform-specific implementation guidance that affects multiple sections of the document. It serves as a quick reference for developers working on Quest 3-specific features.

# 20. References and Source Material

## 20.1 Bystander Intervention

- APA Bystander Intervention: https://www.apa.org/pi/health-equity/bystander-intervention

- UBC 5Ds of Bystander Intervention: https://med-fom-cpp-2022.sites.olt.ubc.ca/files/2024/03/The-5-Ds-of-Bystander-Intervention-6.pdf

## 20.2 Self-Defense Curricula

- Bellevue College PE 240 - Self-Defense: https://catalog.bellevuecollege.edu/preview_course_nopop.php?catoid=12&coid=49316

- RAD Systems of Self Defense: https://www.rad-systems.com/

- NRA Refuse to Be a Victim: https://rtbav.nra.org/

## 20.3 Criminal Psychology (Marc MacYoung)

- Five Stages of Violent Crime: https://conflictresearchgroupintl.com/the-five-stages-of-violent-crime-marc-macyoung/

- No Nonsense Self Defense: http://www.nononsenseselfdefense.com/

- Pre-Attack Indicators: http://www.nononsenseselfdefense.com/preattack.html

- Violence Types: http://www.nononsenseselfdefense.com/violencetypes.htm

- De-Escalation: http://www.nononsenseselfdefense.com/deescalation.htm

- Five Don'ts (How to Get Attacked): http://www.nononsenseselfdefense.com/get_attacked.htm

- NTOA Contact and Cover: https://public.ntoa.org/AppResources/publications/Articles/2311.pdf

## 20.4 ShivWorks / Craig Douglas (MUC, CAP, Verbal Agility)

- ShivWorks: https://shivworks.com/

- ShivWorks Online MUC Course: https://shivworksonline.thinkific.com/courses/ManagingUnknownContacts

- CCW Safe - MUC: https://ccwsafe.com/resources/craig-douglas-on-managing-unknown-contacts/

- CCW Safe - Fence Position: https://ccwsafe.com/resources/get-your-hands-up-craig-douglas-fence-position/

- CCW Safe - A Well-Placed Word: https://ccwsafe.com/resources/a-well-placed-word-is-as-good-as-a-well-placed-shot/

- Criminal Assault Paradigm: https://antifragiletraining.com/2019/03/19/the-criminal-assault-paradigm/

- ECQC Course: https://krtraining.com/KRTraining/Classes/ecqc.html

- MUC Introduction: https://onherown.life/managing-unknown-contacts-an-introduction/

## 20.5 Situational Awareness

- Cooper's Color Code with OODA Loop: https://concealedcarryclassdenver.com/2025/04/26/jeff-coopers-four-levels-of-awareness-with-ooda-loop-integration/

- USCCA Situational Awareness: https://www.usconcealedcarry.com/blog/tips-for-improving-situational-awareness/

## 20.6 Threat Management and De-Selection

- A Girl and A Gun - Threat Management / Rule of Three: https://www.agirlandagun.org/threat-management-situational-awareness-rule-of-three/

- A Girl and A Gun - Victim De-Selection: https://www.agirlandagun.org/victim-deselection-situational-awareness-and-mental-readiness-how-to-protect-yourself-from-predators/

## 20.7 Books

- Gavin de Becker, "The Gift of Fear"

- Patrick Van Horne and Jason A. Riley, "Left of Bang"

- Geoff Thompson, "The Fence"

- Peyton Quinn, "A Bouncer's Guide to Barroom Brawling" (source of the Five Don'ts)

## 20.8 VR Self-Defense Precedents

- SETVR on Steam: https://store.steampowered.com/app/1326650/SETVR/

- Street Smarts VR: https://streetsmartsvr.com/

- VR Hand Tracking Research: https://www.researchgate.net/publication/354710300

## 20.9 Verbal De-Escalation

- Strategic Living: https://www.strategicliving.org/verbal-de-escalation-and-self-defense/

## 20.10 Crisis and Hate Crime Resources

- 988 Suicide and Crisis Lifeline: https://988lifeline.org/

- SAMHSA National Helpline: https://www.samhsa.gov/find-help/national-helpline

- Stop AAPI Hate: https://stopaapihate.org/

- FBI Hate Crime Reporting: https://www.fbi.gov/investigate/civil-rights/hate-crimes

- DOJ Hate Crime Laws: https://www.justice.gov/hatecrimes

## 20.11 Voice Recognition

- Meta Voice SDK: https://developers.meta.com/horizon/documentation/unity/voice-sdk-overview/

- Picovoice Porcupine: https://picovoice.ai/platform/porcupine/

- Whisper on Quest: https://hackaday.com/2024/08/16/robust-speech-to-text-running-locally-on-quest-vr-headset/
