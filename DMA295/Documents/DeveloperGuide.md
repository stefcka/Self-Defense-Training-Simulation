# StandGuard VR - Developer & Debug Guide

This document describes the developer and debug features available in StandGuard VR for testing and development purposes.

---

## VR Debug Console

A floating debug console that displays `Debug.Log` messages in VR.

### Toggle Controls
- **Left Menu Button** (the ☰ button on the left controller)
- **Both Thumbstick Clicks** (press left and right thumbsticks simultaneously)

### Features
- Displays last 15 log messages
- Color-coded by log type:
  - **White**: Normal logs
  - **Yellow**: Warnings
  - **Red**: Errors and exceptions
- Shows timestamp for each message
- Header displays current build version (e.g., "DEBUG CONSOLE v0.1.13")
- Follows player view (positioned 2m in front, slightly below eye level)
- Persists across scene loads

### Configuration
Located in `Assets/Scripts/Debug/VRDebugConsole.cs`:
- `maxLines`: Maximum log lines to display (default: 15)
- `distanceFromCamera`: Distance from player (default: 2m)
- `heightOffset`: Vertical offset (default: -0.3m)
- `fontSize`: Text size (default: 22)
- `startVisible`: Show on startup (default: false)

---

## Thumbstick Locomotion (DevLocomotion)

Enables thumbstick-based movement for development testing, especially useful in stationary boundary mode.

### Controls
- **Left Thumbstick**: Move (forward/back/strafe)
- **Right Thumbstick**: Snap turn (45° increments)

### Features
- Movement is relative to head direction
- Works in both stationary and room-scale modes
- Persists across scene loads (managed by GameManager)

### Configuration
Located in `Assets/Scripts/Debug/DevLocomotion.cs`:
- `moveSpeed`: Movement speed (default: 2.0 m/s)
- `snapTurnAngle`: Rotation per snap (default: 45°)
- `snapTurnCooldown`: Delay between turns (default: 0.3s)

---

## Hand & Controller Pointer (HandPointerUI)

Enables UI interaction via hand tracking or controllers.

### Hand Tracking Mode
- **Point** with index finger to aim
- **Pinch** (thumb to index) to click

### Controller Mode
- **Aim** with controller
- **Trigger** to click

### Features
- Visual ray shows where you're pointing
- Ray turns green when hovering over clickable UI
- Automatically switches between hand tracking and controllers
- Works with all world-space UI canvases

---

## Guardian Boundary Visualizer

Displays the Quest Guardian boundary on the floor.

### Features
- Cyan pulsing line showing play area boundary
- Updates if Guardian is redrawn
- Press **B** key to manually refresh (Editor only)

### Configuration
Located in `Assets/Scripts/Environment/GuardianBoundaryVisualizer.cs`:
- `lineWidth`: Boundary line thickness
- `boundaryColor`: Line color (default: cyan)
- `enablePulse`: Animate the boundary
- `pulseSpeed`: Animation speed

---

## Hand/Controller Visualizer

Manages visibility of hand models and controller models.

### Features
- Automatically shows hands when hand tracking is active
- Shows controllers when controllers are connected
- Smooth switching between input modes

### Settings
- **Prefer Controllers**: Toggle in settings to prefer controllers over hand tracking
- Saved to PlayerPrefs

---

## Build System

### Auto-Increment Versioning
Each build automatically increments the version number:
- Format: `0.1.X` where X increments each build
- Bundle version code also increments

### Build & Deploy Script
Located at `build_and_deploy.bat`:

```batch
build_and_deploy.bat           # Interactive mode (pauses at end)
build_and_deploy.bat nopause   # Automated mode (no pause)
```

### Build Steps
1. Checks for connected Quest device
2. Builds Unity project with auto-increment version
3. Installs APK to Quest
4. Launches app automatically
5. Displays installed version for verification

---

## Useful Debug Logs

Key systems log with prefixes for easy filtering:

| Prefix | System |
|--------|--------|
| `[GameManager]` | Core game management |
| `[VRDebugConsole]` | Debug console |
| `[HandPointerUI]` | UI interaction |
| `[DevLocomotion]` | Movement system |
| `[NPCAudioLoader]` | Audio loading |
| `[HomelessNPC]` | Homeless NPC behavior |
| `[CriminalNPC]` | Criminal NPC behavior |
| `[CooperStateTracker]` | Player awareness state |
| `[ScenarioStateMachine]` | Scenario flow |

---

## Testing Checklist

### Before Each Build
- [ ] Test UI button clicks with controller
- [ ] Test UI button clicks with hand tracking
- [ ] Verify thumbstick movement works
- [ ] Check debug console displays logs
- [ ] Verify version number in debug console header

### After Deploy
- [ ] Check version number matches expected
- [ ] Verify no pink/missing materials
- [ ] Test core scenario flow
- [ ] Check audio plays correctly

---

## Troubleshooting

### Buttons Not Clickable
1. Toggle debug console to check for errors
2. Verify you're using controller trigger (not grip)
3. Check that pointer ray turns green when hovering

### No Hand Tracking
1. Ensure Quest hand tracking is enabled in Settings
2. Check lighting conditions (hand tracking needs good light)
3. Controllers may be connected (system prefers controllers)

### Movement Not Working
1. Verify DevLocomotion is active (check debug console for log)
2. Try both thumbsticks
3. Check if game is paused

### Build Fails
1. Check `build_log.txt` for compiler errors
2. Ensure Unity is not open with the project
3. Verify Quest is connected and authorized

---

## File Locations

| Feature | File Path |
|---------|-----------|
| Debug Console | `Assets/Scripts/Debug/VRDebugConsole.cs` |
| Dev Locomotion | `Assets/Scripts/Debug/DevLocomotion.cs` |
| Hand Pointer | `Assets/Scripts/UI/HandPointerUI.cs` |
| UI Collider Setup | `Assets/Scripts/UI/UIColliderSetup.cs` |
| Guardian Visualizer | `Assets/Scripts/Environment/GuardianBoundaryVisualizer.cs` |
| Hand Visualizer | `Assets/Scripts/Player/HandControllerVisualizer.cs` |
| Build Script | `build_and_deploy.bat` |
| Build Log | `build_log.txt` |
