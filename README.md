# Pakor Game

A Unity first-person parkour prototype with visible hands and legs, checkpoint respawn, multi-level progression, timer, lives, and a generated obstacle course.

## Unity Version

This project was built with Unity `6000.5.4f1`.

Open this folder in Unity Hub:

```text
D:\Pakor Game\Pakur Game
```

## Features

- First-person movement with visible procedural hands and legs.
- Walk, sprint, crouch, slide, jump, vault, mantle, wall-run, and wall-jump.
- Camera-relative controls with mouse look, sprint FOV, head bob, and landing feedback.
- Three generated levels with increasing difficulty.
- Solid obstacles, tilted wall-run surfaces, ramps, platforms, beams, moving platforms, checkpoints, and finish areas.
- Latest-checkpoint respawn after falling.
- Three lives per level, with level restart when lives run out.
- Timer, best-time tracking, pause/menu hooks, and completion popup with Next Level support.
- Optional audio and particle effect hooks.

## Controls

- `WASD`: Move
- `Mouse`: Look
- `Left Shift`: Sprint
- `Space`: Jump, vault, climb, or wall-jump
- `Left Ctrl`: Crouch, or slide while sprinting
- `Esc`: Pause when UI is wired

## Quick Start

1. Open the project in Unity Hub.
2. Let Unity finish importing the project.
3. If Unity asks for TextMeshPro essentials, choose `Import TMP Essentials`.
4. Open `Assets/Scenes/SampleScene.unity`.
5. Run `Tools > Parkour Game > Create Beginner Course`.
6. Press Play.

If the course already exists but checkpoints, obstacle colliders, wall-runs, or level progression are not behaving correctly, run:

```text
Tools > Parkour Game > Repair Current Course Solids And Respawn
```

Then save the scene with `Ctrl + S` and press Play again.

## Important Project Files

- `Assets/Scripts/Player/PlayerMovement.cs`
- `Assets/Scripts/Player/PlayerParkour.cs`
- `Assets/Scripts/Player/FirstPersonBodyAnimator.cs`
- `Assets/Scripts/Camera/FirstPersonCamera.cs`
- `Assets/Scripts/Game/GameManager.cs`
- `Assets/Scripts/Game/GameTimer.cs`
- `Assets/Scripts/Game/RespawnManager.cs`
- `Assets/Scripts/Level/Checkpoint.cs`
- `Assets/Scripts/Level/CourseStart.cs`
- `Assets/Scripts/Level/FinishArea.cs`
- `Assets/Scripts/Level/FallResetZone.cs`
- `Assets/Scripts/Level/FallRespawnSurface.cs`
- `Assets/Scripts/Level/MovingPlatform.cs`
- `Assets/Editor/ParkourCourseBuilder.cs`
- `Docs/Unity_Parkour_Game_Setup.md`
- `PARKOUR_QUICKSTART.md`

## Troubleshooting

If obstacles can be walked through, make sure their colliders are not triggers and run the repair tool.

If falling always respawns at the start, walk through a transparent checkpoint gate first, then test falling again. The repair tool also refreshes checkpoint order and spawn positions.

If the Next Level button does not appear, run the repair tool and confirm the scene contains `Level 2 Start Platform` and `Level 3 Start Platform`.

If the Tools menu is missing, wait for Unity scripts to compile and check the Console for the first red error.
