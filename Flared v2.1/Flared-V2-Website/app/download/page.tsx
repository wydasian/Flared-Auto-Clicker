import { ReleaseList } from "../ui";
export default function Download() {
  return (
    <div className="wrap content">
      <h1>Download Flared V2</h1>
      <p>
        Windows 11 · x64. The self-contained builds include the .NET runtime.
      </p>
      <ReleaseList />
      <h2>Installer or portable?</h2>
      <p>
        Choose FlaredSetup.exe for shortcuts and an uninstaller. For the
        portable edition, extract FlaredPortable.zip to a writable folder and
        open Flared.exe. Both editions store settings in your local Windows
        profile.
      </p>
      <h2>Check a download</h2>
      <p>
        In PowerShell, run{" "}
        <code>Get-FileHash .\FlaredSetup.exe -Algorithm SHA256</code> and
        compare the result with the published SHA-256. Stop if they differ.
      </p>
    </div>
  );
}
