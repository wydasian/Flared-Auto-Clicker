using System.Text.Json;
using System.Text.RegularExpressions;
namespace Flared;

public record Timing(double Cps = 20, double Duty = 50)
{
    public double Period => 1000 / Cps;
    public double Down => Period * Duty / 100;
    public double Up => Period - Down;
    public void Validate()
    {
        if (Cps is not (>= 1 and <= 1000) || Duty is not (>= .01 and <= 99))
            throw new InvalidDataException("Check rate and duty cycle.");
    }
}
public record Profile
{
    public string Name { get; set; } = "Custom";
    public Timing Left { get; set; } = new();
    public Timing Right { get; set; } = new();
    public string Output { get; set; } = "Left";
    public string Key { get; set; } = "Space";
    public bool Hold
    {
        get; set;
    }
    public bool Double
    {
        get; set;
    }
    public double Delay { get; set; } = 80;
    public bool Vary
    {
        get; set;
    }
    public double Variation { get; set; } = 5;
    public string Limit { get; set; } = "Unlimited";
    public int Amount { get; set; } = 100;
    public string Precision { get; set; } = "Balanced";
    public string Associate { get; set; } = "";
    public bool Favorite
    {
        get; set;
    }
    public string Color { get; set; } = "#7865FF";
    public string Symbol { get; set; } = "◆";
    public string Activate { get; set; } = "F6";
    public string Primary { get; set; } = "F7";
    public string Secondary { get; set; } = "F8";
    public string Switch { get; set; } = "";
    public Timing Rate => Output == "Right" ? Right : Left;
    public double Seconds => Limit switch { "Seconds" => Amount, "Minutes" => Amount * 60d, "Hours" => Amount * 3600d, _ => 0 };
    // Windows returns the process name without its executable suffix. Never use partial matches.
    static string Entry(string app)
    {
        app = app.Trim();
        return app.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? app[..^4] : app;
    }
    public bool MatchesApp(string process) => process.Length > 0 && Entry(Associate).Equals(process, StringComparison.OrdinalIgnoreCase);
    public void Validate()
    {
        Left.Validate();
        Right.Validate();
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 60 || !Regex.IsMatch(Color, "^#[a-fA-F0-9]{6}$") ||
            Amount is < 1 or > 100000000 || Delay is not (>= 1 and <= 2000) || Variation is not (>= 0 and <= 50) ||
            Output is not ("Left" or "Right" or "Middle" or "Keyboard") ||
            Limit is not ("Unlimited" or "Clicks" or "Seconds" or "Minutes" or "Hours") || Precision is not ("Eco" or "Balanced" or "High accuracy") || Associate == null || Symbol == null)
            throw new InvalidDataException("Invalid preset.");
    }
    public static List<Profile> Defaults() => [new() { Name = "Standard", Left = new(10), Right = new(10) }, new() { Name = "Fast" }, new() { Name = "Rapid", Left = new(30), Right = new(30) }, new()];
}
public static class Bindings
{
    public static void Check(IEnumerable<string> keys)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in keys.Where(k => k != ""))
            if (!seen.Add(string.Join("+", key.Split('+', StringSplitOptions.TrimEntries).Order(StringComparer.OrdinalIgnoreCase))))
                throw new InvalidDataException("Hotkey conflict: " + key);
    }
}
public static class Store
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true, IgnoreReadOnlyProperties = true };
    public static T Read<T>(string file, Action<T> validate)
    {
        if (new FileInfo(file).Length > 16000000)
            throw new InvalidDataException("File too large.");
        var item = JsonSerializer.Deserialize<T>(File.ReadAllBytes(file), Options) ?? throw new InvalidDataException();
        validate(item);
        return item;
    }
    public static T Recover<T>(string file, Action<T> validate, Func<T> fallback, Action<Exception> log)
    {
        foreach (var path in new[] { file, file + ".bak" })
            if (File.Exists(path))
                try
                {
                    return Read(path, validate);
                }
                catch (Exception e) { log(e); if (path == file) File.Move(path, file + ".bad-" + DateTime.UtcNow.Ticks); }
        return fallback();
    }
    public static void Save<T>(string path, T value)
    {
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            using (var stream = File.Create(temp))
            {
                JsonSerializer.Serialize(stream, value, Options);
                stream.Flush(true);
            }
            if (File.Exists(path))
                File.Replace(temp, path, path + ".bak");
            else
                File.Move(temp, path);
        }
        finally { File.Delete(temp); }
    }
}
