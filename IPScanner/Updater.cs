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
    private sealed record Release(Version Version, string Tag, string Notes, string PageUrl, List<Asset> Assets);

    public static string Repo { get; } =
        typeof(Updater).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "UpdateRepo")?.Value is { Length: > 0 } r
            ? r : "jkusa87-art/IP-Scanner-by-Paker";

    private static Release? _latest;
    private static CancellationTokenSource? _cts;
    private static readonly object Gate = new();

    private static Version Parse(string s) =>
        UpdateChecks.TryVersion(s, out var v) ? v : new Version(0, 0, 0);

    private static HttpClient Client(TimeSpan timeout)
    {
        var c = new HttpClient(new HttpClientHandler {
#if WIN7 // Windows 7 zna TLS 1.2, ale sam go nie wybiera
            SslProtocols = System.Security.Authentication.SslProtocols.Tls12,
#endif
            AllowAutoRedirect = false }) { Timeout = timeout, MaxResponseContentBufferSize = 4 * 1024 * 1024 };
        c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PakerIPScanner", ScannerWindow.Version));
        return c;
    }

    private static async Task<Release?> GetLatest()
    {
        if (!UpdateChecks.RepoValid(Repo)) return null;
        using var c = Client(TimeSpan.FromSeconds(20));
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var resp = await c.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest");
        if (!resp.IsSuccessStatusCode) return null;
        var root = JsonNode.Parse(await resp.Content.ReadAsStringAsync())!;
        string tag = (string?)root["tag_name"] ?? "";
        if (!UpdateChecks.TryVersion(tag, out var version) || tag != "v" + version.ToString(3) || (bool?)root["draft"] == true || (bool?)root["prerelease"] == true) return null;
        var assets = new List<Asset>();
        foreach (var a in root["assets"]?.AsArray() ?? new JsonArray())
        {
            if (a == null) continue;
            string? digest = (string?)a["digest"];
            assets.Add(new Asset((string?)a["name"] ?? "", (string?)a["browser_download_url"] ?? "", (long?)a["size"] ?? 0,
                digest != null && digest.StartsWith("sha256:") ? digest[7..] : null));
        }
        return new Release(version, tag, (string?)root["body"] ?? "", $"https://github.com/{Repo}/releases/tag/{tag}", assets);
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

    private static Asset? SetupAsset(Release r) => r.Assets
        .Where(a => UpdateChecks.SafeAsset(Repo, r.Tag, a.Name, a.Url, a.Size, a.Sha256))
        .OrderBy(a => a.Name == UpdateChecks.Setup ? 0 : 1).FirstOrDefault();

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

    public static void Cancel() { lock (Gate) _cts?.Cancel(); }

    /// <summary>Pobiera i instaluje nową wersję. Zwraca true, gdy program powinien się zamknąć.</summary>
    public static async Task<bool> InstallAsync(Action<JsonObject> send)
    {
        var r = _latest;
        if (r == null || r.Version <= Parse(ScannerWindow.Version)) return false;
        var asset = InstalledBySetup() ? SetupAsset(r) : null;
        if (asset == null) { Platform.OpenExternalLink(r.PageUrl); return false; }
        CancellationTokenSource cts;
        lock (Gate)
        {
            if (_cts != null) return false;
            _cts = cts = new CancellationTokenSource(TimeSpan.FromMinutes(30));
        }
        string? dir = null;
        bool launched = false;
        try
        {
            dir =
#if WIN7
                Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "PakerIPScanner-update-" + Guid.NewGuid().ToString("N"))).FullName;
#else
                Directory.CreateTempSubdirectory("PakerIPScanner-update-").FullName;
#endif
            string file = Path.Combine(dir, UpdateChecks.Setup);
            using var c = Client(TimeSpan.FromMinutes(30));
            using var initial = await c.GetAsync(asset.Url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            HttpResponseMessage resp = initial;
            HttpResponseMessage? redirected = null;
            try
            {
                if ((int)initial.StatusCode is >= 300 and < 400)
                {
                    var uri = initial.Headers.Location;
                    if (uri == null || !uri.IsAbsoluteUri || !UpdateChecks.SafeRedirect(uri)) throw new IOException("Invalid download redirect.");
                    resp = redirected = await c.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                }
                resp.EnsureSuccessStatusCode();
                if (resp.Content.Headers.ContentLength is long length && length != asset.Size) throw new IOException("Installer size mismatch.");
                await using var src = await resp.Content.ReadAsStreamAsync(cts.Token);
                await using var dst = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true);
                var buf = new byte[65536]; long done = 0; int n, lastPct = -1;
                while ((n = await src.ReadAsync(buf, cts.Token)) > 0)
                {
                    done += n;
                    if (done > asset.Size) throw new IOException("Installer exceeds declared size.");
                    await dst.WriteAsync(buf.AsMemory(0, n), cts.Token);
                    int pct = (int)(done * 100 / asset.Size);
                    if (pct != lastPct) { lastPct = pct; send(new JsonObject { ["event"] = "updateProgress", ["percent"] = pct }); }
                }
                if (done != asset.Size) throw new IOException("Incomplete installer.");
            }
            finally { redirected?.Dispose(); }
            // FileShare.Read blocks replacement/truncation while verifying and starting the installer.
            await using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (!Convert.ToHexString(await SHA256.Create().ComputeHashAsync(fs, cts.Token)).Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException(Lang.T("Suma kontrolna się nie zgadza – plik jest uszkodzony.", "Checksum mismatch – the file is damaged."));
            cts.Token.ThrowIfCancellationRequested();
            using var process = Process.Start(new ProcessStartInfo(file, "/S /RUN") { UseShellExecute = true }) ?? throw new IOException("Installer failed to start.");
            launched = true;
            return true;
        }
        catch (OperationCanceledException) { send(new JsonObject { ["event"] = "updateCancelled" }); return false; }
        catch (Exception ex) { send(new JsonObject { ["event"] = "updateError", ["message"] = ex.Message }); return false; }
        finally
        {
            if (!launched && dir != null) { try { Directory.Delete(dir, true); } catch { } }
            lock (Gate) { _cts = null; cts.Dispose(); }
        }
    }
}
