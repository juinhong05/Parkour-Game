# Parkour Game Quick Start

Open this Unity project folder:

`D:\Pakor Game\Pakur Game`

## 1. Let Unity Import

1. Open the project in Unity Hub.
2. Wait until the spinner/importing bar finishes.
3. If Unity asks to import TextMeshPro essentials, click `Import TMP Essentials`.
4. Open `Assets/Scenes/SampleScene.unity`.

## 2. Generate The Playable Levels

In Unity's top menu, run:

`Tools > Parkour Game > Create Beginner Course`

If you already generated the course and want to keep the scene, run:

`Tools > Parkour Game > Repair Current Course Solids And Respawn`

This creates:

- First-person player controller.
- First-person camera with sprint FOV, head bob, and landing shake.
- Procedural hands and legs that move while walking, running, sprinting, crouching, and sliding.
- Three levels in the same scene.
- Level 1: beginner route.
- Level 2: harder gaps, narrower beams, tilted runs, and a faster moving platform.
- Level 3: hardest route with zigzags, taller climbs, moving platforms, and thinner beams.
- Solid vault obstacles, climb ledges, tilted blue run walls, moving platform, transparent checkpoints, start trigger, finish trigger, fall reset zone, and fall recovery floor.
- Longer route with right turns, left turns, balance beams, a harder vault, a second climb, and zigzag platforms.
- Game systems for respawn, timer, completion, level progression, and 3 lives per level.

## 3. Press Play

Controls:

- `WASD`: move
- `Mouse`: look
- `Left Shift`: sprint
- `Space`: jump, vault, climb, wall-jump
- `Left Ctrl`: crouch or slide while sprinting
- `Esc`: pause, once UI panels are wired

## 4. If The Tools Menu Is Missing

Check Unity's Console window.

Most likely causes:

- Scripts are still compiling. Wait a few seconds.
- A compile error exists. Double-click the first red error.
- You opened `D:\Pakor Game` instead of `D:\Pakor Game\Pakur Game`.

The parkour scripts should be under:

`D:\Pakor Game\Pakur Game\Assets\Scripts`

The course builder should be under:

`D:\Pakor Game\Pakur Game\Assets\Editor\ParkourCourseBuilder.cs`

## 5. If The Player Does Not Move

This project uses Unity's new Input System package, and the scripts now support it directly.

Check:

- The Game view is focused after pressing Play.
- The player object exists in the scene.
- The camera is assigned to `PlayerMovement > Camera Transform`.
- The player has `CharacterController`, `PlayerMovement`, `PlayerParkour`, and `FirstPersonBodyAnimator`.

## 6. If Obstacles Can Be Walked Through

Real obstacles must have a non-trigger collider.

Fast fix:

`Tools > Parkour Game > Repair Current Course Solids And Respawn`

Check:

- Vault blocks are on the `Obstacle` layer.
- Climb ledges are on the `Climbable` layer.
- Wall-run walls are on the `WallRun` layer.
- Their `BoxCollider` or `MeshCollider` has `Is Trigger` turned off.
- Add `SolidObstacle` to any obstacle that should always stay solid.
- Blue run walls should be tilted solid surfaces, not vertical trigger walls.

## 7. If Falling Does Not Respawn

Check:

- The scene has a `Game Systems` object with `RespawnManager`.
- The same object has `GameManager`.
- `RespawnManager > Player` points to the player.
- `GameManager > Level Start Points` has 3 entries.
- `Fall Y` is around `-2.5` for the generated course.
- The generated `Fall Reset Zone` has `FallResetZone` and a trigger collider.
- The generated `Fall Recovery Floor` has `FallRespawnSurface` and a non-trigger collider.
- Checkpoints should look like transparent blue/green zones, not opaque blocks.
- Walk through a transparent checkpoint gate before testing. If no checkpoint has been reached yet, respawn uses the start point.
- If falling returns to `Checkpoint 01` after passing later checkpoints, run the fast fix below. It repairs old checkpoint indices and spawn points.

Fast fix:

`Tools > Parkour Game > Repair Current Course Solids And Respawn`

After running the fast fix, save the scene with `Ctrl + S`, press Play, pass `Checkpoint 02` or later, then fall. The player should respawn at the latest checkpoint passed.

## 8. Levels, Lives, And Finish Popup

Each level gives the player 3 lives.

- Falling uses 1 life and respawns at the latest checkpoint.
- On the third fall, the current level restarts from that level's start.
- Starting the next level resets lives back to 3.

When the player enters a finish area, the game creates a completion popup automatically if no UI panel has been assigned.

The popup says, for example:

`Congratulations! You have completed Level 1.`

It also shows final time, best time, Restart, Quit, and `Next Level` when another level is available.

If `Next Level` does not appear:

- Run `Tools > Parkour Game > Repair Current Course Solids And Respawn`.
- Save with `Ctrl + S`.
- Confirm the Hierarchy contains `Level 2 Start Platform` and `Level 3 Start Platform`.
- Press Play again and finish Level 1.

If respawn does not use the latest checkpoint:

- Run through the transparent checkpoint gate, not just near it.
- Run the repair command above so checkpoint trigger sizes, indices, and spawn points are refreshed.
- The game now stores the player's actual position when they pass a checkpoint, so old spawn-point data cannot send the player back to an earlier checkpoint.

## 9. How To Pass The Blue Walls

Do not jump into them anymore. Sprint onto either tilted blue surface and keep running forward.

- Hold `Left Shift` + `W`.
- Aim onto the left or right tilted blue wall.
- Stay on the slope until it carries you to the landing platform.
- Jump only if you need extra distance at the end.

## 10. Next Setup Step

After the generated course runs, follow the full guide:

`D:\Pakor Game\Pakur Game\Docs\Unity_Parkour_Game_Setup.md`

Start with UI wiring, then add animations, sounds, and particles.
