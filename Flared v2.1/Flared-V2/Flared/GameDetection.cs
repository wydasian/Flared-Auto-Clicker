using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Flared;

internal static class GameDetection
{
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static string? Locate()
    {
        foreach (var launcher in new[] { "Roblox", "Bloxstrap", "Fishstrap" })
            try
            {
                if (Gaming.FindPlayer(Path.Combine(Local, launcher, "Versions")) is string file)
                    return file;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return null;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetPackagesByPackageFamily(string family, ref uint count, IntPtr names, ref uint length, IntPtr buffer);
    public static bool StoreInstalled()
    {
        uint count = 0, length = 0;
        int status = GetPackagesByPackageFamily("ROBLOXCORPORATION.ROBLOX_55nm5eh3cm0pr", ref count, 0, ref length, 0);
        return status is 0 or 122 && count > 0;
    }

    public static GameInstance? Find(string target)
    {
        using var self = Process.GetCurrentProcess();
        var names = target == "Roblox" ? new[] { "RobloxPlayerBeta", "Windows10Universal" } : [Path.GetFileNameWithoutExtension(target)];
        GameInstance? result = null;
        foreach (var name in names)
        {
            foreach (var p in Process.GetProcessesByName(name))
            using (p)
            {
                try
                {
                    if (p.SessionId != self.SessionId || p.Id == self.Id || p.MainWindowHandle == 0)
                        continue;
                    if (target != "Roblox" && !string.Equals(p.MainModule?.FileName, target, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (name == "Windows10Universal" && !p.MainWindowTitle.Contains("Roblox", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var found = new GameInstance(p.ProcessName, p.Id, p.StartTime.Ticks);
                    if (result == null || result.Start > found.Start)
                        result = found;
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
            }
        }
        return result;
    }

    public static bool Ended(string key)
    {
        var parts = key.Split('/');
        if (parts.Length != 3 || !int.TryParse(parts[1], out var id) || !long.TryParse(parts[2], out var start))
            return false;
        try
        {
            using var p = Process.GetProcessById(id);
            return p.HasExited || p.StartTime.Ticks != start;
        }
        catch (ArgumentException) { return true; }
        catch { return false; }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct IoCounters
    {
        public ulong Reads, Writes, Others, ReadBytes, WriteBytes, OtherBytes;
    }
    [DllImport("kernel32.dll")] static extern bool GetProcessIoCounters(nint handle, out IoCounters counters);
    internal record WindowInfo(string Name, int Id, long Started, long Cpu, ulong Bytes, long Ram, string File)
    {
        public string Key => $"Priority/{Id}/{Started}";
    }
    static List<WindowInfo> Snapshot()
    {
        List<WindowInfo> result = [];
        using var self = Process.GetCurrentProcess();
        foreach (var p in Process.GetProcesses())
        using (p)
        {
            try
            {
                if (p.Id == self.Id || p.SessionId != self.SessionId || p.MainWindowHandle == 0)
                    continue;
                var bytes = GetProcessIoCounters(p.Handle, out var io) ? io.ReadBytes + io.WriteBytes : 0;
                result.Add(new(p.ProcessName, p.Id, p.StartTime.Ticks, p.TotalProcessorTime.Ticks, bytes,
                    p.WorkingSet64 / 1048576, p.MainModule?.FileName ?? ""));
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
        }
        return result;
    }
    public static async Task<List<(WindowInfo App, double Cpu, double Io)>> Inspect()
    {
        var before = Snapshot().ToDictionary(p => p.Key);
        var watch = Stopwatch.StartNew();
        await Task.Delay(850).ConfigureAwait(false);
        var after = Snapshot();
        var elapsed = watch.Elapsed;
        return after.Where(p => before.ContainsKey(p.Key)).Select(p =>
        {
            var prior = before[p.Key];
            return (p, 100d * (p.Cpu - prior.Cpu) / elapsed.Ticks / Environment.ProcessorCount,
                (p.Bytes - Math.Min(prior.Bytes, p.Bytes)) / elapsed.TotalSeconds / 1048576);
        }).OrderByDescending(x => x.Item2).ToList();
    }
}
