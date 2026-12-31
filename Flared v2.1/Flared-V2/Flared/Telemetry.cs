using System.Diagnostics;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Net.Sockets;
namespace Flared;

public record Sample(DateTime Time, Dictionary<string, double> Values);
public class MonitorService : IDisposable
{
    [DllImport("kernel32")] static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
    [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Memory mem);
    [StructLayout(LayoutKind.Sequential)]
    struct Memory
    {
        public uint Size, Load; public ulong Total, Free, Page, PageFree, Virtual, VirtualFree, Extended;
    }
    ulong total, idle;
    long sent, received, last;
    string? lastAdapter;
    readonly Dictionary<string, PerformanceCounter> counters = [];
    [DllImport("iphlpapi.dll")] static extern int GetBestInterface(uint destination, out uint index);
    static IPAddress? Gateway(NetworkInterface a) => a.GetIPProperties().GatewayAddresses
        .Select(g => g.Address).FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork && !ip.Equals(IPAddress.Any));
    public static NetworkInterface? Adapter()
    {
        var links = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up
            && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).ToArray();
        if (GetBestInterface(0x01010101, out var index) == 0)
            foreach (var link in links)
                if (link.Supports(NetworkInterfaceComponent.IPv4) && link.GetIPProperties().GetIPv4Properties()?.Index == index)
                    return link;
        return links.FirstOrDefault(n => Gateway(n) != null);
    }
    public static string AdapterInfo()
    {
        try
        {
            var a = Adapter();
            if (a == null) return "No active IPv4 route";
            var other = NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up).ToArray();
            bool tunnel = other.Any(x => x.NetworkInterfaceType is NetworkInterfaceType.Ppp or NetworkInterfaceType.Tunnel ||
                x.Description.Contains("VPN",StringComparison.OrdinalIgnoreCase) || x.Description.Contains("WireGuard",StringComparison.OrdinalIgnoreCase));
            var medium = a.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : a.NetworkInterfaceType.ToString();
            return $"{a.Name}   ·   {medium}   ·   {a.OperationalStatus}   ·   Gateway {Gateway(a)?.ToString() ?? "N/A"}\n{a.Description}\nDNS   {string.Join(", ", a.GetIPProperties().DnsAddresses.Select(x => x.ToString()))}" +
                (tunnel ? "\nActive tunnel detected. A VPN may change the route." : "") +
                (medium == "Wi-Fi" && other.Any(x => x.NetworkInterfaceType == NetworkInterfaceType.Ethernet) ? "\nTry the connected Ethernet adapter for comparison." : "");
        }
        catch (Exception e) { return "Route unavailable · " + e.Message; }
    }
    static async Task<(bool Attempted,double? Ms)> Probe(string target)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(target, 1200).WaitAsync(TimeSpan.FromSeconds(3));
            return (true, reply.Status == IPStatus.Success ? reply.RoundtripTime : null);
        }
        catch { return (false, null); }
    }
    public static string Hardware()
    {
        var lines = new List<string>();
        foreach (var query in new[] { "Name,MaxClockSpeed FROM Win32_Processor", "Name,DriverVersion,CurrentRefreshRate FROM Win32_VideoController", "TotalPhysicalMemory FROM Win32_ComputerSystem" })
        {
            try
            {
                using var search = new ManagementObjectSearcher("SELECT " + query);
                using var items = search.Get();
                foreach (var item in items)
                    using (item)
                        foreach (PropertyData p in item.Properties)
                            lines.Add(p.Name + "    " + (p.Value?.ToString() ?? "Unavailable"));
            }
            catch { lines.Add("Unavailable"); }
        }
        return string.Join("\n", lines);
    }
    double Counter(string cat, string name, string instance)
    {
        string id = cat + name + instance;
        if (!counters.TryGetValue(id, out var counter))
            counters[id] = counter = new(cat, name, instance, true);
        return counter.NextValue();
    }
    public async Task<Sample> Read(string? host)
    {
        var d = new Dictionary<string, double> { { "Uptime", Environment.TickCount64 / 3600000d } };
        if (GetSystemTimes(out var i, out var k, out var u))
        {
            if (total > 0 && k + u > total)
                d["CPU"] = 100 * (1 - (i - idle) / (double)(k + u - total));
            total = k + u;
            idle = i;
        }
        Memory m = new()
        {
            Size = (uint)Marshal.SizeOf<Memory>()
        };
        if (GlobalMemoryStatusEx(ref m))
            d["RAM"] = m.Load;
        IPAddress? gateway = null;
        try
        {
            var a = Adapter();
            if (a == null)
                lastAdapter = null;
            else
            {
                gateway = Gateway(a);
                var stat = a.GetIPStatistics();
                var now = Environment.TickCount64;
                if (lastAdapter == a.Id && now > last)
                {
                    if (Traffic.Mbps(received, stat.BytesReceived, now - last) is double down)
                        d["Download"] = down;
                    if (Traffic.Mbps(sent, stat.BytesSent, now - last) is double up)
                        d["Upload"] = up;
                }
                last = now;
                sent = stat.BytesSent;
                received = stat.BytesReceived;
                lastAdapter = a.Id;
            }
        }
        catch (NetworkInformationException) { }
        void Add(string name, Func<double> f)
        {
            try
            {
                var v = f();
                if (double.IsFinite(v) && v >= 0)
                    d[name] = v;
            }
            catch { }
        }
        Add("Disk", () => 100 - Counter("PhysicalDisk", "% Idle Time", "_Total"));
        Add("CPU clock", () => Counter("Processor Information", "Processor Frequency", "_Total"));
        Add("GPU", () => new PerformanceCounterCategory("GPU Engine").GetInstanceNames()
            .Where(x => x.Contains("engtype_3D")).GroupBy(x => x[(x.IndexOf("luid_", StringComparison.Ordinal))..])
            .Max(g => Math.Min(100, g.Sum(x => Counter("GPU Engine", "Utilization Percentage", x)))));
        Add("VRAM", () => new PerformanceCounterCategory("GPU Adapter Memory").GetInstanceNames().Select(x => Counter("GPU Adapter Memory", "Dedicated Usage", x)).Max() / 1048576);
        if (counters.Count > 500)
            Dispose();
        if (host != null)
        {
            var remote = Probe(host);
            var local = gateway == null ? null : Probe(gateway.ToString());
            var result = await remote;
            if (result.Attempted)
                d["Probe loss"] = result.Ms == null ? 100 : 0;
            if (result.Ms is double ms)
                d["Ping"] = ms;
            if (local != null && (await local).Ms is double lan)
                d["Gateway"] = lan;
        }
        return new(DateTime.Now, d);
    }
    public void Dispose()
    {
        foreach (var c in counters.Values)
            c.Dispose();
        counters.Clear();
    }
    public static async Task<double> Benchmark(IPAddress address)
    {
        using var client = new UdpClient(address.AddressFamily);
        client.Connect(address, 53);
        byte[] query = [0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 7, 101, 120, 97, 109, 112, 108, 101, 3, 99, 111, 109, 0, 0, 1, 0, 1];
        Random.Shared.NextBytes(query.AsSpan(0, 2));
        using var timeout = new CancellationTokenSource(2500);
        var timer = Stopwatch.StartNew();
        await client.SendAsync(query, timeout.Token);
        var data = (await client.ReceiveAsync(timeout.Token)).Buffer;
        if (data.Length < query.Length || data[6] == 0 && data[7] == 0 || !data.AsSpan(12, query.Length - 12).SequenceEqual(query.AsSpan(12)) || data[0] != query[0] || data[1] != query[1] || (data[2] & 128) == 0 || (data[3] & 15) != 0)
            throw new IOException("DNS query failed.");
        return timer.Elapsed.TotalMilliseconds;
    }
}
