using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Net.NetworkInformation;
using System.Text;
namespace Flared;

static class PlatformSettings
{
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    static extern bool Get(uint action, uint param, out int result, uint flags);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    static extern bool Set(uint action, uint param, nint value, uint flags);
    public static string Effects(string key, string? value = null)
    {
        uint code = key switch { "Animation" => 0x1042, "Menus" => 0x1002, _ => throw new InvalidDataException() };
        if (value != null && !Set(code + 1, 0, value switch { "On" => 1, "Off" => 0, _ => throw new InvalidDataException() }, 3))
            throw new Win32Exception();
        if (!Get(code, 0, out var enabled, 0))
            throw new Win32Exception();
        return enabled == 0 ? "Off" : "On";
    }

    [DllImport("powrprof.dll")]
    static extern uint PowerEnumerate(nint root, nint scheme, nint subgroup, uint accessor, uint index, out Guid id, ref uint size);
    [DllImport("powrprof.dll")]
    static extern uint PowerReadFriendlyName(nint root, ref Guid scheme, nint sub, nint setting, byte[] data, ref uint size);
    public static Dictionary<string, string> Plans()
    {
        Dictionary<string, string> items = [];
        for (uint i = 0; i < 128; i++)
        {
            uint size = 16;
            if (PowerEnumerate(0, 0, 0, 16, i, out var scheme, ref size) != 0)
                break;
            var id = scheme.ToString();
            var label = Optimization.Schemes.FirstOrDefault(k => k.Value == id).Key;
            size = 2048;
            var data = new byte[size];
            if (label == null && PowerReadFriendlyName(0, ref scheme, 0, 0, data, ref size) == 0)
                label = Encoding.Unicode.GetString(data, 0, (int)size).TrimEnd('\0');
            if (!items.TryAdd(label ?? id, id))
                items[id] = id;
        }
        return items;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettingsW(string? device, int number, nint mode);
    public static string Display()
    {
        var mode = Marshal.AllocHGlobal(220);
        try
        {
            Marshal.WriteInt16(mode, 68, 220);
            Marshal.WriteInt16(mode, 70, 0);
            if (!EnumDisplaySettingsW(null, -1, mode))
                return "Display modes unavailable.";
            int GetValue(int offset) => Marshal.ReadInt32(mode, offset);
            int width = GetValue(172), height = GetValue(176), bits = GetValue(168), hz = GetValue(184), max = hz;
            for (int i = 0; i < 4096 && EnumDisplaySettingsW(null, i, mode); i++)
                if (GetValue(172) == width && GetValue(176) == height && GetValue(168) == bits && (GetValue(180) & 2) == 0)
                    max = Math.Max(max, GetValue(184));
            return $"Primary display   {width} × {height}   ·   {hz} Hz" + (max > hz ? $"   ·   Up to {max} Hz listed at this resolution. Check Advanced display." : "");
        }
        finally { Marshal.FreeHGlobal(mode); }
    }

    // Only a parsed adapter GUID and fixed command fragments can enter this process.
    public static string AdapterOption(string key, string? setting = null)
    {
        var parts = key.Split('/');
        var id = Guid.Parse(parts[1]);
        var mode = setting switch { "Off" => "Disabled", "On" => "Enabled", null => null, _ => throw new InvalidDataException() };
        var script = "$ErrorActionPreference='Stop';$a=Get-NetAdapter | Where-Object { [guid]$_.InterfaceGuid -eq [guid]'" + id +
            "' };if(!$a){exit 5};$n=[System.Management.Automation.WildcardPattern]::Escape($a.Name);";
        if (parts[0] == "EEE")
        {
            script += "$p=Get-NetAdapterAdvancedProperty -Name $n -RegistryKeyword '*EEE' | Where-Object RegistryKeyword -eq '*EEE';if(!$p){exit 6};";
            script += mode == null ? "Write-Output ($p.RegistryValue[0])" :
                "Set-NetAdapterAdvancedProperty -Name $n -RegistryKeyword '*EEE' -RegistryValue " + (setting == "On" ? "1" : "0") + " -NoRestart";
        }
        else if (parts[0] == "Suspend")
            script += mode == null ? "Write-Output (Get-NetAdapterPowerManagement -Name $n).SelectiveSuspend" :
                $"Set-NetAdapterPowerManagement -Name $n -SelectiveSuspend {mode} -NoRestart";
        else throw new InvalidDataException();
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"))
        {
            UseShellExecute = mode != null, CreateNoWindow = mode == null, RedirectStandardOutput = mode == null,
            WindowStyle = ProcessWindowStyle.Hidden, Arguments = "-NoProfile -NonInteractive -Command \"" + script + "\""
        };
        if (mode != null)
            info.Verb = "runas";
        using var process = Process.Start(info) ?? throw new IOException("Network adapter cmdlets unavailable.");
        if (!process.WaitForExit(20000))
            throw new TimeoutException("Adapter query timed out. Check Windows before retrying.");
        if (process.ExitCode != 0)
            throw new IOException("Driver or Windows adapter command unavailable.");
        if (mode != null)
            return setting!;
        return process.StandardOutput.ReadToEnd().Trim() switch
        {
            "Enabled" or "1" => "On", "Disabled" or "0" => "Off", _ => throw new IOException("Unsupported driver setting.")
        };
    }
}
