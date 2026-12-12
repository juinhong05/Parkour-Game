# Fantastic Parkour: desktop web preview

Use Fantastic-Parkour-Web.zip for the game file; upload the five JPGs and
gameplay.mp4 from media/ separately. The ZIP has index.html at its root.
Test over HTTP(S), not by double-clicking the HTML. Embedding must allow
scripts, pointer lock, and storage for persistent best times. Controls require
a keyboard and mouse. No touch support or mobile performance claim.

Guest gameplay has no external SDK dependency, login, ads, or outbound links.
Focus loss pauses active play and mutes the master bus; returning to a paused
run requires Resume. The loader reports download progress and offers Retry on
startup error. Performance, Balanced (default) and High use 65%, 80% and
100% internal browser 3D resolution respectively. UI stays at canvas resolution.

## Before submission

1. Create a Fantastic Parkour draft in your existing Y8 Developer Portal account.
2. Obtain this title's application/game identifiers and follow the SDK setup
   shown for that draft. Do not reuse Sixfold credentials or share account secrets.
3. Verify guest play both with the SDK reachable and blocked. If adding Y8 ads,
   test user-triggered placement, pause/mute during actual display, error/skip,
   and restoration of the previous state. No SDK or ads are included in this ZIP.
4. Play through all six levels in Y8's actual preview, including pointer lock,
   Escape, switching tabs, audio, retry on failed download, and best-time reload.
5. Confirm publishing rights, review engine/font notices, and complete the AI
   Declaration based on how this project was made. Code and procedural content
   were developed with AI assistance. The media comes from native game captures.

## Local checks

The final guest build loaded in a local sandboxed Chrome iframe at 960x540.
Play, forward movement, focus-loss pause and Resume were exercised. The
browser confirmed pointer lock after Resume. Two uninterrupted three-second
game loop samples reported 89.2 and 109.8 FPS. These are not full-course
benchmarks or Y8-hosted results. Audio mute state was checked in the native
regression suite, not by listening to iframe output. Six-level regression
tests ran at simulated 30,
60 and 144 FPS. Gameplay video: continuous native engine recording, 1280x720,
30 FPS, 16 seconds, H.264 MP4. All five images were checked for exact dimensions.

## Rebuild

Use Godot 4.7.2 with its matching single-threaded web release template.
Godot/export_presets.cfg points to the local template in the workspace's
.tools directory; on another machine select your matching installed template.
Run `.\Build-Web.ps1` from the repository root to export the Y8 Web preset,
check the fresh runtime files and replace the guest ZIP. The template loader
is in Godot/web/shell.html. Media is maintained separately.

Official references: https://developer.y8.com/ ,
https://docs.y8.com/studio/game-requirements/ ,
https://docs.y8.com/studio/media/ ,
https://docs.y8.com/sdk/ad-placement-guidelines/ .
