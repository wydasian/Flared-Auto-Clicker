# Build and release

Use Windows 11 x64, .NET 10 SDK, PowerShell 7.4 or later and NSIS 3 with Modern UI 2. Install NSIS in its default directory or put makensis.exe on PATH. From a clean checkout run

```powershell
./scripts/build.ps1
./scripts/review.ps1
dotnet run --project Tests -c Release -- --measure
```

The test executable fails on the first regression. It does not generate OS input. The build outputs a self-contained single-file executable, a portable ZIP, FlaredSetup.exe and SHA256SUMS.txt under artifacts. Visual capture requires Windows. The .NET SDK can also cross-publish on Linux with the Windows targeting packs and NuGet access.

```sh
dotnet restore
dotnet build -m:1 --no-restore
dotnet run --project Tests
dotnet publish Flared -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/portable
makensis installer/Flared.nsi
```

## Authorized publication only

1. Create the official GitHub project when authorized. In Flared/Distribution.cs set Repository to owner/repository, DiscordId to the public Discord application ID and PublicKey to the release verification public PEM as a C# raw string. Blank values keep integrations offline. Never place private keys in the source tree. Configure the website separately.
2. Use a separate ECDSA P-256 update signing key held in a protected release environment. Set FLARED_SIGNING_PEM only there. Protect main and require environment reviewers. Test a signed upgrade with the corresponding public key pinned in the previous app. The signing script authenticates UTF-8 normalized version, LF and uppercase SHA-256 using ECDSA SHA-256 with fixed-width P1363 signature. The signature asset must be named FlaredSetup.sig. GitHub's asset digest alone is insufficient for app installation.
3. For Authenticode, add a protected signing service or Windows certificate store to the authorized build runner. Sign Flared.exe after publish and before NSIS and ZIP creation. Sign FlaredSetup.exe before hashing or signing its digest. Use the Windows SDK signtool sign /sha1 CERT_THUMBPRINT /fd SHA256 /tr RFC3161_URL /td SHA256 FILE with your issuer's timestamp service. Verify with signtool verify /pa /v FILE. No Authenticode certificate is supplied here.
4. Align Directory.Build.props, installer metadata and displayed version before tagging. Use the Windows workflow for ordinary validation. Only the manual main-branch draft option creates a GitHub draft. Verify the tag, notes, assets, hashes, signatures and feature availability, then complete VERIFICATION.md before a maintainer approves publication. Do not publish an unsigned draft as an authenticated upgrade. Mark beta releases as prereleases. Automatic checks run at startup and every six hours when enabled. Updates still require user confirmation and use the interactive setup wizard.

## Small download for systems with the .NET 10 Desktop Runtime

For an optional framework-dependent single file, install the x64 .NET 10 Windows Desktop Runtime or use an existing .NET 10 Windows SDK installation. Extract to a separate directory from the standalone build. The two editions use the same CPU and graphics settings. Only the bundled runtime changes.

```powershell
dotnet publish Flared -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/lite
dotnet run --project Tests -c Release -- --compare-modes
```

The second command reports a short in-memory comparison. See modes-linux.txt for one run in a shared Linux environment using the fallback timer. No visual rendering or real input was measured. The process CPU totals include runtime overhead and cannot rank Windows performance.
