# Flared V2 · 2.2.0 · persistent development checklist

This is a development build. Both repositories are local. Neither is published. Resume by running docs/VERIFICATION.md on Windows and reviewing the specific limits below. See docs/ARCHITECTURE.md for technical decisions.

## 2.2.0 combined requirements

- [x] Integrated Game Mode, Tweaks and Performance Monitor without dropping the V2.1 controls. See docs/V22.md for the combined plan and change inventory.
- [x] Added game discovery, profiles, temporary setting recovery, undo, compatibility checks, live diagnostics, startup path migration and navigation regression guards.
- [x] Cross-compiled Release and self-contained Windows x64 Flared.exe on Linux. Release build had no errors or warnings. 114 automated checks passed. Tests simulate changes and process events and use in-memory click output.
- [x] Added Windows CI checks for 31 WPF captures, rapid navigation, installer, same-version reinstall and uninstall.
- [ ] Run Windows CI and the manual tests listed in docs/VERIFICATION.md before publishing. Windows settings, supported adapter cmdlets, Roblox detection, real input, the installer lifecycle and actual hardware metrics require Windows.
- [ ] Configure the official release repository and public key, then independently verify update and installer signatures. No deployment or signing performed.

## 2.1.0 changes

- [x] Removed Tools, CPS Tester, Statistics, session history writes, application allowlisting and redundant preferences. Existing session archives are untouched. F12, sleep, lock and exit cancellation remain.
- [x] Added eight community timing pairs, decimal CDC down to 0.01%, timing-only Load and three scheduler modes. Reduced idle polling, off-page monitoring and Eco motion.
- [x] Added community links, privacy, terms, bundled license texts and always-enabled release scheduling. This build still needs an official repository and verification key.
- [x] Added no-op detection and cancellation handling to the optimization flow. Confirm actual Windows system changes and recovery in a disposable VM before release.
- [ ] Verify the updated 15-page shell on Windows. See docs/VERIFICATION.md. Earlier milestone notes below describe superseded features.

## Earlier implementation milestones

- [x] 1–4. Separate Git projects, Visual Studio solution, original flame and icon variants, shared native styles and view components.
- [x] 5–9. First-use preferences, searchable shell, dashboard, worker, CPS/CDC, limits, variation, hotkeys, output modes and focus protection.
- [x] 10–11. Profiles, local JSON storage, backups and Macro Coming Soon page. No recording or playback.
- [x] 12–15. Reversible plan, priority and simple IPv4 DNS changes, readback, recovery journal, hardware inventory, counters, ping, DNS benchmarks, graphs, comparisons and CSV.
- [x] 16–19. Desktop overlay, automated/manual tester, local statistics, palettes, wallpaper and personalization.
- [x] 20–24. Core transitions, motion controls, tray, notifications, optional Discord IPC, opt-in release checks, global banner, signed installer verification.
- [x] 25–29. Per-user NSIS installer, self-contained publish, portable ZIP, Next.js static website, GitHub release integration, Cloudflare configuration and Windows/site workflows.
- [x] 30–34. Local cross-build, regression tests, Linux dry timing measurement, responsive web review and fixes. See website PROGRESS.md for separate validation.

## Reference pass

- [x] Clicker reference. Six groups with icon headers and inline segmented choices, speed/interval entry, an editable binding, conditional limits and variation, plus the Flared waveform and measured session counters. The two-column layout changes to one on narrow windows.
- [x] Onboarding reference. Compact dialog over blurred content with circular accent selection, custom HEX, startup switch and secondary options. Skip discards the draft. Connected options remain opt-in.
- [x] Dashboard reference. Sidebar search, active rail, grouped navigation, pinned version/status, wide banner with original vector watermark, two-column action list and three live status rows.
- [x] Updated Windows capture workflow for collapsed and expanded setup, standard and alternate clicker modes and narrow layout. All original Flared branding retained. No third-party artwork bundled.
- [ ] Inspect Windows captures against the examples before release. The references are design inputs and must not be presented as Flared screenshots.

## Animation pass

- [x] Animated the vector flame, startup and modal transitions, navigation rail, category expansion, page entrances, action tiles, segmented selections, active session status, notifications and overlay.
- [x] Added progressive chart and duty-cycle transitions, a tester countdown, optional pointer ripples, and a two-second Start countdown with a global Stop control.
- [x] Added replay, independent effect settings, 0.5×–2× playback, Windows motion preference handling and suspension of ambient clocks when hidden or unloaded. Click scheduling remains independent.
- [x] Removed the redundant PerformanceCounter reference reported by the Windows SDK and added Build-Flared.cmd for local publishing.
- [ ] Run the expanded Windows visual review, check animation continuity at multiple frame rates and measure resource use during animation and idle.

## Dropdown and field pass

- [x] Replaced inherited Windows picker and text field templates. Closed fields, open menus, selection marks, focus and disabled states follow the active palette. All pickers have specific accessibility names.
- [x] Added an inline clock for the rate unit, an animated chevron, hover tint and menu entrance. Rate and limit unit changes keep the controls mounted. Changing rate units converts the display without changing the configured CPS.
- [x] Added Windows visual review checks for rate conversion and selected rows, plus captures of the menu in Midnight Purple and Arctic White.
- [ ] Run the 30-image visual review on Windows. Confirm keyboard focus, menu placement, light theme, high DPI, animation and text editing behavior using docs/VERIFICATION.md.

## Flared V2

- [x] Renamed the Windows desktop app and installer to Flared V2, version 2.0.0. Kept Flared.exe, the settings folder, the single-instance identity and the uninstall registry key for upgrades.
- [x] Replaced the sidebar with persistent navigation, custom vector icons, a moving selection highlight, compact mode and a live preset footer. Reviewed the icon artwork separately from WPF.
- [x] Added custom sliders, smooth wheel scrolling, in-place segmented controls and the Click Duty Cycle label.
- [x] Switched legacy tray defaults to taskbar minimize. Added tray single-click and second-launch restore. Paused automatic preset selection during countdown and added a window chooser with exact process matching.
- [ ] Run the Windows checks in docs/VERIFICATION.md. Actual rendering, restoring from the taskbar or tray and third-party application input remain unverified. No Roblox integration or protected-input workaround.

## Verification and gaps

- [x] Release build cross-compiled on Linux with .NET 10.0.405. Zero warnings or errors. 64 checks passed in Tests. Dry timing results in docs/linux-dry-run.txt do not test real input.
- [ ] Native Windows execution, all-page captures, screenshot comparison, keyboard access, DPI, input timing, sleep, tray, overlay, optimization rollback and installer/update lifecycle. All three supplied reference images were inspected. Windows UI quality sign-off is still pending.
- [ ] Confirm motion and input behavior on Windows. Some controls use the WPF Fluent theme. Layout changes may require Apply layout. Advanced layouts and custom themes need visual validation. The view model is partial and shell code still coordinates several services.
- [ ] FPS, frame time, CPU/GPU temperature and GPU clock have no data provider. No invasive measurement fallback. GPU counters cover 3D engine activity. Vendor-specific behavior and performance on the reference PC remain unknown.
- [ ] Windows Game Mode and graphics use supported Settings links. Application review uses window enumeration and Task Manager. No automatic per-process download attribution or automated bottleneck classification. The game indicator reflects the journal, not live Windows Game Mode. Process-specific history can become stale after exit. Complex DNS and per-adapter configuration go through Windows. Backups apply to the originating PC. No automatic recovery from interrupted changes.
- [ ] Check the actual Discord application, official releases and public key, update failure paths and beta packaging. The installer handles completion and optional relaunch. No silent updater or Authenticode signing is configured. No live repository data was used.
- [ ] Confirm GitHub account, authorized repo names, signing identity, releases and Pages project before external publication. No subdomain availability check, purchase or deployment performed.
