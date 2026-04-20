# StandGuard VR - Scene Design Schema

This document describes the scene design patterns and structure used in StandGuard VR.

---

## Scene Generation System

Scenes are generated programmatically using Editor scripts located in `Assets/Scripts/Editor/`:

| Scene | Generator Script | Menu Path |
|-------|-----------------|-----------|
| MainMenu | `MainMenuSceneGenerator.cs` | StandGuard > Generate Main Menu Scene |
| BusStopScenario | `BusStopSceneGenerator.cs` | StandGuard > Generate Bus Stop Scene |
| Debrief | `DebriefSceneGenerator.cs` | StandGuard > Generate Debrief Scene |
| TutorialHub | `TutorialHubSceneGenerator.cs` | StandGuard > Generate Tutorial Hub Scene |

### Regenerate All Scenes
Use: **StandGuard > Generate All Scenes** to regenerate all scenes with current settings.

---

## Standard Scene Hierarchy

Every scene follows this organizational structure:

```
Scene Root
├── Environment/          # Static geometry, props, ground
│   ├── Floor
│   ├── Backdrop
│   └── Props/
├── Lighting/             # All lights
│   ├── MainLight (Directional)
│   ├── AccentLight (Spot)
│   └── Fill lights
├── UI/                   # World-space UI canvases
│   ├── [Scene]Canvas
│   │   ├── MainPanel
│   │   ├── [Other Panels]
│   │   └── Buttons/Controls
├── Systems/              # Scene-specific managers
│   ├── GameManager (if first scene)
│   ├── [Scene]Manager
│   └── Supporting systems
└── [BuildingBlock] Camera Rig/  # VR camera (added by VRSceneSetup)
```

---

## World-Space UI Standards

All UI in VR uses **World Space** canvas rendering.

### Canvas Settings
```
Render Mode: World Space
Scale: 0.002 (2mm per unit)
Position: 2m in front of player, at eye height (~1.5m)
Dynamic Pixels Per Unit: 100
```

### Panel Design
- **Background Color**: `RGBA(0.1, 0.1, 0.15, 0.9)` - Dark semi-transparent
- **Button Color**: `RGBA(0.2, 0.3, 0.5, 1.0)` - Blue accent
- **Text Color**: White
- **Font Size**:
  - Title: 36-48pt
  - Body: 18-24pt
  - Button labels: 20pt

### VR Interaction Requirements
Every interactive UI element MUST have:
1. `BoxCollider` with size matching RectTransform + 10f depth
2. Proper `Button`/`Toggle`/`Slider` component
3. Colliders enable physics raycast from controllers/hands

---

## Lighting Standards

### Outdoor Scenes (Bus Stop)
```
Main Light: Directional, warm (sunset)
  - Color: RGB(1.0, 0.9, 0.7)
  - Intensity: 0.8
  - Rotation: (50, -30, 0) for long shadows

Ambient: Gradient (sky to ground)
  - Sky: RGB(0.7, 0.75, 0.85)
  - Ground: RGB(0.15, 0.12, 0.1)

Fog: Optional, blue-gray
```

### Indoor/Menu Scenes
```
Main Light: Soft directional
  - Color: RGB(0.8, 0.85, 1.0) cool white
  - Intensity: 0.5
  - Shadows: Soft

Accent Light: Spot on UI
  - Color: RGB(0.6, 0.7, 1.0)
  - Intensity: 1.5
  - Range: 10m

Ambient: Flat color
  - Color: RGB(0.1, 0.1, 0.15)
```

---

## VR Camera Setup

Added via **VRSceneSetup.cs** or Building Blocks:

### Required Components
1. **OVRCameraRig** or **[BuildingBlock] Camera Rig**
2. **OVRManager** with settings:
   - Hand Tracking Support: Controllers and Hands
   - Tracking Origin: Floor Level
3. **Hand anchors** with OVRHand components

### Spawned by GameManager
These systems are added at runtime by GameManager:
- `DevLocomotion` - Thumbstick movement
- `HandPointerUI` - Controller/hand UI interaction
- `VRDebugConsole` - Debug log display
- `GuardianBoundaryVisualizer` - Floor boundary

---

## Material Standards

### URP Shaders
All materials use **Universal Render Pipeline/Lit** shader.

### Standard Colors
| Element | Color (RGB) |
|---------|-------------|
| Floor | (0.1, 0.1, 0.12) |
| Backdrop | (0.05, 0.05, 0.08) |
| UI Background | (0.1, 0.1, 0.15) |
| Button Normal | (0.2, 0.3, 0.5) |
| Button Hover | (0.3, 0.4, 0.6) |
| Accent/Logo | (0.2, 0.4, 0.8) |

### Emission for Highlights
```csharp
material.EnableKeyword("_EMISSION");
material.SetColor("_EmissionColor", color * 0.5f);
```

---

## NPC Spawn Points

### Bus Stop Scene Layout
```
Player Start: (0, 0, 0)
Old Lady: (-2, 0, 1) - Near bench
Homeless Entry: (-10, 0, 5)
Criminal Entry: (8, 0, -3)
Bus Stop Marker: (0, 0, 2)
Exit Points: Various edges of scene
```

### Spacing Guidelines
- NPCs maintain 2m minimum from player initially
- Approach distances trigger state changes
- Exit points 10m+ from center

---

## Audio Zones

### Spatial Audio Setup
- All NPC audio sources: `spatialBlend = 1.0` (full 3D)
- Distance attenuation: 1m - 15m
- Ambient audio: `spatialBlend = 0` (2D)

---

## How to Modify Scene Design

### Option 1: Regenerate Scene
1. Modify the appropriate `*SceneGenerator.cs`
2. Run from StandGuard menu
3. Scene is regenerated with changes

### Option 2: Edit Existing Scene
1. Open scene in Unity
2. Make changes in Hierarchy
3. Save scene

### Option 3: Add New Elements
1. Create prefabs in `Assets/Prefabs/`
2. Update generator to instantiate prefab
3. Or add manually to scene

---

## Troubleshooting

### UI Looks Wrong
- Check Canvas render mode is `WorldSpace`
- Verify scale is `0.002`
- Ensure positioned 2m from player

### Buttons Not Clickable
- Verify `BoxCollider` exists on button
- Check collider size matches button size
- Ensure HandPointerUI is active

### Scene Looks Dark/Pink
- Check URP renderer is assigned
- Verify materials use URP shaders
- Run StandGuard > Fix Pink Materials

### NPCs Not Appearing
- Check NPCManager exists in scene
- Verify spawn points are assigned
- Check ScenarioStateMachine state
