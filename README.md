# Fantastic Parkour

A native **Godot 4.7.2** first-person parkour game in `Godot/`. It uses GDScript
and CharacterBody3D physics. Unity, .NET and external art/audio packages are not
required. Unused Unity project files have been removed.

## Play or Edit

- On this computer, double-click `D:\Pakor Game\Play Fantastic Parkour.cmd`.
- To edit, double-click `D:\Pakor Game\Edit Fantastic Parkour.cmd`.
- In Godot Project Manager, import `Godot/project.godot`, then press **F5**.
- `Play Godot.cmd` also launches the game. On another computer, set `GODOT_BIN`
  to your Godot executable or import the project directly.

**The course is built when the game runs.** The saved main scene contains a
bootstrap node, so an empty editor viewport before F5 is expected. During play,
Godot's Remote scene tree shows the generated player, course, camera and UI.

## Features

- Six separate rooftop courses: Foundations, Precision, Summit, Sky Garden,
  Foundry, and Glassline. Only one is instantiated at a time, with increasing
  length, narrower landings, and alternating turns in later districts.
- Solid rooftop foundations, landing borders, direction arrows, district
  architecture, balconies, solar arrays, roof gardens, factory stacks and a crane.
- First-person mouse look with animated, visible hands and legs.
- Sprinting, jumping, buffered jumps, coyote time, crouching, sliding, vaulting,
  mantling, wall-running, wall-jumping, ramps and moving platforms.
- Solid obstacle physics and checked traversal routes.
- Three lives per level. Falling returns to the level start and consumes one
  life; duplicate callbacks are ignored until safely grounded again.
- Out-of-lives Restart/Main Menu, immediate Next Level, timer, per-level best
  times, level selection, persistent skins with a live 3D preview, and pause.
- Live course previews, district lighting, route progress and contextual
  traversal prompts. Progress advances on landing, not when flying past a roof.
- Mouse sensitivity, FOV, invert Y, head bob, landing shake, reduced motion,
  desktop fullscreen, three graphics presets and separate effects/music volume.
- Original synthesized effects/music, landing particles and batched scenery.

| Input | Action |
| --- | --- |
| WASD / Mouse | Move / look |
| Left Shift | Sprint |
| Space | Jump or valid vault/mantle; wall-jump during wall-run |
| Left Ctrl | Crouch; slide while sprinting |
| Escape | Pause/resume (does not dismiss out-of-lives/results) |

## Project Files

- `Godot/project.godot`: engine project configuration.
- `Godot/scenes/main.tscn`: startup scene.
- `Godot/scripts/game.gd`: session state, level changes, timer, lives and saves.
- `Godot/scripts/interface.gd`: menus, HUD, controls, previews and notifications.
- `Godot/scripts/soundtrack.gd`: procedural music and cached sound effects.
- `Godot/scripts/runner.gd`: player physics, traversal, first-person body/camera.
- `Godot/scripts/course.gd`: level construction and moving platforms.
- `Godot/scripts/level_catalog.gd`: campaign names, difficulty and district themes.
- `Godot/tests/Run-Tests.ps1`: automated physics/flow checks at simulated
  30, 60 and 144 FPS, with 60 Hz physics.
- `Godot/tests/studio.tscn`: development-only tests, benchmarks and capture.
  The studio uses defaults and never reads or writes your game save.
- `Build-Web.ps1`: rebuilds and checks the [guest web package](Release/Y8/README.md).
- `Docs/Godot_Migration.md`: setup, tuning, profiling and known limitations.
- `Docs/Godot_Course_Expansion.md`: six-level expansion and verification details.
- `Docs/Godot/`: screenshots from the native Godot renderer.
- `Docs/Unity_Cleanup.md`: removed legacy files and temporary recovery details.

Run tests from PowerShell:

```powershell
& '.\Godot\tests\Run-Tests.ps1'
```

Build the desktop-browser preview with the local web export template:

```powershell
& '.\Build-Web.ps1'
```

On another computer, pass `-Godot 'C:\path\Godot_console.exe'`.

Settings and best times are stored in Godot's `user://fantastic_parkour.cfg`,
outside the project. They are unaffected by project cleanup.

Checkpoints are nonblocking sector markers by default. To deliberately enable
checkpoint respawning, select the main scene root and change **Respawn Policy**
from **Level Start** to **Last Checkpoint**.

The Godot `.godot/` folder is a generated, Git-ignored import cache. Keep the
portable engine in `D:\Pakor Game\.tools\godot` when using the local launchers.
