param([string]$Source, [string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime] | Out-Null
[Windows.Storage.StorageFolder,Windows.Storage,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.Transcoding.MediaTranscoder,Windows.Media.Transcoding,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media.MediaProperties,ContentType=WindowsRuntime] | Out-Null
$pvAsync=([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1)
function Get-PvResult($operation,$type) {
    $pvTask=$pvAsync.MakeGenericMethod($type).Invoke($null,@($operation))
    $pvTask.GetAwaiter().GetResult()
}
$pvInput=Get-PvResult ([Windows.Storage.StorageFile]::GetFileFromPathAsync($Source)) ([Windows.Storage.StorageFile])
$pvParent=[IO.Path]::GetDirectoryName($Destination)
[IO.Directory]::CreateDirectory($pvParent) | Out-Null
$pvFolder=Get-PvResult ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync($pvParent)) ([Windows.Storage.StorageFolder])
$pvOutput=Get-PvResult ($pvFolder.CreateFileAsync([IO.Path]::GetFileName($Destination),[Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])
$pvProfile=[Windows.Media.MediaProperties.MediaEncodingProfile]::CreateWav([Windows.Media.MediaProperties.AudioEncodingQuality]::Low)
$pvProfile.Audio.SampleRate=44100
$pvProfile.Audio.ChannelCount=2
$pvProfile.Audio.BitsPerSample=16
$pvTranscoder=New-Object Windows.Media.Transcoding.MediaTranscoder
$pvPrepared=Get-PvResult ($pvTranscoder.PrepareFileTranscodeAsync($pvInput,$pvOutput,$pvProfile)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
if(-not $pvPrepared.CanTranscode){throw ('Cannot decode: '+$pvPrepared.FailureReason)}
$pvProgress=([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncActionWithProgress`1' } | Select-Object -First 1)
$pvAction=$pvProgress.MakeGenericMethod([double]).Invoke($null,@($pvPrepared.TranscodeAsync()))
$pvAction.GetAwaiter().GetResult()
Get-Item -LiteralPath $Destination | Select-Object FullName,Length | ConvertTo-Json
