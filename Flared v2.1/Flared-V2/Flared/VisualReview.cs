using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Flared;

public partial class Shell
{
    // Dedicated Windows CI process, with a fresh local profile and input disabled.
    async Task Review()
    {
        async Task Capture(string name, FrameworkElement? target = null)
        {
            await Task.Delay(500);
            await Dispatcher.InvokeAsync(UpdateLayout, DispatcherPriority.ApplicationIdle);
            var view = target ?? root;
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth), (int)Math.Ceiling(view.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            if (target == null)
                bitmap.Render(root);
            else
            {
                // Popup has a separate HWND. Capture the menu in its own coordinates.
                var drawing = new DrawingVisual();
                using (var context = drawing.RenderOpen())
                    context.DrawRectangle(new VisualBrush(view), null, new Rect(view.RenderSize));
                bitmap.Render(drawing);
            }
            var output = new PngBitmapEncoder();
            output.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(App.FileAt(name + ".png"));
            output.Save(stream);
        }
        static T? Find<T>(DependencyObject element, Func<T, bool> matches) where T : DependencyObject
        {
            if (element is T match && matches(match))
                return match;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
                if (Find(VisualTreeHelper.GetChild(element, i), matches) is T result)
                    return result;
            return null;
        }
        async Task ReviewPicker()
        {
            var picker = Find<ComboBox>(body, c => c.Tag is "Time") ?? throw new InvalidOperationException("No rate picker.");
            if (picker.Template?.FindName("Clock", picker) is not FrameworkElement { Visibility: Visibility.Visible }
                || picker.Template.FindName("Choice", picker) is not TextBlock { Text: "Per second" })
                throw new InvalidOperationException("Rate picker is missing its icon or label.");

            async Task Menu(string name)
            {
                picker.IsDropDownOpen = true;
                try
                {
                    await Dispatcher.InvokeAsync(UpdateLayout, DispatcherPriority.ApplicationIdle);
                    if (picker.Template.FindName("PART_Popup", picker) is not Popup { IsOpen: true, Child: FrameworkElement list })
                        throw new InvalidOperationException("Rate menu did not open.");
                    await Capture(name, list);
                    if (picker.ItemContainerGenerator.ContainerFromIndex(picker.SelectedIndex) is not ComboBoxItem row
                        || row.Template?.FindName("Check", row) is not FrameworkElement { Visibility: Visibility.Visible })
                        throw new InvalidOperationException("Rate selection has no checkmark.");
                }
                finally { picker.IsDropDownOpen = false; }
            }

            var cps = P.Rate.Cps;
            await Menu("Rate-menu");
            ApplyTheme(ArcticWhite());
            picker.SelectedIndex = 1;
            await Capture("Rate-minute-light");
            var field = Find<TextBox>(body, t => AutomationProperties.GetName(t) == "Clicks per minute");
            if (!picker.IsLoaded || P.Rate.Cps != cps || field?.Text != (cps * 60).ToString("0.##"))
                throw new InvalidOperationException("Rate conversion lost the picker or changed the click speed.");
            await Menu("Rate-menu-light");
            picker.SelectedIndex = 0;
            ApplyTheme();
        }
        try
        {
            ShowModal(FlameIntro());
            await Capture("Flame");
            CloseModal();
            Setup();
            await Capture("Setup");
            var more = Find<Button>(modal, b => b.Name == "SetupMore") ?? throw new InvalidOperationException("No setup disclosure.");
            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Capture("Setup-expanded");
            CloseModal();
            foreach (var page in Pages)
            {
                Navigate(page);
                await Capture(page);
                if (page == "Tweaks")
                {
                    var search = Find<TextBox>(body, t => AutomationProperties.GetName(t) == "Search Tweaks")
                        ?? throw new InvalidOperationException("No tweak search.");
                    search.Text = "Roblox";
                    await Capture("Filtered-tweaks");
                    search.Text = "";
                }
                if (page == "Presets")
                {
                    var previous = P with { };
                    var load = Find<Button>(body, b => AutomationProperties.GetName(b) == "Load Godlike MS")
                        ?? throw new InvalidOperationException("Community preset missing.");
                    load.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (P != (previous with { Left = new(22.37, .46) }) || E.Running)
                        throw new InvalidOperationException("Preset load changed unrelated values.");
                    await Capture("Preset-loaded");
                    P.Left = previous.Left;
                }
                if (page == "Auto Clicker")
                    await ReviewPicker();
            }
            for (int index = 0; index < 24; index++)
            {
                Navigate("Presets");
                RefreshCurrent();
                destinations["Hotkeys"].Item.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                destinations["Auto Clicker"].Item.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            await Dispatcher.InvokeAsync(UpdateLayout, DispatcherPriority.ApplicationIdle);
            if (vm.Page != "Auto Clicker" || activePage != vm.Page || E.Running)
                throw new InvalidOperationException("Navigation returned to a previous page.");
            await Capture("Rapid-navigation");
            var eco = Find<Button>(body, b => b.Content as string == "Eco")
                ?? throw new InvalidOperationException("Timing controls missing.");
            eco.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            eco.BringIntoView();
            await Capture("Eco");
            if (P.Precision != "Eco")
                throw new InvalidOperationException("Eco was not selected.");
            P.Precision = "Balanced";
            motionReset?.Invoke();
            Navigate("Auto Clicker");
            var originalBody = body.Content;
            ToggleNavigation();
            await Capture("Compact-navigation");
            if (!collapsed || !highlight.IsVisible || !ReferenceEquals(body.Content, originalBody))
                throw new InvalidOperationException("Compact sidebar lost its page or selection.");
            ToggleNavigation();
            var slider = Find<Slider>(body, s => AutomationProperties.GetName(s) == "Pressed (%)")
                ?? throw new InvalidOperationException("Missing duty slider.");
            var prior = P.Rate.Duty;
            slider.Value = 65;
            await Capture("Click-duty-cycle");
            if (P.Rate.Duty != 65 || slider.Template?.FindName("PART_Track", slider) is not Track { Thumb: not null, Value: 65 })
                throw new InvalidOperationException("Duty slider is disconnected.");
            slider.Value = prior;
            WindowState = WindowState.Minimized;
            await Task.Delay(250);
            if (!IsVisible || !ShowInTaskbar || S.Tray || WindowState != WindowState.Minimized)
                throw new InvalidOperationException("Unexpected tray minimization.");
            Bring();
            await Capture("Restored");
            if (WindowState == WindowState.Minimized || !IsVisible || !ReferenceEquals(body.Content, originalBody))
                throw new InvalidOperationException("Restore lost the window or page.");
            interval = true;
            P.Output = "Keyboard";
            P.Limit = "Seconds";
            P.Hold = P.Vary = P.Double = true;
            Navigate("Auto Clicker");
            await Capture("Clicker-alternate");
            interval = false;
            P.Output = "Left";
            P.Limit = "Unlimited";
            P.Hold = P.Vary = P.Double = false;
            S.Speed = 2;
            Navigate("Animations");
            Notify("Motion preview", "Success");
            await Capture("Motion-fast");
            HideNotice();
            S.Speed = .5;
            S.Reduced = true;
            Navigate("Animations");
            if (Animate || Interactive || Transitions)
                throw new InvalidOperationException("Reduced motion failed.");
            await Capture("Motion-reduced");
            S.Reduced = false;
            S.Motion = false;
            if (Animate || Interactive || Transitions)
                throw new InvalidOperationException("Motion switch failed.");
            S.Motion = true;
            S.Speed = 1;
            Width = 865;
            Height = 640;
            Navigate("Auto Clicker");
            await Capture("Narrow");
            File.WriteAllText(App.FileAt("complete.txt"), "Rendered " + Pages.Length + " pages");
        }
        catch (Exception ex) { App.Log(ex); Environment.ExitCode = 1; }
        finally { Close(); }
    }
}
