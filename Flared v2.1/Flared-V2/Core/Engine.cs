using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
namespace Flared;

public record Session(DateTime Start, string Preset, string Output, long Clicks, double Duration, double Peak, double MeanErrorMs, string End)
{
    public double Average => Duration > 0 ? Clicks / Duration : 0;
}
public interface IOutput
{
    void Send(bool down);
}
public sealed class Engine
{
    readonly object gate = new();
    CancellationTokenSource? source;
    Task? worker;
    long clicks;
    double actual, elapsed, peak, error;
    public bool Running
    {
        get
        {
            lock (gate)
                return worker is { IsCompleted: false };
        }
    }
    public long Clicks => Interlocked.Read(ref clicks);
    public double Actual => Running ? Volatile.Read(ref actual) : 0;
    public double Elapsed => Volatile.Read(ref elapsed);
    public double Peak => Volatile.Read(ref peak);
    public double Error => Volatile.Read(ref error);
    public event Action<Session>? Finished;
    public bool Start(Profile settings, IOutput input, Func<bool> foreground)
    {
        lock (gate)
        {
            if (Running)
                return false;
            var p = settings with
            {
            };
            p.Validate();
            if (!foreground())
                throw new InvalidOperationException("Focus an allowed application first.");
            source?.Dispose();
            source = new();
            clicks = 0;
            elapsed = actual = peak = error = 0;
            var token = source.Token;
            worker = Task.Factory.StartNew(() => Run(p, input, foreground, token), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return true;
        }
    }
    public void Stop()
    {
        lock (gate)
            source?.Cancel();
    }
    public void Join()
    {
        Stop();
        worker?.GetAwaiter().GetResult();
    }
    void Run(Profile p, IOutput input, Func<bool> foreground, CancellationToken token)
    {
        var start = DateTime.Now;
        var clock = Stopwatch.StartNew();
        double Now() => clock.Elapsed.TotalMilliseconds;
        double deadline = p.Seconds == 0 ? double.PositiveInfinity : p.Seconds * 1000;
        bool pressed = false;
        string end = "Stopped";
        try
        {
            using var timer = new PreciseWait(token, p.Precision);
            bool Until(double target)
            {
                while (true)
                {
                    elapsed = Now() / 1000;
                    if (token.IsCancellationRequested)
                        return false;
                    if (Now() >= deadline)
                    {
                        end = "Time limit";
                        return false;
                    }
                    if (!foreground())
                    {
                        end = "Focus lost";
                        return false;
                    }
                    var ms = Math.Min(target, deadline) - Now();
                    if (ms <= 0)
                        return true;
                    timer.Wait(Math.Min(25, ms));
                }
            }
            var recent = new Queue<double>();
            double due = Now(), totalError = 0;
            while (Until(due))
            {
                double period = p.Rate.Period * (1 + (p.Vary ? (Random.Shared.NextDouble() * 2 - 1) * p.Variation / 100 : 0));
                var stamp = Now();
                input.Send(true);
                pressed = true;
                bool next = Until(stamp + period * p.Rate.Duty / 100);
                input.Send(false);
                pressed = false;
                var n = Interlocked.Increment(ref clicks);
                recent.Enqueue(stamp);
                while (recent.Peek() <= stamp - 1000)
                    recent.Dequeue();
                actual = recent.Count;
                peak = Math.Max(peak, actual);
                totalError += Math.Abs(stamp - due);
                error = totalError / n;
                if (!next)
                    break;
                if (p.Limit == "Clicks" && n >= p.Amount)
                {
                    end = "Click limit";
                    break;
                }
                due += period;
                if (p.Double && n % 2 == 1)
                    due = Math.Max(due, Now() + p.Delay);
                if (due <= Now())
                    due = Now() + period * (100 - p.Rate.Duty) / 100;
            }
        }
        catch (Exception e) { end = e.Message; }
        finally
        {
            if (pressed)
                try
                {
                    input.Send(false);
                }
                catch (Exception e) { end = "Release failed: " + e.Message; }
            elapsed = clock.Elapsed.TotalSeconds;
            Finished?.Invoke(new(start, p.Name, p.Output, clicks, elapsed, peak, error, end));
        }
    }
}
// One-shot relative deadlines. The cancellation handle always takes precedence.
sealed class PreciseWait : IDisposable
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern SafeWaitHandle CreateWaitableTimerExW(nint attr, string? name, uint flags, uint access);
    [DllImport("kernel32.dll")]
    static extern bool SetWaitableTimer(SafeWaitHandle handle, ref long due, int period, nint cb, nint arg, bool resume);
    readonly WaitHandle cancel;
    readonly EventWaitHandle? timer;
    readonly WaitHandle[] waits;
    readonly CancellationToken token;
    readonly bool precise;
    public PreciseWait(CancellationToken token, string mode)
    {
        this.token = token;
        cancel = token.WaitHandle;
        waits = [];
        precise = mode == "High accuracy";
        if (mode == "Eco" || !OperatingSystem.IsWindows())
            return;
        var h = CreateWaitableTimerExW(0, null, 2, 0x1f0003);
        if (h.IsInvalid)
        {
            h.Dispose();
            return;
        }
        timer = new(false, EventResetMode.AutoReset)
        {
            SafeWaitHandle = h
        };
        waits = [cancel, timer];
    }
    public void Wait(double ms)
    {
        // Bound the fine wait to 150 us and 4% of the outstanding interval.
        var tail = precise && ms >= .4 ? Math.Min(.15, ms * .04) : 0;
        var target = tail > 0 ? Stopwatch.GetTimestamp() + (long)(ms * Stopwatch.Frequency / 1000) : 0;
        ms -= tail;
        long due = -(long)Math.Ceiling(ms * 10000);
        if (timer != null && SetWaitableTimer(timer.SafeWaitHandle, ref due, 0, 0, 0, false))
            WaitHandle.WaitAny(waits);
        else
            cancel.WaitOne((int)Math.Ceiling(ms));
        while (tail > 0 && Stopwatch.GetTimestamp() < target && !token.IsCancellationRequested)
            Thread.SpinWait(12);
    }
    public void Dispose() => timer?.Dispose();
}
