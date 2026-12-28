using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace PakerIPScanner;

/// <summary>Ograniczony serwer plików UI na loopback; klucz każdej sesji jest również wymagany przez most aplikacji.</summary>
internal sealed class LocalServer : IDisposable
{
    private readonly TcpListener _listener;
    private readonly string _root, _authority;
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _slots = new(32);
    internal string Token { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
    public string BaseUrl { get; }

    public LocalServer(string webRoot)
    {
        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(webRoot));
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start(32);
        _authority = $"127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
        BaseUrl = $"http://{_authority}/{Token}/";
        _ = AcceptLoop();
    }

    private async Task AcceptLoop()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(_cts.Token);
                if (!_slots.Wait(0)) { client.Dispose(); continue; }
                _ = Handle(client);
            }
            catch { break; }
        }
    }

    private async Task Handle(TcpClient client)
    {
        using var connection = client;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        var ct = timeout.Token;
        try
        {
            client.NoDelay = true;
            var stream = client.GetStream();
            string? request = await ReadHeaders(stream, ct);
            if (request == null) return;
            var lines = request.Split("\r\n");
            var first = lines[0].Split(' ');
            var hosts = lines.Skip(1).Where(l => l.StartsWith("Host:", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (first.Length != 3 || (first[0] != "GET" && first[0] != "HEAD") || first[2] != "HTTP/1.1" ||
                hosts.Length != 1 || hosts[0][5..].Trim() != _authority ||
                lines.Any(l => l.StartsWith("Transfer-Encoding:", StringComparison.OrdinalIgnoreCase) ||
                               l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase) && l[15..].Trim() != "0"))
            { await Send(stream, 404, "text/plain", Array.Empty<byte>(), false, ct); return; }
            var file = Resolve(first[1]);
            if (file == null) { await Send(stream, 404, "text/plain", Array.Empty<byte>(), first[0] == "HEAD", ct); return; }
            var info = new FileInfo(file);
            if (info.Length > 16 * 1024 * 1024) return;
            await Send(stream, 200, Mime(info.Extension)!, await File.ReadAllBytesAsync(file, ct), first[0] == "HEAD", ct);
        }
        catch { /* błędne lub zamknięte połączenie */ }
        finally { _slots.Release(); }
    }

    private static async Task<string?> ReadHeaders(NetworkStream stream, CancellationToken ct)
    {
        var buf = new List<byte>(1024);
        var chunk = new byte[2048];
        while (buf.Count < 16384)
        {
            int n = await stream.ReadAsync(chunk.AsMemory(), ct);
            if (n == 0) return null;
            for (int i = 0; i < n; i++)
            {
                if (buf.Count >= 16384) return null;
                buf.Add(chunk[i]);
                int c = buf.Count;
                if (c >= 4 && buf[c-4] == 13 && buf[c-3] == 10 && buf[c-2] == 13 && buf[c-1] == 10) return Encoding.ASCII.GetString(buf.ToArray());
            }
        }
        return null;
    }

    private string? Resolve(string target)
    {
        string prefix = "/" + Token + "/";
        string path = target.Split('?', '#')[0];
        if (!path.StartsWith(prefix, StringComparison.Ordinal)) return null;
        string rel = Uri.UnescapeDataString(path[prefix.Length..]);
        if (rel.Length == 0) rel = "index.html";
        // Ścieżki UI są zwykłymi nazwami ASCII, bez kodów dysków, ADS, symlinków i segmentów nadrzędnych.
        var parts = rel.Split('/');
        if (parts.Any(p => p.Length == 0 || p is "." or ".." || p.Any(c => c is not (>= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9') && c is not '-' and not '_' and not '.'))) return null;
        string full = _root;
        foreach (var part in parts)
        {
            full = Path.Combine(full, part);
            if (!File.Exists(full) && !Directory.Exists(full)) return null;
            if ((File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0) return null;
        }
        return File.Exists(full) && Mime(Path.GetExtension(full)) != null ? full : null;
    }

    private static async Task Send(NetworkStream s, int code, string mime, byte[] body, bool headOnly, CancellationToken ct)
    {
        string head = $"HTTP/1.1 {code} {(code == 200 ? "OK" : "Not Found")}\r\nContent-Type: {mime}\r\nContent-Length: {body.Length}\r\n" +
            "Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\n" +
            "Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https://pakersoft.com https://jkusa87-art.github.io; connect-src 'self' https://pakersoft.com https://jkusa87-art.github.io; object-src 'none'; frame-src https://pakersoft.com; frame-ancestors 'none'; base-uri 'none'; form-action 'none'\r\n" +
            "Connection: close\r\n\r\n";
        await s.WriteAsync(Encoding.ASCII.GetBytes(head), ct);
        if (!headOnly) await s.WriteAsync(body, ct);
    }

    private static string? Mime(string ext) => ext.ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8", ".js" or ".mjs" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8", ".json" => "application/json; charset=utf-8", ".svg" => "image/svg+xml",
        ".webp" => "image/webp", ".png" => "image/png", ".ttf" => "font/ttf", ".otf" => "font/otf", _ => null
    };

    public void Dispose() { _cts.Cancel(); try { _listener.Stop(); } catch { } }
}
