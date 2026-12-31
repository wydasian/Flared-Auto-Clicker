using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Windows;
using NuGet.Versioning;
using static Flared.App;
namespace Flared;

public partial class Shell
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromMinutes(8), DefaultRequestHeaders = { { "User-Agent", "Flared/2.2.0" } } };
    static readonly NuGetVersion current = NuGetVersion.Parse(Assembly.GetExecutingAssembly().GetName().Version!.ToString(3));
    static string Connectivity => (Distribution.Repository == "" ? "Updates unavailable until the official repository is configured. " : "") + (Distribution.DiscordId == "" ? "Discord application ID not configured." : "");
    Release? latest;
    long nextCheck;
    bool checking, downloading;
    string updateStatus = Distribution.Repository == "" ? "No official repository configured." : "Ready to check";
    async void CheckUpdates()
    {
        if (checking || downloading || Distribution.Repository == "")
        {
            if (checking || downloading) nextCheck = Environment.TickCount64 + 60000;
            return;
        }
        checking = true;
        try
        {
            var beta = S.Beta;
            var json = await http.GetStringAsync("https://api.github.com/repos/" + Distribution.Repository + "/releases?per_page=100", shutdown.Token);
            if (closing || beta != S.Beta)
                return;
            latest = Release.Latest(json, beta, Distribution.Repository);
            if (!downloading) banner.Children.Clear();
            updateStatus = latest == null ? "No releases available" : latest.Version > current ? "Available: " + latest.Version : "Up to date";
            if (latest != null && latest.Version > current && S.Later <= DateTime.UtcNow && !S.Muted.Contains("Updates"))
                ShowBanner();
        }
        catch (Exception e) { updateStatus = e.Message; }
        finally { checking = false; if (!closing && vm.Page == "Updates") RefreshCurrent(); }
    }
    void ShowBanner()
    {
        banner.Children.Clear();
        var bar = Card(Pair(TitleOf($"Flared v{latest!.Version} is now available!"), Row(InstallButton(), Btn("Later", () => { S.Later = DateTime.UtcNow.AddDays(1); Save(); if (Transitions && banner.Children.Count > 0 && banner.Children[0] is FrameworkElement shown) { shown.IsHitTestVisible = false; Depart(shown, () => banner.Children.Remove(shown), -16); } else banner.Children.Clear(); }), Btn("Release notes", () => Launch(latest.Page)))));
        bar.BorderBrush = BrushOf("Accent");
        banner.Children.Add(bar);
        if (Transitions)
            Enter(bar, 250, -20);
    }
    FrameworkElement InstallButton() => Distribution.PublicKey == "" || latest?.Signature == null || latest.Package == null ? Hint("Signed installer unavailable") : Btn("Download & Install", Install, true);
    FrameworkElement Updates()
    {
        var content = Stack(TitleOf($"Installed   /   {current}"), Text(updateStatus), Hint(Connectivity), Hint("Automatic checks are enabled at startup and every six hours. Installation requires confirmation."),
            Toggle("Include beta releases", S.Beta, v => { if (downloading) { RefreshCurrent(); return; } S.Beta = v; latest = null; banner.Children.Clear(); nextCheck = 0; updateStatus = "Channel changed"; Navigate(vm.Page); }));
        if (Distribution.Repository != "")
            content.Children.Add(Btn("Check for updates", CheckUpdates));
        if (latest != null)
        {
            if (latest.Version > current)
                content.Children.Add(InstallButton());
            content.Children.Add(Text(latest.Notes));
        }
        return Card(content);
    }
    async void Install()
    {
        var release = latest;
        if (busy || restoringExit || checking || downloading || release?.Package == null || release.Signature == null)
            return;
        downloading = true;
        var file = FileAt(Guid.NewGuid() + ".exe");
        var status = Text("Connecting…");
        banner.Children.Clear();
        banner.Children.Add(Card(status));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token);
        timeout.CancelAfter(TimeSpan.FromMinutes(12));
        try
        {
            var token = timeout.Token;
            var sig = await http.GetByteArrayAsync(release.Signature, token);
            using var response = await http.GetAsync(release.Package, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            var size = response.Content.Headers.ContentLength ?? throw new IOException("Missing length.");
            if (size is < 1 or > 500000000)
                throw new IOException("Invalid installer size.");
            await using var data = await response.Content.ReadAsStreamAsync(token);
            using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read, 81920, true))
            {
                byte[] buffer = new byte[81920];
                int n;
                var timer = Stopwatch.StartNew();
                while ((n = await data.ReadAsync(buffer, token)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, n), token);
                    if (output.Length > size)
                        throw new IOException("Unexpected data.");
                    status.Text = $"{100 * output.Length / size}%    /    {output.Length / 1e6 / Math.Max(.01, timer.Elapsed.TotalSeconds):0.0} MB/s    /    {(size - output.Length) / 1e6:0.0} MB remaining";
                }
                output.Position = 0;
                if (output.Length != size || !Release.Verify(output, release.Version.ToNormalizedString(), Distribution.PublicKey, sig))
                    throw new IOException("Signature or integrity check failed.");
            }
            Stop();
            if (busy || restoringExit) throw new IOException("Finish the current system changes before updating.");
            if (!Confirm($"Install verified Flared {release.Version} and close Flared?"))
            {
                File.Delete(file);
                return;
            }
            using var guard = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (!Release.Verify(guard, release.Version.ToNormalizedString(), Distribution.PublicKey, sig))
                throw new IOException("Installer changed.");
            using var installer = Process.Start(new ProcessStartInfo(file) { UseShellExecute = false });
            Close();
        }
        catch (Exception e) { Notify(e.Message, "Error"); try { File.Delete(file); } catch { } }
        finally { downloading = false; banner.Children.Clear(); }
    }
}
