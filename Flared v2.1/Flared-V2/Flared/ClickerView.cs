using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Flared;

public partial class Shell
{
    bool interval;
    string rateUnit = "Per second", mouseButton = "Left", limitUnit = "Clicks";

    // One moving selection surface per strip. Changing an option keeps focus on its button.
    FrameworkElement Segments(string name, string[] labels, string current, Action<string> select)
    {
        var strip = new StackPanel { Orientation = Orientation.Horizontal };
        AutomationProperties.SetName(strip, name);
        var offset = new TranslateTransform();
        var fill = new Border
        {
            CornerRadius = new(6), HorizontalAlignment = HorizontalAlignment.Left,
            RenderTransform = offset, IsHitTestVisible = false
        };
        fill.SetResourceReference(Border.BackgroundProperty, "Accent");
        void Place(bool animate)
        {
            foreach (Button button in strip.Children)
            {
                var label = (string)button.Content;
                bool chosen = current == label;
                AutomationProperties.SetName(button, $"{name}, {label}" + (chosen ? ", selected" : ""));
                button.SetResourceReference(ForegroundProperty, chosen ? "AccentInk" : "Quiet");
                if (!chosen || button.ActualWidth <= 0)
                    continue;
                var x = button.TranslatePoint(new Point(), strip).X;
                if (animate && Interactive && double.IsFinite(fill.Width))
                {
                    Change(offset, TranslateTransform.XProperty, x, 155);
                    Change(fill, WidthProperty, button.ActualWidth, 155);
                }
                else
                {
                    offset.BeginAnimation(TranslateTransform.XProperty, null);
                    fill.BeginAnimation(WidthProperty, null);
                    offset.X = x;
                    fill.Width = button.ActualWidth;
                }
            }
        }
        foreach (var label in labels)
        {
            var button = Flat(name + " · " + label, () =>
            {
                if (current == label)
                    return;
                current = label;
                select(label);
                Place(true);
                Save();
            });
            button.Content = label;
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            button.FontSize = 13;
            button.Padding = new(11, 4, 11, 4);
            button.MinWidth = 45;
            button.FontWeight = FontWeights.SemiBold;
            strip.Children.Add(button);
        }
        strip.SizeChanged += (_, _) => Place(false);
        var frame = new Border
        {
            CornerRadius = new(8), Child = Add(new Grid(), fill, strip), BorderThickness = new(1),
            Margin = new(3, 0, 3, 0), Padding = new(2), HorizontalAlignment = HorizontalAlignment.Right
        };
        frame.SetResourceReference(Border.BackgroundProperty, "Base");
        frame.SetResourceReference(Border.BorderBrushProperty, "Edge");
        return frame;
    }
    Border ControlGroup(string glyph, string title, UIElement action, params UIElement[] fields)
    {
        var icon = Symbol(glyph, 17);
        icon.Margin = new(4, 0, 5, 0);
        ColorIcon(icon, "AccentText");
        var header = Pair(Row(icon, Text(title, 15, "Ink", true)), action);
        var box = Card(header, Divider(), Stack(fields));
        box.Padding = new(S.Theme.Compact ? 8 : 12, 9, S.Theme.Compact ? 8 : 12, 9);
        return box;
    }
    FrameworkElement Clicker()
    {
        if (P.Output != "Keyboard")
            mouseButton = P.Output;
        if (P.Limit != "Unlimited")
            limitUnit = P.Limit;
        var state = Text("", 14, "Ink", true);
        var stats = Hint("");
        var rateText = Text("", 25, "AccentText", true);
        rateText.Margin = new(3, 0, 3, 0);
        var currentRate = Stack(rateText, Hint("Measured CPS"));
        currentRate.MinWidth = 102;
        var progress = new ProgressBar { Height = 4, Maximum = 1, Foreground = BrushOf("Accent") };
        var start = Btn("Start", StartFromButton, true);
        start.MinWidth = 124;
        start.FontSize = 16;
        var graph = new Plot(this) { Width = 105, Height = 42, Margin = new(10, 0, 12, 0) };
        var session = Stack(state, stats);
        var controls = Card(Narrow ? Stack(Pair(Row(currentRate, graph), start), session) : Pair(session, Row(graph, currentRate, start)), progress);
        controls.Padding = new(13, 8, 13, 9);
        string? priorState = null;
        var wave = new Plot(this, true) { Height = 35, Margin = new(12, 0, 5, 0), Width = 112 };
        var cycle = Hint("");
        var timing = Hint("");
        var spread = Hint("");
        void Update()
        {
            var r = P.Rate;
            double v = P.Vary ? P.Variation / 100 : 0;
            cycle.Text = interval ? $"{r.Cps:0.##} CPS" : $"{r.Period:0.###} ms";
            timing.Text = $"Down {r.Down:0.###} ms    ·    Up {r.Up:0.###} ms    ·    Cycle {r.Period:0.###} ms";
            spread.Text = P.Vary ? $"Interval range   {r.Period * (1 - v):0.###} – {r.Period * (1 + v):0.###} ms" : "Fixed interval   " + r.Period.ToString("0.###") + " ms";
            wave.Show([], r.Duty);
        }
        void Set(Timing rate)
        {
            if (P.Output == "Right")
                P.Right = rate;
            else
                P.Left = rate;
            Update();
        }

        double RateFactor() => rateUnit switch
        {
            "Per minute" => 60,
            "Per hour" => 3600,
            _ => 1
        };
        var speed = new Border();
        var duty = new Border();
        var intervalHint = Hint("");
        void DisplaySpeed()
        {
            intervalHint.Text = interval ? "Time between clicks" : "Time per cycle";
            if (interval)
            {
                speed.Child = Range("Interval (ms)", P.Rate.Period, 1, 1000, .1,
                    n => Set(P.Rate with { Cps = 1000 / n }));
                return;
            }
            var picker = Choose(["Per second", "Per minute", "Per hour"], rateUnit, v => rateUnit = v, "Rate unit");
            picker.Tag = "Time";
            picker.MinWidth = 148;
            picker.HorizontalAlignment = HorizontalAlignment.Left;
            speed.Child = Range("Clicks", P.Rate.Cps, 1, 1000, .01,
                n => Set(P.Rate with { Cps = n }), picker, RateFactor);
        }
        void DisplayTiming()
        {
            DisplaySpeed();
            duty.Child = Range("Pressed (%)", P.Rate.Duty, .01, 99, .01, v => Set(P.Rate with { Duty = v }));
            Update();
        }
        DisplayTiming();
        var speedBox = ControlGroup("Speed", "Click speed",
            Segments("Timing", ["Rate", "Interval"], interval ? "Interval" : "Rate", v =>
            {
                interval = v == "Interval";
                DisplaySpeed();
                Update();
                if (Interactive)
                    Enter(speed, 140, 4);
            }),
            Pair(intervalHint, cycle), speed);

        var hotkeyLabel = Text(P.Activate, 15, "AccentText", true);
        string HotkeyHint() => P.Hold ? "Hold the hotkey to click. Release to stop." : "Press once to start and again to stop.";
        var activationHint = Hint(HotkeyHint());
        var hotkeyBox = ControlGroup("Hotkeys", "Hotkey",
            Segments("Activation", ["Toggle", "Hold"], P.Hold ? "Hold" : "Toggle", v =>
            {
                P.Hold = v == "Hold";
                activationHint.Text = HotkeyHint();
            }),
            activationHint,
            Pair(hotkeyLabel, Btn("Edit hotkey", () =>
            {
                Stop();
                recording = key =>
                {
                    var old = P.Activate;
                    P.Activate = key;
                    try
                    {
                        S.Validate();
                    }
                    catch { P.Activate = old; throw; }
                    hotkeyLabel.Text = key;
                    Save();
                };
                Dialog(TitleOf("Press Any Key"), Hint("Use a keyboard shortcut or mouse side button. F12 stays reserved."), Btn("Cancel", CloseModal));
            })), Hint($"Left   {P.Primary}       Right   {P.Secondary}       Emergency   {S.Emergency}"));

        bool keyboard = P.Output == "Keyboard";
        var keyEditor = Pair(Text("Output key"), Edit(P.Key, k => P.Key = NativeOutput.Parse(k).ToString(), "WPF key name"));
        var mouseEditor = Pair(Text("Mouse button"), Segments("Button", ["Left", "Middle", "Right"], mouseButton, v =>
        {
            P.Output = mouseButton = v;
            DisplayTiming();
        }));
        var gap = Range("Pair gap (ms)", P.Delay, 1, 2000, 1, v => P.Delay = v);
        gap.Visibility = P.Double ? Visibility.Visible : Visibility.Collapsed;
        var doubleClick = Toggle("", P.Double, v => { P.Double = v; Reveal(gap, v); });
        void DisplayOutput()
        {
            keyEditor.Visibility = keyboard ? Visibility.Visible : Visibility.Collapsed;
            mouseEditor.Visibility = keyboard ? Visibility.Collapsed : Visibility.Visible;
            doubleClick.Content = keyboard ? "Double press" : "Double click";
        }
        DisplayOutput();
        var typeBox = ControlGroup("Auto Clicker", "Clicker type",
            Segments("Output", ["Mouse", "Keyboard"], keyboard ? "Keyboard" : "Mouse", v =>
            {
                keyboard = v == "Keyboard";
                P.Output = keyboard ? "Keyboard" : mouseButton;
                DisplayOutput();
                DisplayTiming();
            }), mouseEditor, keyEditor, doubleClick, gap);

        var amount = Edit(P.Amount.ToString(), v =>
        {
            if (!int.TryParse(v, out var n) || n is < 1 or > 100000000)
                throw new InvalidDataException("Enter a positive integer up to 100,000,000.");
            P.Amount = n;
        }, "Click or duration limit", 100);
        amount.TextAlignment = TextAlignment.Center;
        var limits = Pair(Text("Stop after"), Row(amount, Choose(["Clicks", "Seconds", "Minutes", "Hours"], limitUnit, v => P.Limit = limitUnit = v, "Stop condition")));
        var limitHint = Hint("");
        void DisplayLimit()
        {
            limits.IsEnabled = P.Limit != "Unlimited";
            limitHint.Text = limits.IsEnabled ? "Stop at the selected count or duration." : "Unlimited until stopped.";
        }
        DisplayLimit();
        var limitBox = ControlGroup("Timer", "Limits",
            Segments("Limits", ["Off", "On"], limits.IsEnabled ? "On" : "Off", v =>
            {
                P.Limit = v == "Off" ? "Unlimited" : limitUnit;
                DisplayLimit();
            }), limitHint, limits);
        var dutyBox = ControlGroup("Cycle", "Click Duty Cycle", wave, duty, timing);
        var variation = Range("Variation (%)", P.Variation, 0, 50, 1, v => { P.Variation = v; Update(); });
        variation.IsEnabled = P.Vary;
        var variationBox = ControlGroup("Performance Monitor", "Speed variation",
            Segments("Variation", ["Off", "On"], P.Vary ? "On" : "Off", v =>
            {
                P.Vary = variation.IsEnabled = v == "On";
                Update();
            }), variation, spread);

        var modeHint = Hint("");
        void SetMode(string mode)
        {
            if (P.Precision != mode)
            {
                P.Precision = mode;
                motionReset?.Invoke();
            }
            modeHint.Text = mode switch
            {
                "Eco" => "Standard timer, slower refresh and no ambient motion. Timing may vary more at high rates.",
                "High accuracy" => "Fine timing near each deadline may use more CPU. Windows can still delay input.",
                _ => "Uses a high-resolution Windows timer when available. No active waiting."
            };
        }
        SetMode(P.Precision);
        var modes = Segments("Timing mode", ["Eco", "Balanced", "High accuracy"], P.Precision, SetMode);
        var modeTitle = Text("Timing mode", 15, "Ink", true);
        var diagnostic = Hint("");
        diagnostic.SetResourceReference(ForegroundProperty, "AccentText");
        var timingOptions = Card(Narrow ? Stack(modeTitle, modes) : Pair(modeTitle, modes), modeHint, diagnostic,
            Pair(Hint("Changes apply to the next session."), Row(Btn("Hotkeys", () => Navigate("Hotkeys")), Btn("Presets", () => Navigate("Presets")))));
        timingOptions.Padding = new(12, 7, 12, 7);
        refresh = () =>
        {
            var p = E.Running ? running! : P;
            bool starting = pendingStart == epoch;
            bool active = E.Running;
            double left = Math.Clamp((countdownEnd - Environment.TickCount64) / 1000d, 0, 2);
            string action = active ? "Stop" : starting ? "Cancel" : "Start";
            if (priorState != action)
            {
                priorState = action;
                start.Content = action;
                if (active || starting)
                {
                    start.Background = start.BorderBrush = Paint(active ? "#FF6478" : "#FFB547");
                    start.Foreground = Brushes.Black;
                }
                else
                {
                    start.SetResourceReference(BackgroundProperty, "Accent");
                    start.SetResourceReference(BorderBrushProperty, "Accent");
                    start.SetResourceReference(ForegroundProperty, "AccentInk");
                }
                if (Interactive)
                    Enter(start, 155, 0, 0, 0, .93);
            }
            diagnostic.Visibility = inputNote == "" ? Visibility.Collapsed : Visibility.Visible;
            diagnostic.Text = inputNote;
            Reading(rateText, E.Actual.ToString("0"));
            double fraction = p.Seconds > 0 ? E.Elapsed / p.Seconds : p.Limit == "Clicks" ? E.Clicks / (double)p.Amount : 0;
            progress.Visibility = !starting && p.Limit == "Unlimited" ? Visibility.Collapsed : Visibility.Visible;
            Progress(progress, starting ? 1 - left / 2 : fraction);
            string remaining = p.Seconds > 0 ? $"{Math.Max(0, p.Seconds - E.Elapsed):0.0} s left" : p.Limit == "Clicks" ? $"{Math.Max(0, p.Amount - E.Clicks)} left" : "Unlimited";
            state.Text = starting ? $"Starting in {left:0.0} s   /   F12 cancels" : $"{vm.Status}   /   {p.Output}   /   {p.Rate.Cps:0.##} target CPS   /   {p.Rate.Duty}% CDC   /   {p.Activate}";
            stats.Text = $"{E.Clicks / Math.Max(.001, E.Elapsed):0.0} avg   ·   {E.Peak} peak   ·   {E.Error:0.###} ms late   ·   {E.Clicks:N0} inputs   ·   {E.Elapsed:0.0} s   ·   {remaining}";
            graph.Show(rates);
        };
        FrameworkElement PairOf(Border a, Border b) => Narrow ? Stack(a, b) : GridOf(2, a, b);
        return Stack(controls, PairOf(speedBox, hotkeyBox), PairOf(typeBox, limitBox), PairOf(dutyBox, variationBox), timingOptions);
    }
}
