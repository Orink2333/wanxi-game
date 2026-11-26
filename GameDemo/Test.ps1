param([int]$Width=1600,[int]$Height=900)
$ErrorActionPreference='Stop'
$wanxiExe=Join-Path $PSScriptRoot 'Windows\Wanxi.exe'
$wanxiQa=Join-Path $env:TEMP ('WanxiStudioLifeQA-'+$Width+'x'+$Height)
New-Item -ItemType Directory -Path $wanxiQa -Force | Out-Null
$wanxiArgs=@('-batchmode','-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,'-force-d3d11','-wanxi-game-test','-wanxi-output',$wanxiQa,'-logFile',(Join-Path $wanxiQa 'player.log'))
$wanxiRunStart=Get-Date
$wanxiPlayer=Start-Process -FilePath $wanxiExe -ArgumentList $wanxiArgs -WindowStyle Hidden -PassThru -Wait
$wanxiQaCopy=Join-Path $PSScriptRoot ('QA-StudioLife\'+$Width+'x'+$Height)
New-Item -ItemType Directory -Path $wanxiQaCopy -Force | Out-Null
Get-ChildItem -LiteralPath $wanxiQa -File | Where-Object LastWriteTime -ge $wanxiRunStart | Copy-Item -Destination $wanxiQaCopy -Force
if($wanxiPlayer.ExitCode -ne 0){throw ('Runtime check failed. See '+$wanxiQaCopy)}
$wanxiReport=Get-Item -LiteralPath (Join-Path $wanxiQa 'runtime-report.json') -ErrorAction Stop
if($wanxiReport.LastWriteTime -lt $wanxiRunStart){throw 'No fresh runtime report was produced.'}
$wanxiResult=Get-Content -LiteralPath $wanxiReport.FullName -Raw | ConvertFrom-Json
if(-not $wanxiResult.passed){throw ('Runtime report contains failures. See '+$wanxiQaCopy)}
if($wanxiResult.version -ne '0.23.0'){throw 'Runtime report is not from the new 0.23 build.'}
Write-Output ('Runtime check passed: '+$wanxiQaCopy)



