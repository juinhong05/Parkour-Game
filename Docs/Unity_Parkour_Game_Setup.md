# Unity Parkour Game Setup

This project gives you the complete C# scripts and a practical setup path for a 3D first-person parkour game. Build it in this order so every feature can be tested before you add the next one.

## 0. Project Setup

Create a Unity 3D project, then copy this folder into the project root so Unity sees the `Assets` folder.

Optional fast start:

1. Open Unity.
2. Wait for scripts to compile.
3. Run `Tools > Parkour Game > Create Beginner Course`.
4. Press Play.

If the course already exists and you only want to fix colliders, checkpoints, respawn, the blue wall section, and the ramp-to-ledge section, run `Tools > Parkour Game > Repair Current Course Solids And Respawn`.

Recommended tags and layers:

| Name | Type | Used By |
| --- | --- | --- |
| `Player` | Tag and Layer | Player controller root |
| `MainCamera` | Tag | Camera lookup |
| `Ground` | Layer | Ground detection and solid platforms |
| `Obstacle` | Layer | Vault blocks |
| `Climbable` | Layer | Mantle/climb ledges |
| `WallRun` | Layer | Wall-running walls |
| `Checkpoint` | Layer | Checkpoint and finish triggers |
| `MovingPlatform` | Layer | Moving platforms and ground detection |

Core scripts:

| Script | Attach To |
| --- | --- |
| `PlayerMovement.cs` | Player root with `CharacterController` |
| `PlayerParkour.cs` | Same Player root |
| `FirstPersonCamera.cs` | Main Camera |
| `FirstPersonBodyAnimator.cs` | Player root |
| `Checkpoint.cs` | Checkpoint trigger objects |
| `FallResetZone.cs` | Large trigger below the course |
| `FallRespawnSurface.cs` | Solid lower floor that respawns the player on contact |
| `SolidObstacle.cs` | Obstacles, ledges, walls, and platforms that must stay solid |
| `RespawnManager.cs` | Empty `Game Systems` object |
| `GameTimer.cs` | Empty `Game Systems` object |
| `MovingPlatform.cs` | Moving platform object |
| `GameManager.cs` | Empty `Game Systems` object |
| `PauseMenu.cs` | UI object or `Game Systems` object |
| `SettingsMenu.cs` | Settings panel |
| `PlayerAudio.cs` | Player root |
| `PlayerEffects.cs` | Player root |

## 1. Player Movement And Camera

Scripts:

- `Assets/Scripts/Player/PlayerMovement.cs`
- `Assets/Scripts/Camera/FirstPersonCamera.cs`
- `Assets/Scripts/Player/FirstPersonBodyAnimator.cs`

Unity setup:

1. Create an empty GameObject named `Player`.
2. Add `CharacterController`.
3. Add `PlayerMovement`.
4. Add `PlayerParkour`.
5. Add `FirstPersonBodyAnimator`.
6. Create a child object named `Ground Check` at local position `(0, 0.08, 0)`.
7. Create or select `Main Camera`, add `FirstPersonCamera`.
8. Assign the camera Transform to `PlayerMovement > Camera Transform`.
9. Assign the player Transform to `FirstPersonCamera > Target Root`.
10. Assign the player component to `FirstPersonCamera > Player Movement`.
11. Assign the Main Camera to `FirstPersonBodyAnimator > View Camera`.
12. Disable `PlayerMovement > Rotate Towards Move Direction` for first-person controls.

Inspector settings:

- `CharacterController`: Height `1.8`, Radius `0.35`, Center Y `0.9`, Step Offset `0.35`, Slope Limit `55`.
- `PlayerMovement > Ground Layers`: include `Ground`, `Obstacle`, `Climbable`, `MovingPlatform`.
- `FirstPersonCamera > Standing Eye Height`: `1.62`.
- `FirstPersonCamera > Crouching Eye Height`: `1.18`.
- `FirstPersonCamera > Mouse Sensitivity`: start at `2.2`.
- `FirstPersonBodyAnimator > Create Rig On Start`: enabled.

Test before continuing:

- WASD moves the player relative to the camera.
- Mouse rotates the camera.
- Left Shift increases speed.
- Hands move while walking or running.
- Legs are visible when looking down.

Common errors:

- Player does not move: click inside the Game view and make sure `ParkourInput.cs` exists.
- Movement points the wrong way: assign the Main Camera Transform to `PlayerMovement`.
- Body blocks the camera: use an empty Player root, or disable the root mesh renderer.
- Hands do not appear: assign the Main Camera to `FirstPersonBodyAnimator > View Camera`.

## 2. Jumping And Ground Detection

Script:

- `Assets/Scripts/Player/PlayerMovement.cs`

Unity setup:

1. Make sure every walkable object has a collider.
2. Put walkable objects on `Ground`, `Obstacle`, `Climbable`, or `MovingPlatform`.
3. Assign `Ground Check`.

Inspector settings:

- `Jump Height`: `1.55`.
- `Gravity`: `-28`.
- `Ground Check Radius`: `0.22`.

Test before continuing:

- Space jumps only while grounded.
- Holding Space does not create unlimited jumps.
- Falling from a platform triggers the falling animation parameter.

Common errors:

- Player never jumps: `Ground Layers` probably excludes the platform layer.
- Player can jump in air: ground check sphere is too large or overlaps nearby walls.
- Player sticks on slopes: reduce `CharacterController > Slope Limit` or lower `Step Offset`.

## 3. Crouching And Sliding

Script:

- `Assets/Scripts/Player/PlayerMovement.cs`

Controls:

- Hold Left Ctrl to crouch.
- Sprint with Left Shift, then press Left Ctrl to slide.

Inspector settings:

- `Crouch Height`: `1.15`.
- `Slide Start Speed`: `11`.
- `Slide Duration`: `0.75`.
- `Stand Blocking Layers`: include overhead collision layers, exclude `Player`.

Test before continuing:

- Ctrl while standing lowers the controller.
- Shift + WASD + Ctrl starts a slide.
- Releasing Ctrl ends the slide if there is room to stand.

Common errors:

- Player cannot stand up: `Stand Blocking Layers` includes the `Player` layer.
- Slide is too short: raise `Slide Duration` or `Slide Start Speed`.
- Slide clips through thin obstacles: use thicker colliders on obstacles.

## 4. Vaulting

Script:

- `Assets/Scripts/Player/PlayerParkour.cs`

Unity setup:

1. Add `PlayerParkour` to the same player object.
2. Put low obstacles on the `Obstacle` layer.
3. Assign `PlayerMovement > Parkour` to the `PlayerParkour` component.

Inspector settings:

- `Vault Obstacle Layers`: `Obstacle`.
- `Landing Layers`: `Ground`, `Obstacle`, `Climbable`, `MovingPlatform`.
- `Vault Check Distance`: `1.35`.
- `Vault Head Clearance Height`: `1.55`.

Test before continuing:

- Run toward a waist-high block.
- Press Space before contact.
- Player arcs smoothly over and lands on the far side.

Common errors:

- Vault never starts: the object is too high or not on `Obstacle`.
- Player lands inside the obstacle: increase `Vault Forward Distance`.
- Vault starts from too far away: lower `Vault Check Distance`.

## 5. Climbing And Mantling

Script:

- `Assets/Scripts/Player/PlayerParkour.cs`

Unity setup:

1. Put climbable ledges on `Climbable`.
2. Ledge top must have enough flat landing space for the player capsule.
3. The front face must have a collider.

Inspector settings:

- `Climbable Layers`: `Climbable`.
- `Mantle Min Height`: `1.05`.
- `Mantle Max Height`: `2.35`.
- `Mantle Duration`: `0.62`.

Test before continuing:

- Run toward a chest-high ledge.
- Press Space.
- Player lifts up and moves onto the ledge.

Common errors:

- Climb behaves like a normal jump: ledge is not on `Climbable`.
- Player stops at the top: landing area is blocked by another collider.
- Mantle looks too fast: raise `Mantle Duration`.

## 6. Wall-Running And Wall-Jumping

Script:

- `Assets/Scripts/Player/PlayerParkour.cs`

Unity setup:

1. Put wall-run surfaces on `WallRun`.
2. Make walls tall enough, about 3 units or more.
3. Give the player a platform or ramp to approach the wall with speed.

Inspector settings:

- `Wall Run Layers`: `WallRun`.
- `Wall Check Distance`: `0.8`.
- `Wall Run Speed`: `8.2`.
- `Wall Run Duration`: `1.25`.
- `Wall Jump Up Speed`: `7.5`.

Test before continuing:

- Sprint and jump beside a `WallRun` wall.
- Player should stick briefly and move forward along the wall.
- Press Space during the wall run to wall-jump away.

Common errors:

- Blue wall section feels confusing: regenerate or repair the course. It should now be tilted blue run surfaces that you sprint across directly.
- Blue wall can be walked through: run `Tools > Parkour Game > Repair Current Course Solids And Respawn`, then confirm the wall collider has `Is Trigger` off.
- Player falls too quickly: make `Wall Run Gravity` closer to `0`.
- Wall-jump feels weak: raise `Wall Jump Away Force` or `Wall Jump Up Speed`.

## 7. Checkpoints And Respawn

Scripts:

- `Assets/Scripts/Level/Checkpoint.cs`
- `Assets/Scripts/Game/RespawnManager.cs`
- `Assets/Scripts/Level/FallResetZone.cs`
- `Assets/Scripts/Level/FallRespawnSurface.cs`

Unity setup:

1. Create an empty object named `Game Systems`.
2. Add `RespawnManager`.
3. Add `GameManager`.
4. Assign `Player`.
5. Create checkpoint trigger cubes with `Collider > Is Trigger`.
6. Add `Checkpoint` to each trigger.
7. Add a child `Spawn Point` to each checkpoint and assign it.
8. Create a wide trigger volume below the course and add `FallResetZone`.
9. Create a lower solid floor below the course, turn `Collider > Is Trigger` off, and add `FallRespawnSurface`.

Inspector settings:

- `RespawnManager > Fall Y`: below the course but above any lower decorative floor, for example `-2.5` in the generated course.
- `RespawnManager > Respawn Delay`: `0.05` for a near-instant teleport.
- `GameManager > Max Lives Per Level`: `3`.
- `GameManager > Level Start Points`: one spawn transform per level.
- `Checkpoint > Checkpoint Index`: increase from start to finish.
- `Checkpoint > Visual Renderers`: assign visible checkpoint mesh renderers.
- Checkpoint material: transparent cyan or green, alpha around `0.12` to `0.25`.
- `FallRespawnSurface > Respawn Cooldown`: `0.25`.

Test before continuing:

- Walk through Checkpoint 1.
- Jump off the course.
- Player respawns at Checkpoint 1.
- Walk through Checkpoint 2, then fall again. Player respawns at Checkpoint 2, not the scene start.
- Fall three times on the same level. The level restarts from its level start with 3 lives.
- Walk backward through an older checkpoint; it should not replace a newer one.

Common errors:

- Checkpoint does nothing: trigger collider is not enabled or not set as trigger.
- Respawn goes to scene start: the player has not passed a checkpoint yet, the checkpoint `Spawn Point` was not assigned, or the checkpoint index is lower than the current checkpoint.
- Respawn always goes to `Checkpoint 01`: run `Tools > Parkour Game > Repair Current Course Solids And Respawn` to recalculate checkpoint indices and spawn points, then save the scene.
- Player respawns facing wrong direction: rotate the checkpoint spawn point.
- Falling reaches a lower floor instead of respawning: run the repair menu, or add `FallRespawnSurface` to the lower floor with `Is Trigger` off.

## 8. Timer And Finish

Scripts:

- `Assets/Scripts/Game/GameTimer.cs`
- `Assets/Scripts/Level/CourseStart.cs`
- `Assets/Scripts/Level/FinishArea.cs`
- `Assets/Scripts/Game/GameManager.cs`

Unity setup:

1. Add `GameTimer` and `GameManager` to `Game Systems`.
2. Create a start trigger and add `CourseStart`.
3. Create a finish trigger and add `FinishArea`.
4. Assign `GameTimer` to `GameManager`.
5. Assign timer UI text to `GameTimer > Timer Text`.
6. Optional: assign a custom completion panel to `GameManager > Completion Panel`. If you leave it empty, `GameManager` creates a popup automatically.

Inspector settings:

- `CourseStart > Level Number`: set to the level number, or leave `0` to allow any level.
- `CourseStart > Start Only Once`: disabled for generated levels, because level restarts reset the timer.
- `FinishArea > Level Number`: set to the level number.
- `FinishArea`: assign completion sound and particle effect if available.
- `GameTimer > Custom Best Time Key`: `GameManager` sets this per level automatically.

Test before continuing:

- Timer remains at zero before the start trigger.
- Timer starts after crossing the start trigger.
- Finish trigger stops the timer.
- Finish trigger shows `Congratulations! You have completed Level 1.`
- Click `Next Level`. The player teleports to the next level start, lives reset to 3, and the timer resets.
- Level best times persist through `PlayerPrefs`.

Common errors:

- Best time never saves: make sure `FinishArea` calls `GameManager.CompleteCourse`.
- Next Level does nothing: `GameManager > Level Start Points` needs more than one assigned start point.
- Timer starts immediately: disable `GameTimer > Start Automatically`.
- Completion screen shows no text: either assign `Final Time Text` and `Final Best Time Text`, or leave `Completion Panel` empty so the automatic popup is created.

## 9. Pause Menu, Main Menu, And Settings

Scripts:

- `Assets/Scripts/Game/GameManager.cs`
- `Assets/Scripts/UI/PauseMenu.cs`
- `Assets/Scripts/UI/SettingsMenu.cs`

Unity setup:

1. Create a Canvas.
2. Create panels named `Main Menu`, `HUD`, `Pause Menu`, `Settings`, and `Completion`.
3. Add buttons:
   - Main Menu: Play, Settings, Quit.
   - Pause Menu: Resume, Restart, Settings, Quit.
   - Completion: Next Level, Restart, Quit.
4. Hook button `OnClick` events to the public methods on `GameManager` and `PauseMenu`.
5. Add `SettingsMenu` to the Settings panel.
6. Add sliders for volume and mouse sensitivity.
7. Add a TMP dropdown for graphics quality.

Inspector settings:

- `PauseMenu > Pause Key`: `Escape`.
- Volume slider: min `0`, max `1`.
- Mouse sensitivity slider: min `0.2`, max `6`.
- Graphics dropdown: leave empty; `SettingsMenu` fills it from `QualitySettings.names`.

Test before continuing:

- Escape opens pause.
- Resume returns to gameplay and locks cursor.
- Restart reloads the level.
- Volume and sensitivity settings persist after restart.

Common errors:

- Buttons do nothing: add an `EventSystem` to the scene.
- Cursor stays visible during gameplay: assign `FirstPersonCamera` to `GameManager` and `PauseMenu`.
- Settings dropdown is empty: import TextMeshPro essentials and assign the dropdown field.

## 10. UI

Scripts:

- `Assets/Scripts/Game/GameTimer.cs`
- `Assets/Scripts/UI/CheckpointNotificationUI.cs`

Unity setup:

1. Add a TMP text element at the top center for the timer.
2. Assign it to `GameTimer > Timer Text`.
3. Add another TMP text element for checkpoint notifications.
4. Add `CanvasGroup` and `CheckpointNotificationUI` to that notification object.
5. Add beginning control instructions to the HUD or an `Instructions` panel.

Suggested instruction text:

`WASD Move | Mouse Look | Shift Sprint | Space Jump | Ctrl Crouch/Slide | Esc Pause`

Test before continuing:

- Timer is readable at the top of the screen.
- Checkpoint text fades after reaching a checkpoint.
- Instructions hide when the course starts if assigned through `GameManager`.

Common errors:

- Notification never appears: assign `RespawnManager` or let it exist before the UI enables.
- Text is invisible: check Canvas render mode, text color, and Canvas scaling.
- UI buttons cannot be clicked: cursor is locked; pause/main menu should unlock it.

## 11. Audio And Effects

Scripts:

- `Assets/Scripts/Player/PlayerAudio.cs`
- `Assets/Scripts/Player/PlayerEffects.cs`
- `Assets/Scripts/Level/Checkpoint.cs`
- `Assets/Scripts/Level/FinishArea.cs`

Unity setup:

1. Add `AudioSource` to the player.
2. Add `PlayerAudio` to the player.
3. Assign footstep arrays and action clips.
4. Add `PlayerEffects` to the player.
5. Assign landing, slide, vault, and climb particle prefabs.
6. Add background music to a scene object with an `AudioSource`, set Loop enabled.

Inspector settings:

- Footstep intervals: Walk `0.5`, Run `0.34`, Sprint `0.24`.
- Background music AudioSource: Loop enabled, Play On Awake enabled.
- Checkpoint and finish objects: assign sounds and particle prefabs.

Test before continuing:

- Footsteps play only while moving on the ground.
- Jump, land, slide, climb, vault, checkpoint, and finish clips play once.
- Slide particles stop when sliding ends.

Common errors:

- No sound: check `AudioListener` exists on the camera.
- Sounds are too loud: reduce clip volume or master volume slider.
- Particle effects spawn too high: assign `PlayerEffects > Effect Origin` near the feet.

## 12. Animation

Scripts using animation parameters:

- `PlayerMovement.cs`
- `PlayerParkour.cs`

Animator parameters:

| Parameter | Type |
| --- | --- |
| `Speed` | Float |
| `VerticalSpeed` | Float |
| `Grounded` | Bool |
| `Sprinting` | Bool |
| `Crouching` | Bool |
| `Sliding` | Bool |
| `WallRunning` | Bool |
| `Jump` | Trigger |
| `Land` | Trigger |
| `Vault` | Trigger |
| `Climb` | Trigger |
| `WallJump` | Trigger |

Animator setup:

1. Create an Animator Controller.
2. Add idle, walk, run, sprint, jump, fall, land, slide, vault, climb, and wall-run states.
3. Use a blend tree driven by `Speed` for idle/walk/run/sprint.
4. Transition to jump on `Jump`.
5. Transition to fall when `Grounded` is false and `VerticalSpeed` is negative.
6. Transition to land on `Land`.
7. Transition to slide while `Sliding` is true.
8. Transition to wall-run while `WallRunning` is true.
9. Use `Vault`, `Climb`, and `WallJump` triggers for parkour action states.

Root motion:

- Keep root motion off for idle, walking, running, sprinting, jumping, falling, and sliding.
- Use root motion only if your vault/climb animations are authored to move the character correctly.
- If root motion is enabled for vault/climb, reduce or disable the scripted movement distances in `PlayerParkour` to avoid double movement.

Test before continuing:

- Idle to run blends smoothly.
- Jump, fall, and land fire in the correct order.
- Vault and climb animations do not fight the scripted movement.

Common errors:

- Animator logs missing parameter warnings: parameter names must match exactly.
- Character slides during idle: animation clip has root motion baked in.
- Vault moves twice as far: root motion and scripted movement are both active.

## 13. Level Design

Beginner-friendly course structure:

1. Level 1: wide start platform, small vaults, short gaps, gentle ramp, climb ledge, balance beam, tilted blue run, moving platform, and finish.
2. Level 2: tighter vaults, larger gaps, narrower beams, harder tilted run, faster moving platform, and finish.
3. Level 3: zigzag jumps, taller climbs, thin runways, two moving platforms, narrow final beam, and finish.

Design rules:

- Increase difficulty gradually.
- Give each level its own start point and finish area.
- Set `GameManager > Level Start Points` in level order.
- Give each level 3 lives through `GameManager > Max Lives Per Level`.
- Put checkpoints after each new mechanic.
- Use yellow arrows, colored platforms, lights, and signs to show the route.
- Keep fall recovery fast with `RespawnManager`.
- Test every jump at normal run speed and sprint speed.

Common level errors:

- Gaps feel unfair: shorten the gap or add a wider landing area.
- Wall-run section feels impossible: lengthen the approach and reduce wall-run gap.
- Moving platform throws player off: make sure the platform has a non-trigger collider plus a trigger collider and `MovingPlatform`.
- Obstacle can be walked through: turn off `Is Trigger` on its collider and add `SolidObstacle`.
- Ramp-to-climb ledge is too high: run `Tools > Parkour Game > Repair Current Course Solids And Respawn` or regenerate the course with `Create Beginner Course`.

## Final Feature Test Pass

Run through this checklist before adding polish:

- WASD camera-relative movement works.
- Space only jumps when grounded.
- Shift sprint changes speed and camera FOV.
- Ctrl crouches, Shift + Ctrl slides.
- Low obstacles vault.
- Ledges mantle.
- Wall-running starts beside `WallRun` walls and Space wall-jumps.
- Checkpoints save and fall respawn works.
- Timer starts at the start trigger and stops at finish.
- Finish popup shows a congratulations message.
- Next Level button moves from Level 1 to Level 2, then Level 2 to Level 3.
- Each level starts with 3 lives.
- Falling removes 1 life and respawns at the latest checkpoint.
- Losing all 3 lives restarts the current level.
- Best time saves after restarting.
- Escape pause menu works.
- Main menu buttons work.
- Settings update volume, mouse sensitivity, and quality.
- Footsteps, action sounds, and particles trigger.
- Animator parameters update without warnings.
