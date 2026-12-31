"use client";
import { useState, useEffect, createContext, useContext } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { motion, MotionConfig } from "motion/react";
import {
  Download,
  Menu,
  X,
  ArrowUpRight,
  Package,
  FileDown,
  ChevronDown,
} from "lucide-react";
import { source, repository, releases } from "./releases.mjs";

type FileInfo = { name: string; url: string; size: number; hash: string };
type Release = {
  tag: string;
  beta: boolean;
  date: string;
  notes: string;
  files: FileInfo[];
};
type State = { items: Release[]; status: string };
const feed = createContext<State>({ items: [], status: "" });
export function Feed({ children }: { children: React.ReactNode }) {
  const [state, set] = useState<State>({
    items: [],
    status: source ? "Checking GitHub Releases…" : "No releases available",
  });
  useEffect(() => {
    if (!source) return;
    const abort = new AbortController();
    const timeout = setTimeout(() => abort.abort(), 10000);
    const key = "flared:" + repository;
    async function get() {
      try {
        const cache = JSON.parse(sessionStorage.getItem(key) || "null");
        if (cache && Date.now() - cache.time < 300000) {
          set({
            items: releases(cache.data, repository),
            status: "No releases available",
          });
          return;
        }
      } catch {}
      try {
        const response = await fetch(
          "https://api.github.com/repos/" +
            repository +
            "/releases?per_page=100",
          { signal: abort.signal },
        );
        if (!response.ok) throw Error();
        const data = await response.json();
        set({
          items: releases(data, repository),
          status: "No releases available",
        });
        try {
          sessionStorage.setItem(
            key,
            JSON.stringify({ data, time: Date.now() }),
          );
        } catch {}
      } catch {
        set({
          items: [],
          status: "Release information is unavailable. Try GitHub Releases.",
        });
      }
    }
    get();
    return () => {
      clearTimeout(timeout);
      abort.abort();
    };
  }, []);
  return (
    <MotionConfig reducedMotion="user">
      <feed.Provider value={state}>{children}</feed.Provider>
    </MotionConfig>
  );
}
const pages = [
  ["Home", "/"],
  ["Features", "/features/"],
  ["Download", "/download/"],
  ["Changelog", "/changelog/"],
  ["Documentation", "/documentation/"],
];
function Brand() {
  return (
    <Link href="/" className="brand">
      <img src="/favicon.svg" width="35" height="35" alt="" />
      Flared V2
    </Link>
  );
}
export function Git() {
  return (
    <svg
      width="19"
      height="19"
      viewBox="0 0 24 24"
      fill="currentColor"
      aria-hidden
    >
      <path d="M12 .6A11.7 11.7 0 0 0 8.3 23.4c.6.1.8-.25.8-.56v-2.2c-3.34.72-4.04-1.4-4.04-1.4-.55-1.38-1.34-1.75-1.34-1.75-1.09-.75.08-.74.08-.74 1.21.08 1.85 1.24 1.85 1.24 1.07 1.83 2.8 1.3 3.49.99.1-.78.42-1.31.76-1.61-2.67-.3-5.47-1.33-5.47-5.93 0-1.31.47-2.38 1.24-3.22-.12-.31-.53-1.53.12-3.18 0 0 1.01-.32 3.31 1.23a11.6 11.6 0 0 1 6.02 0c2.3-1.55 3.31-1.23 3.31-1.23.65 1.65.24 2.87.12 3.18.77.84 1.24 1.91 1.24 3.22 0 4.61-2.81 5.62-5.48 5.92.43.37.81 1.1.81 2.22v3.26c0 .31.21.67.82.56A11.7 11.7 0 0 0 12 .6Z" />
    </svg>
  );
}
export function Header() {
  const path = usePathname();
  const [open, set] = useState(false);
  useEffect(() => set(false), [path]);
  return (
    <header>
      <div
        className="wrap head"
        onKeyDown={(e) => {
          if (e.key === "Escape") set(false);
        }}
      >
        <Brand />
        <nav className={open ? "open" : ""} aria-label="Main">
          {pages.map(([name, href]) => (
            <Link
              key={href}
              aria-current={
                path.replace(/\/$/, "") === href.replace(/\/$/, "")
                  ? "page"
                  : undefined
              }
              href={href}
              onClick={() => set(false)}
            >
              {name}
            </Link>
          ))}
          <a
            href={source || "/documentation/#source"}
            onClick={() => set(false)}
          >
            GitHub <ArrowUpRight size={14} />
          </a>
        </nav>
        <Link
          className="button small"
          href="/download/"
          onClick={() => set(false)}
        >
          <Download size={16} />
          Download
        </Link>
        <button
          className="menu"
          aria-label="Navigation"
          aria-expanded={open}
          onClick={() => set(!open)}
        >
          {open ? <X /> : <Menu />}
        </button>
      </div>
    </header>
  );
}
export function Footer() {
  return (
    <footer>
      <div className="wrap flex flex-wrap items-center justify-between gap-6">
        <Brand />
        <div className="flex flex-wrap gap-6">
          {source ? (
            <>
              <a href={source}>GitHub</a>
              <a href={source + "/issues/new?template=bug.md"}>Report a bug</a>
              <a href={source + "/issues/new?template=feature.md"}>
                Request a feature
              </a>
              <a href={source + "/blob/main/CONTRIBUTING.md"}>Contribute</a>
              <a href={source + "/security/advisories/new"}>Security</a>
            </>
          ) : (
            <Link href="/documentation/#source">Source &amp; community</Link>
          )}
          <a href="/LICENSE.txt">MIT License</a>
          <a href="/THIRD_PARTY.txt">Notices</a>
        </div>
      </div>
    </footer>
  );
}
export function Version() {
  const release = useContext(feed).items.find((i) => !i.beta);
  return (
    <span>
      {release
        ? release.tag + " stable"
        : source
          ? "Release status on Download"
          : "Pre-release"}
    </span>
  );
}
function Entry({ item, expanded }: { item: Release; expanded: boolean }) {
  const [open, set] = useState(expanded);
  return (
    <article className="release">
      <button aria-expanded={open} onClick={() => set(!open)}>
        <b>{item.tag}</b>
        <span>{item.beta ? "Beta" : "Stable"}</span>
        <time>{item.date}</time>
        <ChevronDown style={{ transform: open ? "rotate(180deg)" : "" }} />
      </button>
      {open && (
        <motion.div
          initial={{ opacity: 0, y: -5 }}
          animate={{ opacity: 1, y: 0 }}
        >
          {item.files.map((file) => (
            <div className="asset" key={file.name}>
              <a href={file.url}>
                {file.name.endsWith(".zip") ? <Package /> : <FileDown />}
                {file.name} <span>{(file.size / 1048576).toFixed(2)} MB</span>
              </a>
              {file.hash && <code>SHA-256 {file.hash}</code>}
            </div>
          ))}
          <p className="whitespace-pre-wrap">
            {item.notes || "No release notes supplied."}
          </p>
        </motion.div>
      )}
    </article>
  );
}
export function ReleaseList({ log = false }) {
  const { items, status } = useContext(feed);
  const [beta, set] = useState(log);
  const shown = items.filter((i) => beta || !i.beta);
  return (
    <section>
      {items.length > 0 && (
        <label className="flex items-center gap-3 mb-5">
          <input
            type="checkbox"
            checked={beta}
            onChange={(e) => set(e.target.checked)}
          />
          Include beta releases
        </label>
      )}
      {shown.length ? (
        shown.map((item, i) => (
          <Entry item={item} key={item.tag} expanded={i === 0} />
        ))
      ) : (
        <div className="empty">
          <Package size={36} />
          <h2>{status}</h2>
          <p>
            Installer, portable ZIP and SHA-256 checksums will appear here when
            published.
          </p>
          {source && <a href={source + "/releases"}>GitHub Releases ↗</a>}
        </div>
      )}
    </section>
  );
}
export function Timing() {
  const [cps, setCps] = useState(20),
    [duty, setDuty] = useState(50);
  const period = 1000 / cps;
  return (
    <div className="lab">
      <div>
        <label>
          Clicks per second <output>{cps} CPS</output>
          <input
            type="range"
            min="1"
            max="1000"
            value={cps}
            onChange={(e) => setCps(+e.target.value)}
          />
        </label>
        <label>
          Click duty cycle <output>{duty}%</output>
          <input
            type="range"
            min="1"
            max="99"
            value={duty}
            onChange={(e) => setDuty(+e.target.value)}
          />
        </label>
      </div>
      <div>
        <svg
          role="img"
          aria-label="Four cycles of mouse down and up"
          width="100%"
          viewBox="0 0 404 72"
          preserveAspectRatio="none"
        >
          <path
            fill="none"
            stroke="#9985ff"
            strokeWidth="2.5"
            d={"M2 67" + ("v-62h" + duty + "v62h" + (100 - duty)).repeat(4)}
          />
        </svg>
        <div className="flex justify-between gap-3 flex-wrap">
          {["Down", "Up", "Cycle"].map((s, i) => (
            <span key={s}>
              {s}{" "}
              <b>
                {(period * [duty / 100, 1 - duty / 100, 1][i]).toFixed(2)} ms
              </b>
            </span>
          ))}
        </div>
      </div>
    </div>
  );
}
