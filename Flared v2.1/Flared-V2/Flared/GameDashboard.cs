using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Flared;

public partial class Shell
{
    FrameworkElement HardwareDetails()
    {
        var info = Hint("Checking hardware and display…");
        async Task Load()
        {
            try
            {
                info.Text = await Task.Run(() =>
                {
                    string details = MonitorService.Hardware();
                    var root = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
                    string driver = string.Join("   ·   ", new[] { ("NVIDIA","NVIDIA App"), ("AMD","AMD Software"), ("Intel","Intel Driver & Support Assistant") }
                        .Where(pair => details.Contains(pair.Item1,StringComparison.OrdinalIgnoreCase)).Select(pair => pair.Item2));
                    return $"{details}\n{PlatformSettings.Display()}\nSystem disk   {root.AvailableFreeSpace / 1073741824d:0.0} GB free" +
                        (root.AvailableFreeSpace < root.TotalSize / 10 ? "   ·   Less than 10% free. Review storage." : "") +
                        (driver.Length > 0 ? "\nCheck stable drivers with " + driver : "");
                });
            }
            catch (Exception ex) { info.Text = "Hardware unavailable · " + ex.Message; }
        }
        _ = Load();
        return Stack(info, Row(Btn("Driver updates", () => Launch("ms-settings:windowsupdate-optionalupdates")),
            Btn("Storage", () => Launch("ms-settings:storagesense"))));
    }

    FrameworkElement AppReview()
    {
        var rows = Stack();
        var message = Hint("Measure CPU, memory and combined process I/O for visible applications.");
        async void Inspect()
        {
            rows.Children.Clear();
            message.Text = "Sampling visible applications…";
            try
            {
                var apps = await Task.Run(GameDetection.Inspect);
                if (!rows.IsLoaded) return;
                rows.Children.Clear();
                message.Text = "Combined I/O includes files and devices. It cannot identify a download by itself.";
                foreach (var (p, cpu, io) in apps)
                {
                    bool recorder = new[] { "obs64", "obs32", "ShareX", "GameBar", "bdcam", "NVIDIA Share" }.Contains(p.Name, StringComparer.OrdinalIgnoreCase);
                    var title = Text($"{p.Name}  ·  {p.Id}" + (recorder ? "  ·  recorder present" : ""), 14, "Ink", true);
                    var metrics = Hint($"CPU {cpu:0.0}%   ·   {p.Ram} MB   ·   I/O {io:0.0} MB/s");
                    var actions = Row(Btn("Select for priority", () => { selectedWindow = p.Key; Options.Profile = "Custom"; Save(); RefreshCurrent(); }));
                    if (p.File.Length != 0 && !p.File.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\", StringComparison.OrdinalIgnoreCase)
                        && p.Key != live?.Key && !Gaming.Roblox(p.Name))
                        actions.Children.Add(Btn("Request close", () =>
                        {
                            if (!Confirm($"Ask {p.Name} to close? Save your work first. Flared cannot reopen it."))
                                return;
                            using var app = Process.GetProcessById(p.Id);
                            if (app.StartTime.Ticks != p.Started || !app.CloseMainWindow())
                                Notify("Window is unavailable or declined the close request.", "Error");
                            else Notify("Close request sent.");
                        }));
                    rows.Children.Add(Narrow ? Stack(title, metrics, actions) : Pair(Stack(title, metrics), actions));
                }
            }
            catch (Exception ex) { message.Text = ex.Message; }
        }
        var startup = Hint("");
        var check = Btn("List startup entries", async () =>
        {
            try
            {
                startup.Text = await Task.Run(() =>
                {
                    using var search = new System.Management.ManagementObjectSearcher("SELECT Name FROM Win32_StartupCommand");
                    using var items = search.Get();
                    List<string> names = [];
                    foreach (var item in items)
                        using (item) names.Add(item["Name"]?.ToString() ?? "Unknown");
                    return names.Count > 0 ? string.Join("  ·  ", names.Distinct()) : "No startup entries reported.";
                });
            }
            catch (Exception ex) { startup.Text = ex.Message; }
        });
        return Stack(Row(Btn("Review applications", Inspect), check), startup, message, rows);
    }
    FrameworkElement Game()
    {
        var status = Text("");
        var metrics = Text("");
        var diagnosis = Hint("");
        var active = Hint("");
        var installed = Hint("");
        var choices = Options.Paths.Prepend("Roblox").ToArray();
        void Select(string path)
        {
            Options.Target = path;
            selectedWindow = null;
            live = null;
            locationAt = scanAt = 0;
            Save();
            RefreshCurrent();
        }
        var pick = Choose(choices, Options.Target, Select, "Game executable");
        pick.ToolTip = Options.Target;
        var add = Btn("Add game", () => Open(f =>
        {
            if (!File.Exists(f) || !f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || new Uri(f).IsUnc ||
                string.Equals(f, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Choose a local game executable.");
            if (!Options.Paths.Contains(f,StringComparer.OrdinalIgnoreCase))
            {
                if (Options.Paths.Count >= 100)
                    throw new InvalidDataException("Remove an entry first.");
                Options.Paths.Add(f);
            }
            Select(Options.Paths.First(path => path.Equals(f, StringComparison.OrdinalIgnoreCase)));
        }, "Game executable|*.exe"));
        var games = Row(pick, add, Btn("Rescan", () => { locationAt = scanAt = 0; WatchGames(); }));
        if (Options.Target != "Roblox")
            games.Children.Add(Btn("Remove", () => { Options.Paths.Remove(Options.Target); Select("Roblox"); }));
        var master = Toggle("Game Mode", verified.Any(GameKey), _ => ToggleGame());
        master.Width = 165;
        master.ToolTip = "Apply selected game settings or restore the original values. Windows Game Mode is managed in Tweaks.";
        refresh = () =>
        {
            bool roblox = Options.Target == "Roblox";
            var name = roblox ? Options.Target : Path.GetFileName(Options.Target);
            var path = roblox ? installation ?? (storeInstalled ? "Microsoft Store installation" : null) : Options.Target;
            installed.Text = path ?? "No standard installation found. Add an executable or launch the game.";
            status.Text = live != null ? $"{name}   ·   Running   ·   PID {live.Id}" :
                $"{name}   ·   {(path == null ? "Not detected" : "Not running")}";
            master.IsEnabled = !busy && journal != null;
            master.IsChecked = verified.Any(GameKey);
            active.Text = $"Verified changes   {verified.Count}   ·   {GameStatus}";
            string Read(string key) => Metric(key) is "Unavailable" ? "N/A" : Metric(key);
            metrics.Text = $"CPU   {Read("CPU")}   ·   {Read("CPU temperature")}        GPU   {Read("GPU")}   ·   {Read("GPU temperature")}       VRAM   {Read("VRAM")}       RAM   {Read("RAM")}\n" +
                $"FPS   {Read("FPS")}       Average   N/A       1% low   N/A       Frame time   {Read("Frame time")}\n" +
                $"Internet   {Read("Ping")}       Gateway   {Read("Gateway")}       Loss   {Read("Loss")}       Jitter   {Read("Jitter")}";
            diagnosis.Text = Pressure();
        };
        return Stack(Card(Pair(status, master), installed, games, Divider(), ProfileControls(), active, AutomationOptions(),
            Row(Btn("Optimize Now", () => ApplySelected(false), true), Btn("Tweaks", () => Navigate("Tweaks")),
                Btn("Restore Defaults", () => _ = RestoreOriginal()), Btn("Performance Monitor", () => Navigate("Performance Monitor")))),
            Card(TitleOf("Live performance"), metrics, diagnosis, Hint("Start probes in Tweaks → Network. These are not game server measurements. N/A indicates no reliable source.")),
            Comparison(), RecoveryPanel());
    }

    string Pressure()
    {
        var recent = samples.TakeLast(4).ToArray();
        var flags = new List<string>();
        bool High(string key) => recent.Length == 4 && recent.All(s => s.Values.GetValueOrDefault(key) >= 90);
        if (High("CPU")) flags.Add("Sustained CPU pressure. Review background apps.");
        if (High("GPU")) flags.Add("Sustained 3D load. Compare lower graphics quality.");
        if (High("RAM")) flags.Add("Low available memory.");
        if (High("Disk")) flags.Add("Sustained disk activity.");
        if (flags.Count == 0) flags.Add("Four consecutive samples at 90% trigger a load warning.");
        return string.Join(" ", flags) + "   ·   Thermal throttling N/A";
    }
}
