namespace Flared;

public sealed record GameInstance(string Name, int Id, long Start)
{
    public string Key => $"Priority/{Id}/{Start}";
}

public sealed class GameCycle
{
    public string? Current { get; private set; }
    public (bool End, bool Begin) Observe(string? next)
    {
        if (Current == next)
            return (false, false);
        var end = Current != null;
        Current = next;
        return (end, next != null);
    }
}

public sealed record GameOptions
{
    public string Profile { get; set; } = "Balanced";
    public string Target { get; set; } = "Roblox";
    public List<string> Paths { get; set; } = [];
    public List<string> Selected { get; set; } = ["Priority", "Quiet"];
    public bool Auto { get; set; }
    public bool Restore { get; set; } = true;
    public string Power { get; set; } = "High performance";
    public string Priority { get; set; } = "AboveNormal";
    public static string[] Profiles => ["Balanced", "Competitive", "Maximum FPS", "Custom"];
    public void Choose(string name)
    {
        Selected = name switch
        {
            "Balanced" => ["Priority", "Quiet"],
            "Competitive" => ["Priority", "Power", "Quiet", "Animation"],
            "Maximum FPS" => ["Priority", "Power", "Quiet", "Animation", "Menus", "Tray"],
            "Custom" => Selected,
            _ => throw new InvalidDataException("Unknown performance profile.")
        };
        Profile = name;
        if (name != "Custom")
        {
            Power = "High performance";
            Priority = "AboveNormal";
        }
    }
    public void Validate()
    {
        if (!Profiles.Contains(Profile) || Selected == null || Paths == null || Paths.Count > 100 ||
            string.IsNullOrWhiteSpace(Target) || Paths.Any(x => string.IsNullOrWhiteSpace(x)) ||
            Priority is not ("AboveNormal" or "Normal") || string.IsNullOrWhiteSpace(Power))
            throw new InvalidDataException("Invalid game settings.");
    }
}

public static class Gaming
{
    public static bool Roblox(string name) => name.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Windows10Universal", StringComparison.OrdinalIgnoreCase);
    public static string? FindPlayer(string versions)
    {
        if (!Directory.Exists(versions))
            return null;
        return Directory.EnumerateDirectories(versions)
            .Select(dir => new FileInfo(Path.Combine(dir, "RobloxPlayerBeta.exe")))
            .Where(f => f.Exists).OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()?.FullName;
    }
    public static string Page(string page) => page is "FPS Optimization" or "Network Optimization" ? "Tweaks" : page;
    public static bool Temporary(string key) => key is "Power" or "Animation" or "Menus" or "Quiet" or "Tray" || key.StartsWith("Priority/");
    public static double? Jitter(IEnumerable<double?> series)
    {
        double? previous = null;
        double total = 0;
        int count = 0;
        foreach (var current in series)
        {
            if (previous.HasValue && current.HasValue)
            {
                total += Math.Abs(previous.Value - current.Value);
                count++;
            }
            previous = current;
        }
        return count > 0 ? total / count : null;
    }
}
public sealed class NavigationState
{
    long generation;
    public long Version => generation;
    public void Enter() => generation++;
    public bool Current(long stamp) => stamp == generation;
}

public static class Traffic
{
    public static double? Mbps(long previous, long current, long milliseconds) =>
        milliseconds <= 0 || previous < 0 || current < previous ? null : (current - previous) * .008 / milliseconds;

    public static bool LoadedDelay(IEnumerable<(double Mbps, double Latency)> measurements)
    {
        var ordered = measurements.OrderBy(x => x.Mbps).ToArray();
        if (ordered.Length < 8)
            return false;
        int n = ordered.Length / 4;
        var light = ordered.Take(n).ToArray();
        var heavy = ordered.TakeLast(n).ToArray();
        return heavy.Min(x => x.Mbps) >= light.Max(x => x.Mbps) + 2 &&
               heavy.Average(x => x.Latency) >= light.Average(x => x.Latency) + 25;
    }
}
