using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Shapes;
using Microsoft.Win32;
using static Flared.App;
namespace Flared;

public partial class Shell
{
    static readonly Dictionary<string, string> colors = new() { ["Indigo"] = "#7865FF", ["Purple"] = "#A855F7", ["Blue"] = "#378CFF", ["Red"] = "#FF5263", ["Emerald"] = "#26C88D", ["Orange"] = "#FF924D", ["Pink"] = "#ED73BB" };
    static Brush Contrast(string hex)
    {
        var c = Paint(hex).Color;
        return c.ScR * .2126 + c.ScG * .7152 + c.ScB * .0722 > .179 ? Brushes.Black : Brushes.White;
    }
    static Theme ArcticWhite() => new() { Background = "#F5F7FC", Text = "#172039", Border = "#C9D2E3", Card = "#FFFFFF", Accent = "#6042D9" };
    void ApplyTheme(Theme? preview = null)
    {
        var t = preview ?? S.Theme;
        t.Validate();
        var r = Application.Current.Resources;
        bool light = Contrast(t.Background) == Brushes.Black;
        r["Base"] = Paint(t.Background);
        r["Panel"] = Paint(t.Card);
        r["Edge"] = Paint(t.Border);
        r["Ink"] = Paint(t.Text);
        r["Quiet"] = Paint(light ? "#52607A" : "#A6B0C7");
        r["Side"] = Paint(light ? "#E9EEF7" : t.Background == "#000000" ? "#070707" : "#101526");
        var accent = Paint(t.Accent);
        if (Animate && r["Accent"] is SolidColorBrush old && old.Color != accent.Color)
            accent.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(old.Color, accent.Color, TimeSpan.FromMilliseconds(145 / S.Speed)));
        r["Accent"] = accent;
        var tint = Paint(t.Accent).Color;
        // Keep input surfaces distinct from cards in every palette.
        var panel = Paint(t.Card).Color;
        SolidColorBrush Mix(Color other, double portion) => new(Color.FromRgb(
            (byte)(panel.R + (other.R - panel.R) * portion),
            (byte)(panel.G + (other.G - panel.G) * portion),
            (byte)(panel.B + (other.B - panel.B) * portion)));
        r["FieldSurface"] = Mix(tint, light ? .045 : .075);
        r["FieldEdge"] = Mix(Paint(t.Text).Color, light ? .21 : .19);
        r["AccentWash"] = new SolidColorBrush(Color.FromArgb(43, tint.R, tint.G, tint.B));
        r["AccentLine"] = new SolidColorBrush(Color.FromArgb(145, tint.R, tint.G, tint.B));
        var ink = Paint(t.Text).Color;
        r["AccentText"] = new SolidColorBrush(Color.FromRgb((byte)((tint.R + ink.R) / 2), (byte)((tint.G + ink.G) / 2), (byte)((tint.B + ink.B) / 2)));
        r["AccentInk"] = Contrast(t.Accent);
        r["Secondary"] = Paint(t.Secondary);
        FontSize = t.Font;
        main.LayoutTransform = new ScaleTransform(t.Scale, t.Scale);
    }
    TextBox ColorField(string value, Action<string> set) => Edit(value, v =>
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(v, "^#[a-fA-F0-9]{6}$"))
            throw new InvalidDataException("Use #RRGGBB.");
        var prior = S.Theme with
        {
        };
        set(v);
        try
        {
            S.Theme.Validate();
        }
        catch { S.Theme = prior; RefreshCurrent(); throw; }
        ApplyTheme();
        BackgroundArt();
    }, "HEX #RRGGBB", 110);
    FrameworkElement Swatches() => Palette(S.Theme.Accent, hex => { S.Theme.Accent = hex; ApplyTheme(); BackgroundArt(); Save(); });
    FrameworkElement Appearance()
    {
        string[] names = ["Midnight Purple", "Ocean Blue", "Emerald Green", "Crimson Red", "Sakura Pink", "Sunset Orange", "AMOLED Black", "Arctic White", "Custom Theme"];
        var options = Row();
        void Change(Theme t)
        {
            S.Theme = t;
            ApplyTheme();
            BackgroundArt();
            Save();
            Navigate("Appearance");
        }
        foreach (var name in names)
            options.Children.Add(Btn(name, () => Change(name switch
            {
                "Arctic White" => ArcticWhite(),
                "AMOLED Black" => new() { Background = "#000000", Card = "#0A0A0C", Border = "#28282B" },
                "Custom Theme" => S.Theme,
                _ => new() { Accent = colors.Values.ElementAt(new[] { 0, 2, 4, 3, 6, 5 }[Array.IndexOf(names, name)]) }
            })));
        var t = S.Theme;
        void Layout()
        {
            ApplyTheme();
            RefreshCurrent();
        }
        return Stack(Card(options, Swatches()), GridOf(Narrow ? 1 : 2, Card(TitleOf("Custom palette"),
            Pair(Text("Secondary"), ColorField(t.Secondary, v => t.Secondary = v)), Pair(Text("Background"), ColorField(t.Background, v => t.Background = v)),
            Pair(Text("Card"), ColorField(t.Card, v => t.Card = v)), Pair(Text("Border"), ColorField(t.Border, v => t.Border = v)), Pair(Text("Text"), ColorField(t.Text, v => t.Text = v)),
            Range("Glow", t.Glow, 0, 1, .01, n => { t.Glow = n; BackgroundArt(); }), Row(Btn("Import theme", () => Open(f => Change(Store.Read<Theme>(f, x => x.Validate())))), Btn("Export theme", () => Export("theme", f => Store.Save(f, t))))),
            Card(TitleOf("Layout"), Range("UI scale", t.Scale, .8, 1.25, .05, v => { t.Scale = v; ApplyTheme(); }), Range("Sidebar", t.Width, 200, 320, 1, v => { t.Width = v; if (!collapsed) side.Width = v; }),
            Range("Font size", t.Font, 12, 18, 1, v => FontSize = t.Font = v), Range("Corner radius", t.Radius, 0, 24, 1, v => t.Radius = v), Toggle("Compact spacing", t.Compact, v => { t.Compact = v; Layout(); }), Btn("Apply layout", Layout))));
    }
    FrameworkElement Backdrops() => Stack(Card(TitleOf("Workspace backdrop"),
        Row(Btn("Choose wallpaper", () => Open(f => { S.Wallpaper = f; BackgroundArt(); Save(); }, "Images|*.png;*.jpg;*.jpeg;*.bmp")), Btn("Restore background", () => { S.Wallpaper = ""; S.Gradient = S.Particles = false; S.Opacity = .22; S.Brightness = .8; S.Blur = 3; BackgroundArt(); Save(); Navigate("Backgrounds"); })),
        Toggle("Animated gradient", S.Gradient, v => { S.Gradient = v; BackgroundArt(); }), Toggle("Floating particles", S.Particles, v => { S.Particles = v; BackgroundArt(); })),
        GridOf(Narrow ? 1 : 2, Card(Range("Opacity", S.Opacity, 0, 1, .01, n => { S.Opacity = n; BackgroundArt(); }), Range("Brightness", S.Brightness, 0, 1, .01, n => { S.Brightness = n; BackgroundArt(); }), Range("Blur", S.Blur, 0, 40, 1, n => { S.Blur = n; BackgroundArt(); })),
        Card(Range("Density", S.Density, 0, 100, 1, n => { S.Density = n; BackgroundArt(); }), Range("Particle speed", S.Drift, .1, 4, .1, n => { S.Drift = n; BackgroundArt(); }))));
    BitmapImage? wallpaper;
    void BackgroundArt()
    {
        wall.Children.Clear();
        wall.ClipToBounds = true;
        if (WindowState == WindowState.Minimized)
            return;
        try
        {
            if (S.Wallpaper.Length > 0 && System.IO.Path.IsPathFullyQualified(S.Wallpaper) && !new Uri(S.Wallpaper).IsUnc && File.Exists(S.Wallpaper))
            {
                if (wallpaper?.UriSource.LocalPath != S.Wallpaper)
                {
                    wallpaper = new();
                    wallpaper.BeginInit();
                    wallpaper.CacheOption = BitmapCacheOption.OnLoad;
                    wallpaper.DecodePixelWidth = 1920;
                    wallpaper.UriSource = new(S.Wallpaper);
                    wallpaper.EndInit();
                    wallpaper.Freeze();
                }
                wall.Children.Add(new Image { Source = wallpaper, Stretch = Stretch.UniformToFill, Opacity = S.Opacity * S.Brightness * .65, Effect = new BlurEffect { Radius = S.Blur } });
            }
        }
        catch (Exception e) { S.Wallpaper = ""; wallpaper = null; Log(e); }
        var glow = new RadialGradientBrush(Paint(S.Theme.Secondary).Color, Colors.Transparent)
        {
            Center = new(.75, .32),
            GradientOrigin = new(.75, .32),
            RadiusX = .68,
            RadiusY = .68
        };
        var glowMove = new TranslateTransform();
        var glowLayer = new Border
        {
            Background = glow,
            Opacity = S.Gradient ? S.Opacity * .6 : S.Theme.Glow * .4,
            Margin = new(-120),
            RenderTransform = glowMove
        };
        wall.Children.Add(glowLayer);
        if (S.Gradient)
        {
            Drift(glowLayer, glowMove, TranslateTransform.XProperty, 95, -115, 11000);
            Drift(glowLayer, glowMove, TranslateTransform.YProperty, -80, 96, 9000);
        }
        if (!S.Particles)
            return;
        var canvas = new Canvas();
        wall.Children.Add(canvas);
        var random = new Random(44);
        for (int i = 0; i < S.Density; i++)
        {
            var move = new TranslateTransform();
            var size = random.Next(2, 5);
            var ember = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = BrushOf(i % 3 == 0 ? "Secondary" : "AccentText"),
                Opacity = .32,
                RenderTransform = move
            };
            canvas.Children.Add(ember);
            var x = random.NextDouble();
            var y = random.NextDouble();
            canvas.SizeChanged += (_, _) =>
            {
                Canvas.SetLeft(ember, x * canvas.ActualWidth);
                Canvas.SetTop(ember, y * canvas.ActualHeight);
            };
            double span = random.Next(5000, 14000) / S.Drift;
            Drift(ember, move, TranslateTransform.YProperty, random.Next(20, 95), -random.Next(30, 130), span);
            Drift(ember, move, TranslateTransform.XProperty, -16, random.Next(6, 42), span * 1.2);
            Drift(ember, ember, OpacityProperty, .1, .48, span * .45);
        }
    }
    FrameworkElement Preferences()
    {
        void Restore(Settings s)
        {
            if (!Confirm("Replace preferences and presets, then close Flared? Windows startup registration is unchanged."))
                return;
            if (busy || restoringExit) { Notify("Finish system changes before restoring a backup.", "Error"); return; }
            s.Game.Auto = false;
            s.Discord = false;
            Stop();
            write.Stop();
            Store.Save(FileAt("settings.json"), s);
            restored = true;
            Close();
        }
        var primary = Card(TitleOf("General"), Startup(),
            Toggle("Hide from taskbar when minimized", S.Tray, v => S.Tray = v),
            Toggle("Always on top", S.Top, v => Topmost = S.Top = v),
            Toggle("Notification sounds", S.Sound, v => S.Sound = v),
            Pair(Text("Startup page"), Choose(Pages, S.First, v => S.First = v, "Startup page")),
            Pair(Text("Default preset"), Choose(S.Profiles.Select(x => x.Name).Prepend("Last used"),
                S.DefaultPreset == "" ? "Last used" : S.DefaultPreset, v => S.DefaultPreset = v == "Last used" ? "" : v, "Default preset")));
        var backups = Card(TitleOf("Preferences"), Row(Btn("Setup", Setup),
            Btn("Back up", () => Export("Flared", f => Store.Save(f, S))),
            Btn("Restore", () => Open(f => Restore(Store.Read<Settings>(f, v => v.Validate())))),
            Btn("Reset settings", () => Restore(new() { Profiles = S.Profiles, Selected = S.Selected }))));
        return Stack(primary, OverlayOptions(), backups);
    }
    bool restored;
}
