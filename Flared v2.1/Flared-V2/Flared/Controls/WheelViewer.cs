using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Flared;

public partial class Shell
{
    // Animate wheel gestures only. Thumb drags, keyboard moves and focus changes stay native.
    sealed class WheelViewer(Shell shell) : ScrollViewer
    {
        static readonly DependencyProperty PositionProperty = DependencyProperty.Register(
            "Position", typeof(double), typeof(WheelViewer),
            new PropertyMetadata(double.NaN, (d, e) =>
            {
                var viewer = (WheelViewer)d;
                if (viewer.scrolling && e.NewValue is double y && double.IsFinite(y))
                    viewer.ScrollToVerticalOffset(y);
            }));
        double destination;
        bool scrolling;
        int sequence;

        void CancelWheel()
        {
            if (!scrolling)
                return;
            sequence++;
            scrolling = false;
            BeginAnimation(PositionProperty, null);
        }
        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            CancelWheel();
            base.OnPreviewMouseDown(e);
        }
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            CancelWheel();
            base.OnPreviewKeyDown(e);
        }
        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            if (e.Handled)
                return;
            var lines = SystemParameters.WheelScrollLines;
            if (!shell.Transitions || lines == 0 || ScrollableHeight <= 0 || Keyboard.Modifiers != ModifierKeys.None)
            {
                CancelWheel();
                base.OnMouseWheel(e);
                return;
            }
            var distance = lines < 0 ? ViewportHeight : Math.Min(ViewportHeight, lines * 24d);
            var from = VerticalOffset;
            var delta = -e.Delta / 120d * distance;
            bool continuing = scrolling && (destination - from) * delta > 0;
            destination = Math.Clamp((continuing ? destination : from) + delta, 0, ScrollableHeight);
            e.Handled = true;
            var stamp = ++sequence;
            scrolling = true;
            var movement = shell.Tween(from, destination, 155);
            movement.Completed += (_, _) =>
            {
                if (sequence != stamp)
                    return;
                CancelWheel();
                ScrollToVerticalOffset(destination);
            };
            BeginAnimation(PositionProperty, movement);
        }
    }

    ScrollViewer Scroll(UIElement child) => new WheelViewer(this)
    {
        Content = child,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
    };
}
