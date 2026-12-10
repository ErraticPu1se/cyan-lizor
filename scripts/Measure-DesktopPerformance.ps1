param([Parameter(Mandatory=$true)][ValidateSet('baseline','optimized')][string]$Label, [string]$ScenarioFilter="")
$ErrorActionPreference='Stop'
$project=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$player=Join-Path $project "Builds/Performance-$Label/Lizor.exe"
$logs=Join-Path $project "Logs/performance/live-$Label"
New-Item -ItemType Directory -Path $logs -Force | Out-Null
Add-Type -TypeDefinition 'using System; using System.Text; using System.Runtime.InteropServices; public static class PerformanceWindow { delegate bool EnumProc(IntPtr h, IntPtr d); [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr d); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p); [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder s,int n); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr window,int command); [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr window); public static IntPtr Find(int pid) { IntPtr found=IntPtr.Zero; EnumWindows((h,d)=>{ uint p; GetWindowThreadProcessId(h,out p); if(p!=pid)return true; var s=new StringBuilder(64); GetClassName(h,s,64); if(s.ToString()!="UnityWndClass")return true; found=h; return false; },IntPtr.Zero);return found;} }'
$env:CYAN_DESKTOP_PROFILE='1'
$controller=Start-Process -FilePath $player -ArgumentList ('-logFile "'+(Join-Path $logs 'controller.log')+'"') -WindowStyle Hidden -PassThru
$child=$null
try {
    Start-Sleep -Seconds 6
    $controller.Refresh()
    if($controller.HasExited) {throw 'Benchmark controller failed to start.'}
    $scenarios=@('1-near-idle-hidden','2-near-idle-hidden','3-near-idle-hidden','2-far-idle-hidden','3-far-idle-hidden','2-near-fight-hidden','3-near-fight-hidden','2-near-idle-visible','3-far-idle-visible')
    $samples=@()
    if($ScenarioFilter -and (Test-Path (Join-Path $logs "process-samples.csv"))) { $samples=@(Import-Csv (Join-Path $logs "process-samples.csv") | Where-Object {$_.scenario -notmatch $ScenarioFilter}) }
    foreach($scenario in $scenarios) {
        if($ScenarioFilter -and $scenario -notmatch $ScenarioFilter) {continue}
        $count=[int]$scenario.Substring(0,1)
        $visible=$scenario.EndsWith('visible')
         $controllerWindow=[PerformanceWindow]::Find($controller.Id)
        if($controllerWindow -eq [IntPtr]::Zero) {throw "Controller window not found"}
        [PerformanceWindow]::ShowWindow($controllerWindow,$(if($visible){9}else{0})) | Out-Null
        if([PerformanceWindow]::IsWindowVisible($controllerWindow) -ne $visible) {throw "Controller visibility mismatch"}
        $roster=@()
        $species=@('cyan','white','blue')
        for($index=0;$index -lt $count;$index++) {
            $roster+=@{key=$species[$index];species=$species[$index];id=[string](9320+$index);scale=1.5;roam=$false;sound=$false;jumps=$false;climbingMode=0}
        }
        $settings=@{schema=2;controllerPid=$controller.Id;id='9320';cache=(Join-Path $project 'local-data');language='en';scale=1.5;running=$true;paused=$false;muteAll=$true;allowFighting=$scenario.Contains('fight');showAttentionLabels=$false;pets=$roster}
        $settingsPath=Join-Path $logs "$scenario.json"
        $settings | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 -LiteralPath $settingsPath
        $env:LIZOR_DESKTOP_SCENARIO=$scenario
        $child=Start-Process -FilePath $player -ArgumentList ('--desktop-pet --desktop-settings "'+$settingsPath+'" -logFile "'+(Join-Path $logs "$scenario.log")+'"') -WindowStyle Hidden -PassThru
        $previousChild=$null; $previousController=$null
        for($second=1;$second -le 40;$second++) {
            Start-Sleep -Seconds 1
            $child.Refresh(); $controller.Refresh()
            if($child.HasExited) {break}
            $childCpu=$child.TotalProcessorTime.TotalSeconds; $controllerCpu=$controller.TotalProcessorTime.TotalSeconds
            if($second -gt 10 -and $null -ne $previousChild) {
                $samples+=[pscustomobject]@{scenario=$scenario;second=$second;childCpuSeconds=$childCpu-$previousChild;controllerCpuSeconds=$controllerCpu-$previousController;childWorkingMB=$child.WorkingSet64/1MB;controllerWorkingMB=$controller.WorkingSet64/1MB;childPrivateMB=$child.PrivateMemorySize64/1MB;controllerPrivateMB=$controller.PrivateMemorySize64/1MB}
            }
            $previousChild=$childCpu; $previousController=$controllerCpu
        }
        if(!$child.HasExited) {Stop-Process -Id $child.Id}
        $samples | Export-Csv -LiteralPath (Join-Path $logs 'process-samples.csv') -NoTypeInformation
        Write-Output "Completed $Label $scenario"
    }
}
finally {
    if($null -ne $child -and !$child.HasExited) {Stop-Process -Id $child.Id}
    if(!$controller.HasExited) {Stop-Process -Id $controller.Id}
    Remove-Item Env:LIZOR_DESKTOP_SCENARIO -ErrorAction SilentlyContinue
    Remove-Item Env:CYAN_DESKTOP_PROFILE -ErrorAction SilentlyContinue
}
