using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace Flared;

public partial class Shell
{
    const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static bool StartsWithWindows()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunPath);
        return key?.GetValue("Flared") != null;
    }
    static void RegisterStartup(bool on)
    {
        using var run = Registry.CurrentUser.CreateSubKey(RunPath);
        if (on)
            run.SetValue("Flared", "\"" + Environment.ProcessPath + "\"");
        else
            run.DeleteValue("Flared", false);
    }
    CheckBox Startup() => Toggle("Start with Windows", StartsWithWindows(), RegisterStartup);

    FrameworkElement Palette(string initial, Action<string> select)
    {
        var buttons = Row();
        var rings = new Dictionary<string, Border>();
        var field = new TextBox { Width = 108, Text = initial, MaxLength = 7, ToolTip = "HEX color, #RRGGBB" };
        AutomationProperties.SetName(field, "Custom accent HEX");
        var custom = Pair(Hint("Custom HEX"), field);
        string selected = initial;
        void Highlight()
        {
            foreach (var (hex, ring) in rings)
                ring.BorderBrush = string.Equals(hex, selected, StringComparison.OrdinalIgnoreCase) ? BrushOf("Ink") : Brushes.Transparent;
        }
        void Pick(string hex)
        {
            if (Interactive && rings.TryGetValue(hex, out var chosen))
                Enter(chosen, 165, 0, 0, 0, .74);
            selected = hex;
            Highlight();
            select(hex);
        }
        foreach (var (name, hex) in colors)
        {
            var chip = new Ellipse { Width = 21, Height = 21, Fill = Paint(hex) };
            var ring = new Border { Child = chip, BorderThickness = new(1.5), CornerRadius = new(16), Padding = new(2) };
            rings[hex] = ring;
            var b = Btn("", () => { custom.Visibility = Visibility.Collapsed; field.Text = hex; Pick(hex); });
            b.Content = ring;
            b.ToolTip = name;
            b.Margin = new(0);
            b.Padding = new(0);
            b.Background = b.BorderBrush = Brushes.Transparent;
            AutomationProperties.SetName(b, name);
            buttons.Children.Add(b);
        }
        var edit = Btn("\uE790", () =>
        {
            custom.Visibility = custom.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            if (custom.Visibility == Visibility.Visible)
            {
                field.Focus();
                field.SelectAll();
            }
        });
        edit.Padding = new(6);
        edit.FontFamily = new("Segoe Fluent Icons");
        edit.ToolTip = "Custom HEX";
        AutomationProperties.SetName(edit, "Enter custom HEX");
        buttons.Children.Add(edit);
        custom.Visibility = rings.ContainsKey(initial) ? Visibility.Collapsed : Visibility.Visible;
        field.TextChanged += (_, _) =>
        {
            bool valid = System.Text.RegularExpressions.Regex.IsMatch(field.Text, "^#[a-fA-F0-9]{6}$");
            field.BorderBrush = valid ? BrushOf("Edge") : Paint("#FF5263");
            if (valid)
                Pick(field.Text);
        };
        field.LostKeyboardFocus += (_, _) => field.Text = selected;
        Highlight();
        return Stack(Pair(Text("Accent color", 14, "Ink", true), buttons), custom);
    }

    void Setup()
    {
        Stop();
        bool initialSetup = !S.Setup;
        bool initialRun = StartsWithWindows();
        var draft = S with
        {
            Theme = S.Theme with
            {
            }
        };
        var startup = new CheckBox { Content = "Start with Windows", IsChecked = initialRun };
        WireSwitch(startup);
        CheckBox Option(string title, bool value, Action<bool> change)
        {
            var box = new CheckBox { Content = title, IsChecked = value };
            WireSwitch(box);
            box.Click += (_, _) => change(box.IsChecked == true);
            return box;
        }
        var extras = Stack(
            Option("Hide from taskbar when minimized", draft.Tray, v => draft.Tray = v),
            Option("Enable animations", draft.Motion, v => draft.Motion = v),
            Option("Background particles", draft.Particles, v => draft.Particles = v),
            Option("Discord Rich Presence", draft.Discord, v => draft.Discord = v));
        if (!string.IsNullOrEmpty(Connectivity))
            extras.Children.Add(Hint(Connectivity));
        extras.Visibility = Visibility.Collapsed;

        var color = Palette(draft.Theme.Accent, hex =>
        {
            draft.Theme.Accent = hex;
            ApplyTheme(draft.Theme);
        });
        void Done(bool accept)
        {
            if (accept)
            {
                if (initialRun != startup.IsChecked)
                    RegisterStartup(startup.IsChecked == true);
                S.Theme = draft.Theme;
                S.Tray = draft.Tray;
                S.Motion = draft.Motion;
                S.Particles = draft.Particles;
                S.Discord = draft.Discord;
                nextCheck = nextPresence = 0;
                if (!S.Discord)
                    Presence();
            }
            S.Setup = true;
            Persist();
            CloseModal();
            BackgroundArt();
            if (!initialSetup) RefreshCurrent();
            else Navigate(S.First);
        }
        var more = new Button { Content = "More options", Name = "SetupMore" };
        WireButton(more);
        more.Click += (_, _) =>
        {
            bool expand = extras.Visibility != Visibility.Visible || !extras.IsHitTestVisible;
            Reveal(extras, expand);
            more.Content = expand ? "Fewer options" : "More options";

        };
        more.Background = more.BorderBrush = Brushes.Transparent;
        more.Foreground = BrushOf("Quiet");
        more.Padding = new(2, 6, 2, 6);
        more.HorizontalAlignment = HorizontalAlignment.Left;
        var logo = Logo(36);
        logo.HorizontalAlignment = HorizontalAlignment.Left;
        logo.Margin = new(0, 0, 0, 9);
        var sub = Hint("Make it yours. You can change these settings at any time.");
        sub.Margin = new(3, 3, 3, 12);
        var notice = Hint(Distribution.Repository == "" ? "Update checks are enabled. No release repository is configured." : "Flared checks GitHub for updates automatically. Installation requires approval.");
        var actions = Pair(more, Row(Btn("Skip", () => Done(false)), Btn("Let’s Go", () => Done(true), true)));
        actions.Margin = new(0, 11, 0, 0);
        var panel = Card(logo, Text("Welcome to Flared V2", 21, "Ink", true), sub, color, startup, extras, notice, actions);
        panel.Width = 464;
        panel.Padding = new(22, 20, 22, 17);
        panel.CornerRadius = new(15);
        panel.VerticalAlignment = VerticalAlignment.Center;
        var scroll = Scroll(panel);
        scroll.VerticalAlignment = VerticalAlignment.Center;
        resetPreview = () => ApplyTheme();
        ShowModal(scroll);
        if (Transitions)
        {
            Enter(logo, 270, 8, 50, 0, .72);
            Enter(color, 215, 7, 80);
            Enter(startup, 210, 7, 105);
            Enter(actions, 200, 7, 125);
        }
    }
    Action? resetPreview;
}
