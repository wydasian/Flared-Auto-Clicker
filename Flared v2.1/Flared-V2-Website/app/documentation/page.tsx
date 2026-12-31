import { source } from "../releases.mjs";
const topics = [
  [
    "Install on Windows 11",
    "From Download, verify the checksum, then run FlaredSetup.exe. Choose a folder and shortcuts, or extract the portable ZIP. Launch Flared as a standard user. On first launch, select an accent and confirm your preferences.",
  ],
  [
    "Run your first test",
    "Open Auto Clicker and set a small click limit. Choose Start and move to your test window during the two-second countdown. F12 cancels output. Use automation only in applications where you have permission.",
  ],
  [
    "Configure CPS and CDC",
    "In Auto Clicker, pick Left or Right. Choose a rate unit or a millisecond interval. A 20 CPS rate gives a 50 ms cycle. At 40% duty, the button stays down for 20 ms and up for 30 ms. Watch measured CPS to see what Windows delivered.",
  ],
  [
    "Hotkeys and limits",
    "F6 controls the selected output. F7 and F8 use left and right. In Hotkeys, select a binding and press the new combination. Choose Hold to stop on release. F12 always stops the engine. Set a count or duration before starting.",
  ],
  [
    "Create a preset",
    "Open Presets and select New preset or Duplicate. Edit the name, then open Edit timing. Changes save locally. Enter a process name without .exe for automatic selection. Community presets change only the active timing pair. Switching windows does not stop clicking.",
  ],
  [
    "Game Mode and recovery",
    "In Game Mode, mark a baseline and select a profile. Review each change. An unavailable power plan may be rejected. Compare equivalent workloads. Use Restore next to a change or Restore Defaults before uninstalling. Export your backup first. Restore only backups you trust on the same PC.",
  ],
  [
    "Network tests",
    "Open Tweaks → Network, enter the host and start ping. Some networks block ICMP. The DNS benchmark sends an example.com query to the chosen resolver. DNS changes require Windows approval. Use Restore to revert the adapter setting.",
  ],
  [
    "Configure the overlay",
    "In Settings, choose the metrics, opacity and click-through preference. Use F9 to show or hide the overlay. Unlock it and turn off click-through before dragging or resizing. Exclusive fullscreen apps may cover desktop overlays.",
  ],
  [
    "Update Flared",
    "Open Updates on a configured build and check the release notes. Choose Download & Install and approve only after verification. Later postpones the banner for a day. Back up preferences in Settings before changing versions.",
  ],
  [
    "Troubleshoot input or missing metrics",
    "Press F12. Check the output, binding and target permissions. Flared cannot control elevated apps from an ordinary session. Missing counters display Unavailable. Open About → Open local data for errors.log. Remove personal details before reporting a problem.",
  ],
  [
    "Uninstall",
    "Restore changes, turn off Start with Windows, exit through the tray, and remove Flared from Installed apps. For portable builds, delete the extracted folder. Settings and history remain in %LocalAppData%\\Flared until you remove them.",
  ],
  [
    "Does Flared guarantee 1,000 CPS or higher FPS?",
    "No. Rates are targets. Hardware, application behavior, driver support and scheduling affect results. Compare measured values for your own workload.",
  ],
  [
    "Where is my data stored?",
    "Preferences and recovery logs stay in your local Windows profile. Configured builds check GitHub automatically. Discord presence and network probes are optional.",
  ],
];
export default function Docs() {
  return (
    <div className="content wrap">
      <h1>Documentation</h1>
      <p>
        Setup, controls and frequently asked questions for Flared on Windows.
      </p>
      {topics.map(([q, a], i) => (
        <details key={q} open={i === 0}>
          <summary>{q}</summary>
          <p>{a}</p>
        </details>
      ))}
      <section id="source">
        <h2>Source and community</h2>
        {source ? (
          <p>
            Browse the <a href={source}>desktop source</a>,{" "}
            <a href={source + "/issues/new/choose"}>open an issue</a> or{" "}
            <a href={source + "/security/advisories/new"}>
              report a security concern privately
            </a>
            .
          </p>
        ) : (
          <p>
            The desktop and website sources are MIT licensed. Public GitHub
            repositories and issue trackers have not been configured for this
            build.
          </p>
        )}
        {process.env.NEXT_PUBLIC_BUNDLE === "1" && (
          <p>
            <a href="/Flared-source.zip">Download desktop source (ZIP)</a>
          </p>
        )}
        {process.env.NEXT_PUBLIC_SITE_REPO && (
          <a href={"https://github.com/" + process.env.NEXT_PUBLIC_SITE_REPO}>
            Website repository
          </a>
        )}
      </section>
    </div>
  );
}
