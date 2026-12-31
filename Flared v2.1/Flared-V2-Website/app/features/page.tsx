import { Timing } from "../ui";
const entries = [
  [
    "Input profiles",
    "Choose left, right, middle or keyboard output. Left and right keep independent timing. Select hold or toggle activation and set click or time limits.",
  ],
  [
    "Hotkeys and presets",
    "Record keyboard combinations or mouse side buttons. Switch presets without starting a session. Keep F12 within reach for an emergency stop.",
  ],
  [
    "Game Mode",
    "Review power and process priority changes before applying them. Restore verified settings from the local history. Maximum FPS can increase heat and delay other applications.",
  ],
  [
    "Tweaks",
    "Inspect the detected processor, memory, display refresh rate and graphics driver. Open Windows graphics preferences for per-app changes. Compare system load before and after a change.",
  ],
  [
    "Network diagnostics",
    "Start a ping test to measure round-trip time, jitter and packet loss. Compare DNS response times separately. Changing resolvers does not guarantee lower game latency.",
  ],
  [
    "Performance monitor and overlay",
    "Track available Windows counters and export samples as CSV. Choose metrics for a movable desktop overlay. Unsupported readings, including in-game FPS, show as unavailable.",
  ],
  [
    "Timing modes",
    "Choose Eco, Balanced or High accuracy. Watch measured CPS and timing error during a session.",
  ],
  [
    "Personalization",
    "Choose a palette, import a theme or add a wallpaper. Adjust density and scale, or reduce motion.",
  ],
  [
    "Updates",
    "Configured builds check GitHub automatically. Signed packages need verification and your approval before installation.",
  ],
  ["Macro · Coming Soon", "Macro functionality is currently in development."],
];
export default function Features() {
  return (
    <div className="wrap content">
      <h1>Features</h1>
      <p>
        Set the rate in clicks per second (CPS) and the fraction of each cycle
        spent pressed with click duty cycle (CDC). Windows scheduling determines
        the rate you actually achieve.
      </p>
      <Timing />
      <div className="mt-12">
        {entries.map(([name, body]) => (
          <article key={name}>
            <h3>{name}</h3>
            <p>{body}</p>
          </article>
        ))}
      </div>
    </div>
  );
}
