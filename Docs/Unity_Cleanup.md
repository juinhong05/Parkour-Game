# Unity Cleanup - 2026-11-16

Removed 277 unused Unity files (5.09 MiB) from the working folders:

- Outer workspace `Assets/`, Unity-only `Docs/`, and `PARKOUR_QUICKSTART.md`.
- Repository `Assets/`, `Packages/`, `ProjectSettings/`, and `UserSettings/`.
- Repository `.vsconfig`, `PARKOUR_QUICKSTART.md`, and `PARKOUR_README.md`.
- Repository `Docs/Unity_Parkour_Game_Setup.md`, `Docs/Audio_Sources.md`, and
  `Docs/Polish_Progress.md`, which documented the retired C# implementation.
- Legacy Unity sections in both READMEs and Unity-specific ignore patterns.

The Godot project has no references to those assets, scripts or settings.
Godot source, launch shortcuts, the portable engine, automated tests, current
documentation, Git metadata and workspace instructions were retained. Game saves
and best times outside the workspace were not modified.

## Verification

After deletion, `Godot/tests/Run-Tests.ps1` passed for all six levels at simulated
30, 60 and 144 FPS. The checks cover campaign progression, lives, restart, pause,
level isolation, landing clearance, jumping, crouching, vaulting and platform
transport. A filesystem scan found no remaining Unity scripts, scenes, asset
metadata or IDE project files outside the preserved Git history. No gameplay
code or user settings were changed for this cleanup.

## Temporary Recovery

Some Unity files contained uncommitted edits. Before removing them, an archive
was created outside the project, including the full removed file contents and
previous READMEs/ignore files. Every archived file was compared against the
original using SHA-256 before deletion. The archive keeps workspace-relative
paths and can recover edits that were never committed to Git.

Archive location:

```text
C:\Users\juinh\AppData\Local\Packages\openai.codex_2p2nqsd0c76g0\AC\#!sandbox.{9e22f160-febf-4410-a527-a6b2fa9b55c2}\Temp\FantasticParkour-Unity-Recovery-20261116-1081bc60.zip
```

This is a temporary recovery copy, not a permanent backup; Windows/app temporary
storage cleanup may remove it. Committed Unity history remains in Git. No commit
or push was performed, so the repository shows the intended Unity file deletions.
