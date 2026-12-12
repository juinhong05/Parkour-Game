# Six-District Course Expansion

Implemented on 2026-11-15 in the active Godot project. No Unity files were edited.

## Campaign

| Level | District | Difficulty | Route decks |
| --- | --- | --- | ---: |
| 1 Foundations | Harbor District | Beginner | 15 |
| 2 Precision | Old Quarter | Intermediate | 18 |
| 3 Summit | Civic Heights | Advanced | 21 |
| 4 Sky Garden | Botanical Terraces | Expert | 24 |
| 5 Foundry | Industrial Exchange | Expert+ | 27 |
| 6 Glassline | Financial Spires | Master | 30 |

New levels use alternating 35-60 degree turns and broad 6.8 m junction decks.
Straight deck widths decrease to 3.6 m in Glassline, while beam widths are
clamped to at least 0.85 m. New levels rise 0.3 m every five decks. Turns have
clear landing space instead of stacking a vault/slide obstacle on the junction.
Obstacles are mutually exclusive per deck, and moving decks carry their own
seams/arrows rather than leaving markings behind. First-person movement and
three-life, level-start respawn behavior are unchanged.

`scripts/level_catalog.gd` is the shared source for campaign count, names,
difficulty, lengths, widths and district colors. Level selection, HUD, Next
Level and campaign completion use the catalogue size. Existing three-entry best
time arrays retain their records and receive empty slots for Levels 4-6. Tests
and screenshot runs do not overwrite user saves.

## Track and Buildings

- Solid full-height rooftop foundations replace floating support stubs.
- White landing borders, deck seams, accent edge strips and numbered sector
  signs distinguish the course from decorative city buildings.
- Additional exit arrows point at the actual next landing, including turns.
- Safe start railings and planters, nonblocking checkpoint markings, finish
  arches and checkered finish pads clarify the course structure.
- Nearby architecture has windows on all four sides, vertical facade divisions,
  cornices, service huts, ventilation louvers, solar panels and antennas.
- Old Quarter and Sky Garden have balconies; Sky Garden has planted roofs;
  Foundry adds chimney stacks and a crane; Glassline has stepped glass crowns.
- A street grid below the route provides scale. Distant scenery is decorative,
  outside the playable corridor; all playable decks and obstacles remain solid.
- Shared materials and static MultiMesh batching keep detailed facades from
  producing one draw call per window. Empty decorative nodes are freed after
  batching; physics bodies and moving decks remain separate.
- Lighting intensity was reduced to retain facade detail in bright areas.

## Verification

`Godot/tests/Run-Tests.ps1` passes at simulated 30, 60 and 144 FPS with 60 Hz
physics. In addition to existing movement/lives checks, the suite verifies:

- Six selectable levels and selecting Level 6 through its actual button signal.
- Previous course destruction and exactly one active course.
- Next Level transitions through the complete campaign; Level 6 has no Next
  Level button and remains in completion state.
- Migration of existing three-entry best-time arrays without losing records.
- Deck widths, rises, turning junction counts and conservative jump envelopes.
- Physics ray support and full standing-capsule clearance at stationary landing
  entry points across all six courses.

Native screenshots were rendered and inspected for first-person Level 1,
overview views of Levels 4/5/6, and all six level-selection entries at 1280x720.
The images in `Docs/Godot/` are generated from the game, not mockups.

Short stationary Level 1 performance sample, 1280x720, GL Compatibility,
AMD Ryzen 5 6600HS Creator Edition / RTX 3050 Laptop GPU / driver 531.88:
6.961 ms average wall-clock frame interval; 7.208 ms engine process counter;
0.736 ms physics counter; 225.8 draw calls/frame. The counters have different
sampling semantics and should not be summed. This is not a full-course benchmark
or GPU timing measurement. One benchmark shutdown reported two ObjectDB leaks;
the regression runs and screenshot captures did not report script errors.

Full human playthroughs of the new courses have not been performed. Geometry
and landing checks are useful bounds, not proof that every obstacle combination
feels comfortable. No standalone EXE export or Git push was performed.

## Play and Inspect

Double-click `D:\Pakor Game\Play Fantastic Parkour.cmd`, choose **Levels**, and
select a district. The existing editor shortcut still opens this project; press
F5 to generate the world. No manual scene or Inspector setup is required.

For reproducible captures, append `res://tests/studio.tscn -- --capture --overview --level=4 --hd` to the
Godot executable/project arguments. `--gameplay` captures the starting view,
`--levels` captures level selection, and `--wide` requests a 2560x1080 viewport.
