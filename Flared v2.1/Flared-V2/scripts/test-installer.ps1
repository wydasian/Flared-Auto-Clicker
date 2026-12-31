# This script uses a disposable Windows CI account. Never replace an existing installation.
$ErrorActionPreference = "Stop"
if ($env:GITHUB_ACTIONS -ne "true" -or $env:RUNNER_OS -ne "Windows") {
    throw "Run on the Windows CI runner."
}
$key = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Flared"
if (Test-Path $key) { throw "An existing installation was detected." }
$target = Join-Path $env:RUNNER_TEMP ("FlaredTest-" + [guid]::NewGuid())
$expected = (Get-FileHash "artifacts/portable/Flared.exe").Hash
$version = ([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.Version
foreach ($step in "Install", "Reinstall") {
    $setup = Start-Process -FilePath artifacts/FlaredSetup.exe -ArgumentList "/S /D=$target" -PassThru -Wait
    if ($setup.ExitCode -ne 0) { throw "$step failed" }
    if ((Get-FileHash "$target/Flared.exe").Hash -ne $expected) { throw "Incorrect executable after $step" }
    if ((Get-ItemProperty $key).DisplayVersion -ne $version) { throw "Incorrect installed version" }
}
$uninstaller = Start-Process -FilePath "$target/Uninstall.exe" -ArgumentList "/S" -Wait -PassThru
if ($uninstaller.ExitCode -ne 0 -or (Test-Path "$target/Flared.exe") -or (Test-Path $key)) {
    throw "Uninstall verification failed"
}
