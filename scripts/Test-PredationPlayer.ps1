param([switch]$DisableWhileHidden,[string]$BuildDirectory='Builds/Predation1')
$ErrorActionPreference='Stop'
$project=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$folder=Join-Path $project 'Logs/predation'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$name=if($DisableWhileHidden){'player-toggle'}else{'player'}
$path=Join-Path $folder "$name.json"
$log=Join-Path $folder "$name.log"
$settings=@{schema=2;controllerPid=$PID;id='9320';cache=(Join-Path $project 'local-data');language='en';scale=1.5;running=$true;paused=$false;muteAll=$true;allowFighting=$true;showAttentionLabels=$false;pets=@(
    @{key='cyan';species='cyan';id='9320';scale=1.5;roam=$false;sound=$false;climbingMode=1},
    @{key='blue';species='blue';id='9320';scale=1.0;roam=$false;sound=$false;climbingMode=1})}
function Save-Settings {
    $settings | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath ($path+'.tmp') -Encoding UTF8
    if(Test-Path -LiteralPath $path) { [IO.File]::Replace($path+'.tmp',$path,$path+'.bak') }
    else { [IO.File]::Move($path+'.tmp',$path) }
}
Save-Settings
$oldScenario=$env:LIZOR_DESKTOP_SCENARIO
$child=$null
try {
    $env:LIZOR_DESKTOP_SCENARIO='predation-capture'
    $child=Start-Process -FilePath (Join-Path $project "$BuildDirectory/Lizor.exe") -WindowStyle Hidden -PassThru -ArgumentList ('--desktop-pet --desktop-settings "'+$path+'" -logFile "'+$log+'"')
    $toggled=$false
    for($second=0;$second -lt 42;$second++) {
        if($child.WaitForExit(1000)) {break}
        $output=if(Test-Path -LiteralPath $log){(Get-Content -LiteralPath $log -Raw)}else{''}
        if($DisableWhileHidden -and !$toggled -and $output.Contains('PREDATION_PLAYER_STAGE Hidden')) {
            $settings.allowFighting=$false; $settings.paused=$true; Save-Settings; $toggled=$true
        }
        if($DisableWhileHidden -and $toggled -and $output.Contains('PREDATION_PLAYER_STAGE Emerging')) {break}
    }
    $settings.running=$false; Save-Settings
    if(!$child.WaitForExit(5000)) {throw 'Predation player failed to exit'}
    $output=(Get-Content -LiteralPath $log -Raw)
    if($child.ExitCode -ne 0 -or $output -match 'Exception:') {throw 'Predation player failed; inspect its log'}
    if($DisableWhileHidden) {
        if(!$toggled -or !$output.Contains('PREDATION_PLAYER_STAGE Emerging')) {throw 'Turning fighting off failed to restore hidden Blue'}
        Write-Output 'PLAYER_FIGHTING_OFF_WHILE_PAUSED_RESTORE_PASSED'
    } else {
        if(!$output.Contains('PREDATION_PLAYER_STAGE Hidden') -or !$output.Contains('PREDATION_PLAYER_STAGE Respawned')) {throw 'Player did not complete consumption and respawn'}
        Write-Output 'PLAYER_PREDATION_RESPAWN_PASSED'
    }
    Select-String -LiteralPath $log -Pattern 'PREDATION_PLAYER_STAGE' | Select-Object -ExpandProperty Line
} finally {
    if($null -ne $child -and !$child.HasExited) {Stop-Process -Id $child.Id}
    $env:LIZOR_DESKTOP_SCENARIO=$oldScenario
}
