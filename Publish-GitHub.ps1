param([string]$Repository='Orink2333/wanxi-game',[string]$GitHubCLI=(Join-Path $PSScriptRoot 'Tools/GitHubCLI/gh.exe'),[switch]$PublishRelease)
$ErrorActionPreference='Stop'
# GitHub CLI does not automatically inherit the Windows system proxy.
if(-not $env:HTTPS_PROXY -and [Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT){
 $wanxiProxy=Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings' -ErrorAction SilentlyContinue
 if($wanxiProxy.ProxyEnable -eq 1 -and $wanxiProxy.ProxyServer -match '^(https?://)?[^;=]+:\d+$'){
  $wanxiProxyUrl=$wanxiProxy.ProxyServer
  if($wanxiProxyUrl -notmatch '^https?://'){$wanxiProxyUrl='http://'+$wanxiProxyUrl}
  $env:HTTPS_PROXY=$wanxiProxyUrl
 }
}
if(-not $env:GODEBUG){$env:GODEBUG='http2client=0'}
if(-not (Test-Path -LiteralPath $GitHubCLI)){$GitHubCLI='gh'}
$env:GIT_TERMINAL_PROMPT='0'
$env:GCM_INTERACTIVE='never'
# Reuse the user's standard Git Credential Manager login without printing credentials.
if(-not $env:GH_TOKEN){
 $wanxiCredentials="protocol=https`nhost=github.com`nusername=Orink2333`n`n" | git credential fill
 if($LASTEXITCODE -ne 0){throw 'Sign in through Git Credential Manager before publishing.'}
 $wanxiTokenLine=$wanxiCredentials | Where-Object { $_.StartsWith('password=') } | Select-Object -First 1
 if(-not $wanxiTokenLine){throw 'GitHub credential unavailable.'}
 $env:GH_TOKEN=$wanxiTokenLine.Substring(9)
}
$wanxiLogin=& $GitHubCLI api user --jq .login
if($LASTEXITCODE -ne 0 -or $wanxiLogin -ne 'Orink2333'){throw 'Expected the Orink2333 GitHub account.'}
Push-Location -LiteralPath $PSScriptRoot
try {
 $wanxiRepo=& $GitHubCLI repo view $Repository --json nameWithOwner,isPrivate,url 2>$null
 if($LASTEXITCODE -ne 0){
  & $GitHubCLI repo create $Repository --private --description '晚熙 · Dusk & Night | Unity 2D 叙事游戏、团队原画与设计资料'
  if($LASTEXITCODE -ne 0){throw 'Repository creation failed.'}
  $wanxiRepo=& $GitHubCLI repo view $Repository --json nameWithOwner,isPrivate,url
  if($LASTEXITCODE -ne 0){throw 'Repository verification failed.'}
 }
 $wanxiRepoData=$wanxiRepo | ConvertFrom-Json
 if(-not $wanxiRepoData.isPrivate -or $wanxiRepoData.nameWithOwner -ne $Repository){throw 'Expected a matching private repository.'}
 $wanxiRemote='https://github.com/'+$Repository+'.git'
 $wanxiRemotes=@(git remote)
 if($wanxiRemotes -notcontains 'origin'){git remote add origin $wanxiRemote}
 elseif((git remote get-url origin) -ne $wanxiRemote){throw 'Existing origin differs from the requested repository.'}
 git -c http.version=HTTP/1.1 push -u origin main
 if($LASTEXITCODE -ne 0){throw 'Git push failed.'}
 if($PublishRelease){
  $wanxiArchiveNames=@()
  foreach($wanxiLine in Get-Content -LiteralPath (Join-Path $PSScriptRoot 'GameDemo/SHA256SUMS.txt')){
   if(-not $wanxiLine.Trim()){continue}
   $wanxiPair=$wanxiLine -split '\s+',2
   $wanxiArchive=Join-Path $PSScriptRoot ('GameDemo/'+$wanxiPair[1])
   if((Get-FileHash -LiteralPath $wanxiArchive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $wanxiPair[0]){throw 'Release archive checksum mismatch.'}
   $wanxiArchiveNames+=$wanxiArchive
  }
  & $GitHubCLI release view v0.23.0 --repo $Repository --json tagName 2>$null | Out-Null
  if($LASTEXITCODE -ne 0){
   & $GitHubCLI release create v0.23.0 --repo $Repository --target main --title '晚熙试玩 0.23 · 最新整理版' --notes-file (Join-Path $PSScriptRoot 'GameDemo/ReleaseNotes.md')
   if($LASTEXITCODE -ne 0){throw 'Release creation failed.'}
  }
  & $GitHubCLI release upload v0.23.0 @wanxiArchiveNames (Join-Path $PSScriptRoot 'GameDemo/SHA256SUMS.txt') --repo $Repository --clobber
  if($LASTEXITCODE -ne 0){throw 'Release upload failed.'}
 }
 & $GitHubCLI repo view $Repository --json url,isPrivate --jq '{url,isPrivate}'
} finally {Pop-Location}
