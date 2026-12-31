using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Automation;
namespace Flared;

public partial class Shell
{
    Border Divider()
    {
        var line = new Border { Height = 1, Margin = new(2, 5, 2, 5) };
        line.SetResourceReference(Border.BackgroundProperty, "Edge");
        return line;
    }
    TextBlock SectionLabel(string label)
    {
        var title = Text(label, 12, "Quiet", true);
        title.Margin = new(6, 17, 6, 6);
        return title;
    }
    static Ellipse Signal() => new() { Width = 9, Height = 9, Margin = new(6, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
    readonly Ellipse traySignal = Signal();

    FrameworkElement WelcomeBanner()
    {
        var heading = Text("Welcome to ", 26, "Ink", true);
        var mark = new Run("Flared V2");
        mark.SetResourceReference(ForegroundProperty, "AccentText");
        heading.Inlines.Add(mark);
        var caption = Stack(heading, Text("Precision. Performance. Control.", 15, "Quiet"));
        caption.VerticalAlignment = VerticalAlignment.Center;
        caption.Margin = new(24, 16, 10, 16);
        var change = Btn("Change backdrop", () => Navigate("Backgrounds"));
        change.HorizontalAlignment = HorizontalAlignment.Right;
        change.VerticalAlignment = VerticalAlignment.Top;
        change.Padding = new(11, 6, 11, 6);
        change.Margin = new(12);
        change.FontSize = 12;
        var bannerArt = new Grid { MinHeight = Narrow ? 158 : 146 };
        if (wallpaper != null && S.Wallpaper != "")
            bannerArt.Children.Add(new Image { Source = wallpaper, Stretch = Stretch.UniformToFill, Opacity = S.Opacity * S.Brightness * .55, Height = 146 });
        var seal = new System.Windows.Shapes.Path
        {
            Data = Flame,
            Width = 180,
            Height = 202,
            Stretch = Stretch.Uniform,
            Opacity = .13,
            Margin = new(0, -22, 26, -46),
            HorizontalAlignment = HorizontalAlignment.Right,
            Fill = BrushOf("Accent")
        };
        var floatUp = new TranslateTransform();
        seal.RenderTransform = floatUp;
        Drift(seal, floatUp, TranslateTransform.YProperty, 3, -8, 3400);
        Drift(seal, seal, OpacityProperty, .11, .21, 2750);
        bannerArt.Children.Add(seal);
        if (!Narrow)
        {
            var word = Text("Flared V2", 78, "Ink", true);
            word.Opacity = .075;
            word.HorizontalAlignment = HorizontalAlignment.Right;
            word.Margin = new(0, 0, 145, 0);
            bannerArt.Children.Add(word);
        }
        else
            caption.Margin = new(16, 45, 16, 12);
        bannerArt.Children.Add(caption);
        bannerArt.Children.Add(change);
        var frame = Card();
        frame.Padding = new(0);
        frame.Child = bannerArt;
        var edge = Paint(S.Theme.Card).Color;
        var accent = Paint(S.Theme.Accent).Color;
        frame.Background = new LinearGradientBrush(edge, Color.FromArgb(40, accent.R, accent.G, accent.B), 8);
        bannerArt.SizeChanged += (_, _) => bannerArt.Clip = new RectangleGeometry(new Rect(bannerArt.RenderSize), S.Theme.Radius, S.Theme.Radius);
        return frame;
    }
    FrameworkElement Home()
    {
        var quick = GridOf(Narrow ? 1 : 2);
        (string page, string description)[] destinations = [
            ("Auto Clicker","Set speed, Click Duty Cycle and limits"),
            ("Game Mode","Review power and priority settings"),
            ("Presets","Save and switch click profiles"),
            ("Hotkeys","Edit activation and emergency keys"),
            ("Performance Monitor","Inspect resource usage over time"),
            ("Tweaks","Review system and network settings")
        ];
        foreach (var (page, description) in destinations)
        {
            var button = Btn("", () => Navigate(page));
            AutomationProperties.SetName(button, page);
            button.Padding = new(15, 11, 12, 11);
            button.Margin = new(5);
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            var icon = Symbol(page, 20);
            icon.Margin = new(0);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            ColorIcon(icon, "AccentText");
            var tile = new Border { Width = 40, Height = 40, CornerRadius = new(8), Child = icon, Margin = new(0, 0, 11, 0), VerticalAlignment = VerticalAlignment.Center };
            tile.SetResourceReference(Border.BackgroundProperty, "AccentWash");
            var arrow = Glyph("\uE76C");
            arrow.Margin = new(4, 0, 0, 0);
            arrow.FontSize = 11;
            arrow.SetResourceReference(ForegroundProperty, "Quiet");
            var label = Text(page, 15, "Ink", true);
            label.Margin = new(3, 1, 3, 1);
            var sub = Hint(description);
            sub.Margin = new(3, 1, 3, 1);
            DockPanel.SetDock(tile, Dock.Left);
            DockPanel.SetDock(arrow, Dock.Right);
            button.Content = Add(new DockPanel(), tile, arrow, Stack(label, sub));
            quick.Children.Add(button);
            LiftAction(button, tile, arrow);
            if (Transitions)
                Enter(button, 245, 13, 24 * quick.Children.Count, 0, .975);
        }
        var dot = Signal();
        var session = Text("");
        var timing = Text("");
        var machine = Text("");
        DockPanel StatusRow(UIElement icon, string name, TextBlock value)
        {
            var key = Text(name, 13, "Ink", true);
            key.Width = 115;
            var label = Row(icon, key);
            DockPanel.SetDock(label, Dock.Left);
            return Add(new DockPanel(), label, value);
        }
        var status = Card(StatusRow(dot, "Auto Clicker", session), Divider(),
            StatusRow(Glyph("\uE916"), "Timing", timing), Divider(),
            StatusRow(Glyph("\uE9D9"), "System", machine));
        status.Padding = new(17, 9, 17, 9);
        refresh = () =>
        {
            var p = E.Running ? running! : P;
            dot.Fill = traySignal.Fill;
            session.Text = $"{vm.Status}     ·     {p.Name}     ·     {p.Activate}     ·     {E.Clicks:N0} clicks";
            timing.Text = $"{p.Rate.Cps:0.##} target CPS     ·     {E.Actual} measured CPS     ·     {p.Rate.Duty}% CDC";
            machine.Text = $"Game Mode {GameStatus}     ·     CPU {Metric("CPU")}     ·     GPU {Metric("GPU")}     ·     RAM {Metric("RAM")}     ·     Ping {Metric("Ping")}";
        };
        if (Transitions)
            Enter(status, 240, 10, 140);
        return Stack(WelcomeBanner(), SectionLabel("QUICK ACTIONS"), quick, SectionLabel("SYSTEM STATUS"), status);
    }
}
