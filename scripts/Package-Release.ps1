param(
    [string]$Version='0.3.0',
    [string]$ImporterPath='Builds/Importer/CyanReferenceImporter.exe',
    [string]$NoticesPath='Builds/ImporterNotices'
)
$ErrorActionPreference='Stop'
function Get-PackageHash([string]$Path) {
    $stream=[IO.File]::OpenRead($Path); $sha=[Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','') }
    finally { $stream.Dispose(); $sha.Dispose() }
}
if($Version -notmatch '^[A-Za-z0-9._-]+$') { throw 'Invalid version label.' }
$projectRoot=Split-Path $PSScriptRoot -Parent
$buildRoot=Join-Path $projectRoot 'Builds/LizorWindows'
$stage=Join-Path $projectRoot "Builds/Lizor-$Version-win-x64"
$zip=$stage+'.zip'
$readme=Join-Path $projectRoot "docs/release-$Version.md"
$importer=Join-Path $projectRoot $ImporterPath
$notices=Join-Path $projectRoot $NoticesPath
$runtime=@('Lizor.exe','UnityPlayer.dll','UnityCrashHandler64.exe','Lizor_Data','MonoBleedingEdge')
foreach($item in $runtime) {
    if(!(Test-Path -LiteralPath (Join-Path $buildRoot $item))) { throw "Missing runtime component: $item" }
}
foreach($path in @($importer,$notices,$readme)) {
    if(!(Test-Path -LiteralPath $path)) { throw "Missing package input: $path" }
}
if((Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath $zip)) { throw 'Package output already exists; preserve or rename it before rebuilding.' }
New-Item -ItemType Directory -Path $stage | Out-Null
foreach($item in $runtime) { Copy-Item -LiteralPath (Join-Path $buildRoot $item) -Destination $stage -Recurse }
New-Item -ItemType Directory -Path (Join-Path $stage 'Tools') | Out-Null
Copy-Item -LiteralPath $importer -Destination (Join-Path $stage 'Tools/CyanReferenceImporter.exe')
Copy-Item -LiteralPath $notices -Destination (Join-Path $stage 'ThirdPartyNotices') -Recurse
Copy-Item -LiteralPath $readme -Destination (Join-Path $stage 'README.md')
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE') -Destination $stage
$files=Get-ChildItem -LiteralPath $stage -Recurse -File
$forbidden=Get-ChildItem -LiteralPath $stage -Recurse | Where-Object {
    $_.Name -in @('Assembly-CSharp.dll','Assembly-CSharp-firstpass.dll','reference.json','local-data','decompiled','Player.log','pickup-diagnostics.enabled') -or
    $_.Name -like 'Lizard*.png' -or $_.Extension -in @('.pdb','.log','.meta')
}
if($forbidden) { throw ('Unexpected files in release: '+($forbidden.FullName -join ', ')) }
if(!(Test-Path -LiteralPath (Join-Path $stage 'Lizor_Data/StreamingAssets/ThirdPartyNotices/FusionPixel/OFL.txt'))) {
    throw 'Missing bundled font notices.'
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entries=@($archive.Entries | Where-Object { $_.Name })
    if($entries.Count -ne $files.Count) { throw 'ZIP file count mismatch.' }
    foreach($entry in $entries) {
        $inputStream=$entry.Open(); $sha=[Security.Cryptography.SHA256]::Create()
        try { $actual=[BitConverter]::ToString($sha.ComputeHash($inputStream)).Replace('-','') }
        finally { $inputStream.Dispose(); $sha.Dispose() }
        $expected=Get-PackageHash (Join-Path $stage $entry.FullName)
        if($actual -ne $expected) { throw "ZIP content mismatch: $($entry.FullName)" }
    }
} finally { $archive.Dispose() }
$hash=(Get-PackageHash $zip).ToLowerInvariant()
Set-Content -LiteralPath ($zip+'.sha256') -Value ($hash+'  '+[IO.Path]::GetFileName($zip)) -Encoding ASCII
Write-Output "Verified $($files.Count) packaged files."
Get-Item -LiteralPath $zip | Select-Object FullName,Length
Write-Output "SHA256 $hash"
