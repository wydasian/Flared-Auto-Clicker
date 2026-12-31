$ErrorActionPreference = 'Stop'
$process = Start-Process -FilePath artifacts/portable/Flared.exe -ArgumentList '--visual-review' -PassThru
$dir = Join-Path $env:TEMP "FlaredReview-$($process.Id)"
if (!$process.WaitForExit(120000)) { $process.Kill(); throw "UI review timed out" }
if (Test-Path $dir) { Copy-Item $dir artifacts/screens -Recurse }
if ($process.ExitCode -or !(Test-Path "$dir/complete.txt") -or (Test-Path "$dir/errors.log")) { throw "UI review failed" }
if ((Get-ChildItem $dir -Filter '*.png').Count -lt 31) { throw 'Missing views' }
