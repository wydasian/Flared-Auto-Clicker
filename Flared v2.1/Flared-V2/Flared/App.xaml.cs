using System.Windows;
namespace Flared;

public partial class App : Application
{
    static readonly Mutex Single = new(false, @"Local\Flared.Automation.1");
    // A second launch can restore the existing window. This event never starts input.
    readonly EventWaitHandle restore = new(false, EventResetMode.AutoReset, @"Local\Flared.Restore.1");
    RegisteredWaitHandle? listener;
    protected override void OnExit(ExitEventArgs e)
    {
        listener?.Unregister(null);
        restore.Dispose();
        base.OnExit(e);
    }
    public static readonly bool Reviewing = Environment.GetCommandLineArgs().Contains("--visual-review");
    public static readonly string Root = Directory.CreateDirectory(Reviewing ? Path.Combine(Path.GetTempPath(), "FlaredReview-" + Environment.ProcessId) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Flared")).FullName;
    public static string FileAt(string file) => Path.Combine(Root, file);
    public static void Log(Exception e)
    {
        try
        {
            File.AppendAllText(FileAt("errors.log"), DateTime.Now + " " + e + "\n");
        }
        catch { }
    }
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            if (!Single.WaitOne(0))
            {
                if (!Reviewing)
                    restore.Set();
                Shutdown();
                return;
            }
        }
        catch (AbandonedMutexException) { }
        AppDomain.CurrentDomain.UnhandledException += (_, a) => { (MainWindow as Shell)?.Stop(); if (a.ExceptionObject is Exception ex) Log(ex); };
        DispatcherUnhandledException += (_, a) =>
        {
            Log(a.Exception);
            if (Reviewing)
            {
                a.Handled = true;
                Shutdown(1);
                return;
            }
            if (MainWindow is Shell s && s.IsLoaded)
            {
                s.Stop();
                s.Notify(a.Exception.Message, "Error");
                a.Handled = true;
            }
        };
        try
        {
            var shell = new Shell();
            MainWindow = shell;
            shell.Show();
            if (!Reviewing)
                listener = ThreadPool.RegisterWaitForSingleObject(restore, (_, _) =>
                {
                    if (!Dispatcher.HasShutdownStarted)
                        Dispatcher.InvokeAsync(shell.Bring);
                }, null, Timeout.Infinite, false);
        }
        catch (Exception ex) { Log(ex); if (!Reviewing) MessageBox.Show(ex.Message, "Flared V2"); Shutdown(1); }
    }
}
