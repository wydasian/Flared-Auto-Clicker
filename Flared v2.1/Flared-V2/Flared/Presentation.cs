using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using PathShape = System.Windows.Shapes.Path;

namespace Flared;

public partial class Shell
{
    static readonly Geometry Flame = Geometry.Parse("M27 62C6 56 4 38 15 25L14 36C28 25 33 14 31 2C44 10 47 23 43 32L53 21C63 42 53 59 37 62C46 53 43 44 36 36C35 46 22 49 27 62Z");
    FrameworkElement FlameIntro()
    {
        var field = new Grid { Width = 300, Height = 170 };
        var tint = Paint(S.Theme.Accent).Color;
        var halo = new Ellipse { Width = 230, Height = 170, Fill = new RadialGradientBrush(tint, Colors.Transparent), Opacity = .23 };
        var outline = new PathShape { Data = Flame, Stroke = BrushOf("AccentText"), StrokeThickness = 1.25, StrokeDashArray = new DoubleCollection { 220, 220 }, Opacity = .68 };
        var fill = new PathShape { Data = Flame, Fill = new LinearGradientBrush(Paint(S.Theme.Secondary).Color, tint, 70) };
        var logo = new Viewbox { Width = 92, Height = 92, Child = Add(new Grid { Width = 64, Height = 64 }, fill, outline) };
        logo.VerticalAlignment = VerticalAlignment.Top;
        logo.Margin = new(0, 14, 0, 0);
        var word = Text("Flared V2", 29, "Ink", true);
        word.HorizontalAlignment = HorizontalAlignment.Center;
        word.VerticalAlignment = VerticalAlignment.Bottom;
        word.Margin = new(0, 0, 0, 14);
        Add(field, halo, logo, word);
        if (Animate)
        {
            outline.BeginAnimation(Shape.StrokeDashOffsetProperty, Tween(220, 0, 620));
            var reveal = new RectangleGeometry(new Rect(0, 0, 64, 64));
            fill.Clip = reveal;
            reveal.BeginAnimation(RectangleGeometry.RectProperty, new RectAnimation(new Rect(0, 64, 64, 0), new Rect(0, 0, 64, 64), DurationOf(635))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
                FillBehavior = FillBehavior.Stop
            });
            Enter(halo, 670, 0, 0, 0, .65);
            Enter(logo, 570, 18, 0, 0, .67);
            Enter(word, 325, 11, 285);
        }
        return field;
    }
    async Task PlayIntro()
    {
        if (!Animate || !S.Intro)
            return;
        var intro = FlameIntro();
        ShowModal(intro);
        await Task.Delay(DurationOf(870));
        if (closing || !modal.Children.Contains(intro))
            return;
        CloseModal();
    }

    int modalGeneration, noticeGeneration;
    void ShowModal(FrameworkElement item)
    {
        modalGeneration++;
        modal.Children.Clear();
        modal.Children.Add(item);
        modal.BeginAnimation(OpacityProperty, null);
        modal.RenderTransform = Transform.Identity;
        modal.IsHitTestVisible = true;
        modal.Visibility = Visibility.Visible;
        main.IsEnabled = false;
        var fog = new BlurEffect { Radius = 8 };
        main.Effect = fog;
        if (!Transitions)
            return;
        fog.BeginAnimation(BlurEffect.RadiusProperty, Tween(0, 8, 185));
        modal.BeginAnimation(OpacityProperty, Tween(0, 1, 140));
        Enter(item, 250, 14, 0, 0, .952);
    }
    void CloseModal()
    {
        resetPreview?.Invoke();
        resetPreview = null;
        recording = null;
        if (modal.Visibility != Visibility.Visible)
            return;
        int generation = ++modalGeneration;
        modal.IsHitTestVisible = false;
        main.IsEnabled = true;
        void End()
        {
            if (generation != modalGeneration)
                return;
            main.Effect = null;
            modal.Visibility = Visibility.Collapsed;
            modal.Children.Clear();
        }
        if (!Transitions || App.Reviewing)
        {
            End();
            return;
        }
        if (main.Effect is BlurEffect fog && !fog.IsFrozen)
            fog.BeginAnimation(BlurEffect.RadiusProperty, Tween(fog.Radius, 0, 145));
        Depart(modal, End, 6);
    }
    void ShowNotice(string message, string category)
    {
        noticeGeneration++;
        var color = category switch
        {
            "Error" => Paint("#FF5263"),
            "Emergency" => Paint("#FFB547"),
            "Success" or "Complete" => Paint("#42D990"),
            _ => BrushOf("AccentText")
        };
        var mark = new PathShape
        {
            Stroke = color,
            StrokeThickness = 2,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeDashArray = new DoubleCollection { 36, 36 },
            Width = 22,
            Height = 22,
            Margin = new(1, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Data = Geometry.Parse(category switch
            {
                "Success" or "Complete" => "M3 11L9 17 20 4",
                "Start" => "M5 3L19 11 5 19Z",
                "Stop" => "M4 4H18V18H4Z",
                "Emergency" or "Error" => "M11 2L21 20H1ZM11 8V12M11 16V16.3",
                _ => "M11 2A9 9 0 1 1 10.9 2M11 10V16M11 6V6.3"
            })
        };
        DockPanel.SetDock(mark, Dock.Left);
        var line = new ScaleTransform();
        var time = new Border { Height = 2, Margin = new(0, 8, 0, 0), Background = color, RenderTransform = line };
        toast.Padding = new(15, 11, 15, 8);
        toast.Child = Stack(Add(new DockPanel(), mark, Text(message)), time);
        toast.BorderBrush = BrushOf("AccentLine");
        toast.IsHitTestVisible = false;
        toast.Visibility = Visibility.Visible;
        toast.BeginAnimation(OpacityProperty, null);
        toast.RenderTransform = Transform.Identity;
        if (Transitions)
        {
            Enter(toast, 235, 8, 0, 28, .98);
            mark.BeginAnimation(Shape.StrokeDashOffsetProperty, Tween(36, 0, 300, 85));
            line.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 0, TimeSpan.FromSeconds(S.Toast)));
        }
        else
            time.Visibility = Visibility.Collapsed;
    }
    void HideNotice()
    {
        hide.Stop();
        var generation = noticeGeneration;
        void End()
        {
            if (generation == noticeGeneration)
                toast.Visibility = Visibility.Collapsed;
        }
        if (Transitions)
            Depart(toast, End);
        else
            End();
    }
    void AnimatePage(FrameworkElement layout, FrameworkElement content, int direction)
    {
        if (!Transitions)
            return;
        Enter(layout, 230, 4, 0, 22 * direction);
        if (content is not StackPanel items || vm.Page == "Home")
            return;
        int delay = 10;
        foreach (FrameworkElement section in items.Children)
        {
            if (section is Border or Panel)
            {
                Enter(section, 235, 13, delay);
                delay = Math.Min(110, delay + 32);
            }
        }
    }
    Button stopSession = null!;
    TextBlock stopText = null!;
    Button SessionStop()
    {
        var signal = Signal();
        signal.Fill = Paint("#FF677B");
        Drift(signal, signal, OpacityProperty, .45, 1, 770);
        stopText = Text("", 12, "Ink", true);
        stopText.Margin = new(0, 0, 5, 0);
        stopSession = Btn("", () =>
        {
            Stop();
            pendingStart = null;
        });
        stopSession.Content = Row(signal, stopText);
        stopSession.Padding = new(4, 4, 4, 4);
        stopSession.Margin = new(0, 2, 14, 2);
        stopSession.Visibility = Visibility.Collapsed;
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(stopSession, true);
        System.Windows.Automation.AutomationProperties.SetName(stopSession, "Stop clicking");
        return stopSession;
    }
    void UpdateSessionStop()
    {
        if (!E.Running && pendingStart != epoch)
        {
            stopSession.Visibility = Visibility.Collapsed;
            return;
        }
        stopText.Text = pendingStart == epoch ? "Cancel start    F12" : $"Stop    ·    {E.Actual:0} CPS    ·    F12";
        if (stopSession.Visibility == Visibility.Visible)
            return;
        stopSession.Visibility = Visibility.Visible;
        if (Transitions)
            Enter(stopSession, 175, -5);
    }
}
