# 3D First-Person Parkour Game

Unity-ready C# scaffold for a beginner-friendly first-person parkour course.

## What Is Included

- Player movement, sprinting, crouching, jumping, sliding
- Camera-relative movement
- First-person mouse camera with sprint FOV, head bob, and landing feedback
- Procedural visible hands and legs that animate from movement speed
- Vaulting, mantling/climbing, wall-running, and wall-jumping
- Checkpoints, fall respawn, moving platforms, start/finish triggers
- Timer, best-time saving, pause menu, settings hooks, checkpoint notifications
- Footstep/action audio hooks and particle effect hooks
- Optional editor course generator: `Tools > Parkour Game > Create Beginner Course`

## Main Files

- `Assets/Scripts/Player/PlayerMovement.cs`
- `Assets/Scripts/Player/PlayerParkour.cs`
- `Assets/Scripts/Camera/FirstPersonCamera.cs`
- `Assets/Scripts/Player/FirstPersonBodyAnimator.cs`
- `Assets/Scripts/Level/Checkpoint.cs`
- `Assets/Scripts/Game/RespawnManager.cs`
- `Assets/Scripts/Game/GameTimer.cs`
- `Assets/Scripts/Level/MovingPlatform.cs`
- `Assets/Scripts/Game/GameManager.cs`
- `Assets/Scripts/UI/PauseMenu.cs`
- `Docs/Unity_Parkour_Game_Setup.md`

Open `Docs/Unity_Parkour_Game_Setup.md` for the full step-by-step Unity setup.
