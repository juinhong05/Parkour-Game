@echo off
setlocal
if defined GODOT_BIN (
  set "GODOT=%GODOT_BIN%"
) else (
  set "GODOT=%~dp0..\.tools\godot\Godot_v4.7.2-stable_win64.exe"
)
if not exist "%GODOT%" (
  echo Set GODOT_BIN to your Godot executable, or import Godot\project.godot in Godot.
  pause
  exit /b 1
)
start "" "%GODOT%" --path "%~dp0Godot"
