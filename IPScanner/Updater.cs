using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace PakerIPScanner;

/// <summary>
/// Aktualizacje z GitHub Releases. Windows (instalator): pobiera nowy instalator, instaluje po cichu i uruchamia nową wersję.
/// Pozostałe sposoby uruchomienia (wersja przenośna, Linux): otwiera stronę wydania.
/// </summary>
internal static class Updater
{
    private sealed record Asset(string Name, string Url, long Size, string? Sha256);
    private sealed record Release(Version Version, string Notes, string PageUrl, List<Asset> Assets);

    public static string Repo { get; } =
        typeof(Updater).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "UpdateRepo")?.Value is { Length: > 0 } r
            ? r : "jkusa87-art/IP-Scanner-by-Paker";

    private static Release? _latest;
    private static CancellationTokenSource? _cts;

    private static Version Parse(string s) =>
        Version.TryParse(s.Trim().TrimStart('v', 'V').Split('-', '+')[0], out var v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : new Version(0, 0, 0);

    private static HttpClient Client(TimeSpan timeout)
    {
        var c = new HttpClient { Timeout = timeout };
        c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PakerIPScanner", ScannerWindow.Version));
        return c;
    }

    private static async Task<Release?> GetLatest()
    {
        using var c = Client(TimeSpan.FromSeconds(20));
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var resp = await c.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest");
        if (!resp.IsSuccessStatusCode) return null;
        var root = JsonNode.Parse(await resp.Content.ReadAsStringAsync())!;
        var assets = new List<Asset>();
        foreach (var a in root["assets"]?.AsArray() ?? new JsonArray())
        {
            if (a == null) continue;
            string? digest = (string?)a["digest"];
            assets.Add(new Asset((string?)a["name"] ?? "", (string?)a["browser_download_url"] ?? "", (long?)a["size"] ?? 0,
                digest != null && digest.StartsWith("sha256:") ? digest[7..] : null));
        }
        return new Release(Parse((string?)root["tag_name"] ?? ""), (string?)root["body"] ?? "",
            (string?)root["html_url"] ?? $"https://github.com/{Repo}/releases/latest", assets);
    }

    /// <summary>Czy ta kopia jest zainstalowana instalatorem (a nie wersja przenośna)?</summary>
    private static bool InstalledBySetup()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            using var hk = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                .OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PakerIPScanner");
            return hk?.GetValue("InstallLocation") is string dir &&
                   string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), AppContext.BaseDirectory.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    private static Asset? SetupAsset(Release r) =>
        r.Assets.FirstOrDefault(a => a.Name.Equals("IPScanner-Windows.exe", StringComparison.OrdinalIgnoreCase))
        ?? r.Assets.FirstOrDefault(a => a.Name.StartsWith("PakerIPScanner-Setup-") && a.Name.EndsWith(".exe"));

    /// <summary>Sprawdza nową wersję. Automatycznie – najwyżej co 20 godzin i bez komunikatów, gdy brak nowości.</summary>
    public static async Task CheckAsync(Action<JsonObject> send, bool manual)
    {
        try
        {
            string stamp = Path.Combine(AppSettings.Dir, "update-check");
            if (!manual && File.Exists(stamp) && File.GetLastWriteTimeUtc(stamp) > DateTime.UtcNow.AddHours(-20)) return;
            var r = await GetLatest();
            File.WriteAllText(stamp, DateTime.UtcNow.ToString("o"));
            if (r == null)
            {
                if (manual) send(new JsonObject { ["event"] = "updateFailed" });
                return;
            }
            _latest = r;
            if (r.Version <= Parse(ScannerWindow.Version))
            {
                if (manual) send(new JsonObject { ["event"] = "upToDate", ["version"] = ScannerWindow.Version });
                return;
            }
            send(new JsonObject
            {
                ["event"] = "update",
                ["version"] = r.Version.ToString(3),
                ["current"] = ScannerWindow.Version,
                ["notes"] = Trim(r.Notes),
                ["url"] = r.PageUrl,
                ["canInstall"] = InstalledBySetup() && SetupAsset(r) != null,
                ["manual"] = manual,
            });
        }
        catch
        {
            if (manual) send(new JsonObject { ["event"] = "updateFailed" });
        }
    }

    private static string Trim(string notes)
    {
        var lines = notes.Replace("\r", "").Split('\n')
            .Where(l => !l.StartsWith("|") && !l.StartsWith("## Szybkie") && !l.Contains("Assets"))
            .Select(l => l.TrimEnd());
        string s = string.Join("\n", lines).Trim();
        return s.Length > 1200 ? s[..1200] + "…" : s;
    }

    public static void Cancel() => _cts?.Cancel();

    /// <summary>Pobiera i instaluje nową wersję. Zwraca true, gdy program powinien się zamknąć.</summary>
    public static async Task<bool> InstallAsync(Action<JsonObject> send)
    {
        var r = _latest;
        var asset = r != null && InstalledBySetup() ? SetupAsset(r) : null;
        if (r == null || asset == null)
        {
            if (r != null) Platform.OpenUrl(r.PageUrl);
            return false;
        }
        _cts = new CancellationTokenSource();
        string dir = Path.Combine(Path.GetTempPath(), "PakerIPScanner-update");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, asset.Name);
        try
        {
            using (var c = Client(TimeSpan.FromMinutes(30)))
            using (var resp = await c.GetAsync(asset.Url, HttpCompletionOption.ResponseHeadersRead, _cts.Token))
            {
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? asset.Size;
                await using var src = await resp.Content.ReadAsStreamAsync(_cts.Token);
                await using var dst = File.Create(file);
                var buf = new byte[1 << 16];
                long done = 0; int n, lastPct = -1;
                while ((n = await src.ReadAsync(buf, _cts.Token)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n), _cts.Token);
                    done += n;
                    int pct = total > 0 ? (int)(done * 100 / total) : 0;
                    if (pct != lastPct) { lastPct = pct; send(new JsonObject { ["event"] = "updateProgress", ["percent"] = pct }); }
                }
            }
            if (asset.Sha256 != null)
            {
                await using var fs = File.OpenRead(file);
                if (!Convert.ToHexString(await SHA256.HashDataAsync(fs)).Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new IOException(Lang.T("Suma kontrolna się nie zgadza – plik jest uszkodzony.", "Checksum mismatch – the file is damaged."));
            }
            // instalator po cichu (Windows zapyta o uprawnienia administratora), potem uruchomi nową wersję
            Process.Start(new ProcessStartInfo(file, "/S /RUN") { UseShellExecute = true });
            return true;
        }
        catch (OperationCanceledException)
        {
            send(new JsonObject { ["event"] = "updateCancelled" });
            return false;
        }
        catch (Exception ex)
        {
            send(new JsonObject { ["event"] = "updateError", ["message"] = ex.Message });
            return false;
        }
    }
}
