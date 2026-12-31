using System.IO;
using System.ComponentModel;
using System.Windows.Media;
using System.Text.RegularExpressions;
namespace Flared;

public record Theme
{
    public string Accent { get; set; } = "#7865FF";
    public string Secondary { get; set; } = "#A855F7";
    public string Background { get; set; } = "#0B0F1E";
    public string Card { get; set; } = "#151C2E";
    public string Border { get; set; } = "#30394F";
    public string Text { get; set; } = "#F1F3FF";
    public double Radius { get; set; } = 9;
    public double Scale { get; set; } = 1;
    public double Font { get; set; } = 14;
    public double Width { get; set; } = 232;
    public double Glow { get; set; } = .12;
    public bool Compact
    {
        get; set;
    }
    public void Validate()
    {
        foreach (var hex in new[] { Accent, Secondary, Background, Card, Border, Text })
            if (!Regex.IsMatch(hex, "^#[0-9a-fA-F]{6}$"))
                throw new InvalidDataException("Use #RRGGBB.");
        static double Luma(string hex)
        {
            var c = (Color)ColorConverter.ConvertFromString(hex);
            return c.ScR * .2126 + c.ScG * .7152 + c.ScB * .0722;
        }
        foreach (var surface in new[] { Card, Background })
        {
            var a = Luma(surface);
            var b = Luma(Text);
            if ((Math.Max(a, b) + .05) / (Math.Min(a, b) + .05) < 4.5)
                throw new InvalidDataException("Increase text contrast for this theme.");
        }
        if (Scale is < .8 or > 1.25 || Font is < 12 or > 18 || Width is < 200 or > 320 || Radius is < 0 or > 24 || Glow is < 0 or > 1)
            throw new InvalidDataException();
    }
}
public record Settings
{
    public GameOptions Game { get; set; } = new();
    public List<Profile> Profiles { get; set; } = Profile.Defaults();
    public string Selected { get; set; } = "Fast"; public string DefaultPreset { get; set; } = "";
    public Profile Current => Profiles.First(p => p.Name == Selected);
    public Theme Theme { get; set; } = new();
    public bool Setup
    {
        get; set;
    }
    public string Emergency { get; set; } = "F12"; public string OverlayKey { get; set; } = "F9"; public string First { get; set; } = "Home";
    // Older builds serialized Tray=true even when the user never opened the option.
    [System.Text.Json.Serialization.JsonPropertyName("MinimizeToTray")]
    public bool Tray { get; set; }
    public bool CompactNavigation { get; set; }
    public bool Top
    {
        get; set;
    }
    public bool Motion { get; set; } = true;
    public bool Intro { get; set; } = true;
    public bool Transitions { get; set; } = true;
    public bool Interactions { get; set; } = true;
    public bool GraphMotion { get; set; } = true;
    public bool Ambient { get; set; } = true;
    public bool Ripples { get; set; } = true;
    public bool Reduced
    {
        get; set;
    }
    public bool Particles
    {
        get; set;
    }
    public bool Gradient
    {
        get; set;
    }
    public string Wallpaper { get; set; } = "";
    public double Speed { get; set; } = 1; public double Opacity { get; set; } = .22; public double Blur { get; set; } = 3; public double Brightness { get; set; } = .8; public double Density { get; set; } = 20; public double Drift { get; set; } = 1;
    public bool Beta
    {
        get; set;
    }
    public DateTime Later
    {
        get; set;
    }
    public bool Discord
    {
        get; set;
    }
    public bool Sound
    {
        get; set;
    }
    public List<string> Muted { get; set; } = [];
    public Dictionary<string, string> Sounds { get; set; } = [];
    public int Toast { get; set; } = 3; public int Refresh { get; set; } = 2;
    public double Alpha { get; set; } = .9; public double X { get; set; } = 40; public double Y { get; set; } = 40; public double W { get; set; } = 260; public double H { get; set; } = 350;
    public bool Through
    {
        get; set;
    }
    public bool Locked
    {
        get; set;
    }
    public string OverlayColor { get; set; } = "#A694FF";
    public List<string> Metrics { get; set; } = ["Status", "Preset", "Actual CPS", "Clicks", "CPU", "Ping"];
    public string Host { get; set; } = "1.1.1.1";
    public void Validate()
    {
        Theme.Validate();
        Game.Validate();
        if (Host == null || Wallpaper == null || First == null || DefaultPreset == null || Refresh is < 1 or > 60 || Toast is < 1 or > 30 || Speed is < .5 or > 2 || Density is < 0 or > 100 || Drift is < .1 or > 4 ||
            Opacity is < 0 or > 1 || Blur is < 0 or > 40 || Brightness is < 0 or > 1 || Alpha is < .2 or > 1 || W < 120 || H < 60 ||
            !Regex.IsMatch(OverlayColor, "^#[0-9a-fA-F]{6}$") || Profiles.Count is 0 or > 100 || Profiles.Select(p => p.Name).Distinct().Count() != Profiles.Count ||
            string.IsNullOrEmpty(Emergency) || Sounds == null || Muted == null || Metrics == null)
            throw new InvalidDataException("Invalid settings.");
        if (DefaultPreset.Length > 0 && !Profiles.Any(p => p.Name == DefaultPreset))
            DefaultPreset = "";
        _ = Current;
        foreach (var p in Profiles)
        {
            p.Validate();
            NativeOutput.Parse(p.Key);
            var keys = new[] { p.Activate, p.Primary, p.Secondary, Emergency, OverlayKey }.Concat(Profiles.Select(x => x.Switch)).ToArray();
            Bindings.Check(keys);
            if (keys.Except([Emergency]).Any(k => k.Split('+').Last() == "F12") || new[] { p.Activate, p.Primary, p.Secondary, OverlayKey }.Any(string.IsNullOrEmpty))
                throw new InvalidDataException("Activation keys are required. F12 is reserved.");
            foreach (var k in keys.Where(k => k != ""))
            {
                var key = Regex.Replace(k, "^(Ctrl\\+)?(Alt\\+)?(Shift\\+)?", "");
                if (key is not ("BackMouse" or "ForwardMouse"))
                    NativeOutput.Parse(key);
            }
        }
    }
}
public class MainViewModel(Settings settings) : INotifyPropertyChanged
{
    public Settings Config { get; } = settings;
    public Engine Engine { get; } = new();
    public Profile Current => Config.Current;
    public string Status => Engine.Running ? "Clicking" : "Idle";
    public string Summary => $"{Current.Name}    /    {Current.Output}    /    {Current.Rate.Cps:0.##} CPS";
    public string Page { get; set; } = settings.First;
    public event PropertyChangedEventHandler? PropertyChanged;
    public void Refresh() => PropertyChanged?.Invoke(this, new(null));
}
