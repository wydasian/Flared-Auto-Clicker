using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls;

namespace Flared;

public partial class Shell
{
    // Draw from immutable snapshots supplied by the UI timer. The renderer never calls the input worker.
    sealed class Plot : FrameworkElement
    {
        static readonly DependencyProperty PhaseProperty = DependencyProperty.Register("Phase", typeof(double), typeof(Plot),
            new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
        static readonly DependencyProperty ScanProperty = DependencyProperty.Register("Scan", typeof(double), typeof(Plot),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));
        readonly Shell shell;
        double[] previous = [], values = [];
        double previousMax = 1, maximum = 1, previousDuty, duty;
        double Phase => (double)GetValue(PhaseProperty);
        bool Motion => shell.Animate && shell.S.GraphMotion && shell.P.Precision != "Eco";
        public Plot(Shell owner, bool waveform = false)
        {
            shell = owner;
            IsHitTestVisible = false;
            if (waveform && Motion)
                owner.Drift(this, this, ScanProperty, 0, 1, 3000);
        }
        static double Interpolate(double a, double b, double t) => a + (b - a) * t;
        public void Show(IEnumerable<double> data, double nextDuty = 0)
        {
            var next = data.TakeLast(300).ToArray();
            if (nextDuty == duty && values.AsSpan().SequenceEqual(next))
                return;
            previous = values;
            previousMax = maximum;
            previousDuty = duty == 0 ? nextDuty : Interpolate(previousDuty, duty, Phase);
            values = next;
            duty = nextDuty;
            maximum = values.Length == 0 ? 1 : Math.Max(1, values.Max());
            if (Motion && IsVisible && (duty > 0 || previous.Length > 1))
            {
                var a = shell.Tween(0, 1, duty > 0 ? 125 : 165);
                Timeline.SetDesiredFrameRate(a, 60);
                BeginAnimation(PhaseProperty, a);
            }
            else
                BeginAnimation(PhaseProperty, null);
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth - 8, h = ActualHeight - 12;
            if (w < 1 || h < 1)
                return;
            dc.PushTransform(new TranslateTransform(4, 6));
            var accent = (SolidColorBrush)BrushOf("Accent");
            var stroke = new Pen(accent, 2.1) { LineJoin = PenLineJoin.Round };
            var grid = new Pen(BrushOf("Edge"), .75);
            var tint = accent.Color;
            var area = new LinearGradientBrush(Color.FromArgb(65, tint.R, tint.G, tint.B), Color.FromArgb(1, tint.R, tint.G, tint.B), 90);
            var t = Phase;
            int rows = h < 40 ? 2 : 4;
            for (int i = 0; i <= rows; i++)
                dc.DrawLine(grid, new(0, h * i / rows), new(w, h * i / rows));
            if (duty > 0)
            {
                var part = Interpolate(previousDuty, duty, t) / 100;
                for (int i = 0; i < 4; i++)
                {
                    double x = i * w / 4, up = x + w * part / 4;
                    dc.DrawRectangle(area, null, new Rect(x, 0, w * part / 4, h));
                    dc.DrawLine(stroke, new(x, h), new(x, 0));
                    dc.DrawLine(stroke, new(x, 0), new(up, 0));
                    dc.DrawLine(stroke, new(up, 0), new(up, h));
                    dc.DrawLine(stroke, new(up, h), new(x + w / 4, h));
                }
                if (Motion && shell.S.Ambient)
                {
                    var scan = (double)GetValue(ScanProperty);
                    dc.DrawEllipse(BrushOf("Ink"), null, new(scan * w, (scan * 4) % 1 < part ? 0 : h), 2.75, 2.75);
                }
            }
            else if (values.Length > 1)
            {
                var poly = new StreamGeometry();
                var fill = new StreamGeometry();
                Point At(int i)
                {
                    var old = previous.Length > 0 ? previous[Math.Min(i, previous.Length - 1)] / previousMax : 0;
                    return new(w * i / (values.Length - 1), h * (1 - Interpolate(old, values[i] / maximum, t)));
                }
                using (var line = poly.Open())
                using (var surface = fill.Open())
                {
                    line.BeginFigure(At(0), false, false);
                    surface.BeginFigure(new(0, h), true, true);
                    for (int i = 0; i < values.Length; i++)
                    {
                        Point p = At(i);
                        if (i > 0)
                            line.LineTo(p, true, false);
                        surface.LineTo(p, false, false);
                    }
                    surface.LineTo(new(w, h), false, false);
                }
                dc.DrawGeometry(area, null, fill);
                dc.DrawGeometry(null, stroke, poly);
                dc.DrawEllipse(accent, null, At(values.Length - 1), 3, 3);
            }
            dc.Pop();
        }
    }
    // Keep exact numbers readable. Animate the change, never invent intermediate readings.
    void Reading(TextBlock label, string text)
    {
        if (label.Text == text)
            return;
        var old = label.Text;
        label.Text = text;
        if (old.Length > 0 && S.GraphMotion && Animate && label.IsVisible)
        {
            var move = new TranslateTransform();
            label.RenderTransform = move;
            move.BeginAnimation(TranslateTransform.YProperty, Tween(2.5, 0, 125));
            label.BeginAnimation(OpacityProperty, Tween(.76, 1, 115));
        }
    }
}
