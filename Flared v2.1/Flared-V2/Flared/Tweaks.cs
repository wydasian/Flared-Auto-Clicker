using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;
using static Flared.App;
namespace Flared;

public partial class Shell
{
    sealed record Tweak(string Group, string Id, string Title, string Help, string? Key, string Target, bool Admin = false);
    string searchTweaks = "";
    bool onlyActive;
    string? adapterId;
    readonly Dictionary<string,(long Time,string? Value,string Status)> adapterCache = [];
    List<Tweak> Catalog(bool automatic = false)
    {
        var pid = automatic ? live?.Key : selectedWindow ?? live?.Key;
        var power = plans.GetValueOrDefault(Options.Power);
        var adapter = adapterId;
        return [
            new("CPU", "Power", "Power plan", "Higher clocks may reduce delays but increase heat and energy use.", power == null ? null : "Power", power ?? ""),
            new("CPU", "Priority", "Application priority", "Give the game more CPU scheduling preference. Other apps may respond more slowly.", pid, Options.Priority),
            new("Windows", "Animation", "Reduce Windows animations", "Disable client-area motion system-wide to reduce visual work.", "Animation", "Off"),
            new("Windows", "Menus", "Reduce menu animation", "Remove animated Windows menu transitions.", "Menus", "Off"),
            new("Windows", "Quiet", "Lightweight Flared", "Pause ambient motion and slow monitoring. Gaming also reduces monitoring automatically.", "Quiet", "On"),
            new("Windows", "Tray", "Minimize Flared to tray", "Hide the main window and pause visual updates. Click the tray icon to return.", "Tray", "On"),
            new("Network", "DNS", "IPv4 DNS provider", "Use the resolver chosen below. This can affect lookup time, not game server latency.",
                adapter == null ? null : "DNS/" + adapter, provider == "Custom" ? custom : dns[provider], true),
            new("Network", "Suspend", "Disable selective suspend", "Avoid power-state transitions on supported adapters. May use more power.", adapter == null ? null : "Suspend/" + adapter, "Off", true),
            new("Network", "EEE", "Disable Energy Efficient Ethernet", "Avoid low-power transitions on supported Ethernet adapters. Uses more power.", adapter == null ? null : "EEE/" + adapter, "Off", true)
        ];
    }
    void ApplySelected(bool recommended)
    {
        if (busy)
            return;
        if (recommended)
        {
            selectedWindow = null;
            Options.Choose("Balanced");
            Save();
        }
        _ = Apply(false);
    }
    async Task Apply(bool automatic)
    {
        try
        {
            if (plans.Count == 0)
                plans = await Task.Run(PlatformSettings.Plans);
            if (!automatic && Options.Selected.Any(id => id is "EEE" or "DNS" or "Suspend"))
            {
                var current = MonitorService.Adapter()?.Id;
                if (current == null || adapterId != null && current != adapterId)
                    throw new IOException("Active adapter changed or unavailable. Refresh Tweaks before applying.");
                adapterId = current;
            }
            if (closing || busy || automatic && (!Options.Auto || live == null))
                return;
            var changes = new List<(string,string)>();
            var skipped = new List<string>();
            foreach (var spec in Catalog(automatic).Where(s => Options.Selected.Contains(s.Id)))
            {
                if (spec.Key == null || automatic && spec.Admin || spec.Admin && adapterCache.TryGetValue(spec.Key, out var known) && known.Value == null)
                {
                    skipped.Add(spec.Title);
                    continue;
                }
                changes.Add((spec.Key, spec.Target));
            }
            await RunChanges(changes, [], automatic);
            if (skipped.Count > 0)
            {
                var note = "Skipped unavailable or manual settings · " + string.Join(", ", skipped);
                lastReport = note + "\n" + lastReport;
                Notify(note, "Info");
            }
        }
        catch (Exception e) { Log(e); Notify(e.Message, "Error"); }
    }

    FrameworkElement AutomationOptions()
    {
        var enable = Toggle("Automatically optimize Roblox or selected game", Options.Auto, v => Options.Auto = v);
        enable.ToolTip = "On the next detected launch, apply selected non-administrator settings. No input is generated.";
        var revert = Toggle("Automatically restore on game exit", Options.Restore, v => Options.Restore = v);
        revert.ToolTip = "Applies to new game-session changes. Adapter settings are always manual.";
        return Stack(enable, revert, Hint("Automatic changes can affect power, priority and Windows animations. Adapter changes always require confirmation."));
    }

    FrameworkElement ProfileControls()
    {
        var profile = Choose(GameOptions.Profiles, Options.Profile, value =>
        {
            if (value != "Custom") selectedWindow = null;
            Options.Choose(value);
            RefreshCurrent();
        }, "Performance profile");
        return Row(profile, Btn("Apply Selected Tweaks", () => ApplySelected(false), true),
            Btn("Apply Recommended Tweaks", () => ApplySelected(true)),
            Btn("Reset Selection", () => { selectedWindow = null; Options.Choose("Balanced"); Save(); RefreshCurrent(); }));
    }

    FrameworkElement RecoveryPanel()
    {
        if (busy)
            return Card(Text("Verifying changes…"));
        if (journal == null)
            return Card(Text("History unreadable. Preserve changes.json and its backup before troubleshooting."));
        var list = Stack(TitleOf("Optimization history"),
            Row(Btn("Restore Original Settings", () => _ = RestoreOriginal()), Btn("Undo Last Optimization", () => _ = RestoreOriginal(last:true)),
            Btn("Export", () => { if (!busy) Export("changes", f => Store.Save(f, Journal.History)); }),
            Btn("Import", () => { if (!busy) Open(f => { Journal.Import(f); verifyAt = 0; RefreshCurrent(); }); })));
        if (lastReport.Length > 0)
            list.Children.Add(Text(lastReport));
        var active = Journal.Active.Reverse().ToArray();
        foreach (var item in active.Concat(Journal.History.Where(x => x.Result is "Expired" or "Restored").Reverse().Take(30)))
        {
            bool open = active.Contains(item);
            string state = open && item.Result == "Verified" && !verified.Contains(item.Key) ? "Check live state" : item.Result;
            var label = Hint($"{item.Date:g}   ·   {item.Key}   ·   {state}\n{item.Original} → {item.Target}");
            list.Children.Add(open ? Pair(label, Btn("Restore", () => _ = RunChanges([], [item]))) : label);
        }
        return Card(list);
    }

    FrameworkElement Tweaks()
    {
        var stamp = navigation.Version;
        var count = Text("Reading Windows settings…", 13, "AccentText", true);
        var query = new TextBox { Text = searchTweaks, Width = 220, MaxLength = 100 };
        AutomationProperties.SetName(query, "Search Tweaks");
        var list = Stack();
        var guide = new Dictionary<string, (string Title, string Info, string? Link)[]>
        {
            ["GPU"] = [
                ("High-performance GPU and windowed games", "Choose your game in Graphics, then Options. On supported PCs select High performance and windowed optimizations. Restart the game.", "ms-settings:display-advancedgraphics"),
                ("Hardware-accelerated GPU scheduling", "Available on supported drivers under default graphics settings. Compare frame times after restarting Windows.", "ms-settings:display-advancedgraphics"),
                ("Auto HDR and fullscreen optimizations", "Use HDR settings to turn off Auto HDR. For classic games, test Disable fullscreen optimizations in the executable’s Compatibility properties. Relaunch to compare.", "ms-settings:display-advancedcolor"),
                ("Refresh rate and drivers", "Choose the correct monitor and the highest stable refresh rate. Check optional driver updates or the manufacturer’s official utility.", "ms-settings:display-advanced")
            ],
            ["Windows"] = [
                ("Windows Game Mode", "Turn on in Windows to prioritize games where supported.", "ms-settings:gaming-gamemode"),
                ("Background recording", "Disable recording what happened when you do not need instant replays.", "ms-settings:gaming-gamedvr"),
                ("Game Bar and overlays", "Review Game Bar shortcuts and disable unused overlays in their own applications.", "ms-settings:gaming-gamebar"),
                ("Transparency effects", "Turn off transparency under Visual effects for a simpler desktop.", "ms-settings:easeofaccess-visualeffects")
            ],
            ["Roblox"] = [
                ("Graphics quality and effects", "In a running experience press Esc → Settings. Set Graphics Mode to Manual and move Graphics Quality to the lowest level. Compare the same scene.", null),
                ("Frame-rate cap and fullscreen", "Choose the highest Maximum Frame Rate offered by your client. Toggle Fullscreen and compare frame consistency. Higher limits can increase heat.", null),
                ("Shadows, particles and low-detail mode", "Use the experience’s own low-detail, shadows, particles or effects controls if offered. These controls vary by experience.", null),
                ("Performance statistics", "Enable Performance Stats in Roblox Settings to inspect actual client FPS and server ping. Flared’s ICMP probes measure a different endpoint.", null)
            ],
            ["Background Applications"] = [
                ("Startup applications", "Review startup entries and disable only programs you recognize and do not need.", "ms-settings:startupapps"),
                ("Uploads, downloads and recording", "Sort Task Manager by Network or Disk. Pause transfers in the originating app. A running recorder does not prove capture is active.", "taskmgr.exe")
            ]
        };
        var checks = new Dictionary<string, (string? Value,string Note)>();
        var options = Catalog();
        var network = Network();
        var background = AppReview();
        var hardware = HardwareDetails();
        var profile = ProfileControls();
        var profilePicker = (ComboBox)((WrapPanel)profile).Children[0];
        void Filter()
        {
            list.Children.Clear();
            bool Matches(string text) => text.Contains(searchTweaks, StringComparison.OrdinalIgnoreCase);
            int available = 0, unsupported = 0, applied = 0;
            foreach (var group in new[] { "CPU", "GPU", "Windows", "Roblox", "Network", "Background Applications" })
            {
                var rows = Stack(TitleOf(group));
                void AddRow(FrameworkElement row) { if (row.Parent is Panel parent) parent.Children.Remove(row); rows.Children.Add(Divider()); rows.Children.Add(row); }
                foreach (var spec in options.Where(x => x.Group == group))
                {
                    var key = spec.Key;
                    var state = checks.GetValueOrDefault(spec.Id);
                    bool supported = state.Value != null;
                    bool active = supported && key != null && verified.Contains(key) && !busy && journal != null && Journal.Active.Any(x => x.Key == key && x.Target == state.Value);
                    if (supported) available++;
                    else if (checks.ContainsKey(spec.Id)) unsupported++;
                    if (active) applied++;
                    if (onlyActive && !active || !Matches(group + " " + spec.Title + " " + spec.Help))
                        continue;
                    var box = Toggle(spec.Title, Options.Selected.Contains(spec.Id), on =>
                    {
                        if (on) Options.Selected.Add(spec.Id); else Options.Selected.Remove(spec.Id);
                        Options.Profile = "Custom";
                        count.Text = $"{Options.Selected.Count} enabled · Custom";
                        if (profilePicker.SelectedItem as string != "Custom")
                            profilePicker.SelectedItem = "Custom";
                        else
                            Filter();
                    });
                    box.ToolTip = spec.Help;
                    box.IsEnabled = !busy && (supported || Options.Selected.Contains(spec.Id) || spec.Id == "Priority");
                    var status = active ? "Verified" : supported ? "Available" : state.Note ?? "Checking…";
                    var value = state.Value;
                    if (spec.Id == "Power" && value != null)
                        value = plans.FirstOrDefault(x => x.Value == value).Key ?? value;
                    string rights = spec.Id == "DNS" ? "Administrator · no restart" : spec.Admin ? "Administrator · restart adapter" : "Standard user · no restart";
                    var line = Stack(box, Hint(spec.Help), Hint($"{status}   ·   {value ?? "N/A"}   ·   {rights}"));
                    if (spec.Id == "Power" && plans.Count > 0)
                        line.Children.Add(Choose(plans.Keys, Options.Power, v => { Options.Power = v; Options.Profile = "Custom"; RefreshCurrent(); }, "Power plan"));
                    if (spec.Id == "Priority")
                        line.Children.Add(Row(Choose(["Normal", "AboveNormal"], Options.Priority, v => { Options.Priority = v; Options.Profile = "Custom"; RefreshCurrent(); }, "Process priority"),
                            Hint(selectedWindow == null ? live?.Name ?? "Launch the selected game" : selectedWindow),
                            Btn("Use selected game", () => { selectedWindow = null; RefreshCurrent(); })));
                    AddRow(line);
                }
                if (!onlyActive)
                {
                    foreach (var item in guide.GetValueOrDefault(group) ?? [])
                    {
                        if (!Matches(group + " " + item.Title + " " + item.Info)) continue;
                        var title = Text(item.Title, 14, "Ink", true);
                        AddRow(Stack(item.Link == null ? title : Pair(title, Btn("Open", () => Launch(item.Link))),
                            Hint(item.Info), Hint("Manual · availability and state checked in the target application")));
                    }
                    if (group == "Network" && Matches("Network DNS adapter ping ethernet Wi-Fi VPN benchmark jitter download upload latency gateway packet loss congestion"))
                        AddRow(network);
                    if (group == "Background Applications" && Matches("Background Applications startup CPU IO disk RAM memory recording priority"))
                        AddRow(background);
                    if (group == "GPU" && Matches("CPU GPU hardware display drivers storage"))
                        AddRow(hardware);
                }
                if (rows.Children.Count > 1)
                    list.Children.Add(Card(rows));
            }
            count.Text = $"{available} available    ·    {Options.Selected.Count} enabled    ·    {applied} verified    ·    {unsupported} unavailable";
            if (list.Children.Count == 0)
                list.Children.Add(Hint("No matching tweaks."));
        }
        query.TextChanged += (_, _) => { searchTweaks = query.Text.Trim(); Filter(); };
        var filter = Toggle("Show active tweaks only", onlyActive, v => { onlyActive = v; Filter(); });
        Filter();
        async Task Scan()
        {
            try
            {
                var data = await Task.Run(() => (Plans: PlatformSettings.Plans(), Adapter: MonitorService.Adapter()?.Id));
                if (!navigation.Current(stamp) || closing) return;
                plans = data.Plans;
                adapterId = data.Adapter;
                options = Catalog();
                foreach (var spec in options)
                {
                    if (spec.Key == null)
                        checks[spec.Id] = (null, spec.Id == "Priority" ? "No live target" : "Unavailable");
                    else if (spec.Admin && adapterCache.TryGetValue(spec.Key, out var cache) && Environment.TickCount64 - cache.Time < 60000)
                        checks[spec.Id] = (cache.Value, cache.Status);
                    else
                    {
                        try { checks[spec.Id] = (await Task.Run(() => ReadValue(spec.Key)), "Available"); }
                        catch (Exception ex) { checks[spec.Id] = (null, ex.Message); }
                        if (spec.Admin && navigation.Current(stamp))
                            adapterCache[spec.Key] = (Environment.TickCount64, checks[spec.Id].Value, checks[spec.Id].Note);
                    }
                    if (!navigation.Current(stamp) || closing) return;
                    if (spec.Id == "Tray")
                        Filter();
                }
                await VerifyActive();
                if (navigation.Current(stamp)) Filter();
            }
            catch (Exception e) { count.Text = e.Message; }
        }
        _ = Scan();
        return Stack(Card(profile, AutomationOptions(), Row(Text("Search Tweaks"), query, filter, Btn("Refresh", () => { adapterCache.Clear(); RefreshCurrent(); })), count),
            list, RecoveryPanel());
    }
}
