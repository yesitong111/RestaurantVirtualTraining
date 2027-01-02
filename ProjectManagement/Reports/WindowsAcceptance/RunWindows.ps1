#requires -Version 7.0
param([Parameter(Mandatory)][string]$Executable)
$ErrorActionPreference='Stop'
$exe=(Resolve-Path -LiteralPath $Executable).Path
$folder=Join-Path $env:USERPROFILE 'AppData/LocalLow/RestaurantVirtualTraining/米线餐饮岗位虚拟仿真培训/Acceptance'
$run=Join-Path (Resolve-Path Temp).Path ('WindowsAcceptance-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $run | Out-Null
foreach($file in 'run.txt','performance.csv'){
    if(Test-Path -LiteralPath "$folder/$file"){Move-Item -LiteralPath "$folder/$file" -Destination "$run/old-$file"}
}
$timer=[Diagnostics.Stopwatch]::StartNew()
$info=[Diagnostics.ProcessStartInfo]::new($exe)
$info.UseShellExecute=$false
$info.WorkingDirectory=Split-Path $exe
foreach($arg in @('-trainingAcceptance','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',"$run/Player.log")){$info.ArgumentList.Add($arg)}
$process=[Diagnostics.Process]::Start($info)
while(!(Test-Path "$folder/run.txt") -and !$process.HasExited -and $timer.Elapsed.TotalSeconds -lt 30){Start-Sleep -Milliseconds 25}
$first=$timer.Elapsed.TotalSeconds
"ProcessToFirstFrameSeconds {0:F4}" -f $first | Set-Content "$run/startup.txt"
if (!$process.WaitForExit(180000)) {
    $process.CloseMainWindow() | Out-Null
    throw '独立客户端测试或退出超时，请检查 Player.log。'
}
Copy-Item -LiteralPath "$folder/run.txt","$folder/performance.csv" -Destination $run
$rows=Import-Csv "$run/performance.csv"
"ExitCode $($process.ExitCode) TotalSeconds $($timer.Elapsed.TotalSeconds)" | Add-Content "$run/run.txt"
$summary=Get-Content "$run/run.txt"
$summary
"ProcessToFirstFrameSeconds {0:F4}" -f $first |Add-Content "$run/run.txt"
if($process.ExitCode -ne 0 -or $first -gt 12 -or $rows.Count -ne 12 -or ($rows|Where-Object {[double]$_.mean_fps -lt 30}) -or 'Errors 0' -notin $summary){throw '验收未通过'}
"PASS $run"
