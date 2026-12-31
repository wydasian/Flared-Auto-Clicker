using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using static Flared.App;
namespace Flared;

public partial class Shell
{
    readonly System.Collections.Concurrent.ConcurrentQueue<Session> completed = new();
    void DrainResults()
    {
        while (completed.TryDequeue(out var item))
        {
            try
            {
                Result(item);
            }
            catch (Exception e) { Log(e); if (!closing) Notify("Unable to display session result.", "Error"); }
        }
    }
    string inputNote = "";
    int? pendingStart;
    long countdownEnd;
    async void StartFromButton()
    {
        if (E.Running || pendingStart == epoch)
        {
            Stop();
            pendingStart = null;
            return;
        }
        int stamp = Interlocked.Increment(ref epoch);
        countdownEnd = Environment.TickCount64 + 2000;
        pendingStart = stamp;
        Notify("Move the pointer to your target. Starting in two seconds. F12 cancels.");
        await Task.Delay(2000);
        if (pendingStart != stamp)
            return;
        pendingStart = null;
        if (stamp == Volatile.Read(ref epoch) && !closing && vm.Page == "Auto Clicker")
            Start();
    }
    public void Stop()
    {
        Interlocked.Increment(ref epoch);
        E.Stop();
    }
    void Start(string? output = null)
    {
        pendingStart = null;
        DrainResults();
        if (exiting || closing || restoringExit || busy || Reviewing || E.Running || !S.Setup || modal.Visibility == Visibility.Visible)
            return;
        var p = P with
        {
            Output = output ?? P.Output
        };
        if (p.Output == "Keyboard" && (p.Key == S.Emergency || p.Key == "F12"))
            throw new InvalidOperationException("Choose a different output key.");
        if (E.Start(p, new NativeOutput(p), static () => true))
        {
            inputNote = "";
            running = p;
            rates.Clear();
            Notify($"{p.Output} started  ·  {S.Emergency} to stop", "Start");
        }
    }
    void ToggleSession()
    {
        if (pendingStart == epoch || E.Running)
            Stop();
        else
            Start();
    }
    void Result(Session session)
    {
        if (holding != null && !E.Running)
            holding = null;
        if (closing)
            return;
        inputNote = session.End switch
        {
            "Stopped" or "Click limit" or "Time limit" => "",
            _ => session.End
        };
        Notify($"{session.End}   ·   {session.Clicks:N0} inputs", session.End switch
        {
            "Stopped" => "Stop",
            "Click limit" or "Time limit" => "Complete",
            _ => "Error"
        });
    }
    void OnKey(string key, bool down)
    {
        if (exiting || Reviewing || closing)
            return;
        if (!down)
        {
            if (holding == key)
            {
                holding = null;
                Stop();
            }
            return;
        }
        if (recording != null)
        {
            if (key == "Escape")
            {
                CloseModal();
                return;
            }
            var cb = recording;
            CloseModal();
            cb(key);
            return;
        }
        if (modal.Visibility == Visibility.Visible || !S.Setup)
            return;
        if (key == S.OverlayKey)
        {
            ToggleOverlay();
            return;
        }
        if (Keyboard.FocusedElement is TextBox && IsActive)
            return;
        var match = S.Profiles.Find(p => p.Switch == key);
        if (match != null)
        {
            SelectProfile(match);
            return;
        }
        if (key != P.Activate && key != P.Primary && key != P.Secondary)
            return;
        if (pendingStart == epoch)
        {
            Stop();
            pendingStart = null;
            return;
        }
        if (E.Running)
        {
            if (holding == null)
                Stop();
            return;
        }
        Start(key == P.Primary ? "Left" : key == P.Secondary ? "Right" : null);
        holding = E.Running && P.Hold ? key : null;
    }
    void SelectProfile(Profile p)
    {
        Stop();
        pendingStart = null;
        S.Selected = p.Name;
        motionReset?.Invoke();
        Save();
        if (vm.Page is "Presets" or "Auto Clicker" or "Hotkeys" or "Animations")
            RefreshCurrent();
        UpdateMenu();
    }
    FrameworkElement Macro()
    {
        var icon = new System.Windows.Shapes.Path { Data = Geometry.Parse("M3 4 L19 14 3 24Z M23 4 L23 24 M29 4 L29 24"), Stroke = BrushOf("Accent"), StrokeThickness = 2, Stretch = Stretch.Uniform, Width = 46, Height = 46, Margin = new(12) };
        if (Transitions)
            Enter(icon, 275, 10, 80, 0, .72);
        var title = Text("Coming Soon!", 26, "Ink", true);
        title.TextAlignment = TextAlignment.Center;
        return new Border { Child = Stack(icon, title, Hint("Macro functionality is currently in development.")), HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 140, 0, 0) };
    }
    FrameworkElement BindingsPage()
    {
        UIElement Bind(string name, string value, Action<string> set, bool clear = false)
        {
            void Apply(string key)
            {
                set(key);
                try
                {
                    S.Validate();
                }
                catch { set(value); throw; }
                emergency = S.Emergency;
                Save();
                Navigate("Hotkeys");
            }
            var button = Btn(value == "" ? "Assign" : value, () =>
            {
                Stop();
                recording = Apply;
                Dialog(TitleOf("Press Any Key"), Hint("Ctrl, Alt and Shift combinations or mouse side buttons. Escape cancels. F12 stays reserved."), Btn("Cancel", CloseModal));
            });
            return Pair(Text(name), clear ? Row(button, Btn("Clear", () => Apply(""))) : button);
        }
        return Stack(Card(TitleOf("Active preset"), Bind("Start / stop", P.Activate, k => P.Activate = k), Bind("Left profile", P.Primary, k => P.Primary = k), Bind("Right profile", P.Secondary, k => P.Secondary = k), Bind("Select " + P.Name, P.Switch, k => P.Switch = k, true)),
            Card(TitleOf("Global"), Bind("Toggle overlay", S.OverlayKey, k => S.OverlayKey = k), Bind("Emergency stop", S.Emergency, k => S.Emergency = k), Hint("F12 always stops output, even if another stop key is assigned."), Btn("Restore F12", () => { S.Emergency = emergency = "F12"; Save(); Navigate("Hotkeys"); })));
    }
    void AddProfile(Profile p)
    {
        string name = p.Name;
        for (int i = 2; S.Profiles.Any(x => x.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase)); i++)
        {
            string suffix = " " + i;
            p.Name = name[..Math.Min(name.Length, 60 - suffix.Length)] + suffix;
        }
        S.Profiles.Add(p);
        try
        {
            S.Validate();
        }
        catch { S.Profiles.Remove(p); throw; }
        SelectProfile(p);
    }
    FrameworkElement Presets()
    {
        var list = Stack();
        var editing = P;
        Button? activeButton = null;
        string Label(Profile p) => $"{p.Symbol}    {p.Name}    /    {p.Rate.Cps:0.##} CPS     {p.Switch}";
        void Retitle()
        {
            if (activeButton != null)
                activeButton.Content = Label(editing);
        }
        foreach (var profile in S.Profiles.OrderByDescending(p => p.Favorite))
        {
            var b = Btn(Label(profile), () => SelectProfile(profile), profile == P);
            if (ReferenceEquals(profile, editing))
                activeButton = b;
            b.BorderBrush = Paint(profile.Color);
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            list.Children.Add(Pair(b, Btn(profile.Favorite ? "★" : "☆", () => { profile.Favorite = !profile.Favorite; Save(); Navigate("Presets"); })));
        }
        var editor = Card(TitleOf("Edit preset"),
            Pair(Text("Name"), Edit(P.Name, v => { if (v.Length is 0 or > 60 || S.Profiles.Any(p => !ReferenceEquals(p, editing) && p.Name.Equals(v, StringComparison.OrdinalIgnoreCase))) throw new InvalidDataException("Choose a unique name."); if (S.DefaultPreset == editing.Name) S.DefaultPreset = v; if (S.Selected == editing.Name) S.Selected = v; editing.Name = v; UpdateMenu(); Retitle(); }, "Name")),
            Pair(Text("Icon"), Edit(editing.Symbol, v => { editing.Symbol = v; Retitle(); }, "Symbol")),
            Pair(Text("Color"), ColorField(editing.Color, v => { editing.Color = v; if (activeButton != null) activeButton.BorderBrush = Paint(v); })),
            Pair(Text("Auto-select for"), Edit(editing.Associate, v => editing.Associate = v, "Process name, with or without .exe")),
            Hint("Selecting a preset never starts output."),
            Row(Btn("Edit timing", () => Navigate("Auto Clicker")), Btn("Hotkeys", () => Navigate("Hotkeys")), Btn("Export", () => Export("preset", f => Store.Save(f, P))),
            Btn("Delete", () => { if (S.Profiles.Count > 1 && Confirm("Delete " + P.Name + "?")) { if (S.DefaultPreset == P.Name) S.DefaultPreset = ""; S.Profiles.Remove(P); SelectProfile(S.Profiles[0]); } })));
        return Stack(CommunityPresets(Retitle), Row(Btn("New preset", () => AddProfile(new()), true), Btn("Duplicate", () => AddProfile(P with { Switch = "", Associate = "" })), Btn("Import", () => Open(f => AddProfile(Store.Read<Profile>(f, p => p.Validate())))),
            Btn("Restore examples", () => { if (Confirm("Replace all presets with examples?")) { S.Profiles = Profile.Defaults(); S.DefaultPreset = ""; SelectProfile(S.Profiles[1]); } })), GridOf(Narrow ? 1 : 2, Card(list), editor));
    }
}
