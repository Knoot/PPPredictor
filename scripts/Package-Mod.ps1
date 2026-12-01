param(
    [Parameter(Mandatory)][ValidateSet('Manifest', 'Zip')][string]$Action,
    [Parameter(Mandatory)][string]$SourceManifest,
    [Parameter(Mandatory)][string]$GameDirectory,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$GameVersion,
    [string]$DllPath
)
$ErrorActionPreference = 'Stop'
$manifest = Get-Content -LiteralPath $SourceManifest -Raw | ConvertFrom-Json
if (!$GameVersion) { $GameVersion = Split-Path ($GameDirectory.TrimEnd('\', '/')) -Leaf }
if ($GameVersion -notmatch '^\d+\.\d+\.\d+$') { throw 'Specify /p:GameVersion=x.y.z for a game directory without a version name.' }
$manifest.gameVersion = $GameVersion
if ([version]$GameVersion -ge [version]'1.44.1') {
    $manifest.dependsOn.BeatSaberMarkupLanguage = '^1.14.1'
    $manifest.dependsOn.SiraUtil = '^3.3.1'
    $manifest.dependsOn.SongCore = '^3.16.0'
}
[IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
if ($Action -eq 'Manifest') {
    $path = Join-Path $OutputDirectory 'manifest.json'
    $json = $manifest | ConvertTo-Json -Depth 30
    if (!(Test-Path -LiteralPath $path) -or [IO.File]::ReadAllText($path) -ne $json) {
        [IO.File]::WriteAllText($path, $json)
    }
    exit
}
Add-Type -AssemblyName System.IO.Compression
$zipPath = Join-Path $OutputDirectory "$($manifest.id)-$($manifest.version)-$GameVersion.zip"
$stream = [IO.File]::Open($zipPath, [IO.FileMode]::Create)
try {
    $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $entry = $zip.CreateEntry("Plugins/$([IO.Path]::GetFileName($DllPath))")
        $destination = $entry.Open()
        $source = [IO.File]::OpenRead($DllPath)
        try { $source.CopyTo($destination) } finally { $source.Dispose(); $destination.Dispose() }
    } finally { $zip.Dispose() }
} finally { $stream.Dispose() }
Write-Host "Created $zipPath"
