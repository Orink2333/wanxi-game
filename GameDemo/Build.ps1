param([string]$EditorPath='D:\2022.3.62f3c1\Editor\Unity.exe',[string]$StagingDirectory=(Join-Path $env:TEMP 'WanxiGameBuild'),[switch]$Quick)
$ErrorActionPreference='Stop'
$wanxiProject=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'Wanxi')).Path
$wanxiAlias='D:\WanxiGameProject'
if(Test-Path -LiteralPath $wanxiAlias){$wanxiAliasItem=Get-Item -LiteralPath $wanxiAlias -Force;if($wanxiAliasItem.LinkType -ne 'Junction' -or $wanxiAliasItem.Target -notcontains $wanxiProject){throw 'Build alias belongs to another directory.'}}
else {New-Item -ItemType Junction -Path $wanxiAlias -Target $wanxiProject | Out-Null}
$wanxiStaging=[IO.Path]::GetFullPath($StagingDirectory)
New-Item -ItemType Directory -Path $wanxiStaging -Force | Out-Null
$wanxiBuildMethod=if($Quick){'Wanxi.Game.Editor.GameBuild.Rebuild'}else{'Wanxi.Game.Editor.GameBuild.Windows'}
$wanxiArgs=@('-batchmode','-nographics','-quit','-projectPath',$wanxiAlias,'-executeMethod',$wanxiBuildMethod,'-wanxi-build-output',('"'+$wanxiStaging+'"'),'-logFile','D:\wanxi-game-build.log')
$wanxiBuildStarted=(Get-Date).ToUniversalTime()
$wanxiProcess=Start-Process -FilePath $EditorPath -ArgumentList $wanxiArgs -WindowStyle Hidden -PassThru
$wanxiProcess.WaitForExit()
$wanxiProcess.Refresh()
if($wanxiProcess.ExitCode -ne 0){throw ('Unity build failed: '+$wanxiProcess.ExitCode+'. See D:\wanxi-game-build.log')}
$wanxiBuildLog=Get-Item -LiteralPath 'D:\wanxi-game-build.log' -ErrorAction Stop
$wanxiExpectedExe=Join-Path $wanxiStaging 'Wanxi.exe'
if($wanxiBuildLog.LastWriteTimeUtc -lt $wanxiBuildStarted -or
   -not (Select-String -LiteralPath $wanxiBuildLog.FullName -SimpleMatch ('WANXI_GAME_BUILD_PASS '+$wanxiExpectedExe) -Quiet) -or
   -not (Test-Path -LiteralPath $wanxiExpectedExe)){
    throw 'Unity did not produce a fresh Windows player. See D:\wanxi-game-build.log.'
}
$wanxiDestination=Join-Path $PSScriptRoot 'Windows'
New-Item -ItemType Directory -Path $wanxiDestination -Force | Out-Null
Get-ChildItem -LiteralPath $wanxiStaging -Force | Copy-Item -Destination $wanxiDestination -Recurse -Force
New-Item -ItemType Directory -Path (Join-Path $wanxiDestination 'Licenses') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $wanxiProject 'Packages\com.harumak.unityscreennavigator\LICENSE.md') -Destination (Join-Path $wanxiDestination 'Licenses\UnityScreenNavigator-MIT.txt') -Force
Copy-Item -LiteralPath (Join-Path $wanxiProject 'Packages\com.inkle.ink-unity-integration\LICENCE.md') -Destination (Join-Path $wanxiDestination 'Licenses\Ink-MIT.txt') -Force
Copy-Item -LiteralPath (Join-Path $wanxiProject 'Assets\ThirdParty\LeanTween\License.txt') -Destination (Join-Path $wanxiDestination 'Licenses\LeanTween-MIT-BSD.txt') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Research\Arcweave-LICENSE.txt') -Destination (Join-Path $wanxiDestination 'Licenses\Arcweave-template-MIT.txt') -Force
Copy-Item -LiteralPath (Join-Path $wanxiProject 'Assets\ThirdParty\FancyScrollView\LICENSE') -Destination (Join-Path $wanxiDestination 'Licenses\FancyScrollView-MIT.txt') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Research\Audio\Pencil-CC0.txt') -Destination (Join-Path $wanxiDestination 'Licenses\Pencil-CC0.txt') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'SFX-Credits.md') -Destination (Join-Path $wanxiDestination 'Licenses\SFX-Credits.md') -Force
Copy-Item -LiteralPath (Join-Path $wanxiProject 'Assets\Resources\Fonts\OFL.txt') -Destination (Join-Path $wanxiDestination 'Licenses\LXGWWenKaiLite-OFL.txt') -Force
Write-Output ('Ready: '+(Join-Path $wanxiDestination 'Wanxi.exe'))
Copy-Item -LiteralPath (Join-Path $wanxiProject 'Assets\ThirdParty\ScratchCard\LICENSE.md') -Destination (Join-Path $wanxiDestination 'Licenses\ScratchCard-MIT.txt') -Force
$wanxiCurlSource=Join-Path $wanxiDestination 'Licenses\NotebookCurl'
New-Item -ItemType Directory -Path $wanxiCurlSource -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $wanxiProject 'Assets\ThirdParty\NotebookCurl') -File | Where-Object Extension -ne '.meta' | Copy-Item -Destination $wanxiCurlSource -Force
