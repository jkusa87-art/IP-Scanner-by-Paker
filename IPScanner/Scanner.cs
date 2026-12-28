#if WIN7
using Photino.NET;
#endif
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace PakerIPScanner;

internal sealed class HostInfo
{
    public string Ip = "";
    public bool Alive;
    public long Ms = -1;
    public string Name = "";
    public string Mac = "";
    public string Vendor = "";
    public List<int> Ports = new();
    /// <summary>true = wyniki są jeszcze uzupełniane (nazwa, porty).</summary>
    public bool Pending;
}

internal sealed record LocalNet(string Name, string Ip, uint Network, uint Mask, int Prefix, bool HasGateway);

/// <summary>Silnik skanowania: zakresy adresów, ping, tablica ARP, nazwy (DNS + NetBIOS) i porty TCP.</summary>
internal static class Scanner
{
    public const int MaxHosts = 65536;
    public const long MaxPortAttempts = 1_000_000;
    private static readonly SemaphoreSlim TcpSlots = new(64);

    // ───────────── adresy ─────────────

    public static uint ToUInt(IPAddress a)
    {
        var b = a.GetAddressBytes();
        return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
    }

    public static IPAddress ToAddress(uint v) =>
        new(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v });

    public static string ToText(uint v) => $"{v >> 24}.{(v >> 16) & 255}.{(v >> 8) & 255}.{v & 255}";

    private static bool TryIp(string s, out uint v)
    {
        v = 0;
        if (!IPAddress.TryParse(s.Trim(), out var a) || a.AddressFamily != AddressFamily.InterNetwork || a.ToString() != s.Trim()) return false;
        // „1.2” czy „1” System.Net uzna za poprawne – wymagamy pełnego zapisu a.b.c.d
        if (s.Trim().Split('.').Length != 4) return false;
        v = ToUInt(a);
        return true;
    }

    /// <summary>
    /// Zakres jako lista adresów. Obsługuje: 192.168.1.0/24, 192.168.1.10-192.168.1.50, 192.168.1.10-50,
    /// pojedynczy adres oraz kilka pozycji po przecinku lub spacji.
    /// </summary>
    public static List<uint> ParseRange(string text, out string? error)
    {
        error = null;
        var set = new SortedSet<uint>();
        if (text.Length > 8192) { error = Lang.T("Za długi zakres.", "Range is too long."); return new(); }
        var parts = text.Split(new[] { ',', ';', ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) { error = Lang.T("Wpisz zakres adresów, np. 192.168.1.0/24.", "Enter an address range, e.g. 192.168.1.0/24."); return new(); }
        foreach (var part in parts)
        {
            uint from, to;
            int slash = part.IndexOf('/');
            int dash = part.IndexOf('-');
            if (slash > 0)
            {
                if (!TryIp(part[..slash], out var ip) || !int.TryParse(part[(slash + 1)..], out int bits) || bits < 8 || bits > 32)
                { error = Lang.F("Nieprawidłowy zakres: {0}", "Invalid range: {0}", part); return new(); }
                uint mask = bits == 0 ? 0 : uint.MaxValue << (32 - bits);
                from = ip & mask;
                to = from | ~mask;
                if (bits <= 30) { from++; to--; } // bez adresu sieci i rozgłoszeniowego
            }
            else if (dash > 0)
            {
                if (!TryIp(part[..dash], out from)) { error = Lang.F("Nieprawidłowy zakres: {0}", "Invalid range: {0}", part); return new(); }
                string right = part[(dash + 1)..];
                if (right.Contains('.')) { if (!TryIp(right, out to)) { error = Lang.F("Nieprawidłowy zakres: {0}", "Invalid range: {0}", part); return new(); } }
                else
                {
                    if (!int.TryParse(right, out int last) || last < 0 || last > 255) { error = Lang.F("Nieprawidłowy zakres: {0}", "Invalid range: {0}", part); return new(); }
                    to = (from & 0xFFFFFF00u) | (uint)last;
                }
                if (to < from) (from, to) = (to, from);
            }
            else
            {
                if (!TryIp(part, out from)) { error = Lang.F("Nieprawidłowy adres: {0}", "Invalid address: {0}", part); return new(); }
                to = from;
            }
            if ((long)to - from + 1 > MaxHosts)
            { error = Lang.F("Zakres jest za duży (najwyżej {0} adresów).", "The range is too large (at most {0} addresses).", MaxHosts); return new(); }
            for (long x = from; x <= to; x++)
            {
                set.Add((uint)x);
                if (set.Count > MaxHosts) { error = Lang.F("Zakres jest za duży (najwyżej {0} adresów).", "The range is too large (at most {0} addresses).", MaxHosts); return new(); }
            }
        }
        return set.ToList();
    }

    // ───────────── interfejsy ─────────────

    public static List<LocalNet> LocalNets()
    {
        var res = new List<LocalNet>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                var props = nic.GetIPProperties();
                bool gw = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                foreach (var ua in props.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != AddressFamily.InterNetwork || ua.IPv4Mask == null) continue;
                    uint ip = ToUInt(ua.Address), mask = ToUInt(ua.IPv4Mask);
                    if ((ip >> 24) == 169 && ((ip >> 16) & 255) == 254) continue; // adres automatyczny 169.254.x.x
                    int prefix = 0;
                    for (uint m = mask; m != 0; m <<= 1) prefix++;
                    res.Add(new LocalNet(nic.Name, ua.Address.ToString(), ip & mask, mask, prefix, gw));
                }
            }
        }
        catch { }
        return res.OrderByDescending(n => n.HasGateway).ThenBy(n => n.Name).ToList();
    }

    /// <summary>Adres „klucz sieci” (np. 192.168.1.0) – służy do pamiętania znanych urządzeń osobno dla każdej sieci.</summary>
    public static string Scope(uint firstIp, List<LocalNet> nets)
    {
        foreach (var n in nets) if ((firstIp & n.Mask) == n.Network) return ToText(n.Network);
        return ToText(firstIp & 0xFFFFFF00u);
    }

    // ───────────── porty ─────────────

    private static readonly int[] Quick =
        { 21, 22, 23, 25, 53, 80, 110, 135, 139, 143, 443, 445, 515, 554, 631, 993, 1883, 3306, 3389, 5900, 8000, 8080, 8443, 9100 };

    private static readonly int[] Top =
        { 20, 21, 22, 23, 25, 53, 67, 80, 81, 88, 110, 111, 119, 123, 135, 137, 139, 143, 161, 179, 389, 443, 445, 465, 500, 514, 515, 548, 554, 587, 631,
          636, 873, 902, 993, 995, 1080, 1194, 1433, 1521, 1723, 1883, 1900, 2049, 2082, 2222, 2375, 3000, 3128, 3306, 3389, 3690, 4443, 5000, 5001, 5060,
          5222, 5357, 5432, 5555, 5601, 5672, 5900, 5985, 6379, 6667, 7001, 8000, 8008, 8080, 8081, 8123, 8443, 8554, 8888, 9000, 9090, 9100, 9200, 9443,
          10000, 27017, 32400, 51820 };

    private static readonly Dictionary<int, string> Services = new()
    {
        [20] = "ftp-data", [21] = "ftp", [22] = "ssh", [23] = "telnet", [25] = "smtp", [53] = "dns", [67] = "dhcp", [80] = "http", [81] = "http", [88] = "kerberos",
        [110] = "pop3", [111] = "rpc", [119] = "nntp", [123] = "ntp", [135] = "rpc", [137] = "netbios", [139] = "netbios", [143] = "imap", [161] = "snmp",
        [179] = "bgp", [389] = "ldap", [443] = "https", [445] = "smb", [465] = "smtps", [500] = "ipsec", [514] = "syslog", [515] = "lpd", [548] = "afp",
        [554] = "rtsp", [587] = "smtp", [631] = "ipp", [636] = "ldaps", [873] = "rsync", [902] = "vmware", [993] = "imaps", [995] = "pop3s", [1080] = "socks",
        [1194] = "openvpn", [1433] = "mssql", [1521] = "oracle", [1723] = "pptp", [1883] = "mqtt", [1900] = "upnp", [2049] = "nfs", [2375] = "docker",
        [3000] = "http", [3128] = "proxy", [3306] = "mysql", [3389] = "rdp", [3690] = "svn", [4443] = "https", [5000] = "http", [5001] = "https",
        [5060] = "sip", [5222] = "xmpp", [5357] = "wsd", [5432] = "postgres", [5555] = "adb", [5601] = "kibana", [5672] = "amqp", [5900] = "vnc",
        [5985] = "winrm", [6379] = "redis", [6667] = "irc", [8000] = "http", [8008] = "http", [8080] = "http", [8081] = "http", [8123] = "home-assistant",
        [8443] = "https", [8554] = "rtsp", [8888] = "http", [9000] = "http", [9090] = "http", [9100] = "jetdirect", [9200] = "elastic", [9443] = "https",
        [10000] = "webmin", [27017] = "mongodb", [32400] = "plex", [51820] = "wireguard",
    };

    public static string ServiceName(int port) => Services.TryGetValue(port, out var s) ? s : "";

    /// <summary>„quick”, „top”, „none” albo własna lista, np. 22,80,8000-8100.</summary>
    public static int[]? ParsePorts(string? spec, out string? error)
    {
        error = null;
        spec = (spec ?? "quick").Trim().ToLowerInvariant();
        if (spec.Length > 8192) { error = Lang.T("Za długa lista portów.", "Port list is too long."); return null; }
        if (spec == "none" || spec.Length == 0) return Array.Empty<int>();
        if (spec == "quick") return Quick;
        if (spec == "top") return Top;
        var set = new SortedSet<int>();
        foreach (var part in spec.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            int dash = part.IndexOf('-');
            int a, b;
            bool ok;
            if (dash > 0)
            {
                ok = int.TryParse(part[..dash], out a);
                ok = int.TryParse(part[(dash + 1)..], out b) && ok;
            }
            else
            {
                ok = int.TryParse(part, out a);
                b = a;
            }
            if (!ok || a < 1 || b > 65535 || b < a) { error = Lang.F("Nieprawidłowe porty: {0}", "Invalid ports: {0}", part); return null; }
            for (int p = a; p <= b; p++) set.Add(p);
        }
        return set.ToArray();
    }

    // ───────────── skanowanie ─────────────

    /// <summary>
    /// Skanuje adresy. Wywołuje onHost dla każdego znalezionego urządzenia: najpierw szybko (ping, MAC),
    /// potem ponownie z nazwą i portami. onProgress(etap, zrobione, razem).
    /// </summary>
    public static async Task ScanAsync(IReadOnlyList<uint> targets, int[] ports, bool resolveNames,
        Action<HostInfo> onHost, Action<string, int, int> onProgress, CancellationToken ct)
    {
        var nets = LocalNets();
        var found = new System.Collections.Concurrent.ConcurrentDictionary<uint, HostInfo>();
        int done = 0, total = targets.Count;
        onProgress("discover", 0, total);

        // 1) ping wszystkich adresów
        await Parallel.ForEachAsync(targets, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(targets.Count / 4, 16, 128), CancellationToken = ct }, async (ip, token) =>
        {
            try
            {
                using var ping = new Ping();
                var r = await ping.SendPingAsync(ToAddress(ip), 900).WaitAsync(token);
                if (r.Status == IPStatus.Success)
                {
                    var h = new HostInfo { Ip = ToText(ip), Alive = true, Ms = r.RoundtripTime, Pending = true };
                    found[ip] = h;
                    onHost(Clone(h));
                }
            }
            catch (Exception) when (!token.IsCancellationRequested) { }
            int d = Interlocked.Increment(ref done);
            if ((d & 7) == 0 || d == total) onProgress("discover", d, total);
        });
        ct.ThrowIfCancellationRequested();

        // 2) tablica ARP: adresy MAC oraz urządzenia, które nie odpowiadają na ping, ale są w sieci lokalnej
        var arp = await ReadArpAsync(ct);
        foreach (var ip in targets)
        {
            ct.ThrowIfCancellationRequested();
            if (!arp.TryGetValue(ToText(ip), out var mac)) continue;
            bool local = nets.Any(n => (ip & n.Mask) == n.Network);
            if (!local) continue;
            var h = found.GetOrAdd(ip, _ => new HostInfo { Ip = ToText(ip), Alive = true, Pending = true });
            h.Mac = mac;
            h.Vendor = Oui.Lookup(mac);
            onHost(Clone(h));
        }

        // 3) nazwy i porty
        var list = found.Values.OrderBy(h => ToUInt(IPAddress.Parse(h.Ip))).ToList();
        int d2 = 0;
        onProgress("details", 0, list.Count);
        await Parallel.ForEachAsync(list, new ParallelOptions { MaxDegreeOfParallelism = 24, CancellationToken = ct }, async (h, token) =>
        {
            try
            {
                var addr = IPAddress.Parse(h.Ip);
                var nameTask = resolveNames ? ResolveNameAsync(addr, token) : Task.FromResult("");
                var portTask = ports.Length > 0 ? ScanPortsAsync(addr, ports, 500, null, token) : Task.FromResult(new List<int>());
                await Task.WhenAll(nameTask, portTask);
                h.Name = await nameTask;
                h.Ports = await portTask;
            }
            catch (Exception) when (!token.IsCancellationRequested) { }
            h.Pending = false;
            onHost(Clone(h));
            onProgress("details", Interlocked.Increment(ref d2), list.Count);
        });
    }

    private static HostInfo Clone(HostInfo h) => new()
    {
        Ip = h.Ip, Alive = h.Alive, Ms = h.Ms, Name = h.Name, Mac = h.Mac, Vendor = h.Vendor, Ports = new List<int>(h.Ports), Pending = h.Pending,
    };

    /// <summary>Skanuje porty TCP jednego urządzenia. Zwraca otwarte, posortowane.</summary>
    public static async Task<List<int>> ScanPortsAsync(IPAddress ip, int[] ports, int timeoutMs, Action<int, int>? onProgress, CancellationToken ct)
    {
        var open = new System.Collections.Concurrent.ConcurrentBag<int>();
        int done = 0;
        await Parallel.ForEachAsync(ports, new ParallelOptions { MaxDegreeOfParallelism = 64, CancellationToken = ct }, async (port, token) =>
        {
            if (await TcpOpenAsync(ip, port, timeoutMs, token)) open.Add(port);
            int d = Interlocked.Increment(ref done);
            if (onProgress != null && ((d & 63) == 0 || d == ports.Length)) onProgress(d, ports.Length);
        });
        return open.OrderBy(p => p).ToList();
    }

    private static async Task<bool> TcpOpenAsync(IPAddress ip, int port, int timeoutMs, CancellationToken ct)
    {
        await TcpSlots.WaitAsync(ct);
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeoutMs);
            using var client = new TcpClient();
            try { await client.ConnectAsync(ip, port, cts.Token); return client.Connected; }
            catch (Exception) when (!ct.IsCancellationRequested) { return false; }
        }
        finally { TcpSlots.Release(); }
    }

    // ───────────── nazwy ─────────────

    private static async Task<string> ResolveNameAsync(IPAddress ip, CancellationToken ct)
    {
        var dns = DnsNameAsync(ip, ct);
        var nb = NetBiosNameAsync(ip, ct);
        await Task.WhenAll(dns, nb);
        ct.ThrowIfCancellationRequested();
        return dns.Result.Length > 0 ? dns.Result : nb.Result;
    }

    private static async Task<string> DnsNameAsync(IPAddress ip, CancellationToken ct)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(1500);
            string n = (await Dns.GetHostEntryAsync(ip.ToString(), timeout.Token)).HostName;
            return n == ip.ToString() ? "" : n;
        }
        catch { return ""; }
    }

    /// <summary>Zapytanie NBSTAT (UDP 137) – nazwy komputerów z Windows, które nie mają wpisu w DNS.</summary>
    private static async Task<string> NetBiosNameAsync(IPAddress ip, CancellationToken ct)
    {
        try
        {
            var q = new List<byte> { 0x4E, 0x42, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0x20 };
            q.Add((byte)'C'); q.Add((byte)'K');
            for (int i = 0; i < 30; i++) q.Add((byte)'A');
            q.AddRange(new byte[] { 0, 0, 0x21, 0, 1 });
            using var udp = new UdpClient();
            udp.Connect(ip, 137);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(700);
            await udp.SendAsync(q.ToArray().AsMemory(), timeout.Token);
            var data = (await udp.ReceiveAsync(timeout.Token)).Buffer;
            if (data.Length < 57) return "";
            int count = data[56];
            int pos = 57;
            for (int i = 0; i < count && pos + 18 <= data.Length; i++, pos += 18)
            {
                byte suffix = data[pos + 15];
                int flags = (data[pos + 16] << 8) | data[pos + 17];
                bool group = (flags & 0x8000) != 0;
                if (suffix == 0 && !group) return Encoding.ASCII.GetString(data, pos, 15).Trim(' ', '\0');
            }
        }
        catch { }
        return "";
    }

    // ───────────── ARP ─────────────

    private static readonly Regex ArpLine = new(@"(\d+\.\d+\.\d+\.\d+)\s+([0-9a-fA-F]{2}(?:[-:][0-9a-fA-F]{2}){5})", RegexOptions.Compiled);

    private static string NormalizeMac(string mac) => mac.Replace('-', ':').ToUpperInvariant();

    /// <summary>Adresy MAC z tablicy ARP systemu (IP → MAC).</summary>
    public static async Task<Dictionary<string, string>> ReadArpAsync(CancellationToken ct)
    {
        var res = new Dictionary<string, string>();
        try
        {
            IEnumerable<string> lines;
            if (OperatingSystem.IsWindows())
            {
                var psi = new ProcessStartInfo("arp", "-a") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
                using var p = Process.Start(psi)!;
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(3000);
                try
                {
                    var output = p.StandardOutput.ReadToEndAsync(timeout.Token);
                    await p.WaitForExitAsync(timeout.Token);
                    lines = (await output).Split('\n');
                }
                catch (OperationCanceledException) { try { if (!p.HasExited) p.Kill(); } catch { } ct.ThrowIfCancellationRequested(); return res; }
            }
            else if (File.Exists("/proc/net/arp")) lines = File.ReadAllLines("/proc/net/arp").Skip(1).Select(l => { var f = l.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries); return f.Length >= 4 && f[2] == "0x2" ? f[0] + " " + f[3] : ""; });
            else return res;

            foreach (var line in lines)
            {
                var m = ArpLine.Match(line);
                if (!m.Success) continue;
                string mac = NormalizeMac(m.Groups[2].Value);
                if (mac == "00:00:00:00:00:00" || mac == "FF:FF:FF:FF:FF:FF" || mac.StartsWith("01:00:5E")) continue;
                res[m.Groups[1].Value] = mac;
            }
        }
        catch (Exception) when (!ct.IsCancellationRequested) { }
        ct.ThrowIfCancellationRequested();
        return res;
    }

    // ───────────── Wake-on-LAN ─────────────

    public static bool TryParseMac(string? text, out byte[] mac)
    {
        mac = new byte[6];
        if (text == null) return false;
        var parts = text.Split(':', '-');
        if (parts.Length != 6) return false;
        for (int i = 0; i < 6; i++)
            if (parts[i].Length != 2 || !byte.TryParse(parts[i], System.Globalization.NumberStyles.HexNumber, null, out mac[i])) return false;
        return true;
    }

    public static async Task WakeAsync(byte[] mac, string? ip)
    {
        var packet = new byte[6 + 16 * 6];
        for (int i = 0; i < 6; i++) packet[i] = 0xFF;
        for (int r = 0; r < 16; r++) Array.Copy(mac, 0, packet, 6 + r * 6, 6);
        using var udp = new UdpClient { EnableBroadcast = true };
        var targets = new List<IPAddress> { IPAddress.Broadcast };
        // rozgłoszenie w sieci, do której należy urządzenie
        if (ip != null && IPAddress.TryParse(ip, out var a))
        {
            uint v = ToUInt(a);
            foreach (var n in LocalNets())
                if ((v & n.Mask) == n.Network) targets.Add(ToAddress(n.Network | ~n.Mask));
        }
        foreach (var t in targets)
            foreach (int port in new[] { 9, 7 })
                await udp.SendAsync(packet, packet.Length, new IPEndPoint(t, port));
    }
}
