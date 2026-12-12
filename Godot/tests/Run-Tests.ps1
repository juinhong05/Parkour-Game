param(
    [string]$Godot = (Join-Path $PSScriptRoot '..\..\..\.tools\godot\Godot_v4.7.2-stable_win64_console.exe')
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (-not (Test-Path -LiteralPath $Godot)) { throw 'Pass -Godot with the path to a Godot 4.7.2 console executable.' }
foreach ($fps in @(30, 60, 144)) {
    $output = & $Godot --headless --fixed-fps $fps --path $project --quit-after 7000 res://tests/studio.tscn -- --self-test 2>&1
    $exitCode = $LASTEXITCODE
    $text = $output -join "`n"
    Write-Output $text
    if ($exitCode -ne 0 -or $text -notmatch 'PASS:' -or $text -match 'SCRIPT ERROR:|ERROR:|Assertion failed') {
        throw "Godot regression suite failed at $fps FPS (exit $exitCode)."
    }
    Write-Output "Verified simulated render rate: $fps FPS; physics: 60 Hz."
}
