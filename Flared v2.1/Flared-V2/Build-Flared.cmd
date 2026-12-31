@echo off
setlocal
pushd "%~dp0"
echo Building Flared for Windows x64...
dotnet publish ".\Flared\Flared.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o ".\build"
if errorlevel 1 (
  echo Build failed. Check the output above and confirm that the .NET 10 SDK is installed.
  popd
  pause
  exit /b 1
)
echo Build complete.
explorer.exe /select,"%CD%\build\Flared.exe"
popd
