param([string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe')
$project = Join-Path $PSScriptRoot 'UnityProject'
$log = Join-Path $PSScriptRoot 'unity-build.log'
$arguments = @('-batchmode', '-nographics', '-quit', '-projectPath', ('"' + $project + '"'), '-executeMethod', 'ArenaBuilder.Build', '-logFile', ('"' + $log + '"'))
$process = Start-Process -FilePath $Unity -ArgumentList $arguments -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -Wait -PassThru
Write-Host "Build log: $log"
if ($process.ExitCode -ne 0) { throw "Unity build failed with exit code $($process.ExitCode). See $log" }
if (-not (Select-String -LiteralPath $log -Pattern 'ARENA_BUILD_SUCCESS' -Quiet)) { throw "Unity did not report a successful build. See $log" }
