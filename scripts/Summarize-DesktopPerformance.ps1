# Report warmed five-second windows. Scopes are nested; do not sum their durations.
$project=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$results=[ordered]@{}
$metrics=@('fps','WindowsFrameMs','MeshFrameMs','FrameFrameMs','SocialFrameMs','ContactsFrameMs','ReadbackFrameMs','PackFrameMs','avgPixels','intervalP95Ms','managedMB')
foreach($label in @('baseline','optimized')) {
    $cases=[ordered]@{}
    $folder=Join-Path $project "Logs/performance/live-$label"
    foreach($log in Get-ChildItem -LiteralPath $folder -Filter '*.log' -ErrorAction SilentlyContinue) {
        if($log.BaseName -eq 'controller') {continue}
        $samples=@(Get-Content -LiteralPath $log.FullName | Where-Object {$_.StartsWith('DESKTOP_PROFILE ')} | Select-Object -Skip 2 | ForEach-Object {
            $sample=@{}
            foreach($match in [regex]::Matches($_,'(\w+)=([^ ]+)')) {
                if($match.Groups[2].Value -ne 'NA') {$sample[$match.Groups[1].Value]=[double]::Parse($match.Groups[2].Value,[Globalization.CultureInfo]::InvariantCulture)}
            }
            $sample
        })
        if(!$samples.Count) {continue}
        $frames=0; $gc=0
        foreach($sample in $samples) {$frames+=$sample.frames; $gc+=$sample.gc0}
        $values=[ordered]@{}
        foreach($metric in $metrics) {
            $total=0
            foreach($sample in $samples) {$total+=$sample[$metric]*$sample.frames}
            $values[$metric]=$total/$frames
        }
        $values.frames=$frames; $values.gc0Per1000Frames=$gc*1000/$frames
        $cases[$log.BaseName]=$values
    }
    $results[$label]=$cases
}
$results | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $project 'Logs/performance/live-summary.json')
foreach($scenario in $results.baseline.Keys) {
    Write-Output $scenario
    foreach($metric in @('WindowsFrameMs','MeshFrameMs','FrameFrameMs','avgPixels','gc0Per1000Frames')) {
        $before=$results.baseline[$scenario][$metric]
        if($results.optimized.Contains($scenario)) {
            $after=$results.optimized[$scenario][$metric]
            Write-Output ('  {0}: {1:F3} -> {2:F3} ({3:+0.0;-0.0}%)' -f $metric,$before,$after,(($after/$before-1)*100))
        } else {Write-Output ('  {0}: {1:F3}' -f $metric,$before)}
    }
}
