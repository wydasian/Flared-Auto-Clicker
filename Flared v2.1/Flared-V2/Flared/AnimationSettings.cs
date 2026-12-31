using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Flared;

public partial class Shell
{
    FrameworkElement MotionPage()
    {
        var preview = new Grid { Height = 180, ClipToBounds = true };
        var status = Hint("");
        var playback = Hint("");
        void Replay()
        {
            preview.Children.Clear();
            var mark = FlameIntro();
            var wave = new Plot(this, true) { Height = 52, Margin = new(10, 5, 10, 8) };
            wave.Show([], P.Rate.Duty);
            var cycle = Text($"{P.Rate.Cps:0.##} CPS    /    {P.Rate.Duty:0.##}% Click Duty Cycle", 15, "Ink", true);
            var description = Hint("Current profile    ·    " + P.Name);
            var panel = Stack(cycle, wave, description);
            panel.VerticalAlignment = VerticalAlignment.Center;
            panel.Margin = new(10, 0, 22, 0);
            Add(preview, GridOf(2, mark, panel));
            if (Transitions)
                Enter(panel, 250, 12, 100);
            status.Text = !S.Motion ? "Animations off" : S.Reduced ? "Reduced motion" : !SystemParameters.ClientAreaAnimation ?
                "Animation effects are off in Windows." : $"Playing at {S.Speed:0.0}×";
            playback.Text = S.GraphMotion ? "Preview only. No inputs are sent." : "Live graph animation is off.";
        }
        void Changed()
        {
            motionReset?.Invoke();
            BackgroundArt();
            Replay();
        }
        CheckBox Choice(string label, bool value, Action<bool> set) => Toggle(label, value, v => { set(v); Changed(); });
        var play = Btn("Replay", Replay, true);
        var title = Pair(TitleOf("Motion preview"), Row(status, play));
        var speed = Range("Playback speed", S.Speed, .5, 2, .1, n =>
        {
            S.Speed = n;
            if (Animate)
                status.Text = $"Playback speed   {n:0.0}×";
        });
        speed.LostMouseCapture += (_, _) => Changed();
        speed.LostKeyboardFocus += (_, _) => Changed();
        var general = Card(TitleOf("Playback"),
            Choice("Enable animations", S.Motion, v => S.Motion = v),
            Choice("Reduced motion", S.Reduced, v => S.Reduced = v),
            speed, Hint("This speed affects the interface only. Click timing stays the same."),
            Btn("Customize background", () => Navigate("Backgrounds")));
        var effects = Card(TitleOf("Effects"),
            Choice("Flame at startup", S.Intro, v => S.Intro = v),
            Choice("Page and dialog transitions", S.Transitions, v => S.Transitions = v),
            Choice("Control and hover effects", S.Interactions, v => S.Interactions = v),
            Choice("Click ripples", S.Ripples, v => S.Ripples = v),
            Choice("Graphs and counters", S.GraphMotion, v => S.GraphMotion = v),
            Choice("Ambient motion", S.Ambient, v => S.Ambient = v));
        Replay();
        return Stack(Card(title, preview, playback), Narrow ? Stack(general, effects) : GridOf(2, general, effects));
    }
}
