using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Flared;

public partial class Shell
{
    event Action? motionReset;
    bool Animate => S.Motion && !S.Reduced && SystemParameters.ClientAreaAnimation &&
                    WindowState != WindowState.Minimized && !closing;
    bool Interactive => Animate && S.Interactions;
    bool Transitions => Animate && S.Transitions;
    TimeSpan DurationOf(double ms) => TimeSpan.FromMilliseconds(ms / S.Speed);

    // The base property always holds the final state. No finished clock holds a visual in place.
    DoubleAnimationUsingKeyFrames Tween(double from, double to, double ms, int delay = 0)
    {
        var a = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        if (delay > 0)
            a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(DurationOf(delay))));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(to, KeyTime.FromTimeSpan(DurationOf(ms + delay)),
            new CubicEase { EasingMode = EasingMode.EaseOut }));
        return a;
    }
    void Change(IAnimatable subject, DependencyProperty key, double destination, double ms = 150)
    {
        var obj = (DependencyObject)subject;
        double current = (double)obj.GetValue(key);
        if (current == destination && !subject.HasAnimatedProperties)
            return;
        obj.SetCurrentValue(key, destination);
        subject.BeginAnimation(key, Animate && current != destination ? Tween(current, destination, ms) : null);
    }
    void Enter(FrameworkElement target, double ms = 225, double offset = 9, int delay = 0, double horizontal = 0, double scale = 1)
    {
        if (!Animate)
            return;
        var shift = new TranslateTransform();
        var zoom = new ScaleTransform();
        target.RenderTransformOrigin = new(.5, .5);
        target.RenderTransform = new TransformGroup { Children = { zoom, shift } };
        target.BeginAnimation(OpacityProperty, Tween(0, (double)target.GetAnimationBaseValue(OpacityProperty), ms * .85, delay));
        if (offset != 0)
            shift.BeginAnimation(TranslateTransform.YProperty, Tween(offset, 0, ms, delay));
        if (horizontal != 0)
            shift.BeginAnimation(TranslateTransform.XProperty, Tween(horizontal, 0, ms, delay));
        if (scale != 1)
        {
            zoom.BeginAnimation(ScaleTransform.ScaleXProperty, Tween(scale, 1, ms, delay));
            zoom.BeginAnimation(ScaleTransform.ScaleYProperty, Tween(scale, 1, ms, delay));
        }
    }
    void Depart(FrameworkElement element, Action? finish, double offset = 8)
    {
        if (!Animate || !element.IsVisible)
        {
            finish?.Invoke();
            return;
        }
        var tr = new TranslateTransform();
        element.RenderTransform = tr;
        tr.BeginAnimation(TranslateTransform.YProperty, Tween(0, offset, 145));
        var fade = Tween(element.Opacity, 0, 145);
        if (finish != null)
            fade.Completed += (_, _) => finish();
        element.BeginAnimation(OpacityProperty, fade);
    }
    void Reveal(FrameworkElement group, bool open)
    {
        if (!Transitions)
        {
            group.BeginAnimation(HeightProperty, null);
            group.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            group.IsHitTestVisible = open;
            return;
        }
        var previous = group.Visibility == Visibility.Collapsed ? 0 : group.ActualHeight;
        group.BeginAnimation(HeightProperty, null);
        group.Visibility = Visibility.Visible;
        group.ClipToBounds = true;
        group.IsHitTestVisible = open;
        group.Measure(new Size(group.Parent is FrameworkElement container && container.ActualWidth > 0 ? container.ActualWidth : Math.Max(200, side.Width - 12), double.PositiveInfinity));
        var slide = Tween(previous, open ? group.DesiredSize.Height : 0, 215);
        if (!open)
            slide.Completed += (_, _) => { if (!group.IsHitTestVisible) group.Visibility = Visibility.Collapsed; };
        else
            Enter(group, 195, -5);
        group.BeginAnimation(HeightProperty, slide);
    }
    void WireSwitch(CheckBox box)
    {
        box.Click += (_, _) =>
        {
            if (!Interactive || box.Template?.FindName("Dot", box) is not FrameworkElement dot)
                return;
            var slide = new TranslateTransform();
            dot.RenderTransform = slide;
            slide.BeginAnimation(TranslateTransform.XProperty, Tween(box.IsChecked == true ? -17 : 17, 0, 145));
            if (box.Template.FindName("Track", box) is Border track)
                track.BeginAnimation(OpacityProperty, Tween(.62, 1, 150));
        };
    }
    void WireButton(Button b)
    {
        long lastRipple = -1000;
        void Hover(double amount)
        {
            if (b.Template?.FindName("Tint", b) is not Border tint)
                return;
            if (Interactive)
                Change(tint, OpacityProperty, amount, 125);
            else
            {
                tint.BeginAnimation(OpacityProperty, null);
                tint.Opacity = amount;
            }
        }
        void Press(bool down)
        {
            if (b.Template?.FindName("Base", b) is not Border plate)
                return;
            if (plate.RenderTransform is not ScaleTransform scale || scale.IsFrozen)
                plate.RenderTransform = scale = new ScaleTransform();
            var factor = down && Interactive ? .966 : 1;
            Change(scale, ScaleTransform.ScaleXProperty, factor, down ? 90 : 140);
            Change(scale, ScaleTransform.ScaleYProperty, factor, down ? 90 : 140);
        }
        b.MouseEnter += (_, _) => Hover(.085);
        b.MouseLeave += (_, _) => { Hover(0); Press(false); };
        b.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (!Interactive)
                return;
            Press(true);
            if (!S.Ripples || Environment.TickCount64 - lastRipple < 90 || b.Template?.FindName("Impact", b) is not Canvas canvas)
                return;
            lastRipple = Environment.TickCount64;
            Ripple(canvas, e.GetPosition(canvas));
        };
        b.PreviewMouseLeftButtonUp += (_, _) => Press(false);
        b.LostMouseCapture += (_, _) => Press(false);
        b.PreviewKeyDown += (_, e) => { if (e.Key == Key.Space && !e.IsRepeat) Press(true); };
        b.PreviewKeyUp += (_, e) => { if (e.Key == Key.Space) Press(false); };
        b.LostKeyboardFocus += (_, _) => Press(false);
    }
    void Ripple(Canvas canvas, Point point)
    {
        if (canvas.Children.Count >= 5)
            return;
        double size = Math.Min(220, Math.Max(64, canvas.ActualWidth * 1.6));
        var expand = new ScaleTransform();
        var circle = new Ellipse
        {
            Fill = BrushOf("Ink"),
            Opacity = 0,
            Width = size,
            Height = size,
            RenderTransform = expand,
            RenderTransformOrigin = new(.5, .5),
            IsHitTestVisible = false
        };
        Canvas.SetLeft(circle, point.X - size / 2);
        Canvas.SetTop(circle, point.Y - size / 2);
        canvas.Children.Add(circle);
        expand.BeginAnimation(ScaleTransform.ScaleXProperty, Tween(.06, 1, 375));
        expand.BeginAnimation(ScaleTransform.ScaleYProperty, Tween(.06, 1, 375));
        var fade = Tween(.24, 0, 380);
        fade.Completed += (_, _) => canvas.Children.Remove(circle);
        circle.BeginAnimation(OpacityProperty, fade);
    }
    void WireSlider(Slider slider)
    {
        void ThumbScale(double factor)
        {
            if (slider.Template?.FindName("PART_Track", slider) is not Track { Thumb: Thumb thumb })
                return;
            if (thumb.RenderTransform is not ScaleTransform zoom || zoom.IsFrozen)
            {
                thumb.RenderTransformOrigin = new(.5, .5);
                thumb.RenderTransform = zoom = new ScaleTransform();
            }
            Change(zoom, ScaleTransform.ScaleXProperty, Interactive ? factor : 1, 115);
            Change(zoom, ScaleTransform.ScaleYProperty, Interactive ? factor : 1, 115);
        }
        slider.MouseEnter += (_, _) => ThumbScale(1.12);
        slider.PreviewMouseLeftButtonDown += (_, _) => ThumbScale(1.24);
        slider.LostMouseCapture += (_, _) => ThumbScale(slider.IsMouseOver ? 1.12 : 1);
        slider.MouseLeave += (_, _) => ThumbScale(1);
    }
    void LiftAction(Button b, Border tile, TextBlock arrow)
    {
        var tilt = new RotateTransform();
        var nudge = new TranslateTransform();
        tile.RenderTransformOrigin = new(.5, .5);
        tile.RenderTransform = tilt;
        arrow.RenderTransform = nudge;
        var light = new RadialGradientBrush(((SolidColorBrush)BrushOf("Accent")).Color, Colors.Transparent)
        {
            RadiusX = .52,
            RadiusY = 1.55
        };
        void Lift(bool on)
        {
            Change(tilt, RotateTransform.AngleProperty, on && Interactive ? -8 : 0, 150);
            Change(nudge, TranslateTransform.XProperty, on && Interactive ? 4 : 0, 150);
        }
        b.MouseEnter += (_, _) => Lift(true);
        b.MouseLeave += (_, _) => Lift(false);
        b.MouseMove += (_, e) =>
        {
            if (!Interactive || b.ActualWidth <= 0 || b.ActualHeight <= 0 || b.Template?.FindName("Tint", b) is not Border surface)
                return;
            var point = e.GetPosition(b);
            light.Center = light.GradientOrigin = new(point.X / b.ActualWidth, point.Y / b.ActualHeight);
            surface.Background = light;
        };
    }
    void Progress(ProgressBar bar, double value)
    {
        value = Math.Clamp(value, bar.Minimum, bar.Maximum);
        if (S.GraphMotion && Animate && value > bar.Value)
            Change(bar, RangeBase.ValueProperty, value, 155);
        else if (value != bar.Value)
        {
            bar.BeginAnimation(RangeBase.ValueProperty, null);
            bar.Value = value;
        }
    }
    // A page owns its ambient clocks. They end with it and pause while hidden.
    void Drift(FrameworkElement owner, IAnimatable subject, DependencyProperty key, double from, double to, double ms)
    {
        void Sync()
        {
            if (owner.IsLoaded && owner.IsVisible && IsVisible && S.Ambient && !Quiet && P.Precision != "Eco" && Animate)
            {
                var a = new DoubleAnimation(from, to, DurationOf(ms))
                {
                    RepeatBehavior = RepeatBehavior.Forever,
                    AutoReverse = true,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                Timeline.SetDesiredFrameRate(a, 30);
                subject.BeginAnimation(key, a);
            }
            else
                subject.BeginAnimation(key, null);
        }
        void State(object? sender, EventArgs e) => Sync();
        void Visible(object sender, DependencyPropertyChangedEventArgs e) => Sync();
        void PreferenceChanged() => Sync();
        owner.Loaded += (_, _) => { StateChanged += State; owner.IsVisibleChanged += Visible; motionReset += PreferenceChanged; Sync(); };
        owner.Unloaded += (_, _) => { StateChanged -= State; owner.IsVisibleChanged -= Visible; motionReset -= PreferenceChanged; subject.BeginAnimation(key, null); };
    }
}
