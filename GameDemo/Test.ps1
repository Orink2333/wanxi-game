param([int]$Width=1600,[int]$Height=900,[switch]$Comic,[switch]$Cutscene,[switch]$Credits)
$ErrorActionPreference='Stop'
$wanxiExe=Join-Path $PSScriptRoot 'Windows\Wanxi.exe'
if($Credits){
    $wanxiRoot=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
    $wanxiCreditsLog=Join-Path $PSScriptRoot 'QA-StudioLife/credits.log'
    New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot 'QA-StudioLife') | Out-Null
    $wanxiArgs=@('-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,
        '-force-d3d11','-wanxi-credits-test','-logFile',('"'+$wanxiCreditsLog+'"'))
    $wanxiPlayer=Start-Process -FilePath $wanxiExe -ArgumentList $wanxiArgs -WorkingDirectory $wanxiRoot -WindowStyle Hidden -PassThru
    if(-not $wanxiPlayer.WaitForExit(120000)){
        Stop-Process -Id $wanxiPlayer.Id -ErrorAction SilentlyContinue
        throw 'Credits validation timed out.'
    }
    if($wanxiPlayer.ExitCode -ne 0 -or -not (Select-String -LiteralPath $wanxiCreditsLog -SimpleMatch 'WANXI_CREDITS_QA_PASS' -Quiet)){
        throw ('Credits validation failed. See '+$wanxiCreditsLog)
    }
    Write-Output ('Credits validation passed: '+$wanxiCreditsLog)
    return
}
if($Cutscene){
    $wanxiRoot=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
    $wanxiCutsceneLog=Join-Path $PSScriptRoot 'QA-StudioLife/comic-cutscene.log'
    New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot 'QA-StudioLife') | Out-Null
    $wanxiArgs=@('-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,
        '-force-d3d11','-wanxi-cutscene-test','-logFile',('"'+$wanxiCutsceneLog+'"'))
    $wanxiPlayer=Start-Process -FilePath $wanxiExe -ArgumentList $wanxiArgs -WorkingDirectory $wanxiRoot -WindowStyle Hidden -PassThru
    if(-not $wanxiPlayer.WaitForExit(120000)){
        Stop-Process -Id $wanxiPlayer.Id -ErrorAction SilentlyContinue
        throw 'Comic cutscene validation timed out.'
    }
    if($wanxiPlayer.ExitCode -ne 0 -or -not (Select-String -LiteralPath $wanxiCutsceneLog -SimpleMatch 'WANXI_CUTSCENE_QA_PASS' -Quiet)){
        throw ('Comic cutscene validation failed. See '+$wanxiCutsceneLog)
    }
    Write-Output ('Comic cutscene validation passed: '+$wanxiCutsceneLog)
    return
}
if($Comic){
    $wanxiRoot=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
    $wanxiComicLog=Join-Path $PSScriptRoot 'QA-StudioLife/comic-preview.log'
    $wanxiArgs=@('-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,
        '-force-d3d11','-wanxi-comic-test','-logFile',('"'+$wanxiComicLog+'"'))
    $wanxiPlayer=Start-Process -FilePath $wanxiExe -ArgumentList $wanxiArgs -WorkingDirectory $wanxiRoot -WindowStyle Hidden -PassThru
    if(-not $wanxiPlayer.WaitForExit(90000)){
        Stop-Process -Id $wanxiPlayer.Id -ErrorAction SilentlyContinue
        throw 'Comic preview validation timed out.'
    }
    if($wanxiPlayer.ExitCode -ne 0 -or -not (Select-String -LiteralPath $wanxiComicLog -SimpleMatch 'WANXI_COMIC_QA_PASS' -Quiet)){
        throw ('Comic preview validation failed. See '+$wanxiComicLog)
    }
    Write-Output ('Comic preview validation passed: '+$wanxiComicLog)
    return
}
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
if($wanxiResult.version -ne '0.26.0'){throw 'Runtime report is not from the new 0.25 build.'}
Write-Output ('Runtime check passed: '+$wanxiQaCopy)



