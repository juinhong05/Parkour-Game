param(
    [string]$Godot = (Join-Path $PSScriptRoot '..\.tools\godot\Godot_v4.7.2-stable_win64_console.exe')
)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'Godot'
$out = Join-Path $project 'export\web'
$release = Join-Path $PSScriptRoot 'Release\Y8'
if (-not (Test-Path -LiteralPath $Godot)) { throw 'Set -Godot to the Godot 4.7.2 console executable.' }
[void][IO.Directory]::CreateDirectory($out)
[void][IO.Directory]::CreateDirectory($release)
$started = [DateTime]::UtcNow.AddSeconds(-2)
& $Godot --headless --path $project --export-release 'Y8 Web' 'export/web/index.html'
if ($LASTEXITCODE -ne 0) { throw "Web export failed ($LASTEXITCODE)." }

# Only include the runtime files produced by this preset, never editor imports.
$files = foreach ($suffix in @('html','js','wasm','pck','png','icon.png','apple-touch-icon.png','audio.worklet.js','audio.position.worklet.js')) {
    $file = Get-Item -LiteralPath (Join-Path $out "index.$suffix")
    if ($file.Length -eq 0 -or $file.LastWriteTimeUtc -lt $started) { throw "Missing fresh export: $file" }
    $file.FullName
}
$zip = Join-Path $release 'Fantastic-Parkour-Web.zip'
$temp = Join-Path $out 'guest.zip'
Compress-Archive -LiteralPath $files -DestinationPath $temp -Force
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($temp)
try {
    foreach ($file in $files) {
        $entry = $archive.GetEntry([IO.Path]::GetFileName($file))
        if (!$entry -or $entry.Length -ne (Get-Item -LiteralPath $file).Length) {
            throw "Invalid ZIP entry for $file"
        }
    }
} finally {
    $archive.Dispose()
}
Copy-Item -LiteralPath $temp -Destination $zip -Force
Get-Item -LiteralPath $zip | Select-Object FullName,Length
