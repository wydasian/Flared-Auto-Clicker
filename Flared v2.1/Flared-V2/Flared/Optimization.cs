using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;
using static Flared.App;
namespace Flared;

static class Optimization
{
    [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(nint root, out nint guid);
    [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(nint root, ref Guid guid);
    [DllImport("kernel32.dll")] static extern nint LocalFree(nint ptr);
    public static readonly Dictionary<string, string> Schemes = new()
    {
        ["Balanced"] = "381b4222-f694-41f0-9685-ff5bb260df2e",
        ["High performance"] = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c",
        ["Ultimate Performance"] = "e9a42b02-d5df-448d-aa00-03f14749eb61",
        ["Power saver"] = "a1841308-3541-4fab-bc81-f71556f20b4a"
    };
    public static string Plan()
    {
        if (PowerGetActiveScheme(0, out var p) != 0)
            throw new IOException("No power plan available.");
        try
        {
            return Marshal.PtrToStructure<Guid>(p).ToString();
        }
        finally { LocalFree(p); }
    }
    static readonly int SessionId = CurrentSession();
    static int CurrentSession()
    {
        using var process = Process.GetCurrentProcess();
        return process.SessionId;
    }
    static Process Target(string key)
    {
        var parts = key.Split('/');
        if (parts.Length != 3 || parts[0] != "Priority")
            throw new InvalidDataException();
        var p = Process.GetProcessById(int.Parse(parts[1]));
        try
        {
            if (p.Id == Environment.ProcessId || p.MainWindowHandle == 0 || p.SessionId != SessionId || p.StartTime.Ticks != long.Parse(parts[2]))
            throw new InvalidOperationException("Application closed or changed.");
            return p;
        }
        catch { p.Dispose(); throw; }
    }
    static NetworkInterface Network(string key) => NetworkInterface.GetAllNetworkInterfaces().Single(n => n.Id == key[4..]);
    public static string Read(string key)
    {
        if (key is "Menus" or "Animation")
            return PlatformSettings.Effects(key);
        if (key.StartsWith("EEE/") || key.StartsWith("Suspend/"))
            return PlatformSettings.AdapterOption(key);
        if (key == "Power")
            return Plan();
        if (key.StartsWith("DNS/"))
        {
            var a = Network(key);
            var value = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\" + a.Id, "NameServer", null) as string;
            if (string.IsNullOrWhiteSpace(value))
                return "Automatic";
            var ips = value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries);
            if (ips.Length != 1 || !IPAddress.TryParse(ips[0], out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
                throw new InvalidOperationException("Multiple or mixed DNS servers: use Windows Settings to preserve them.");
            return ip.ToString();
        }
        using var p = Target(key);
        if (p.PriorityClass is not (ProcessPriorityClass.Normal or ProcessPriorityClass.AboveNormal))
            throw new InvalidOperationException("Only Normal and Above Normal are supported.");
        return p.PriorityClass.ToString();
    }
    public static void Set(string key, string value)
    {
        if (key is "Menus" or "Animation")
        {
            PlatformSettings.Effects(key, value);
            return;
        }
        if (key.StartsWith("EEE/") || key.StartsWith("Suspend/"))
        {
            PlatformSettings.AdapterOption(key, value);
            return;
        }
        if (key == "Power")
        {
            var g = Guid.Parse(value);
            if (PowerSetActiveScheme(0, ref g) != 0)
                throw new IOException("Plan unavailable on this device.");
            return;
        }
        if (key.StartsWith("DNS/"))
        {
            var index = Network(key).GetIPProperties().GetIPv4Properties().Index;
            var mode = value == "Automatic" ? "source=dhcp" : IPAddress.TryParse(value, out var ip) && ip.AddressFamily == AddressFamily.InterNetwork ? "source=static address=" + ip + " validate=yes" : throw new InvalidDataException();
            using var proc = Process.Start(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "netsh.exe"), $"interface ipv4 set dnsservers name={index} {mode}") { UseShellExecute = true, Verb = "runas" })!;
            proc.WaitForExit();
            if (proc.ExitCode != 0)
                throw new IOException("Windows rejected the DNS change.");
            return;
        }
        using var p = Target(key);
        p.PriorityClass = value switch
        {
            "Normal" => ProcessPriorityClass.Normal,
            "AboveNormal" => ProcessPriorityClass.AboveNormal,
            _ => throw new InvalidDataException()
        };
    }
}
public partial class Shell
{
    Recovery? journal;
    Recovery Journal => journal ??= new(FileAt("changes.json"));
    GameOptions Options => S.Game;
    bool busy, quiet, trayOverride, watching, restoringExit;
    long scanAt, locationAt;
    string? installation;
    bool storeInstalled;
    GameInstance? live;
    readonly GameCycle cycle = new();
    readonly HashSet<string> verified = [];
    Dictionary<string,string> plans = [];
    string? selectedWindow;
    string lastReport = "";
    string GameStatus => busy ? "Checking" : verified.Any(GameKey) ? $"Verified · {verified.Count(GameKey)}" : "Off";
    bool GameActive => live != null;
    bool Quiet => quiet || GameActive;
    static void Launch(string path)
    {
        if (path == "taskmgr.exe")
            path = Path.Combine(Environment.SystemDirectory, path);
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    string ReadValue(string key) => key switch
    {
        "Quiet" => quiet ? "On" : "Off",
        "Tray" => trayOverride ? "On" : "Off",
        _ => Optimization.Read(key)
    };
    void WriteValue(string key, string value)
    {
        if (key is "Quiet" or "Tray")
        {
            Dispatcher.Invoke(() =>
            {
                if (key == "Quiet")
                {
                    quiet = value == "On";
                    motionReset?.Invoke();
                }
                else
                {
                    trayOverride = value == "On";
                    if (trayOverride && tray.Visible)
                        WindowState = WindowState.Minimized;
                    else if (!trayOverride && !IsVisible && !closing && !restoringExit)
                        Bring();
                }
            });
        }
        else Optimization.Set(key, value);
    }
    static bool GameKey(string key) => Gaming.Temporary(key);
    async Task VerifyActive()
    {
        if (journal == null || busy || closing)
            return;
        var pending = Journal.Active.Where(x => x.Result == "Verified").ToArray();
        var good = await Task.Run(() =>
        {
            List<string> valid = [];
            foreach (var change in pending)
                try
                {
                    if (ReadValue(change.Key) == change.Target)
                        valid.Add(change.Key);
                }
                catch { }
            return valid;
        });
        if (busy || closing || !pending.SequenceEqual(Journal.Active.Where(x => x.Result == "Verified")))
            return;
        verified.Clear();
        verified.UnionWith(good);
    }
    async Task RunChanges(List<(string Key,string Target)> edits, Change[] undo, bool automatic = false)
    {
        if (busy || closing || journal == null)
        {
            if (!closing)
                Notify(busy ? "Another operation is in progress." : "Recovery data unavailable. No changes made.", "Error");
            return;
        }
        if (edits.Count + undo.Length == 0)
        {
            if (!automatic)
                Notify("No eligible changes.");
            return;
        }
        busy = true;
        int completed = 0, failures = 0, unchanged = 0;
        var messages = new List<string>();
        var game = live;
        bool temporary = Options.Restore && game != null;
        try
        {
            if (!automatic)
            {
                Stop();
                var details = edits.Select(x => $"{x.Key} → {x.Target}").Concat(undo.Select(x => $"{x.Key} → {x.Original}"));
                if (!Confirm(string.Join("\n", details) + "\n\nPower and priority changes can increase heat or delay other apps. Adapter changes require elevation and may interrupt connectivity. Restart the adapter after changing EEE or suspend. Continue?"))
                    return;
            }
            async Task Run(string key, string value, Change? original)
            {
                if (automatic && !GameKey(key))
                    return;
                try
                {
                    var note = await Task.Run(() =>
                    {
                        if (original != null && key.StartsWith("Priority/") && GameDetection.Ended(key))
                        {
                            Journal.Expire(original);
                            return "Process ended";
                        }
                        string Read() => ReadValue(key);
                        void Write(string v) => WriteValue(key, v);
                        if (original != null)
                        {
                            Journal.Restore(original, Read, Write);
                            return "Restored";
                        }
                        if (automatic && (game == null || GameDetection.Ended(game.Key)))
                            throw new IOException("Game closed before application.");
                        if (Read() == value)
                            return "Already set";
                        Journal.Apply(key, value, Read, Write, GameKey(key) && (temporary || key is "Quiet" or "Tray"));
                        return "Verified";
                    });
                    if (note == "Verified")
                        verified.Add(key);
                    if (original != null)
                        verified.Remove(key);
                    if (note == "Already set")
                        unchanged++;
                    else
                        completed++;
                    messages.Add(key + " · " + note);
                }
                catch (Exception e)
                {
                    failures++;
                    messages.Add(key + " · " + e.Message);
                    App.Log(e);
                }
            }
            foreach (var item in undo)
                await Run(item.Key, item.Original, item);
            foreach (var edit in edits)
                await Run(edit.Key, edit.Target, null);
            lastReport = string.Join("\n", messages);
            try
            {
                var entry = $"{DateTimeOffset.Now:O}   {(automatic ? "Automatic" : "Manual")}\n{lastReport}\n";
                await File.AppendAllTextAsync(FileAt("optimizations.log"), entry);
            }
            catch (Exception ex) { Log(ex); }
            Notify($"{completed} completed · {unchanged} unchanged · {failures} failed", failures > 0 ? "Error" : "Info");
        }
        finally
        {
            busy = false;
            adapterCache.Clear();
            scanAt = 0;
            if (!closing && !restoringExit && vm.Page is "Game Mode" or "Tweaks")
                RefreshCurrent();
        }
    }
    Task RestoreOriginal(bool temporaryOnly = false, bool gameOnly = false, bool last = false)
    {
        var changes = busy || journal == null ? [] : Journal.Active.Reverse()
            .Where(c => (!temporaryOnly || c.Temporary) && (!gameOnly || GameKey(c.Key)))
            .Take(last ? 1 : int.MaxValue).ToArray();
        return RunChanges([], changes, temporaryOnly);
    }
    void ToggleGame()
    {
        if (busy || journal == null)
        {
            Notify("Optimization service unavailable or busy.", "Error");
            return;
        }
        if (Journal.Active.Any(x => GameKey(x.Key)))
            _ = RestoreOriginal(gameOnly:true);
        else
            ApplySelected(false);
    }
    async void WatchGames(bool first = false)
    {
        long now = Environment.TickCount64;
        if (watching || busy || closing || exiting || Reviewing || restoringExit || !S.Setup || now < scanAt)
            return;
        watching = true;
        try
        {
            if (first || !initializedGaming)
            {
                initializedGaming = true;
                await RestoreOriginal(true);
                await VerifyActive();
                verifyAt = now + 30000;
            }
            var target = Options.Target;
            bool locate = now >= locationAt;
            var scan = await Task.Run(() => (Instance: GameDetection.Find(target),
                Path: locate ? GameDetection.Locate() : installation,
                Store: locate ? GameDetection.StoreInstalled() : storeInstalled));
            if (closing || exiting || target != Options.Target || busy || restoringExit)
                return;
            if (locate)
                locationAt = now + 60000;
            installation = scan.Path;
            storeInstalled = scan.Store;
            var transition = cycle.Observe(scan.Instance?.Key);
            live = scan.Instance;
            scanAt = now + (GameActive ? 4000 : 2500);
            if (transition.End || transition.Begin)
            {
                motionReset?.Invoke();
                if (transition.End)
                    await RestoreOriginal(true);
                if (transition.Begin && Options.Auto)
                    await Apply(true);
                if (vm.Page is "Game Mode" or "Tweaks" && !busy)
                    RefreshCurrent();
            }
            if (now >= verifyAt && !busy && !closing)
            {
                verifyAt = now + 30000;
                await VerifyActive();
            }
        }
        catch (Exception e) { scanAt = now + 15000; Log(e); }
        finally { watching = false; }
    }
    bool initializedGaming;
    long verifyAt;
    async void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (busy || restoringExit)
        {
            e.Cancel = true;
            if (exiting) { exiting = false; root.IsEnabled = true; }
            Notify("Wait for the current system change to finish.");
            return;
        }
        if (journal == null || !Journal.Active.Any(c => c.Temporary && GameKey(c.Key)))
            return;
        e.Cancel = true;
        Stop();
        restoringExit = true;
        await Task.Yield();
        try { await RestoreOriginal(true); }
        finally
        {
            restoringExit = false;
            Closing -= OnClosing;
            Close();
        }
    }
}
