<img src="assets/flame.svg" alt="" width="64">

# Flared V2

**Precision. Performance. Control.**

Windows 11 x64 desktop automation and system diagnostics. Version 2.2.0 is a development build. No production release, verified publisher or download mirrors have been established. See [progress](PROGRESS.md) and the [release gate](docs/VERIFICATION.md).

## Run

Use a trusted build of FlaredSetup.exe for a per-user installation, or extract FlaredPortable.zip and open Flared.exe. The runtime is bundled. Unsigned test packages may trigger SmartScreen. Do not override a security warning for a build you cannot verify. The portable version stores data in the same profile as the installer.

Choose an accent and check More options for optional services. Let’s Go saves your choices. Skip keeps the previous settings. Clicking always starts off. Use automation only where permitted. Avoid elevated targets, games that prohibit automated input and sensitive windows. Do not use this utility for unattended actions.

| Control | Default |
|---|---|
| Selected output | F6 |
| Left and right profiles | F7 and F8 |
| Overlay | F9 |
| Stop immediately | F12 |
| Page search | Ctrl+K |

**Switching windows no longer stops clicks.** Start with a low finite limit in a permitted test window. Press F12 to stop. Locking Windows, suspending the computer and exiting Flared also stop output. The Start button gives you two seconds to move the pointer. Activation hotkeys start immediately. Changes to a running profile apply on the next start.

## Timing modes and presets

In Auto Clicker, choose the mode for the current profile. Eco uses ordinary cancellable waits, slows display refresh and pauses ambient motion. Balanced requests high-resolution Windows timers. High accuracy reserves up to 150 microseconds at the end of eligible waits for a short precision loop. This may cost more CPU. It never adds artificial GPU work. Hardware, system load and Windows timer policy determine the actual results.

In Presets, each community **Load** button directly edits the current profile's timing. Right updates the right pair. Left, Middle and Keyboard use the left pair. Back up or duplicate your profile first if you want to keep the old values. Loading never starts a session. Names are user-provided examples, with no claim of endorsement.

At 20 CPS each cycle is 50 ms. A 50% duty cycle requests 25 ms down and 25 ms up. The left profile supplies middle and keyboard timing. Double mode adds a minimum gap between the first and second inputs in each pair. Limits count individual inputs. The measured counter counts successful down/up pairs sent through Windows, which may differ from accepted events. High requested rates and extreme duty cycles may exceed timer resolution.

Use Presets to duplicate, rename, favorite, export or associate a profile with an application. Switch profiles with Hotkeys. Settings includes overlay options and preference backups. Back up local data before replacing settings. Imports turn off Discord presence and leave startup registration unchanged. Release checks run automatically at startup and every six hours once an official repository is configured. Installation still requires approval.

## Minimizing and checking input

Flared V2 keeps the same Flared.exe filename and local settings folder. Exit any older copy from its tray menu first. V2 resets the old tray preference once so Minimize keeps the taskbar button. To opt back in, enable **Settings → Hide from taskbar when minimized**. Click the tray icon once or open the V2 EXE again to restore the running instance. Closing the window stops input and exits.

The Tools pages, session logging and focus protection were removed in 2.1. Older sessions.json files remain on disk. To check input, use a permitted local receiver and a finite click limit. Measured CPS counts pairs sent to Windows. Applications may reject them. Follow each service’s rules.

See About for [Discord](https://discord.gg/zCfy7KwnS), [YouTube](https://www.youtube.com/@asianbedwars), Terms of Service, privacy and licenses.

## Animation preview

Open Animations from Personalization or search with Ctrl+K. Replay shows the vector flame and your selected profile's duty-cycle waveform. It sends no input. Adjust playback speed from 0.5× to 2×. This affects visual transitions only. Use the individual switches to customize the startup sequence, navigation, interaction feedback, ripples, chart changes and ambient motion. Reduced motion and the Windows Animation effects setting override these preferences.

The live CPS readout reports measured input. The waveform marker moves at a visual preview speed, independent of the scheduler. Press F12 or use the title-bar stop control during a session. The two-second Start countdown has a Cancel action.

## Game Mode and Tweaks

Open Game Mode to check game detection, select an executable, choose a profile or compare equal sample windows. Use Tweaks to search CPU, GPU, Windows, Roblox, Network and Background Applications. A selected toggle stages a change. Apply Selected Tweaks and review the confirmation before continuing. Deselecting an item does not undo a previous write. Use Undo Last Optimization or the individual Restore action.

Automatic application is opt-in. A game already running on first observation counts as a launch. Automatic restoration covers temporary changes made during detected sessions. Changes made before launch, DNS and network adapter configuration can persist. Review the history and restore any outstanding changes before uninstalling. For full details see the [2.2 plan, changelog, tweak inventory and limitations](docs/V22.md).

## System changes

Start ping explicitly. A timeout can mean blocked ICMP. Throughput shows current adapter traffic. DNS benchmarking sends example.com to the selected resolver. DNS changes use elevated Windows netsh only for the selected IPv4 operation. Complex resolver configurations are left to Windows. Keep backups for the same computer. Use Game Mode → Restore Defaults or Tweaks → Restore Original Settings before uninstalling. Review failed changes against Windows Settings if verification or rollback fails. Process priority is temporary and ends when the process exits.

To remove Flared, turn off Windows startup, restore changes, exit via the tray, then use Installed apps or delete the portable files. Local settings, journals and history remain in %LocalAppData%\Flared. Delete that directory separately only if you no longer need it.

## Build and contribute

On Windows, install the .NET 10 SDK, extract the source archive and double-click Build-Flared.cmd. The script publishes a self-contained x64 build and selects build\Flared.exe in Explorer. Close any running copy before rebuilding.

Open Flared.slnx in Visual Studio with the .NET 10 desktop workload. See [build and release](docs/BUILD.md), [design decisions](docs/ARCHITECTURE.md), [contributing](CONTRIBUTING.md) and [security](SECURITY.md). Original code is MIT licensed. See THIRD_PARTY.md for additional licenses.
