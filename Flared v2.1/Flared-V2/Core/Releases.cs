using NuGet.Versioning;
using System.Text.Json;
using System.Security.Cryptography;
namespace Flared;

public record Release(NuGetVersion Version, string Notes, string? Package, string? Signature, string Page)
{
    public static Release? Latest(string json, bool beta, string repo)
    {
        var root = "https://github.com/" + repo + "/releases/";
        using var doc = JsonDocument.Parse(json);
        var all = new List<Release>();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var tag = item.GetProperty("tag_name").GetString()?.TrimStart('v');
            if (item.GetProperty("draft").GetBoolean() || !NuGetVersion.TryParse(tag, out var ver) ||
                (!beta && (ver.IsPrerelease || item.GetProperty("prerelease").GetBoolean())))
                continue;
            string? Asset(string name) => item.GetProperty("assets").EnumerateArray()
                .Where(a => a.GetProperty("name").GetString() == name)
                .Select(a => a.GetProperty("browser_download_url").GetString())
                .FirstOrDefault(s => s?.StartsWith(root + "download/", StringComparison.Ordinal) == true);
            all.Add(new(ver, item.GetProperty("body").GetString() ?? "", Asset("FlaredSetup.exe"), Asset("FlaredSetup.sig"), root + "tag/" + Uri.EscapeDataString(item.GetProperty("tag_name").GetString()!)));
        }
        return all.MaxBy(r => r.Version);
    }
    public static bool Verify(Stream file, string version, string publicPem, byte[] signature)
    {
        using var key = ECDsa.Create();
        key.ImportFromPem(publicPem);
        var payload = System.Text.Encoding.UTF8.GetBytes(version + "\n" + Convert.ToHexString(SHA256.HashData(file)));
        return key.VerifyData(payload, signature, HashAlgorithmName.SHA256);
    }
}
