using System.Drawing;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Photino.NET;

namespace PakerIPScanner;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Windows 10 bez składnika WebView2: najpierw go doinstaluj (inaczej okno znika zaraz po otwarciu)
        if (OperatingSystem.IsWindows() && !WebViewRuntime.Ensure()) return;
        PakerFolder.Init("Skaner IP", "IP Scanner", k => AppSettings.GetString(k, ""), AppSettings.SetString);
        new ScannerWindow().Run();
    }
}

/// <summary>Okno programu: Photino + interfejs z folderu web. Komunikacja: wiadomości JSON (patrz web/bridge.js).</summary>
internal sealed class ScannerWindow
{
    private readonly PhotinoWindow _win;
    private readonly LocalServer _server;
    private CancellationTokenSource? _scanCts;
    private readonly object _lock = new();
    private string _scope = "";

    public static string Version =>
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    public ScannerWindow()
    {
        _server = new LocalServer(Path.Combine(AppContext.BaseDirectory, "web"));
        var size = AppSettings.WindowSize;
        bool dev = Environment.GetEnvironmentVariable("PAKER_DEVTOOLS") == "1";

        _win = new PhotinoWindow()
            .SetLogVerbosity(dev ? 2 : 0)
            .SetTitle("IP Scanner by Paker")
            .SetUseOsDefaultSize(false)
            .SetSize(new Size(size.w, size.h))
            .SetMinSize(760, 480)
            .Center()
            .SetMaximized(size.max)
            .SetContextMenuEnabled(true)
            .SetDevToolsEnabled(dev)
            .SetTemporaryFilesPath(AppSettings.WebDataDir)
            .SetIconFile(Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "ipscanner.ico" : "ipscanner.png"))
            .RegisterWebMessageReceivedHandler((_, msg) => OnMessage(msg))
            .RegisterWindowClosingHandler((_, _) => OnClosing());
    }

    public void Run()
    {
        _win.Load(_server.BaseUrl + "index.html");
        _win.WaitForClose();
        CancelScan(); Updater.Cancel();
        _server.Dispose();
    }

    private void CancelScan() { lock (_lock) _scanCts?.Cancel(); }

    private bool OnClosing()
    {
        try
        {
            var s = _win.Size;
            AppSettings.SaveWindow(s.Width, s.Height, _win.Maximized);
        }
        catch { }
        CancelScan();
        return false;
    }

    // ───────────── wysyłanie do strony ─────────────

    private void Send(JsonObject msg) => _win.SendWebMessage(msg.ToJsonString());

    /// <summary>Bezpieczne wysyłanie z dowolnego wątku.</summary>
    private void Post(JsonObject msg)
    {
        try { _win.Invoke(() => Send(msg)); } catch { }
    }

    private void Error(string message) => Post(new JsonObject { ["event"] = "error", ["message"] = message });

    // ───────────── polecenia ze strony ─────────────

    private void OnMessage(string raw)
    {
        if (raw.Length > 32 * 1024 * 1024) return;
        JsonObject? m;
        try { m = JsonNode.Parse(raw) as JsonObject; } catch { return; }
        if (m == null) return;
        try
        {
            if ((string?)m["token"] != _server.Token) return;
            string cmd = (string?)m["cmd"] ?? "";
            switch (cmd)
            {
                case "lang": Lang.Set((string?)m["lang"] ?? ""); if (m["title"] is JsonNode tn) _win.SetTitle((string?)tn ?? "IP Scanner by Paker"); break;
                case "ready": SendInfo(); _ = Updater.CheckAsync(Post, false); break;
                case "scan": StartScan(m); break;
                case "stop": CancelScan(); break;
                case "portscan": _ = PortScan(m); break;
                case "action": DoAction(m); break;
                case "wake": _ = Wake(m); break;
                case "export": _ = Export(m); break;
                case "favorites": AppSettings.SetFavorites(((JsonArray?)m["list"] ?? new JsonArray()).Select(n => (string?)n ?? "")); break;
                case "setting": if (m["key"] != null && m["value"] != null) AppSettings.SetString(((string?)m["key"])!, ((string?)m["value"])!); break;
                case "alias": Devices.SetAlias(((string?)m["key"]) ?? "", ((string?)m["name"]) ?? ""); break;
                case "approve": Approve(m); break;
                case "pakerFolder": _ = SaveFolder(m); break;
                case "link": Platform.OpenExternalLink((string?)m["url"] ?? ""); break;
                case "checkUpdate": _ = Updater.CheckAsync(Post, true); break;
                case "installUpdate": _ = InstallUpdate(); break;
                case "cancelUpdate": Updater.Cancel(); break;
            }
        }
        catch (Exception ex) { Error(ex.Message); }
    }

    private void SendInfo()
    {
        var nets = Scanner.LocalNets();
        var arr = new JsonArray();
        // jak w klasycznych skanerach: podpowiadamy tylko własną podsieć /24, nawet gdy maska sieci jest szersza (np. /22)
        string Suggest(LocalNet n)
        {
            if (n.Prefix >= 24 || !System.Net.IPAddress.TryParse(n.Ip, out var own)) return $"{Scanner.ToText(n.Network)}/{n.Prefix}";
            return $"{Scanner.ToText(Scanner.ToUInt(own) & 0xFFFFFF00u)}/24";
        }
        var wide = new HashSet<string>();   // dawne podpowiedzi „całej szerokiej sieci” – nie przywracamy ich jako ostatniego zakresu
        foreach (var n in nets)
        {
            if (n.Prefix < 24) wide.Add($"{Scanner.ToText(n.Network)}/{n.Prefix}");
            arr.Add(new JsonObject
            {
                ["name"] = n.Name, ["ip"] = n.Ip, ["cidr"] = Suggest(n), ["gateway"] = n.HasGateway,
            });
        }
        string lastRange = AppSettings.GetString("lastRange", "");
        if (wide.Contains(lastRange)) lastRange = "";
        var favs = new JsonArray();
        foreach (var f in AppSettings.Favorites()) favs.Add(f);
        var aliases = new JsonObject();
        foreach (var kv in Devices.Aliases()) aliases[kv.Key] = kv.Value;
        Send(new JsonObject
        {
            ["event"] = "info",
            ["version"] = Version,
            ["platform"] = OperatingSystem.IsWindows() ? "windows" : "linux",
            ["nets"] = arr,
            ["favorites"] = favs,
            ["aliases"] = aliases,
            ["lastRange"] = lastRange,
            ["lastPorts"] = AppSettings.GetString("lastPorts", "quick"),
            ["vendors"] = Oui.Available,
        });
    }

    // ───────────── skanowanie ─────────────

    private static JsonObject HostJson(HostInfo h, Dictionary<string, string> aliases, HashSet<string>? known, bool baseline)
    {
        var ports = new JsonArray();
        foreach (int p in h.Ports) ports.Add(new JsonObject { ["p"] = p, ["s"] = Scanner.ServiceName(p) });
        string key = h.Mac.Length == 17 ? h.Mac : "ip:" + h.Ip;
        aliases.TryGetValue(key, out var alias);
        return new JsonObject
        {
            ["ip"] = h.Ip, ["ms"] = h.Ms, ["name"] = h.Name, ["mac"] = h.Mac, ["vendor"] = h.Vendor, ["ports"] = ports,
            ["pending"] = h.Pending, ["alias"] = alias ?? "",
            ["isNew"] = known != null && !baseline && h.Mac.Length == 17 && !known.Contains(h.Mac),
        };
    }

    private void StartScan(JsonObject m)
    {
        string range = ((string?)m["range"] ?? "").Trim();
        string portSpec = (string?)m["ports"] ?? "quick";
        bool names = (bool?)m["names"] ?? true;

        var targets = Scanner.ParseRange(range, out string? err);
        if (err != null) { Error(err); Post(new JsonObject { ["event"] = "scanEnd", ["error"] = true }); return; }
        var ports = Scanner.ParsePorts(portSpec, out err);
        if (ports == null) { Error(err ?? "?"); Post(new JsonObject { ["event"] = "scanEnd", ["error"] = true }); return; }

        if ((long)targets.Count * ports.Length > Scanner.MaxPortAttempts)
        { Error(Lang.T("Za dużo kombinacji adresów i portów. Zmniejsz zakres lub liczbę portów.", "Too many address/port combinations. Reduce the range or port count.")); Post(new JsonObject { ["event"] = "scanEnd", ["error"] = true }); return; }

        lock (_lock)
        {
            if (_scanCts != null) { Error(Lang.T("Skanowanie już trwa.", "A scan is already running.")); return; }
            _scanCts = new CancellationTokenSource();
        }
        var cts = _scanCts;
        AppSettings.SetString("lastRange", range);
        AppSettings.SetString("lastPorts", portSpec);

        var nets = Scanner.LocalNets();
        _scope = Scanner.Scope(targets[0], nets);
        bool baseline = !Devices.HasBaseline(_scope);
        var known = Devices.Known(_scope);
        var aliases = Devices.Aliases();

        Send(new JsonObject { ["event"] = "scanStart", ["total"] = targets.Count, ["scope"] = _scope, ["baseline"] = baseline,
            ["prev"] = Devices.LastScan(_scope) });

        _ = Task.Run(async () =>
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var queue = new System.Collections.Concurrent.ConcurrentDictionary<string, HostInfo>();
            var seen = new System.Collections.Concurrent.ConcurrentDictionary<string, HostInfo>();
            string stage = "discover"; int done = 0, total = targets.Count;
            int finished = 0;

            // wyniki i postęp wysyłamy porcjami, żeby nie zalać interfejsu
            var pump = Task.Run(async () =>
            {
                while (true)
                {
                    bool last = Volatile.Read(ref finished) != 0;
                    var items = new JsonArray();
                    foreach (var key in queue.Keys.ToList())
                        if (queue.TryRemove(key, out var h)) items.Add(HostJson(h, aliases, known, baseline));
                    if (items.Count > 0) Post(new JsonObject { ["event"] = "hosts", ["items"] = items });
                    Post(new JsonObject { ["event"] = "progress", ["stage"] = stage, ["done"] = done, ["total"] = total });
                    if (last) break;
                    await Task.Delay(200);
                }
            });

            bool cancelled = false, failed = false;
            try
            {
                await Scanner.ScanAsync(targets, ports, names,
                    h => { queue[h.Ip] = h; seen[h.Ip] = h; },
                    (st, d, t) => { stage = st; done = d; total = t; },
                    cts.Token);
            }
            catch (OperationCanceledException) { cancelled = true; }
            catch (Exception ex) { failed = true; Error(ex.Message); }

            Volatile.Write(ref finished, 1);
            await pump;

            int newCount = 0;
            if (!cancelled && !failed)
            {
                var withMac = seen.Values.Where(h => h.Mac.Length == 17).Select(h => h.Mac).ToList();
                if (baseline) Devices.Approve(_scope, withMac);
                else newCount = withMac.Count(mac => !known.Contains(mac));
                // pełny skan (nie przerwany) staje się punktem odniesienia dla porównania przy następnym skanie
                try { Devices.SaveScan(_scope, seen.Values); } catch { }
            }
            lock (_lock) { _scanCts = null; }
            Post(new JsonObject
            {
                ["event"] = "scanEnd", ["found"] = seen.Count, ["ms"] = sw.ElapsedMilliseconds, ["cancelled"] = cancelled,
                ["newCount"] = newCount, ["baseline"] = baseline && !cancelled && !failed, ["error"] = failed, ["scope"] = _scope,
            });
            cts.Dispose();
        });
    }

    private async Task PortScan(JsonObject m)
    {
        string? ip = Platform.CleanIp((string?)m["ip"]);
        var ports = Scanner.ParsePorts((string?)m["ports"], out string? err);
        if (ip == null || ports == null || ports.Length == 0) { Error(err ?? Lang.T("Nieprawidłowe porty.", "Invalid ports.")); return; }
        CancellationTokenSource cts;
        lock (_lock)
        {
            if (_scanCts != null) { Error(Lang.T("Skanowanie już trwa.", "A scan is already running.")); return; }
            cts = _scanCts = new CancellationTokenSource();
        }
        Post(new JsonObject { ["event"] = "portScanStart", ["ip"] = ip, ["total"] = ports.Length });
        try
        {
            var open = await Task.Run(() => Scanner.ScanPortsAsync(System.Net.IPAddress.Parse(ip), ports, 600,
                (d, t) => Post(new JsonObject { ["event"] = "progress", ["stage"] = "ports", ["done"] = d, ["total"] = t }), cts.Token));
            var arr = new JsonArray();
            foreach (int p in open) arr.Add(new JsonObject { ["p"] = p, ["s"] = Scanner.ServiceName(p) });
            Post(new JsonObject { ["event"] = "portScanEnd", ["ip"] = ip, ["ports"] = arr, ["cancelled"] = false });
        }
        catch (OperationCanceledException) { Post(new JsonObject { ["event"] = "portScanEnd", ["ip"] = ip, ["cancelled"] = true }); }
        catch (Exception ex) { Error(ex.Message); Post(new JsonObject { ["event"] = "portScanEnd", ["ip"] = ip, ["cancelled"] = true }); }
        finally { lock (_lock) { _scanCts = null; } cts.Dispose(); }
    }

    // ───────────── działania na urządzeniu ─────────────

    private void DoAction(JsonObject m)
    {
        string? ip = Platform.CleanIp((string?)m["ip"]);
        if (ip == null) return;
        string type = (string?)m["type"] ?? "";
        int port = (int?)m["port"] ?? 0;
        switch (type)
        {
            case "browser":
                if (port is < 0 or > 65535) return;
                bool tls = port is 443 or 8443 or 4443 or 9443 or 5001;
                string url = (tls ? "https://" : "http://") + ip + (port is 0 or 80 or 443 ? "" : ":" + port) + "/";
                Platform.OpenUrl(url);
                break;
            case "rdp":
                if (OperatingSystem.IsWindows()) Platform.Start("mstsc.exe", "/v:" + ip);
                break;
            case "ping": Platform.Console("ping -t", ip); break;
            case "tracert": Platform.Console("tracert", ip); break;
            case "ssh": Platform.Console("ssh", ip); break;
            case "folder":
                if (OperatingSystem.IsWindows()) Platform.Start("explorer.exe", @"\\" + ip);
                break;
        }
    }

    private async Task Wake(JsonObject m)
    {
        string? mac = (string?)m["mac"];
        if (!Scanner.TryParseMac(mac, out var bytes)) { Error(Lang.T("To urządzenie nie ma znanego adresu MAC.", "This device has no known MAC address.")); return; }
        try
        {
            await Scanner.WakeAsync(bytes, Platform.CleanIp((string?)m["ip"]));
            Post(new JsonObject { ["event"] = "woke", ["mac"] = mac });
        }
        catch (Exception ex) { Error(ex.Message); }
    }

    private void Approve(JsonObject m)
    {
        var macs = new List<string>();
        foreach (var n in (JsonArray?)m["macs"] ?? new JsonArray())
            if ((string?)n is { Length: 17 } s) macs.Add(s.ToUpperInvariant());
        string scope = (string?)m["scope"] is { Length: > 0 } sc ? sc : _scope;
        if (scope.Length == 0) return;
        Devices.Approve(scope, macs);
        Post(new JsonObject { ["event"] = "approved", ["macs"] = new JsonArray(macs.Select(x => (JsonNode)x).ToArray()) });
    }

    /// <summary>Folder zapisu z okna ustawień: odczyt, zmiana, powrót do domyślnego i otwarcie.</summary>
    private async Task SaveFolder(JsonObject m)
    {
        string act = (string?)m["act"] ?? "";
        try
        {
            if (act == "pick")
            {
                var d = (await _win.ShowOpenFolderAsync(Lang.T("Folder zapisu", "Save folder"), PakerFolder.Ready(), false))?.FirstOrDefault();
                if (!string.IsNullOrEmpty(d)) PakerFolder.Choose(d);
            }
            else if (act == "reset") PakerFolder.Choose("");
            else if (act == "open") Platform.OpenFolder(PakerFolder.Ready());
        }
        catch (Exception ex) { _win.Invoke(() => Error(ex.Message)); }
        string dir = PakerFolder.Current; bool standard = PakerFolder.IsStandard; int id = (int?)m["id"] ?? 0;
        _win.Invoke(() => Send(new JsonObject { ["event"] = "pakerFolder", ["id"] = id, ["dir"] = dir, ["standard"] = standard }));
    }

    private async Task Export(JsonObject m)
    {
        string csv = (string?)m["csv"] ?? "";
        string suggested = Path.Combine(PakerFolder.Ready(), $"skan-sieci-{DateTime.Now:yyyy-MM-dd-HHmm}.csv");
        string? path = await _win.ShowSaveFileAsync(Lang.T("Zapisz wyniki skanowania", "Save scan results"), suggested,
            new[] { (Lang.T("Plik CSV (Excel)", "CSV file (Excel)"), new[] { "*.csv" }) });
        if (string.IsNullOrEmpty(path)) return;
        if (!path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)) path += ".csv";
        try
        {
            await File.WriteAllTextAsync(path, csv, new UTF8Encoding(true)); // z BOM – Excel poprawnie czyta polskie znaki
            Post(new JsonObject { ["event"] = "exported", ["name"] = Path.GetFileName(path) });
        }
        catch (Exception ex) { Error(ex.Message); }
    }

    private async Task InstallUpdate()
    {
        bool quit = await Updater.InstallAsync(Post);
        if (quit) _win.Invoke(() => _win.Close());
    }
}
