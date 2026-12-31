using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.IO.Pipes;
using System.Text.Json;
using System.Diagnostics;
using Forms = System.Windows.Forms;
using IconType = System.Drawing.Icon;
namespace Flared;

public partial class Shell
{
    readonly Forms.NotifyIcon tray = new();
    readonly IconType idleIcon = IconFile("Flared"), activeIcon = IconFile("Active");
    static IconType IconFile(string name) => new(Application.GetResourceStream(new Uri("pack://application:,,,/" + name + ".ico")).Stream, 32, 32);
    WindowState lastVisibleState = WindowState.Normal;
    bool initialized;
    void WindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState != WindowState.Minimized)
            lastVisibleState = WindowState;
        else if ((S.Tray || trayOverride) && tray.Visible)
        {
            // Defer until the native state transition has finished. Restore wins races.
            Dispatcher.InvokeAsync(() =>
            {
                if (!closing && (S.Tray || trayOverride) && tray.Visible && WindowState == WindowState.Minimized)
                    Hide();
            });
        }
        BackgroundArt();
    }
    internal void Bring()
    {
        if (closing || exiting)
            return;
        if (!IsVisible)
            Show();
        if (WindowState == WindowState.Minimized)
            WindowState = lastVisibleState;
        Activate();
    }
    void InitTray()
    {
        tray.Icon = idleIcon;
        tray.Text = Title;
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Bring(); };
        UpdateMenu();
        tray.Visible = true;
    }
    void UpdateMenu()
    {
        var old = tray.ContextMenuStrip;
        var m = new Forms.ContextMenuStrip();
        m.Items.Add("Open Flared V2", null, (_, _) => Bring());
        m.Items.Add("Start / Stop", null, (_, _) => ToggleSession());
        var items = new Forms.ToolStripMenuItem("Select Preset");
        foreach (var p in S.Profiles)
            items.DropDownItems.Add(p.Name, null, (_, _) => Dispatcher.InvokeAsync(() => SelectProfile(p)));
        m.Items.Add(items);
        m.Items.Add("Toggle Game Mode", null, (_, _) => { Bring(); ToggleGame(); });
        m.Items.Add("Show / Hide Overlay", null, (_, _) => ToggleOverlay());
        m.Items.Add("Settings", null, (_, _) => { Bring(); Navigate("Settings"); });
        m.Items.Add("Exit", null, (_, _) => Close());
        tray.ContextMenuStrip = m;
        old?.Dispose();
    }
    Window? overlay;
    TextBlock? overlayText;
    [DllImport("user32.dll")] static extern nint GetWindowLongPtrW(nint hwnd, int index);
    [DllImport("user32.dll")] static extern nint SetWindowLongPtrW(nint hwnd, int index, nint value);
    void ToggleOverlay()
    {
        if (overlay != null)
        {
            overlay.Close();
            return;
        }
        var w = overlay = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Topmost = true,
            ShowInTaskbar = false,
            ShowActivated = false,
            Width = Math.Clamp(S.W, 140, 1000),
            Height = Math.Clamp(S.H, 75, 900),
            MinWidth = 140,
            MinHeight = 75,
            Opacity = S.Alpha,
            Foreground = BrushOf("Ink"),
            Background = BrushOf("Panel"),
            Left = Math.Clamp(S.X, 0, SystemParameters.WorkArea.Width - 100),
            Top = Math.Clamp(S.Y, 0, SystemParameters.WorkArea.Height - 55),
            ResizeMode = S.Locked || S.Through ? ResizeMode.NoResize : ResizeMode.CanResizeWithGrip
        };
        w.MouseLeftButtonDown += (_, _) => { if (!S.Locked && !S.Through) w.DragMove(); };
        overlayText = Text("");
        overlayText.Foreground = Paint(S.OverlayColor);
        w.Content = new Border { Padding = new(14), Child = overlayText };
        w.Closed += (_, _) => { S.X = w.Left; S.Y = w.Top; S.W = w.ActualWidth; S.H = w.ActualHeight; overlay = null; Save(); };
        w.Show();
        if (Transitions && w.Content is Border panel)
            Enter(panel, 205, 8, 0, 0, .96);
        var handle = new WindowInteropHelper(w).Handle;
        if (S.Through)
            SetWindowLongPtrW(handle, -20, GetWindowLongPtrW(handle, -20) | 0x20 | 0x08000000);
        UpdateOverlay();
    }
    void UpdateOverlay()
    {
        if (overlay == null)
            return;
        string Value(string key) => key switch
        {
            "Status" => vm.Status,
            "Actual CPS" => E.Actual.ToString(),
            "CDC" => (E.Running ? running! : P).Rate.Duty + "%",
            "Preset" => P.Name,
            "Clicks" => E.Clicks.ToString(),
            "Game Mode" => GameStatus,
            _ => Metric(key)
        };
        overlayText!.Text = "FLARED V2\n\n" + string.Join("\n", S.Metrics.Select(k => k + "    " + Value(k)));
    }
    FrameworkElement OverlayOptions()
    {
        void Reopen()
        {
            if (overlay != null)
            {
                ToggleOverlay();
                ToggleOverlay();
            }
        }
        var checks = GridOf(3);
        foreach (var name in new[] { "Status", "Actual CPS", "CDC", "Preset", "Clicks", "FPS", "Ping", "CPU", "GPU", "Game Mode" })
            checks.Children.Add(Toggle(name, S.Metrics.Contains(name), v => { if (v) S.Metrics.Add(name); else S.Metrics.Remove(name); }));
        return Card(Pair(TitleOf("Floating overlay"), Btn("Toggle   /   " + S.OverlayKey, ToggleOverlay, true)), checks,
            Toggle("Lock position", S.Locked, v => { S.Locked = v; Reopen(); }), Toggle("Click through", S.Through, v => { S.Through = v; Reopen(); }),
            Range("Opacity", S.Alpha, .2, 1, .05, v => { S.Alpha = v; if (overlay != null) overlay.Opacity = v; }),
            Pair(Text("Overlay accent"), ColorField(S.OverlayColor, v => { S.OverlayColor = v; Reopen(); })));
    }
    NamedPipeClientStream? discord;
    long nextPresence;
    readonly long launched = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    async void Presence()
    {
        nextPresence = Environment.TickCount64 + 30000;
        if (!S.Discord || Distribution.DiscordId == "")
        {
            discord?.Dispose();
            discord = null;
            return;
        }
        using var timeout = new CancellationTokenSource(2000);
        var token = timeout.Token;
        async Task Send(int opcode, object value)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(value);
            var stream = discord!;
            await stream.WriteAsync(BitConverter.GetBytes(opcode), token);
            await stream.WriteAsync(BitConverter.GetBytes(bytes.Length), token);
            await stream.WriteAsync(bytes, token);
            byte[] header = new byte[8];
            await stream.ReadExactlyAsync(header, token);
            int size = BitConverter.ToInt32(header, 4);
            if (size is < 0 or > 65536)
                throw new IOException();
            await stream.ReadExactlyAsync(new byte[size], token);
        }
        try
        {
            if (discord == null)
            {
                discord = new(".", "discord-ipc-0", PipeDirection.InOut, PipeOptions.Asynchronous, System.Security.Principal.TokenImpersonationLevel.Identification);
                await discord.ConnectAsync(600, token);
                await Send(0, new
                {
                    v = 1,
                    client_id = Distribution.DiscordId
                });
            }
            await Send(1, new
            {
                cmd = "SET_ACTIVITY",
                args = new
                {
                    pid = Environment.ProcessId,
                    activity = new
                    {
                        details = "Using Flared V2",
                        state = vm.Page,
                        timestamps = new
                        {
                            start = launched
                        }
                    }
                },
                nonce = Guid.NewGuid()
            });
        }
        catch { discord?.Dispose(); discord = null; }
    }
}
