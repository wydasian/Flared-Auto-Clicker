using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Win32;
using static Flared.App;

namespace Flared;

public partial class Shell : Window
{
    readonly MainViewModel vm;
    Settings S => vm.Config;
    Profile P => vm.Current;
    Engine E => vm.Engine;
    readonly Grid root = new(), wall = new(), main = new(), modal = new();
    readonly StackPanel nav = new(), banner = new();
    readonly ContentControl body = new();
    readonly DispatcherTimer pulse = new() { Interval = TimeSpan.FromMilliseconds(200) }, write = new() { Interval = TimeSpan.FromMilliseconds(500) }, hide = new();
    readonly Hotkeys? keys;
    readonly Border toast;
    readonly CancellationTokenSource shutdown = new();
    readonly HashSet<string> folded = ["PERSONALIZATION", "SYSTEM"];
    readonly Queue<double> rates = new();
    readonly Dictionary<string, string[]> sections = new()
    {
        ["GENERAL"] = ["Home", "Auto Clicker", "Macro", "Hotkeys", "Presets"],
        ["PERFORMANCE"] = ["Game Mode", "Tweaks", "Performance Monitor"],
        ["PERSONALIZATION"] = ["Appearance", "Animations", "Backgrounds"],
        ["SYSTEM"] = ["Settings", "Updates", "About"]
    };
    string[] Pages => sections.Values.SelectMany(x => x).ToArray();
    Border side = null!;
    bool collapsed, closing;
    bool Narrow => ActualWidth / Math.Max(.8, S.Theme.Scale) - (collapsed ? 64 : S.Theme.Width) < 770;
    Action? refresh;
    Action<string>? recording;
    string? holding;
    Profile? running;
    volatile string emergency = "F12";
    int epoch;
    static Image Logo(double size) => new() { Source = BitmapFrame.Create(new Uri("pack://application:,,,/Flared.ico")), Width = size, Height = size, Margin = new(5) };
    public Shell()
    {
        vm = new(Store.Recover<Settings>(FileAt("settings.json"), a => a.Validate(), () => new(), Log));
        if (S.Profiles.Any(p => p.Name == S.DefaultPreset))
            S.Selected = S.DefaultPreset;
        S.First = vm.Page = Gaming.Page(S.First);
        if (!Pages.Contains(S.First))
            S.First = vm.Page = "Home";
        try
        {
            _ = Journal;
        }
        catch (Exception ex) { Log(ex); }
        DataContext = vm;
        Title = "Flared V2";
        Width = 1200;
        Height = 760;
        MinWidth = 840;
        MinHeight = 610;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new("Segoe UI Variable Text, Segoe UI");
        Topmost = S.Top;
        collapsed = S.CompactNavigation;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        WindowChrome.SetWindowChrome(this, new()
        {
            CaptionHeight = 38,
            ResizeBorderThickness = new(6),
            GlassFrameThickness = new(0),
            CornerRadius = new(0),
            UseAeroCaptionButtons = false
        });
        ApplyTheme();
        SetResourceReference(BackgroundProperty, "Base");
        SetResourceReference(ForegroundProperty, "Ink");
        Button Icon(string glyph, string hint, Action f)
        {
            var b = Btn(glyph, f);
            b.FontFamily = new("Segoe Fluent Icons");
            b.ToolTip = hint;
            System.Windows.Automation.AutomationProperties.SetName(b, hint);
            b.Background = b.BorderBrush = Brushes.Transparent;
            b.Padding = new(14, 7, 14, 7);
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            return b;
        }
        var bar = Pair(Row(Icon("\uE700", "Toggle navigation", ToggleNavigation), Hint(Title)),
            Row(SessionStop(),Icon("\uE921", "Minimize", () => WindowState = WindowState.Minimized), Icon("\uE922", "Maximize or restore", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized), Icon("\uE8BB", "Close", ExitFromCaption)));
        DockPanel.SetDock(bar, Dock.Top);
        DockPanel.SetDock(banner, Dock.Top);
        side = Navigation();
        LayoutNavigation(false);
        wall.IsHitTestVisible = false;
        var surface = Add(new DockPanel(), side, Add(new Grid(), wall, Add(new DockPanel(), banner, body)));
        Add(main, Add(new DockPanel(), bar, surface));
        toast = Card();
        toast.MaxWidth = 540;
        toast.VerticalAlignment = VerticalAlignment.Bottom;
        toast.HorizontalAlignment = HorizontalAlignment.Right;
        toast.Margin = new(24);
        toast.Visibility = modal.Visibility = Visibility.Collapsed;
        modal.Background = Paint("#99040814");
        Content = Add(root, main, modal, toast);
        write.Tick += (_, _) => { write.Stop(); Persist(); };
        hide.Tick += (_, _) => HideNotice();
        if (!Reviewing)
        {
            keys = new();
            emergency = S.Emergency;
            keys.Press += (key, down) =>
            {
                if (down && (key == emergency || key.EndsWith("+F12") || key == "F12"))
                {
                    Stop();
                    Dispatcher.InvokeAsync(() => { if (S.Setup) CloseModal(); Notify("Emergency stop", "Emergency"); });
                    return;
                }
                var stamp = Volatile.Read(ref epoch);
                Dispatcher.InvokeAsync(() =>
                {
                    if ((!down || stamp == epoch) && !closing)
                    {
                        try
                        {
                            OnKey(key, down);
                        }
                        catch (Exception error) { Stop(); Notify(error.Message, "Error"); }
                    }
                });
            };
        }
        E.Finished += session =>
        {
            completed.Enqueue(session);
            Dispatcher.InvokeAsync(DrainResults);
        };
        SystemParameters.StaticPropertyChanged += SystemMotionChanged;
        SystemEvents.SessionSwitch += SessionChanged;
        SystemEvents.PowerModeChanged += Power;
        PreviewKeyDown += (_, e) =>
        {
            if (exiting)
                return;
            if (e.Key == Key.Escape && (S.Setup || recording != null))
                CloseModal();
            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control && modal.Visibility != Visibility.Visible && !e.IsRepeat)
            {
                Search();
                e.Handled = true;
            }
        };
        pulse.Tick += (_, _) =>
        {
            Tick();
            UpdateSessionStop();
        };
        SizeChanged += (_, _) =>
        {
            if (initialized && WindowState != WindowState.Minimized && layoutNarrow != Narrow)
                Reflow();
        };
        StateChanged += WindowStateChanged;
        Loaded += async (_, _) =>
        {
            if (initialized)
                return;
            initialized = true;
            BackgroundArt();
            Navigate(vm.Page);
            if (Reviewing)
            {
                await Review();
                return;
            }
            InitTray();
            pulse.Start();
            WatchGames(true);
            await PlayIntro();
            if (!closing && S.Setup && Transitions)
                Enter(body, 280, 12);
            if (!S.Setup && !closing)
                Setup();
        };
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            closing = true;
            Stop();
            E.Join();
            DrainResults();
            shutdown.Cancel();
            pulse.Stop();
            write.Stop();
            hide.Stop();
            keys?.Dispose();
            discord?.Dispose();
            tray.Dispose();
            idleIcon.Dispose();
            activeIcon.Dispose();
            overlay?.Close();
            write.Stop();
            SystemParameters.StaticPropertyChanged -= SystemMotionChanged;
            SystemEvents.SessionSwitch -= SessionChanged;
            SystemEvents.PowerModeChanged -= Power;
            if (!restored)
                Persist();
            if (!reading)
                monitor.Dispose();
        };
    }
    void SystemMotionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SystemParameters.ClientAreaAnimation))
            return;
        Dispatcher.InvokeAsync(() => { if (!closing) motionReset?.Invoke(); });
    }
    bool exiting;
    async void ExitFromCaption()
    {
        if (exiting)
            return;
        if (!Transitions || busy)
        {
            Close();
            return;
        }
        Stop();
        exiting = true;
        root.IsEnabled = false;
        Depart(root, null, 5);
        await Task.Delay(DurationOf(140));
        if (!closing)
            Close();
    }
    void SessionChanged(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason != SessionSwitchReason.SessionUnlock)
            Stop();
    }
    void Power(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend)
            Stop();
    }
    void Save()
    {
        if (closing || restored) return;
        write.Stop();
        write.Start();
        vm.Refresh();
    }
    void Persist()
    {
        try
        {
            S.Validate();
            Store.Save(FileAt("settings.json"), S);
        }
        catch (Exception e) { Log(e); Notify(e.Message, "Error"); }
    }
    bool layoutNarrow;
    void Reflow()
    {
        layoutNarrow = Narrow;
        if (vm.Page is "Auto Clicker" or "Home" or "Settings" or "Appearance" or "Presets" or "Backgrounds")
            Navigate(vm.Page);
    }
    readonly NavigationState navigation = new();
    void RefreshCurrent()
    {
        var stamp = navigation.Version;
        Dispatcher.InvokeAsync(() =>
        {
            if (!closing && navigation.Current(stamp))
                Navigate(vm.Page);
        }, DispatcherPriority.ContextIdle);
    }
    void Navigate(string page)
    {
        if (closing)
            return;
        navigation.Enter();
        page = Gaming.Page(page);
        if (page != vm.Page)
            pendingStart = null;
        if (!Pages.Contains(page))
            page = "Home";
        layoutNarrow = Narrow;
        int direction = Math.Sign(Array.IndexOf(Pages, page) - Array.IndexOf(Pages, vm.Page));
        bool newPage = body.Content == null || direction != 0;
        var scrollOffset = newPage ? 0 : (body.Content as ScrollViewer)?.VerticalOffset ?? 0;
        vm.Page = page;
        vm.Refresh();
        refresh = null;
        SelectDestination(page);
        FrameworkElement content = page switch
        {
            "Home" => Home(),
            "Auto Clicker" => Clicker(),
            "Hotkeys" => BindingsPage(),
            "Presets" => Presets(),
            "Game Mode" => Game(),
            "Tweaks" => Tweaks(),
            "Performance Monitor" => MonitorPage(),
            "Appearance" => Appearance(),
            "Animations" => MotionPage(),
            "Backgrounds" => Backdrops(),
            "Settings" => Preferences(),
            "Updates" => Updates(),
            "About" => About(),
            _ => Macro()
        };
        var layout = Stack();
        layout.Margin = new(24, 14, 24, 22);
        layout.MaxWidth = 1210;
        if (page != "Home")
        {
            var summary = Hint("");
            summary.SetBinding(TextBlock.TextProperty, "Summary");
            summary.TextTrimming = TextTrimming.CharacterEllipsis;
            summary.TextWrapping = TextWrapping.NoWrap;
            summary.MaxWidth = Narrow ? 165 : 320;
            var pageHeader = Pair(Text(page, 23, "Ink", true), summary);
            pageHeader.Margin = new(3, 0, 3, 7);
            layout.Children.Add(pageHeader);
        }
        layout.Children.Add(content);
        var viewer = Scroll(layout);
        viewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        body.Content = viewer;
        if (scrollOffset > 0)
            viewer.ScrollToVerticalOffset(scrollOffset);
        if (newPage)
            AnimatePage(layout, content, direction);
        refresh?.Invoke();
    }
    void Dialog(params UIElement[] items)
    {
        var box = Card(items);
        box.Width = 510;
        box.VerticalAlignment = VerticalAlignment.Center;
        var scroll = Scroll(box);
        scroll.VerticalAlignment = VerticalAlignment.Center;
        if (recording != null)
        {
            var key = Glyph("\uE765");
            key.FontSize = 32;
            key.Margin = new(3, 4, 3, 11);
            key.SetResourceReference(ForegroundProperty, "AccentText");
            ((StackPanel)box.Child).Children.Insert(0, key);
            Drift(key, key, OpacityProperty, .52, 1, 600);
        }
        ShowModal(scroll);
    }
    void Search()
    {
        var field = new TextBox();
        var results = Stack();
        void Find()
        {
            results.Children.Clear();
            foreach (var p in Pages.Where(p => p.Contains(field.Text, StringComparison.OrdinalIgnoreCase)))
                results.Children.Add(Btn(p, () => { CloseModal(); Navigate(p); }));
        }
        field.TextChanged += (_, _) => Find();
        Find();
        field.KeyDown += (_, e) => { if (e.Key == Key.Enter && results.Children.Count > 0) ((Button)results.Children[0]).RaiseEvent(new(Button.ClickEvent)); };
        Dialog(TitleOf("Find a page"), field, results);
        field.Focus();
    }
    public void Notify(string message, string category = "Info")
    {
        if (closing || exiting || S.Muted.Contains(category))
            return;
        if (WindowState == WindowState.Minimized && tray.Visible && category == "Error")
            tray.ShowBalloonTip(4000, "Flared V2", message, System.Windows.Forms.ToolTipIcon.Warning);
        ShowNotice(message, category);
        hide.Stop();
        hide.Interval = TimeSpan.FromSeconds(S.Toast);
        hide.Start();
        if (S.Sound)
            try
            {
                if (S.Sounds.TryGetValue(category, out var path))
                    new System.Media.SoundPlayer(path).Play();
                else
                    System.Media.SystemSounds.Asterisk.Play();
            }
            catch (Exception e) { Log(e); }
    }
}
