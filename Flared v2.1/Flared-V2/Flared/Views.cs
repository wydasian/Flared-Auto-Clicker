using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Automation;
using Microsoft.Win32;
namespace Flared;

public partial class Shell
{
    static SolidColorBrush Paint(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    static Brush BrushOf(string key) => (Brush)Application.Current.Resources[key];
    static T Add<T>(T root, params UIElement[] elements) where T : Panel
    {
        foreach (var e in elements)
            root.Children.Add(e);
        return root;
    }
    static StackPanel Stack(params UIElement[] items) => Add(new StackPanel(), items);
    static WrapPanel Row(params UIElement[] items) => Add(new WrapPanel { VerticalAlignment = VerticalAlignment.Center }, items);
    static UniformGrid GridOf(int cols, params UIElement[] items) => Add(new UniformGrid { Columns = cols }, items);
    static DockPanel Pair(UIElement left, UIElement right)
    {
        DockPanel.SetDock(right, Dock.Right);
        return Add(new DockPanel { Margin = new(0, 2, 0, 2) }, right, left);
    }
    TextBlock Text(string s, double size = 0, string ink = "Ink", bool bold = false)
    {
        var t = new TextBlock
        {
            Text = s,
            FontSize = size == 0 ? S.Theme.Font : size,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            Margin = new(3, 4, 3, 4),
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };
        t.SetResourceReference(ForegroundProperty, ink);
        return t;
    }
    TextBlock Hint(string s) => Text(s, 13, "Quiet");
    TextBlock TitleOf(string s) => Text(s, 18, "Ink", true);
    TextBlock Glyph(string s) => new() { Text = s, FontFamily = new("Segoe Fluent Icons"), FontSize = 17, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 12, 0) };
    Border Card(params UIElement[] items)
    {
        var b = new Border { Margin = new(5), Padding = new(S.Theme.Compact ? 10 : 17), BorderThickness = new(1), CornerRadius = new(S.Theme.Radius), Child = Stack(items) };
        b.SetResourceReference(Border.BackgroundProperty, "Panel");
        b.SetResourceReference(Border.BorderBrushProperty, "Edge");
        return b;
    }
    Button Btn(string text, Action action, bool primary = false)
    {
        var b = new Button { Content = text };
        b.Click += (_, _) => action();
        WireButton(b);
        if (primary)
        {
            b.SetResourceReference(BackgroundProperty, "Accent");
            b.SetResourceReference(BorderBrushProperty, "Accent");
            b.SetResourceReference(ForegroundProperty, "AccentInk");
        }
        return b;
    }
    CheckBox Toggle(string title, bool value, Action<bool> setter)
    {
        var c = new CheckBox { Content = title, IsChecked = value };
        WireSwitch(c);
        c.Click += (_, _) =>
        {
            bool enabled = c.IsChecked == true;
            setter(enabled);
            Save();
        };
        return c;
    }
    ComboBox Choose(IEnumerable<string> values, string current, Action<string> set, string label)
    {
        var c = new ComboBox { ItemsSource = values.ToArray(), SelectedItem = current };
        c.IsEnabled = c.HasItems;
        AutomationProperties.SetName(c, label);
        var turn = new RotateTransform();
        void Highlight()
        {
            if (c.Template?.FindName("Tint", c) is not Border tint)
                return;
            var opacity = c.IsDropDownOpen ? .75 : c.IsMouseOver ? .42 : 0;
            if (Interactive)
                Change(tint, OpacityProperty, opacity, 125);
            else
            {
                tint.BeginAnimation(OpacityProperty, null);
                tint.Opacity = opacity;
            }
        }
        void Rotate(double angle)
        {
            Highlight();
            if (c.Template?.FindName("Chevron", c) is not FrameworkElement arrow)
                return;
            arrow.RenderTransform = turn;
            if (Interactive)
                Change(turn, RotateTransform.AngleProperty, angle, 150);
            else
            {
                turn.BeginAnimation(RotateTransform.AngleProperty, null);
                turn.Angle = angle;
            }
        }
        c.PreviewMouseWheel += (_, e) =>
        {
            if (c.IsDropDownOpen) return;
            e.Handled = true;
            if (c.Parent is UIElement parent)
                parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = Mouse.MouseWheelEvent });
        };
        c.MouseEnter += (_, _) => Highlight();
        c.MouseLeave += (_, _) => Highlight();
        c.DropDownClosed += (_, _) => Rotate(0);
        c.DropDownOpened += (_, _) =>
        {
            Rotate(180);
            if (Interactive && c.Template?.FindName("PART_Popup", c) is Popup { Child: FrameworkElement list })
                Enter(list, 145, -5);
        };
        c.SelectionChanged += (_, _) =>
        {
            if (c.SelectedItem is not string v)
                return;
            if (Interactive && c.Template?.FindName("Choice", c) is TextBlock text)
                Enter(text, 125, 3);
            set(v);
            Save();
        };
        return c;
    }
    TextBox Edit(string value, Action<string> set, string label, double width = 165)
    {
        var t = new TextBox { Text = value, Width = width, MaxLength = 512, ToolTip = label };
        AutomationProperties.SetName(t, label);
        t.GotKeyboardFocus += (_, _) => value = t.Text;
        t.LostKeyboardFocus += (_, _) =>
        {
            if (t.Text == value)
                return;
            try
            {
                set(t.Text.Trim());
                value = t.Text;
                Save();
            }
            catch (Exception ex) { t.Text = value; Notify(ex.Message, "Error"); }
        };
        t.KeyDown += (_, e) => { if (e.Key == Key.Enter) t.MoveFocus(new(FocusNavigationDirection.Next)); };
        return t;
    }
    FrameworkElement Range(string title, double value, double min, double max, double step, Action<double> set,
        ComboBox? units = null, Func<double>? unitFactor = null)
    {
        var s = new Slider
        {
            IsSnapToTickEnabled = true,
            Margin = new(0, 1, 0, 2),
            AutoToolTipPrecision = step < 1 ? 2 : 0
        };
        WireSlider(s);
        var t = Edit("", v =>
        {
            var n = double.Parse(v);
            if (!double.IsFinite(n) || n < s.Minimum || n > s.Maximum)
                throw new ArgumentOutOfRangeException(title);
            s.Value = n;
        }, title, units == null ? 76 : 88);
        t.TextAlignment = TextAlignment.Center;
        t.FontWeight = FontWeights.SemiBold;

        double factor = 1;
        void SaveValue(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            var n = Math.Round(s.Value, 3);
            t.Text = n.ToString("0.##");
            value = n / factor;
            set(value);
            Save();
        }
        // Convert the display in place. Do not change CPS or take focus away from the picker.
        void ShowUnit()
        {
            s.ValueChanged -= SaveValue;
            factor = unitFactor?.Invoke() ?? 1;
            s.Minimum = min * factor;
            s.Maximum = max * factor;
            s.SmallChange = s.TickFrequency = step * factor;
            s.LargeChange = Math.Min(s.Maximum - s.Minimum, 10 * s.SmallChange);
            s.Value = value * factor;
            t.Text = s.Value.ToString("0.##");
            var label = units?.SelectedItem is string unit ? $"{title} {unit.ToLowerInvariant()}" : title;
            AutomationProperties.SetName(s, label);
            AutomationProperties.SetName(t, label);
            t.ToolTip = label;
            s.ValueChanged += SaveValue;
        }
        ShowUnit();
        if (units != null)
            units.SelectionChanged += (_, _) =>
            {
                ShowUnit();
                if (Interactive)
                    Enter(t, 135, 3);
            };
        var dec = Btn("−", () => s.Value = Math.Max(s.Minimum, s.Value - s.SmallChange));
        var inc = Btn("+", () => s.Value = Math.Min(s.Maximum, s.Value + s.SmallChange));
        inc.Padding = dec.Padding = new(9, 5, 9, 5);
        inc.MinHeight = dec.MinHeight = 35;
        AutomationProperties.SetName(dec, "Decrease " + title);
        AutomationProperties.SetName(inc, "Increase " + title);
        return Stack(Pair((FrameworkElement?)units ?? Text(title), Row(dec, t, inc)), s);
    }
    static void Export(string name, Action<string> save, string ext = "json")
    {
        var d = new SaveFileDialog { FileName = name + "." + ext, Filter = $"{ext}|*.{ext}" };
        if (d.ShowDialog() == true)
            save(d.FileName);
    }
    static void Open(Action<string> load, string filter = "JSON|*.json")
    {
        var d = new OpenFileDialog { Filter = filter };
        if (d.ShowDialog() == true)
            load(d.FileName);
    }
    bool Confirm(string message) => MessageBox.Show(this, message, "Flared V2", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
}
