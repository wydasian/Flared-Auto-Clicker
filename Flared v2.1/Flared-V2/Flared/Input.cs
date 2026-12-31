using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Input;
namespace Flared;

public class NativeOutput(Profile p) : IOutput
{
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct Input
    {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public ushort key;
        [FieldOffset(12)] public uint keyFlags;
        [FieldOffset(20)] public uint mouseFlags;
    }
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, ref Input input, int size);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, out int id);
    public static string Foreground()
    {
        try
        {
            GetWindowThreadProcessId(GetForegroundWindow(), out int id);
            using var process = Process.GetProcessById(id);
            return process.ProcessName;
        }
        catch { return ""; }
    }
    public static Key Parse(string name) => Enum.TryParse<Key>(name, out var k) && Enum.IsDefined(k) && KeyInterop.VirtualKeyFromKey(k) > 0 ? k : throw new InvalidDataException("Unknown key: " + name);
    public void Send(bool down)
    {
        Input i = new();
        if (p.Output == "Keyboard")
        {
            i.type = 1;
            i.key = (ushort)KeyInterop.VirtualKeyFromKey(Parse(p.Key));
            i.keyFlags = down ? 0u : 2u;
            if (i.key is >= 33 and <= 46 or 163 or 165)
                i.keyFlags |= 1;
        }
        else
            i.mouseFlags = (p.Output switch
            {
                "Left" => 2u,
                "Right" => 8u,
                _ => 32u
            }) * (down ? 1u : 2u);
        if (SendInput(1, ref i, 40) != 1)
            throw new InvalidOperationException("Windows blocked input. Check the target's privilege level.");
    }
}
// Process physical key transitions on a separate message pump. Never suppress user input.
public sealed class Hotkeys : IDisposable
{
    delegate nint Hook(int code, nint msg, nint data);
    [DllImport("user32.dll", SetLastError = true)] static extern nint SetWindowsHookExW(int type, Hook cb, nint mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] static extern nint CallNextHookEx(nint hook, int code, nint msg, nint data);
    [DllImport("user32.dll")] static extern int GetMessageW(out System.Windows.Interop.MSG msg, nint window, uint min, uint max);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint thread, uint message, nint wp, nint lp);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll")] static extern nint GetModuleHandleW(string? module);
    readonly HashSet<string> held = [];
    readonly Dictionary<string, string> active = [];
    readonly Hook keyboard, mouse;
    readonly Thread thread;
    uint id;
    public event Action<string, bool>? Press;
    public Hotkeys()
    {
        keyboard = (c, m, d) =>
        {
            if (c >= 0 && (Marshal.ReadInt32(d, 8) & 16) == 0)
                Handle(KeyInterop.KeyFromVirtualKey(Marshal.ReadInt32(d)).ToString(), m is 256 or 260);
            return CallNextHookEx(0, c, m, d);
        };
        mouse = (c, m, d) =>
        {
            if (c >= 0 && m is 523 or 524 && (Marshal.ReadInt32(d, 12) & 1) == 0)
                Handle((Marshal.ReadInt32(d, 8) >> 16) == 1 ? "BackMouse" : "ForwardMouse", m == 523);
            return CallNextHookEx(0, c, m, d);
        };
        using var ready = new ManualResetEventSlim();
        Exception? error = null;
        thread = new(() =>
        {
            id = GetCurrentThreadId();
            var k = SetWindowsHookExW(13, keyboard, GetModuleHandleW(null), 0);
            var x = SetWindowsHookExW(14, mouse, GetModuleHandleW(null), 0);
            if (k == 0 || x == 0)
                error = new Win32Exception();
            ready.Set();
            if (error == null)
                while (GetMessageW(out _, 0, 0, 0) > 0)
                {
                }
            UnhookWindowsHookEx(k);
            UnhookWindowsHookEx(x);
        })
        {
            IsBackground = true
        };
        thread.Start();
        ready.Wait();
        if (error != null)
            throw error;
    }
    void Handle(string key, bool down)
    {
        if (!down)
        {
            held.Remove(key);
            if (active.Remove(key, out var chord))
                Press?.Invoke(chord, false);
            return;
        }
        if (!held.Add(key) || key is "LeftCtrl" or "RightCtrl" or "LeftAlt" or "RightAlt" or "LeftShift" or "RightShift" or "LWin" or "RWin")
            return;
        string Mod(string suffix) => held.Contains("Left" + suffix) || held.Contains("Right" + suffix) ? suffix + "+" : "";
        var name = Mod("Ctrl") + Mod("Alt") + Mod("Shift") + key;
        active[key] = name;
        Press?.Invoke(name, true);
    }
    public void Dispose()
    {
        PostThreadMessageW(id, 18, 0, 0);
        thread.Join(1000);
    }
}
