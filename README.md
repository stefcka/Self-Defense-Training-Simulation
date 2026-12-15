# StandGuard VR

StandGuard VR is a virtual-reality self-defense and bystander-intervention training project built in Unity. Players practice situational awareness, managing distance, setting boundaries, verbal de-escalation, and responding to staged incidents in a bus-stop scenario. A tutorial hub introduces the skills through guided modules and exercises.

The project is designed as a training simulation, not a substitute for professional instruction.

## Features

- **VR awareness training:** `CooperStateTracker` evaluates headset movement and sustained focus to track awareness states. The project does not rely on eye tracking.
- **Hand-tracked interactions:** `GestureRecognizer`, `FencePositionDetector`, `DodgeDetector`, and `StrikeDetector` support gesture recognition, defensive hand positioning, dodging, and strike-form detection.
- **Scenario-based practice:** A scenario state machine coordinates the bus-stop experience, including scanning the environment, NPC interactions, and a post-incident debrief.
- **Voice interaction:** `VoiceInputManager` supports spoken phrases and commands through configurable recognition backends. Pointing gestures can activate voice input.
- **Tutorial progression:** The tutorial hub contains five learning modules covering situational awareness, criminal psychology, verbal skills, physical defense, and mental preparedness.
- **Feedback and scoring:** Gameplay events are recorded for a scored debrief with category breakdowns and an event timeline.
- **Meta XR and OpenXR packages:** The project manifest includes the Meta XR SDK and Unity XR packages listed below.

## Technology

- **Unity Editor:** 
- **XR packages** 
  - Meta XR All-in-One SDK 
  - Unity OpenXR Plugin 
  - Unity XR Management
  - Android XR OpenXR 
- **Other notable packages:** Input System `1.19.0`, Universal Render Pipeline `17.4.0`, Cinemachine `3.1.7`, and Unity Test Framework `1.6.0`.

## Getting Started

### Requirements

- Git
- Unity Hub
- Unity Editor `6000.4.2f1`
- A compatible XR runtime and headset for VR playtesting

### Clone and open

1. Clone the repository:

   ```bash
   git clone https://github.com/stefcka/Self-Defense-Training-Simulation.git
   ```

2. In Unity Hub, choose **Add** (or **Add project from disk**) and select the `DMA295` folder inside the cloned repository. This nested folder contains `Assets`, `Packages`, and `ProjectSettings`.
3. If prompted, install or select Unity Editor version `6000.4.2f1`.
4. Open the project and allow Unity Package Manager to resolve the packages in `DMA295/Packages/manifest.json`.
5. To run in the Editor, open the enabled `MainMenuV2` scene or the `BusStopScenario` scene from `Assets/Scenes`. For headset testing or a device build, configure the corresponding XR runtime and platform settings for your hardware.

## Project Structure

```text
DMA295/
├── Assets/
│   ├── Scenes/          # Main menu, bus-stop scenario, debrief, and tutorial scenes
│   ├── Scripts/         # Gameplay, player, NPC, tutorial, scoring, voice, and UI systems
│   └── Tests/           # Edit Mode and Play Mode tests
├── Packages/            # Unity Package Manager manifest and lock file
└── ProjectSettings/     # Unity Editor and project configuration
```

## My Role & Key Contributions

Git history records commits from **Stefanie Lvovsky (`stefcka`)** that contributed to gameplay polish and the Unity scene and asset pipeline, including:

- Improved the environment-scanning mechanic and scan highlighting (`36df164`, `55b48f8`).
- Fixed scanning and instruction flow in the bus-stop scenario (`28744a7`).
- Added and organized environment materials and building assets (`092c860`).
- Contributed criminal and elderly-NPC animation/prefab work (`3196857`, `8750a86`).
- Updated the old-lady scene setup and added audio-related assets (`fd02742`, `82b53d6`).

## Team & Credits

Contributor names below are listed as recorded in the repository's Git history:

- Stefanie Lvovsky (`stefcka`)
- WendellSwyfft
- `wendellj`
- `syenbu`

The project also includes third-party Unity packages and imported art/audio assets; see their respective package and asset licenses for attribution and usage terms.
