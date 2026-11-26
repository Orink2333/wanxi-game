param([string]$PythonPath='python')
$ErrorActionPreference='Stop'
& $PythonPath (Join-Path $PSScriptRoot 'package_demo.py')
if($LASTEXITCODE -ne 0){throw 'Packaging failed.'}
