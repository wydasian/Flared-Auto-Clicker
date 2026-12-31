using System.Windows;
using System.Windows.Controls;
using System.Net;
using System.Diagnostics;
using System.Globalization;
using static Flared.App;
namespace Flared;

public partial class Shell
{
    readonly MonitorService monitor = new();
    readonly List<Sample> samples = [];
    static readonly Dictionary<string, string> units = new()
    {
        ["CPU"] = "%",
        ["GPU"] = "%",
        ["RAM"] = "%",
        ["Disk"] = "%",
        ["CPU clock"] = " MHz",
        ["VRAM"] = " MiB",
        ["Download"] = " Mbps",
        ["Upload"] = " Mbps",
        ["Ping"] = " ms",
        ["Gateway"] = " ms",
        ["Jitter"] = " ms",
        ["Loss"] = "%",
        ["Uptime"] = " h",
        ["FPS"] = "",
        ["Frame time"] = " ms",
        ["CPU temperature"] = " °C",
        ["GPU temperature"] = " °C",
        ["GPU clock"] = " MHz"
    };
    bool probing, reading;
    long nextSample, nextApp;
    int baseline, probeGeneration;
    string? benchmarkTarget;
    int benchmarkInterval;
    string? benchmarkHost;
    string? benchmarkGame;
    int EffectiveInterval => Quiet || P.Precision == "Eco" ? Math.Max(4, S.Refresh) : S.Refresh;
    readonly Queue<double?> probeWindow = new();
    string congestion = "";
    void ResetProbes()
    {
        probeGeneration++;
        probeWindow.Clear();
        congestion = "";
        foreach (var s in samples)
            foreach (var key in new[] { "Ping", "Loss", "Jitter", "Gateway", "Probe loss" })
                s.Values.Remove(key);
        nextSample = 0;
    }
    string graphMetric = "CPU", provider = "Cloudflare", custom = "1.1.1.1";
    readonly Dictionary<string, string> dns = new() { ["Automatic"] = "Automatic", ["Cloudflare"] = "1.1.1.1", ["Google"] = "8.8.8.8", ["Quad9"] = "9.9.9.9", ["Custom"] = "" };
    string Metric(string key) => samples.LastOrDefault()?.Values.TryGetValue(key, out double n) == true ? $"{n:0.#}{units[key]}" : "Unavailable";
    double[] Values(string key) => samples.Where(s => s.Values.ContainsKey(key)).Select(s => s.Values[key]).ToArray();
    string SummaryFor(string key)
    {
        var v = Values(key);
        return v.Length == 0 ? "Unavailable" : $"{Metric(key)}    /    {v.Min():0.#}    ·    {v.Average():0.#}    ·    {v.Max():0.#}";
    }
    async void SampleNow()
    {
        reading = true;
        try
        {
            int generation = probeGeneration;
            string? host = probing ? S.Host : null;
            var sample = await Task.Run(() => monitor.Read(host));
            if (closing || generation != probeGeneration || host != (probing ? S.Host : null))
                return;
            if (probing)
            {
                probeWindow.Enqueue(sample.Values.TryGetValue("Ping", out var ping) ? ping : null);
                if (probeWindow.Count > 30) probeWindow.Dequeue();
                if (Gaming.Jitter(probeWindow) is double jitter)
                    sample.Values["Jitter"] = jitter;
                var losses = samples.TakeLast(29).Append(sample).Where(s => s.Values.ContainsKey("Probe loss"))
                    .Select(s => s.Values["Probe loss"]).ToArray();
                if (losses.Length > 0)
                    sample.Values["Loss"] = losses.Average();
                var readings = samples.TakeLast(29).Append(sample).Select(s => s.Values)
                    .Where(d => d.ContainsKey("Ping") && d.ContainsKey("Upload") && d.ContainsKey("Download"))
                    .Select(d => (d["Download"] + d["Upload"], d["Ping"]));
                congestion = Traffic.LoadedDelay(readings)
                    ? "Higher latency during traffic. Possible queueing. Pause transfers and compare router SQM or QoS."
                    : "Compare idle and busy periods. ICMP can be filtered or rate-limited.";
            }
            samples.Add(sample);
            if (samples.Count > 1800)
            {
                samples.RemoveAt(0);
                baseline = Math.Max(0, baseline - 1);
            }
        }
        catch (Exception ex) { Log(ex); }
        finally { reading = false; if (closing) monitor.Dispose(); }
    }
    void Tick()
    {
        var now = Environment.TickCount64;

        bool visible = IsVisible && WindowState != WindowState.Minimized;
        bool watch = visible && vm.Page is "Home" or "Performance Monitor" or "Tweaks" or "Game Mode";
        WatchGames();
        bool eco = Quiet || (E.Running ? running : P)?.Precision == "Eco";
        var cadence = TimeSpan.FromMilliseconds(!visible && overlay == null ? 1000 : pendingStart == epoch ? 150 : eco ? 500 : 200);
        if (pulse.Interval != cadence)
            pulse.Interval = cadence;
        bool overlayNeedsHardware = overlay?.IsVisible == true && S.Metrics.Any(m => m is "CPU" or "GPU" or "Ping");
        if (!reading && now >= nextSample && (watch || overlayNeedsHardware || probing))
        {
            nextSample = now + 1000 * (eco ? Math.Max(4, S.Refresh) : S.Refresh);
            SampleNow();
        }
        if (now >= nextApp)
        {
            nextApp = now + 1000;
            if (!E.Running && pendingStart != epoch && S.Setup && !IsActive && modal.Visibility != Visibility.Visible && S.Profiles.Any(p => p.Associate != ""))
            {
                var name = NativeOutput.Foreground();
                var match = S.Profiles.Find(p => p.MatchesApp(name));
                if (match != null && match != P)
                    SelectProfile(match);
            }
            if (S.Setup && !Reviewing && Distribution.Repository.Length > 0 && now >= nextCheck)
            {
                nextCheck = now + 21600000;
                CheckUpdates();
            }
            if (S.Discord && S.Setup && now >= nextPresence)
                Presence();
        }
        if (tray.Icon != (E.Running ? activeIcon : idleIcon))
        {
            vm.Refresh();
            tray.Icon = E.Running ? activeIcon : idleIcon;
            traySignal.Fill = Paint(E.Running ? "#42D990" : "#969FB5");
            tray.Text = E.Running ? "Flared V2  ·  Clicking  ·  F12 to stop" : Title;
        }
        if (visible)
        {
            if (vm.Page == "Auto Clicker")
            {
                if (rates.Count >= 100)
                    rates.Dequeue();
                rates.Enqueue(E.Actual);
            }
            refresh?.Invoke();
        }
        UpdateOverlay();
    }
    FrameworkElement Comparison()
    {
        var label = Hint("");
        void Compare()
        {
            if (baseline == 0)
            {
                label.Text = "Collect samples, mark a baseline, make one change, then compare.";
                return;
            }
            int count = Math.Min(30, Math.Min(baseline, samples.Count - baseline));
            if (count < 3 || benchmarkTarget != Options.Target || benchmarkInterval != EffectiveInterval || benchmarkHost != (probing ? S.Host : null) || benchmarkGame != live?.Key)
            {
                label.Text = "Use the same game and sample interval. Collect at least three samples on each side.";
                return;
            }
            label.Text = $"Last {count} paired samples   ·   Repeat the same scene and workload.\n" + string.Join("\n", new[] { "CPU", "GPU", "RAM", "Ping" }.Select(k =>
            {
                string Mean(IEnumerable<Sample> set) => set.Where(x => x.Values.ContainsKey(k)).Select(x => (double?)x.Values[k]).Average()?.ToString("0.0") ?? "Unavailable";
                return $"{k}   {Mean(samples.Take(baseline).TakeLast(count))} → {Mean(samples.TakeLast(count))} {units[k]}";
            }));
        }
        Compare();
        return Card(TitleOf("Before and after"), label, Row(Btn("Mark baseline", () => { baseline = samples.Count; benchmarkTarget = Options.Target; benchmarkInterval = EffectiveInterval; benchmarkHost = probing ? S.Host : null; benchmarkGame = live?.Key; Compare(); }), Btn("Compare", Compare)));
    }
    FrameworkElement MonitorPage()
    {
        var graph = new Plot(this) { Height = 115 };
        var labels = units.Keys.ToDictionary(k => k, k => Hint(""));
        var table = Stack(TitleOf("Current   /   Minimum   ·   Average   ·   Maximum"));
        foreach (var entry in labels)
            table.Children.Add(Pair(Text(entry.Key), entry.Value));
        Sample? displayed = null;
        string? displayedMetric = null;
        refresh = () => { if (displayedMetric == graphMetric && displayed == samples.LastOrDefault()) return;
            displayedMetric = graphMetric; displayed = samples.LastOrDefault();
            foreach (var pair in labels) pair.Value.Text = SummaryFor(pair.Key); graph.Show(Values(graphMetric).TakeLast(100)); };
        return Stack(Card(Pair(Choose(units.Keys, graphMetric, v => graphMetric = v, "Graph metric"), Btn("Export CSV", () => Export("monitor", f => File.WriteAllLines(f,
            samples.Select(s => s.Time.ToString("O") + "," + string.Join(",", units.Keys.Select(k => s.Values.TryGetValue(k, out double v) ? v.ToString(CultureInfo.InvariantCulture) : ""))).Prepend("Date," + string.Join(",", units.Keys))), "csv"))), graph, Hint("Latest 1,800 samples. GPU shows the busiest 3D engine. Ping requires starting a network test.")),
            Card(table, Range("Sample interval (s)", S.Refresh, 1, 60, 1, v => S.Refresh = (int)v)), Comparison());
    }
    FrameworkElement Network()
    {
        void ApplyDns()
        {
            var adapter = MonitorService.Adapter();
            var address = provider == "Custom" ? custom : dns[provider];
            if (adapter == null || (provider != "Automatic" && (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)))
            {
                Notify("An active adapter and a valid IPv4 DNS address are required.", "Error");
                return;
            }
            _ = RunChanges([("DNS/" + adapter.Id, address)], []);
        }
        var ping = Text("");
        var info = Hint("");
        var chart = new Plot(this) { Height = 100 };
        var result = Text("");
        string Address() => provider == "Custom" ? custom : provider == "Automatic" ? MonitorService.Adapter()?.GetIPProperties().DnsAddresses.FirstOrDefault()?.ToString() ?? "" : dns[provider];
        async void Benchmark()
        {
            result.Text = "Looking up example.com…";
            try
            {
                var ip = IPAddress.Parse(Address());
                result.Text = $"{ip}    /    DNS lookup {await MonitorService.Benchmark(ip):0.0} ms";
            }
            catch (Exception e) { result.Text = "Unavailable   /   " + e.Message; }
        }
        Sample? previousSample = null;
        var previousRefresh = refresh;
        refresh = () =>
        {
            previousRefresh?.Invoke();
            if (previousSample != null && previousSample == samples.LastOrDefault()) return;
            previousSample = samples.LastOrDefault();
            var v = Values("Ping");
            ping.Text = $"Gateway   {Metric("Gateway")}     ·     Internet   {Metric("Ping")}     ·     Jitter   {Metric("Jitter")}     ·     Loss   {Metric("Loss")}" +
                (v.Length > 0 ? $"\nInternet min / mean / max   {v.Min():0.#} / {v.Average():0.#} / {v.Max():0.#} ms" : "");
            info.Text = $"Adapter traffic   ↓ {Metric("Download")}   ↑ {Metric("Upload")}\n{congestion}";
            chart.Show(v.TakeLast(100));
        };
        return Stack(Card(TitleOf("Active connection"), Text(MonitorService.AdapterInfo()), info,
            Pair(Edit(S.Host, v => { if (Uri.CheckHostName(v) == UriHostNameType.Unknown) throw new InvalidDataException(); S.Host = v; ResetProbes(); }, "Ping destination", 210),
            Btn(probing ? "Stop ping" : "Start ping", () => { probing = !probing; ResetProbes(); RefreshCurrent(); }, true)),
            Hint("ICMP to your target and gateway. Loss and jitter use up to 30 samples. This is not Roblox ping."), ping, chart),
            Card(TitleOf("DNS and adapter"), Hint("Benchmark sends an example.com query to the selected resolver. DNS lookup time does not measure game latency."),
            Row(Choose(dns.Keys, provider, v => { provider = v; RefreshCurrent(); }, "DNS provider"), provider == "Custom" ? Edit(custom, v => custom = IPAddress.Parse(v).ToString(), "IPv4") : Text(Address()), Btn("Benchmark", Benchmark),
            Btn("Apply IPv4 DNS", ApplyDns), Btn("Adapter settings", () => Launch("ms-settings:network-advancedsettings"))), result));
    }
}
