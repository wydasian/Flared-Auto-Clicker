# Use only on a protected manual build, after any Authenticode step.
$ErrorActionPreference = 'Stop'
$version=([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.Version
$hash=(Get-FileHash artifacts/FlaredSetup.exe).Hash
$data=[Text.Encoding]::UTF8.GetBytes("$version`n$hash")
$key=[Security.Cryptography.ECDsa]::Create()
try {
  $key.ImportFromPem($env:FLARED_SIGNING_PEM)
  $sig=$key.SignData($data,[Security.Cryptography.HashAlgorithmName]::SHA256)
  [IO.File]::WriteAllBytes((Join-Path $PWD 'artifacts/FlaredSetup.sig'),$sig)
} finally { $key.Dispose() }
