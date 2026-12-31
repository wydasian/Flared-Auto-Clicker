# Release gate

Run scripts/build.ps1 and scripts/review.ps1 on Windows. The latter starts the actual executable in a temporary, isolated visual-review profile with global input disabled. It exports the WPF root visual without the OS frame and captures the rate menu from its separate popup. It opens the picker, verifies its label and checkmark, switches units and checks that CPS stays unchanged. Review all PNGs in artifacts/screens. Physical mouse and keyboard interaction still need manual testing.

The checked-in dry run used the release test harness on a shared Linux machine. Each target ran for three seconds using the cancellation-handle fallback timer and an in-memory sink. CPU time is process time, not system utilization. These measurements do not represent Windows SendInput, OS acceptance or performance on gaming hardware.

Before publication, on Windows 11 x64:

- [ ] Run normal startup with a clean profile, opt-out and opt-in setup paths, Ctrl+K and keyboard-only navigation. Check all 14 pages and all controls. Review the 31 PNGs, especially Home, Setup, Setup-expanded, Auto Clicker, Clicker-alternate and Narrow. Check all six groups, independent left/right values and disabled states. Confirm that custom HEX previews immediately, Skip discards the draft, and only Let’s Go can apply startup or Discord preferences.
- [ ] Review Rate-menu, Rate-minute-light and Rate-menu-light. Tab to the picker, use Alt+Down, arrows and Enter, then open again and cancel with Escape. Check for a clear focus border, matching fonts, one selected checkmark, a rotating chevron and no white Windows menu in Midnight Purple. Verify reduced motion disables movement. Check 20 per second, 1,200 per minute and 72,000 per hour show the same cycle and preserve scroll position. Verify editing and stepping work in each unit.
- [ ] Check long preset and process names, an empty process list, disabled limits, keyboard search within long menus and both light and dark field contrast. Try the HEX field and a numeric field with selection, copy, paste, undo and invalid input.
- [ ] Inspect every palette, custom contrast, reduced motion, wallpaper load failures, sizes from 840×610 to maximized, 100–200% DPI and monitor changes. Check screen reader names, scrolling and tray menu.
- [ ] Use an isolated input test window. Check all outputs, rates, duty, double gap, limits, mouse back/forward, simultaneous keys, focus loss, sleep, lock, process exit, emergency stop during down, overlay focus, and shutdown. Validate pairing and timestamps from the receiver independently. Never run high-rate testing on live applications.
- [ ] Confirm fresh launch, crash recovery and single instance never activate output. Inspect backups, invalid presets, config restore and statistics separation. Verify title bar, tray, overlay, Discord absent and connected.
- [ ] In a disposable VM, exercise cancellation and failure of power, priority and IPv4 DNS operations. Compare originals against Windows before and after restore and after an interrupted change. Check UAC denial and unsupported plans.
- [ ] Test cold start, idle/minimized load, memory growth, high-refresh animations and timing at 1, 20, 100, 500 and 1000 CPS on reference and lower-end hardware. Use the same scene and power conditions for comparisons.
- [ ] Test GitHub offline, API limits, beta/stable, 24-hour snooze, signed upgrade, wrong signature, replay, interrupted transfer, denied installation, relaunch and preserved settings. Verify checksums for the final assets.
- [ ] Install, upgrade and uninstall as a standard user. Verify selected shortcuts, startup, app data preservation and clean removal. Review MIT, dependency notices, installer signature and update public key.


## Timing and preset acceptance

- [ ] Inspect Preset-loaded and Eco. Load each entry on both outputs, restart and verify decimal values, hotkeys, limits and output selection. Check an ongoing session keeps its snapshot.
- [ ] Verify all three timer modes in a permitted input receiver. Compare achieved CPS, lateness, idle CPU and graphics load separately on Windows. The Linux dry run uses fallback waits and cannot evaluate Windows timer fidelity.
- [ ] Confirm the About links and license documents open. With a configured test repository check startup, periodic checks, offline response and explicit installer confirmation.
- [ ] Test unavailable plans, cancellation of the first change and a plan that is already selected. Confirm every applied change in Windows before and after restoration.

## Flared V2 acceptance

- [ ] Inspect Compact-navigation, Click-duty-cycle and Restored. Check icon centering, rail placement, keyboard focus, fast section changes, wheel reversals, reduced motion and per-monitor DPI.
- [ ] Start with a legacy Tray=true profile. Confirm the first V2 minimize stays on the taskbar, including when maximized. Opt in to tray hiding. Restore with one left click and by launching the EXE again. Repeat and confirm only one hotkey listener and one tray icon.
- [ ] Use a permitted local input receiver with a finite click limit. Verify the hotkey starts and stops while minimized, changing foreground windows no longer stops a finite test and F12 releases held inputs. No game compatibility is inferred from this test.
- [ ] Compare click speed and duty for left and right profiles across mode changes, move sliders with the keyboard, and confirm changing tabs never starts a session.

## Motion acceptance

- [ ] Inspect Flame, Motion-fast and Motion-reduced in addition to the main views. Replay at both speed extremes. Verify that replay generates no input, switches survive restart and Windows Animation effects takes precedence.
- [ ] Change categories and segments rapidly. Interrupt setup and toast transitions. Confirm the modal releases focus and new notices survive old dismissal callbacks.
- [ ] Minimize, hide, restore and change pages repeatedly with particles enabled. Check compositor load and object retention. Verify no visual timer changes real click timing or delays cancellation.
- [ ] During the start countdown, try the title-bar Cancel action and F12. During a harmless test, verify the Stop control on another page and immediate input cleanup on window close.

## 2.2 Windows release gate

- [ ] Check Filtered-tweaks and Rapid-navigation. Rename a preset and immediately click another page. Scroll over a closed dropdown, change scale, switch profiles and navigate while a hardware query finishes. Confirm selection stays on the latest destination.
- [ ] On a clean account run the Windows CI build, review and installer checks. Test an upgrade from 2.1, the retry dialog while Flared is running, settings retention and changing the install directory. Test on a second account without administrator rights.
- [ ] Check a missing install, an updated Versions folder, Bloxstrap and Fishstrap, a Store package and an explicitly selected executable. Check short launches, relaunch, PID reuse, minimize, lock, sleep and game exit. Confirm that app detection never starts input.
- [ ] In a disposable VM record Windows values independently, opt in to automatic changes, close the game and compare after restore. Kill Flared after a pending write, start it again and inspect the recovery history. Test conflicting external changes, revoked access, UAC cancellation, driver rejection, mixed DNS and absent power plans.
- [ ] Validate each power plan with powercfg /getactivescheme. Compare priority with Task Manager. Verify accessibility preferences in Windows, selected adapter values with Get-NetAdapterAdvancedProperty and Get-NetAdapterPowerManagement, and DNS with Get-DnsClientServerAddress. Recheck after adapter restart.
- [ ] Compare gateway and endpoint ICMP with Windows ping. Repeat with a VPN, offline target, packet loss, adapter switch, light and busy connection. Repeat a fixed workload with identical hardware, settings, sample interval and scene. Inspect CPU, memory, disk, GPU and refresh rate against independent Windows counters. Treat N/A as missing.
