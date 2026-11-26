param([string]$Repository='Orink2333/wanxi-game',[string]$GitHubCLI=(Join-Path $PSScriptRoot 'Tools/GitHubCLI/gh.exe'))
$ErrorActionPreference='Stop'
if(-not (Test-Path -LiteralPath $GitHubCLI)){$GitHubCLI='gh'}
$wanxiLogin=& $GitHubCLI api user --jq .login
if($LASTEXITCODE -ne 0 -or $wanxiLogin -ne 'Orink2333'){throw 'Sign in to GitHub CLI as Orink2333 before publishing.'}
$wanxiRepo=& $GitHubCLI repo view $Repository --json nameWithOwner,isPrivate --jq 'select(.isPrivate == true) | .nameWithOwner' 2>$null
if($LASTEXITCODE -ne 0){
 & $GitHubCLI repo create $Repository --private --description '晚熙 · Dusk & Night | Unity 2D 叙事游戏、团队原画与设计资料'
 if($LASTEXITCODE -ne 0){throw 'Repository creation failed.'}
}elseif($wanxiRepo -ne $Repository){throw 'The existing repository is not private; inspect it before uploading.'}
$wanxiRemote='https://github.com/'+$Repository+'.git'
$wanxiExisting=git remote get-url origin 2>$null
if($LASTEXITCODE -ne 0){git remote add origin $wanxiRemote}
elseif($wanxiExisting -ne $wanxiRemote){throw 'Existing origin differs from the requested repository.'}
& $GitHubCLI auth setup-git
if($LASTEXITCODE -ne 0){throw 'Git authentication setup failed.'}
git push -u origin main
if($LASTEXITCODE -ne 0){throw 'Push failed.'}
& $GitHubCLI repo view $Repository --json url,isPrivate --jq '{url,isPrivate}'
