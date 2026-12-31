import {
  Activity,
  ArrowRight,
  Download,
  Gamepad2,
  MousePointer2,
  Palette,
  Radio,
  RefreshCcw,
  SquareCode,
} from "lucide-react";
import Link from "next/link";
import { existsSync } from "node:fs";
import Artwork from "./art";
import { Git, Version, Timing } from "./ui";
import { source } from "./releases.mjs";
export default function Home() {
  return (
    <>
      <section className="hero">
        <div className="wrap">
          <div className="intro">
            <div className="eyebrow">
              <svg
                width="16"
                height="16"
                fill="currentColor"
                viewBox="0 0 16 16"
                aria-hidden
              >
                <path d="M0 0H7.5V7.5H0ZM8.5 0H16V7.5H8.5ZM0 8.5H7.5V16H0ZM8.5 8.5H16V16H8.5Z" />
              </svg>
              Windows 11 x64 <i />
              <Version />
            </div>
            <h1>Flared V2</h1>
            <h2>
              Precision. Performance. <em>Control.</em>
            </h2>
            <p>
              Open-source click automation for Windows. Fine-tune click timing,
              switch presets with a hotkey, and monitor system performance in
              one native app.
            </p>
            <div className="actions">
              <Link className="button" href="/download/">
                <Download />
                Download for Windows
              </Link>
              <a
                className="button outline"
                href={
                  source ||
                  (process.env.NEXT_PUBLIC_BUNDLE === "1"
                    ? "/Flared-source.zip"
                    : "/documentation/#source")
                }
              >
                <Git />
                View Source Code
              </a>
            </div>
          </div>
          <Artwork />
        </div>
      </section>
      <section className="wrap highlights">
        <div className="section-head">
          <h2>Inside Flared</h2>
          <Link href="/features/">
            Explore all features <ArrowRight size={17} />
          </Link>
        </div>
        <div className="features">
          {[
            [
              MousePointer2,
              "Click control",
              "Set rate and duty cycle independently for the left and right mouse buttons.",
            ],
            [
              Gamepad2,
              "Game Mode",
              "Review power plans and process priority, then restore your previous settings.",
            ],
            [
              Activity,
              "Performance monitor",
              "Track CPU, GPU and memory usage with live graphs and CSV exports.",
            ],
            [
              Radio,
              "Network diagnostics",
              "Measure latency, jitter and packet loss against a host you choose.",
            ],
            [
              Palette,
              "Personalization",
              "Adjust colors, layout, backgrounds and motion to suit your desktop.",
            ],
            [
              RefreshCcw,
              "Release checks",
              "Configured builds check GitHub Releases automatically. You approve each installation.",
            ],
          ].map(([Icon, title, desc]) => (
            <article key={String(title)}>
              <Icon size={24} strokeWidth={1.8} />
              <h3>{String(title)}</h3>
              <p>{String(desc)}</p>
            </article>
          ))}
        </div>
      </section>
      <section className="wrap lower">
        <div className="section-head">
          <h2>Try the timing controls</h2>
        </div>
        <p>Adjust the waveform below. This preview generates no input.</p>
        <Timing />
      </section>
      {existsSync("public/Flared.png") && (
        <section className="wrap lower">
          <h2>Flared on Windows</h2>
          <img
            loading="lazy"
            width={1200}
            height={760}
            className="mt-6"
            alt="The Flared desktop app in Midnight Purple"
            src="/Flared.png"
          />
        </section>
      )}
      <section className="wrap lower">
        <h2 className="flex items-center gap-3">
          <SquareCode />
          Open source
        </h2>
        <p>Both the native app and this site use the MIT license.</p>
        <Link href="/documentation/#source">
          Source and contribution guide →
        </Link>
      </section>
    </>
  );
}
