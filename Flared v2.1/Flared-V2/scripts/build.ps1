# Run with PowerShell 7 at the repository root.
$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $true
dotnet restore
dotnet build -c Release --no-restore
dotnet run --project Tests -c Release --no-build
dotnet publish Flared -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/portable
Copy-Item LICENSE,THIRD_PARTY.md artifacts/portable
$nsis = Get-Command makensis.exe -ErrorAction SilentlyContinue
if ($nsis) { & $nsis.Source installer/Flared.nsi }
else { & "${env:ProgramFiles(x86)}\NSIS\makensis.exe" installer/Flared.nsi }
Compress-Archive -Path artifacts/portable/Flared.exe,artifacts/portable/LICENSE,artifacts/portable/THIRD_PARTY.md -DestinationPath artifacts/FlaredPortable.zip -Force
Get-FileHash artifacts/FlaredSetup.exe,artifacts/FlaredPortable.zip | ForEach-Object { "$($_.Hash)  $(Split-Path $_.Path -Leaf)" } | Set-Content -Encoding ascii artifacts/SHA256SUMS.txt
