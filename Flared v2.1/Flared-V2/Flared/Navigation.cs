using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using VectorPath = System.Windows.Shapes.Path;

namespace Flared;

public partial class Shell
{
    // A common 24-unit grid keeps the navigation and dashboard symbols aligned.
    static readonly Dictionary<string, string> Symbols = new()
    {
        ["Cycle"] = "M2 18H5V6H12V18H19V6H22",
        ["Home"] = "M3 10L12 3 21 10V20Q21 21 20 21H15V14H9V21H4Q3 21 3 20Z",
        ["Auto Clicker"] = "M8 8L21 13 15.7 15.5 13 21Z M4 4L5.5 5.5 M10 2V4 M2 10H4 M4 16L5.5 14.5 M14.5 5.5L16 4",
        ["Macro"] = "M8 4H5Q3 4 3 6V18Q3 20 5 20H8 M16 4H19Q21 4 21 6V18Q21 20 19 20H16 M10 8L16 12 10 16Z",
        ["Hotkeys"] = "M4 5H20Q22 5 22 7V17Q22 19 20 19H4Q2 19 2 17V7Q2 5 4 5Z M6 9H6.4 M10 9H10.4 M14 9H14.4 M18 9H18.4 M6 12H6.4 M10 12H10.4 M14 12H14.4 M18 12H18.4 M8 15H16",
        ["Presets"] = "M2 8L12 3 22 8 12 13Z M3 12L12 16.5 21 12 M3 16.5L12 21 21 16.5",
        ["Game Mode"] = "M7 6H17Q20 6 21 12L22 17Q21.5 21 18 18L15 15H9L6 18Q2.5 21 2 17L3 12Q4 6 7 6Z M6 10.5H10 M8 8.5V12.5 M15 11.5H15.2 M17.5 9.5H17.7",
        ["Speed"] = "M3 18A10 10 0 1 1 21 18H3Z M12 15L17 9 M6 13H7 M9 9L8 8 M12 6V7",
        ["Tweaks"] = "M3 6H8 M12 6H21 M3 12H14 M18 12H21 M3 18H6 M10 18H21 M8 4H12V8H8Z M14 10H18V14H14Z M6 16H10V20H6Z",
        ["Network Optimization"] = "M2 8Q12 -1 22 8 M5 12Q12 5.5 19 12 M8.5 15.5Q12 12.5 15.5 15.5 M11.6 19H12.4",
        ["Performance Monitor"] = "M2 12H7L10 4 14 20 17 12H22",
        ["Timer"] = "M4 13A8 8 0 1 1 20 13 8 8 0 1 1 4 13Z M9 2H15 M12 2V5 M18 7L20 5 M12 13L15 10",
        ["Appearance"] = "M12 3A9 9 0 1 0 12 21C17 21 11 15 16 15H18C24 15 21 3 12 3Z M7 11H7.5 M10 7.5H10.5 M15 8H15.5 M9 15H9.5",
        ["Animations"] = "M2 7H7 M4 12H8 M2 17H7 M11 4L22 12 11 20Z",
        ["Backgrounds"] = "M5 4H19Q21 4 21 6V18Q21 20 19 20H5Q3 20 3 18V6Q3 4 5 4Z M3 17L8 12 11 15 16 10 21 15 M7 8H7.5",
        ["Settings"] = "M3 6H7 M11 6H21 M3 12H13 M17 12H21 M3 18H6 M10 18H21 M7 6A2 2 0 1 0 11 6A2 2 0 1 0 7 6 M13 12A2 2 0 1 0 17 12A2 2 0 1 0 13 12 M6 18A2 2 0 1 0 10 18A2 2 0 1 0 6 18",
        ["Updates"] = "M12 3V15 M7 10L12 15 17 10 M4 15V19Q4 21 6 21H18Q20 21 20 19V15",
        ["About"] = "M3 12A9 9 0 1 0 21 12A9 9 0 1 0 3 12Z M11 11H12V16 M11 16H13 M12 7.5V8",
        ["Search"] = "M3 10A7 7 0 1 0 17 10A7 7 0 1 0 3 10Z M15 15L21 21",
        ["Chevron"] = "M9 5L16 12 9 19"
    };

    static Viewbox Symbol(string name, double size = 18)
    {
        var stroke = new VectorPath
        {
            Data = Geometry.Parse(Symbols[name]), StrokeThickness = 1.8,
            StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
        };
        stroke.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding()
        {
            Source = stroke,
            Path = new PropertyPath(System.Windows.Documents.TextElement.ForegroundProperty)
        });
        return new Viewbox
        {
            Child = Add(new Grid { Width = 24, Height = 24 }, stroke),
            Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center
        };
    }

    readonly Dictionary<string, (Button Item, TextBlock Label)> destinations = new();
    readonly Dictionary<string, (Button Header, Border Rule, StackPanel Items, RotateTransform Angle)> groups = new();
    readonly List<FrameworkElement> expandedOnly = [];
    readonly Border highlight = new()
    {
        Height = 36, Margin = new(9, 0, 9, 0), VerticalAlignment = VerticalAlignment.Top,
        CornerRadius = new(8), IsHitTestVisible = false, Visibility = Visibility.Hidden
    };
    readonly TranslateTransform indicator = new();
    string? activePage;
    ScrollViewer navScroll = null!;
    Button navSearch = null!, navProfile = null!;
    bool positioning;
    int highlightTicket;

    static void ColorIcon(FrameworkElement icon, string color) =>
        icon.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, color);

    Button Flat(string label, Action action)
    {
        var button = Btn("", action);
        button.Background = button.BorderBrush = Brushes.Transparent;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Padding = button.Margin = new(0);
        button.ToolTip = label;
        AutomationProperties.SetName(button, label);
        return button;
    }

    Border Navigation()
    {
        var mark = new VectorPath { Data = Flame, Height = 31, Width = 28, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
        mark.SetResourceReference(Shape.FillProperty, "Accent");
        var word = Text("Flared V2", 21, "Ink", true);
        word.Margin = new(8, 0, 0, 0);
        var brand = Flat("Home", () => Navigate("Home"));
        brand.Height = 58;
        brand.Margin = new(16, 0, 16, 0);
        brand.Content = Add(new DockPanel(), mark, word);

        var lens = Symbol("Search", 17);
        var prompt = Text("Search", 13, "Quiet");
        var shortcut = Text("Ctrl K", 11, "Quiet", true);
        var cap = new Border { Child = shortcut, BorderThickness = new(1), CornerRadius = new(4), Padding = new(3, 0, 3, 0), VerticalAlignment = VerticalAlignment.Center };
        shortcut.Margin = new(2, 1, 2, 1);
        cap.SetResourceReference(Border.BorderBrushProperty, "FieldEdge");
        DockPanel.SetDock(cap, Dock.Right);
        ColorIcon(lens, "Quiet");
        lens.Margin = new(0, 0, 6, 0);
        navSearch = Flat("Search pages, Ctrl + K", Search);
        navSearch.Height = 35;
        navSearch.SetResourceReference(BackgroundProperty, "Base");
        navSearch.SetResourceReference(BorderBrushProperty, "Edge");
        navSearch.Content = Add(new DockPanel(), cap, lens, prompt);

        var bottom = new Border { BorderThickness = new(0, 1, 0, 0), Padding = new(8, 6, 8, 6) };
        bottom.SetResourceReference(Border.BorderBrushProperty, "Edge");
        navProfile = Flat("Select preset", () => Navigate("Presets"));
        var current = Text("", 13, "Ink", true);
        current.SetBinding(TextBlock.TextProperty, "Current.Name");
        current.TextWrapping = TextWrapping.NoWrap;
        current.TextTrimming = TextTrimming.CharacterEllipsis;
        var status = Text("", 12, "Quiet");
        status.SetBinding(TextBlock.TextProperty, "Status");
        current.Margin = status.Margin = new(0, 1, 0, 1);
        var profile = Stack(current, status);
        traySignal.Fill = Paint("#969FB5");
        var version = Text("v2.2.0", 11, "Quiet");
        DockPanel.SetDock(version, Dock.Right);
        navProfile.Content = Add(new DockPanel { Height = 43 }, version, traySignal, profile);
        bottom.Child = navProfile;
        expandedOnly.AddRange([word, prompt, cap, profile, version]);

        var rail = new Border { Width = 3, Height = 18, CornerRadius = new(2), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        rail.SetResourceReference(Border.BackgroundProperty, "Accent");
        highlight.Child = rail;
        highlight.RenderTransform = indicator;
        highlight.SetResourceReference(Border.BackgroundProperty, "AccentWash");
        foreach (var (group, names) in sections)
        {
            var items = Stack();
            var rule = Divider();
            rule.Margin = new(18, 6, 18, 6);
            var arrow = Symbol("Chevron", 12);
            var angle = new RotateTransform();
            arrow.RenderTransformOrigin = new(.5, .5);
            arrow.RenderTransform = angle;
            ColorIcon(arrow, "Quiet");
            var heading = Flat(group, () => Fold(group, !folded.Contains(group), true));
            heading.Height = 31;
            heading.Margin = new(11, 4, 11, 0);
            heading.Padding = new(5, 0, 8, 0);
            heading.Content = Pair(Text(group, 11, "Quiet", true), arrow);
            groups[group] = (heading, rule, items, angle);
            Add(nav, heading, rule, items);
            foreach (var page in names)
            {
                var item = Flat(page, () => { if (vm.Page != page) Navigate(page); });
                var icon = Symbol(page, 18);
                var label = Text(page, 13);
                label.TextWrapping = TextWrapping.NoWrap;
                label.TextTrimming = TextTrimming.CharacterEllipsis;
                label.Margin = new(10, 0, 2, 0);
                item.Height = 36;
                item.Margin = new(9, 1, 9, 1);
                item.Content = Add(new DockPanel(), icon, label);
                item.SetResourceReference(ForegroundProperty, "Quiet");
                label.SetResourceReference(ForegroundProperty, "Quiet");
                items.Children.Add(item);
                destinations[page] = (item, label);
            }
        }
        nav.SizeChanged += (_, _) => PositionHighlight(false);
        navScroll = Scroll(Add(new Grid(), highlight, nav));
        DockPanel.SetDock(brand, Dock.Top);
        DockPanel.SetDock(navSearch, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        var frame = new Border
        {
            Child = Add(new DockPanel(), brand, navSearch, bottom, navScroll),
            BorderThickness = new(0, 0, 1, 0), ClipToBounds = true
        };
        frame.SetResourceReference(Border.BackgroundProperty, "Side");
        frame.SetResourceReference(Border.BorderBrushProperty, "Edge");
        DockPanel.SetDock(frame, Dock.Left);
        return frame;
    }

    void Fold(string group, bool fold, bool animate)
    {
        var (_, _, items, angle) = groups[group];
        if (fold)
            folded.Add(group);
        else
            folded.Remove(group);
        bool open = collapsed || !fold;
        if (animate && Transitions)
        {
            Reveal(items, open);
            Change(angle, RotateTransform.AngleProperty, open ? 90 : 0);
        }
        else
        {
            items.BeginAnimation(HeightProperty, null);
            items.BeginAnimation(OpacityProperty, null);
            items.RenderTransform = Transform.Identity;
            items.IsHitTestVisible = open;
            items.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            angle.BeginAnimation(RotateTransform.AngleProperty, null);
            angle.Angle = open ? 90 : 0;
        }
        if (activePage != null && sections[group].Contains(activePage) && !open)
            highlight.Visibility = Visibility.Hidden;
    }

    void LayoutNavigation(bool animate)
    {
        var details = collapsed ? Visibility.Collapsed : Visibility.Visible;
        foreach (var element in expandedOnly)
            element.Visibility = details;
        foreach (var (group, parts) in groups)
        {
            parts.Header.Visibility = details;
            parts.Rule.Visibility = collapsed && group != "GENERAL" ? Visibility.Visible : Visibility.Collapsed;
            Fold(group, folded.Contains(group), false);
        }
        foreach (var (item, label) in destinations.Values)
        {
            item.Padding = new(collapsed ? 0 : 11, 0, 0, 0);
            item.HorizontalContentAlignment = collapsed ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
            label.Visibility = details;
        }
        navSearch.Margin = new(collapsed ? 10 : 14, 0, collapsed ? 10 : 14, 8);
        navSearch.Padding = new(collapsed ? 3 : 10, 0, collapsed ? 0 : 8, 0);
        navSearch.HorizontalContentAlignment = navProfile.HorizontalContentAlignment =
            collapsed ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
        traySignal.Margin = collapsed ? new(0) : new(8, 0, 11, 0);
        side.Width = collapsed ? 64 : S.Theme.Width;
        // Change the actual layout once, then move only the visual layer during the transition.
        if (animate && Transitions)
            Enter((FrameworkElement)side.Child, 185, 0, 0, collapsed ? 6 : -10);
    }

    void ToggleNavigation()
    {
        bool before = Narrow;
        collapsed = S.CompactNavigation = !collapsed;
        LayoutNavigation(true);
        Save();
        if (before != Narrow)
            Reflow();
        ScheduleHighlight(false);
    }

    void SelectDestination(string page)
    {
        if (activePage == page)
            return;
        void StyleEntry(string name, bool active)
        {
            var (item, label) = destinations[name];
            item.SetResourceReference(ForegroundProperty, active ? "AccentText" : "Quiet");
            label.SetResourceReference(ForegroundProperty, active ? "Ink" : "Quiet");
            label.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        }
        if (activePage != null)
            StyleEntry(activePage, false);
        StyleEntry(page, true);
        var group = sections.Single(g => g.Value.Contains(page)).Key;
        if (!collapsed && folded.Contains(group))
            Fold(group, false, false);
        activePage = page;
        ScheduleHighlight(true);
    }

    void ScheduleHighlight(bool animate)
    {
        positioning = true;
        var ticket = ++highlightTicket;
        Dispatcher.InvokeAsync(() =>
        {
            if (ticket != highlightTicket || closing) return;
            positioning = false;
            PositionHighlight(animate);
            if (activePage != null && destinations[activePage].Item.IsVisible)
                destinations[activePage].Item.BringIntoView();
        }, DispatcherPriority.Loaded);
    }

    void PositionHighlight(bool animate)
    {
        if (activePage == null || positioning)
            return;
        var item = destinations[activePage].Item;
        if (!item.IsVisible || item.Parent is StackPanel { IsHitTestVisible: false })
        {
            highlight.Visibility = Visibility.Hidden;
            return;
        }
        var y = item.TranslatePoint(new Point(), nav).Y;
        if (animate && Transitions && highlight.IsVisible && Math.Abs(y - indicator.Y) < 310)
            Change(indicator, TranslateTransform.YProperty, y, 205);
        else
        {
            indicator.BeginAnimation(TranslateTransform.YProperty, null);
            indicator.Y = y;
            if (animate && Transitions)
                highlight.BeginAnimation(OpacityProperty, Tween(.3, 1, 155));
        }
        highlight.Visibility = Visibility.Visible;
    }
}
