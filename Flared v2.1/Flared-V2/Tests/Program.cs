using Flared;
using System.Security.Cryptography;
using System.Text;
using NuGet.Versioning;
int count = 0;
void Assert(bool ok, string name)
{
    if (!ok)
        throw new Exception(name);
    Console.WriteLine("PASS " + name);
    count++;
}
bool Fails(Action f) { try { f(); return false; } catch { return true; } }
var t = new Timing(20, 25);
Assert(t.Period == 50 && t.Down == 12.5 && t.Up == 37.5, "CPS, CDC and interval");
Assert(Fails(() => new Timing(1001).Validate()) && Fails(() => new Timing(1, 100).Validate()), "boundaries");
Assert(new Profile { Limit = "Hours", Amount = 2 }.Seconds == 7200, "duration conversion");
Assert(Fails(() => Bindings.Check(["Ctrl+F1", "F1+Ctrl"])), "duplicate bindings");
var dir = Directory.CreateTempSubdirectory();
try
{
    var nav = new NavigationState();
    var stale = new List<long>();
    for (int i = 0; i < 500; i++)
    {
        stale.Add(nav.Version);
        nav.Enter();
    }
    Assert(!stale.Any(nav.Current) && nav.Current(nav.Version), "500 superseded navigation refreshes");
    Assert(Gaming.Page("FPS Optimization") == "Tweaks" && Gaming.Page("Network Optimization") == "Tweaks"
        && Gaming.Page("Hotkeys") == "Hotkeys", "migrate old startup pages");
    var options = new GameOptions();
    foreach (var preset in GameOptions.Profiles)
    {
        options.Choose(preset);
        options.Validate();
        Assert(options.Profile == preset && !options.Selected.Contains("EEE") && !options.Selected.Contains("Suspend"), preset + " excludes elevated settings");
    }
    options.Auto = true;
    options.Paths.Add("C:\\Test\\Player.exe");
    var settingsFile = Path.Combine(dir.FullName, "game.json");
    Store.Save(settingsFile, options);
    var saved = Store.Read<GameOptions>(settingsFile, v => v.Validate());
    Assert(saved.Auto && saved.Restore && saved.Paths.SequenceEqual(options.Paths) && saved.Selected.SequenceEqual(options.Selected), "game settings round trip");
    Assert(Fails(() => (options with { Priority = "RealTime" }).Validate()), "reject unsafe priority");
    Assert(Fails(() => options.Choose("Unknown")), "reject unknown profile");
    var versions = Path.Combine(dir.FullName, "Versions");
    Assert(Gaming.FindPlayer(versions) == null, "missing installation");
    string Player(string version, int hours)
    {
        var folder = Directory.CreateDirectory(Path.Combine(versions, version));
        var fileName = Path.Combine(folder.FullName, "RobloxPlayerBeta.exe");
        File.WriteAllText(fileName, "");
        File.SetLastWriteTimeUtc(fileName, DateTime.UtcNow.AddHours(hours));
        return fileName;
    }
    var oldPlayer = Player("version-one", -3);
    Assert(Gaming.FindPlayer(versions) == oldPlayer, "standard and launcher versions path");
    var nextPlayer = Player("version-two", -1);
    Assert(Gaming.FindPlayer(versions) == nextPlayer, "new install after update");
    Assert(Gaming.Roblox("RobloxPlayerBeta") && Gaming.Roblox("Windows10Universal") && !Gaming.Roblox("RobloxStudioBeta"), "player names");
    var cycle = new GameCycle();
    var game = new GameInstance("Game", 1, 100);
    Assert(cycle.Observe(null) == (false,false) && cycle.Observe(game.Key) == (false,true), "launch triggers once");
    Assert(cycle.Observe(game.Key) == (false,false), "stable game does not retrigger");
    Assert(cycle.Observe((game with { Start = 101 }).Key) == (true,true), "PID reuse ends prior game");
    Assert(cycle.Observe(null) == (true,false) && cycle.Observe(null) == (false,false), "exit triggers once");
    Assert(!Gaming.Temporary("DNS/id") && !Gaming.Temporary("Suspend/id") && !Gaming.Temporary("EEE/id"), "manual-only changes");
    foreach (var keyName in new[] { "Power", "Priority/323/12345", "Animation", "Menus", "Quiet", "Tray", "DNS/id", "Suspend/id", "EEE/id" })
    {
        string entry = "off";
        var recoveryFile = Path.Combine(dir.FullName, "changes.json");
        var recovery = new Recovery(recoveryFile);
        bool backedUp = false;
        recovery.Apply(keyName, "on", () => entry, v =>
        {
            var pending = new Recovery(recoveryFile).Active.Single();
            backedUp = pending.Original == "off" && pending.Result == "Pending";
            entry = v;
        }, Gaming.Temporary(keyName));
        recovery = new Recovery(recoveryFile);
        var record = recovery.Active.Single();
        Assert(backedUp && record.Result == "Verified" && record.Temporary == Gaming.Temporary(keyName), "snapshot before write " + keyName);
        recovery.Restore(record, () => entry, v => entry = v);
        Assert(!recovery.Active.Any() && entry == "off", "readback after restore " + keyName);
    }
    var crashFile = Path.Combine(dir.FullName, "restart.json");
    Store.Save(crashFile, new[] { new Change("Power", "old", "new", DateTime.Now, Temporary: true) });
    var resumed = new Recovery(crashFile);
    var liveValue = "new";
    resumed.Restore(resumed.Active.Single(c => c.Temporary), () => liveValue, v => liveValue = v);
    Assert(liveValue == "old" && !resumed.Active.Any(), "recover interrupted write from pending journal");
    resumed.Apply("Power", "new", () => liveValue, v => liveValue = v, true);
    liveValue = "external";
    Assert(Fails(() => resumed.Restore(resumed.Active.Single(), () => liveValue, v => liveValue = v)) && liveValue == "external", "preserve outside changes");
    var imported = new Recovery(Path.Combine(dir.FullName, "import.json"));
    imported.Import(crashFile);
    Assert(!imported.Active.Single().Temporary, "import cannot schedule unattended changes");
    Assert(Fails(() => resumed.Apply("EEE/id", "new", () => "old", _ => throw new UnauthorizedAccessException())) &&
        resumed.Active.Any(c => c.Key == "EEE/id" && c.Result.StartsWith("Failed")), "UAC denial never reports success");
    Assert(Fails(() => resumed.Apply("Missing", "new", () => throw new NotSupportedException(), _ => { })) &&
        !resumed.Active.Any(c => c.Key == "Missing"), "skip unsupported setting");
    Assert(Traffic.Mbps(0,125000,1000) == 1 && Traffic.Mbps(10,9,1000) == null && Traffic.Mbps(0,0,0) == null, "throughput units and counter reset");
    Assert(Gaming.Jitter([10, 20, null, 100, 104]) == 7 && Gaming.Jitter([1,null,4]) == null, "jitter excludes dropped probes");
    Assert(Traffic.LoadedDelay([(0,10),(0,11),(1,10),(1,12),(2,14),(2,13),(7,78),(8,79)]) &&
        !Traffic.LoadedDelay([(0,10),(1,80)]), "queueing heuristic requires load and enough samples");
    var path = Path.Combine(dir.FullName, "profile.json");
    var profile = new Profile { Right = t, Associate = "Notepad.exe" };
    Store.Save(path, profile);
    Assert(Store.Read<Profile>(path, p => p.Validate()) == profile, "JSON profile round trip");
    Assert(profile.MatchesApp("notepad") && !profile.MatchesApp("note"), "preset association");
    var expected = new (double Cps, double Cdc)[] { (22.37,.46), (82.91,83.52), (24.89,10.81), (40.03,29.86),
        (134,81.55), (105,30), (131.68,81.37), (69.41,67.61) };
    Assert(CommunityTiming.All.Count == expected.Length, "all community entries");
    foreach (var output in new[] { "Left", "Right", "Keyboard", "Middle" })
        for (int i = 0; i < expected.Length; i++)
        {
            var sample = profile with { Output = output, Hold = true, Limit = "Clicks", Amount = 7, Precision = "Eco" };
            var timing = new Timing(expected[i].Cps, expected[i].Cdc);
            var wanted = output == "Right" ? sample with { Right = timing } : sample with { Left = timing };
            CommunityTiming.All[i].Load(sample);
            sample.Validate();
            Store.Save(path, sample);
            Assert(Store.Read<Profile>(path, p => p.Validate()) == wanted, $"timing only, {output} {CommunityTiming.All[i].Name}");
        }
    Store.Save(path, profile);
    Assert(Fails(() => new Timing(10,0).Validate()) && Fails(() => new Profile { Precision = "Unknown" }.Validate()), "reject invalid duty and precision");
    Store.Save(path, new Profile());
    File.WriteAllText(path, "{");
    Assert(Store.Recover<Profile>(path, p => p.Validate(), () => new(), _ => { }) == profile, "backup recovery");
    var corrupt = Path.Combine(dir.FullName, "broken.json");
    Store.Save(corrupt, new[] { new Change("Power", "original", "requested", DateTime.Now, Temporary:true) });
    Store.Save(corrupt, Array.Empty<Change>());
    File.WriteAllText(corrupt, "{");
    Assert(new Recovery(corrupt).Active.Single().Original == "original", "recover original from journal backup");
    var outside = new Recovery(Path.Combine(dir.FullName, "external.json"));
    int reads = 0;
    bool overwritten = false;
    Assert(Fails(() => outside.Apply("Power", "requested", () => ++reads == 1 ? "first" : "external", _ => overwritten = true)) && !overwritten, "detect change between backup and write");
    var file = Path.Combine(dir.FullName, "restore.json");
    string state = "old";
    var book = new Recovery(file);
    book.Apply("plan", "new", () => state, v => state = v);
    book = new(file);
    Assert(state == "new" && book.Active.Single().Result == "Verified", "persistent change journal");
    book.Restore(book.Active.Single(), () => state, v => state = v);
    Assert(state == "old" && !book.Active.Any(), "restore and verify");
    Assert(Fails(() => book.Apply("plan", "other", () => state, _ => { })) && book.Active.Single().Result.StartsWith("Failed"), "unverified optimization");
}
finally { dir.Delete(true); }
var engine = new Engine();
var sink = new Sink();
engine.Start(new() { Limit = "Clicks", Amount = 4, Left = new(100) }, sink, () => true);
Assert(SpinWait.SpinUntil(() => !engine.Running, 2000) && engine.Clicks == 4 && !sink.Held, "exact click limit");
sink.Down.Reset();
engine.Start(new() { Left = new(1, 99) }, sink, () => true);
Assert(sink.Down.Wait(1000) && !engine.Start(new(), sink, () => true), "exclude overlapping sessions");
engine.Join();
Assert(!sink.Held && engine.Elapsed < .9, "cancel during press releases input");
var json = """
[{"tag_name":"v1.0.2","prerelease":false,"draft":false,"assets":[{"name":"FlaredSetup.exe","browser_download_url":"https://github.com/org/app/releases/download/v1.0.2/FlaredSetup.exe"}],"body":"notes"},
{"tag_name":"v1.1.0-beta.1","prerelease":true,"draft":false,"assets":[],"body":"beta"}]
""";
Assert(Release.Latest(json, false, "org/app")?.Package != null && Release.Latest(json, true, "org/app")!.Version.IsPrerelease, "GitHub assets and channels");
Assert(NuGetVersion.Parse("1.10.0") > NuGetVersion.Parse("1.9.1"), "semantic order");
using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
byte[] bytes = [42, 73];
var sig = key.SignData(Encoding.UTF8.GetBytes("1.0.1\n" + Convert.ToHexString(SHA256.HashData(bytes))), HashAlgorithmName.SHA256);
bool Verify(string version) => Release.Verify(new MemoryStream(bytes), version, key.ExportSubjectPublicKeyInfoPem(), sig);
Assert(Verify("1.0.1") && !Verify("1.1.0"), "version-bound signature");
bytes[0]++;
Assert(!Verify("1.0.1"), "tampered package");
sink.Down.Reset();
int focus = 1;
engine.Start(new() { Left = new(2, 99) }, sink, () => Volatile.Read(ref focus) == 1);
Assert(sink.Down.Wait(1000), "input pressed before foreground switch");
Volatile.Write(ref focus, 0);
Assert(SpinWait.SpinUntil(() => !engine.Running, 1500) && !sink.Held, "release after foreground switch");
Assert(Fails(() => engine.Start(new(), sink, () => false)) && !engine.Running, "reject disallowed start");
var timed = new Profile { Limit = "Seconds", Amount = 1 };
engine.Start(timed, sink, () => true);
Assert(SpinWait.SpinUntil(() => !engine.Running, 3000) && engine.Elapsed >= .99 && !sink.Held, "time limit");
foreach (var mode in new[] { "Eco", "Balanced", "High accuracy" })
{
    engine.Start(new() { Precision = mode, Left = CommunityTiming.All[0].Values, Limit = "Clicks", Amount = 5 }, sink, () => true);
    Assert(SpinWait.SpinUntil(() => !engine.Running, 2000) && engine.Clicks == 5 && !sink.Held, mode + " fractional CDC and limits");
    sink.Down.Reset();
    engine.Start(new() { Precision = mode, Left = new(1,99) }, sink, () => true);
    Assert(sink.Down.Wait(1000), mode + " starts");
    engine.Join();
    Assert(!sink.Held && engine.Elapsed < .9, mode + " cancellation releases button");
}
foreach (var output in new[] { "Left", "Right", "Middle", "Keyboard" })
{
    var cfg = new Profile { Output = output, Left = new(50), Right = new(75), Double = true, Vary = true, Delay = 10, Limit = "Clicks", Amount = 5 };
    engine.Start(cfg, sink, () => true);
    Assert(SpinWait.SpinUntil(() => !engine.Running, 2000) && engine.Clicks == 5 && !sink.Held, output + " variation double and odd limit");
}
Console.WriteLine($"{count} checks passed");
if (args.Contains("--compare-modes"))
{
    Console.WriteLine(System.Runtime.InteropServices.RuntimeInformation.OSDescription);
    Console.WriteLine("In-memory output only. No Windows input, GPU work or visual rendering.");
    Console.WriteLine("Mode,ConfiguredCPS,Count,Seconds,AchievedCPS,MeanLatenessMs,ProcessCpuMs");
    using var process = System.Diagnostics.Process.GetCurrentProcess();
    foreach (var mode in new[] { "Eco", "Balanced", "High accuracy" })
    {
        var before = process.TotalProcessorTime;
        engine.Start(timed with { Precision = mode, Left = new(40.03, 29.86), Amount = 3 }, sink, () => true);
        while (engine.Running)
            Thread.Sleep(25);
        Console.WriteLine(FormattableString.Invariant($"{mode},40.03,{engine.Clicks},{engine.Elapsed:0.000},{engine.Clicks / engine.Elapsed:0.00},{engine.Error:0.###},{(process.TotalProcessorTime - before).TotalMilliseconds:0}"));
    }
}
if (args.Contains("--measure"))
{
    Console.WriteLine("Platform: " + System.Runtime.InteropServices.RuntimeInformation.OSDescription);
    Console.WriteLine("Dry output only. No Windows input or UI.");
    Console.WriteLine("Target,Count,ElapsedSeconds,Achieved,MeanLatenessMs,ProcessCpuMs");
    using var proc = System.Diagnostics.Process.GetCurrentProcess();
    foreach (int target in new[] { 1, 20, 100, 500, 1000 })
    {
        var cpu = proc.TotalProcessorTime;
        engine.Start(timed with
        {
            Amount = 3,
            Left = new(target)
        }, sink, () => true);
        while (engine.Running)
            Thread.Sleep(25);
        Console.WriteLine(FormattableString.Invariant($"{target},{engine.Clicks},{engine.Elapsed:0.000},{engine.Clicks / engine.Elapsed:0.00},{engine.Error:0.000},{(proc.TotalProcessorTime - cpu).TotalMilliseconds:0}"));
    }
}
class Sink : IOutput
{
    public bool Held;
    public ManualResetEventSlim Down = new();
    public void Send(bool down)
    {
        if (Held == down)
            throw new Exception("unbalanced");
        Held = down;
        if (down)
            Down.Set();
    }
}
