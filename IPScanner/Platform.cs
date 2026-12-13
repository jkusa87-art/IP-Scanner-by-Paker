using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PakerIPScanner;

/// <summary>Rzeczy zależne od systemu: otwieranie linków i programów.</summary>
internal static class Platform
{
    /// <summary>Zwraca adres IPv4 w postaci kanonicznej albo null – wszystko, co trafia do poleceń systemu, przechodzi tędy.</summary>
    public static string? CleanIp(string? s)
    {
        if (s == null || s.Length > 15) return null;
        return IPAddress.TryParse(s, out var a) && a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? a.ToString() : null;
    }

    public static void OpenUrl(string url)
    {
        if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            if (OperatingSystem.IsWindows()) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            else
            {
                var psi = new ProcessStartInfo("xdg-open") { UseShellExecute = false };
                psi.ArgumentList.Add(url);
                Process.Start(psi);
            }
        }
        catch { }
    }

    /// <summary>Uruchamia program z argumentami (bez powłoki, więc bez wstrzykiwania poleceń).</summary>
    public static void Start(string exe, params string[] args)
    {
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        Process.Start(psi);
    }

    /// <summary>Otwiera okno konsoli z poleceniem (np. ping -t), które zostaje otwarte po zakończeniu.</summary>
    public static void Console(string command, string ip)
    {
        if (!OperatingSystem.IsWindows()) return;
        var psi = new ProcessStartInfo("cmd.exe") { UseShellExecute = true };
        psi.ArgumentList.Add("/k");
        psi.ArgumentList.Add(command + " " + ip);
        Process.Start(psi);
    }
}

/// <summary>Teksty okien systemowych w języku systemu.</summary>
internal static class Lang
{
    private static readonly bool Pl = CultureInfo.CurrentUICulture.Name.StartsWith("pl", StringComparison.OrdinalIgnoreCase)
        || (Environment.GetEnvironmentVariable("LANG") ?? "").StartsWith("pl", StringComparison.OrdinalIgnoreCase);
    public static string T(string pl, string en) => Pl ? pl : en;
}

/// <summary>Ustawienia programu w plikach JSON: okno, ulubione zakresy, znane urządzenia, własne nazwy.</summary>
internal static class AppSettings
{
    public static string Dir
    {
        get
        {
            string root = OperatingSystem.IsWindows()
                ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                : Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } x ? x
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            string d = Path.Combine(root, "Paker", "IPScanner");
            Directory.CreateDirectory(d);
            return d;
        }
    }

    /// <summary>Dane przeglądarki (motyw, język interfejsu).</summary>
    public static string WebDataDir => Path.Combine(Dir, "WebView");

    private static readonly object Gate = new();

    public static JsonObject LoadFile(string name)
    {
        lock (Gate)
        {
            try { return JsonNode.Parse(File.ReadAllText(Path.Combine(Dir, name))) as JsonObject ?? new(); }
            catch { return new(); }
        }
    }

    public static void StoreFile(string name, JsonObject o)
    {
        lock (Gate)
        {
            try
            {
                string path = Path.Combine(Dir, name), tmp = path + ".tmp";
                File.WriteAllText(tmp, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tmp, path, true);
            }
            catch { }
        }
    }

    public static (int w, int h, bool max) WindowSize
    {
        get
        {
            var o = LoadFile("settings.json");
            int w = (int?)o["width"] ?? 1180, h = (int?)o["height"] ?? 760;
            return (Math.Clamp(w, 760, 8000), Math.Clamp(h, 480, 8000), (bool?)o["maximized"] ?? false);
        }
    }

    public static void SaveWindow(int w, int h, bool max)
    {
        var o = LoadFile("settings.json");
        o["maximized"] = max;
        if (!max) { o["width"] = w; o["height"] = h; }
        StoreFile("settings.json", o);
    }

    public static string LastFolder
    {
        get
        {
            var d = (string?)LoadFile("settings.json")["lastFolder"];
            return d != null && Directory.Exists(d) ? d : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }
        set { var o = LoadFile("settings.json"); o["lastFolder"] = value; StoreFile("settings.json", o); }
    }

    public static string GetString(string key, string def) => (string?)LoadFile("settings.json")[key] ?? def;
    public static void SetString(string key, string value) { var o = LoadFile("settings.json"); o[key] = value; StoreFile("settings.json", o); }

    public static List<string> Favorites()
    {
        var res = new List<string>();
        if (LoadFile("settings.json")["favorites"] is JsonArray a)
            foreach (var n in a) if (n is JsonValue v && v.TryGetValue<string>(out var s) && s.Length is > 0 and < 200) res.Add(s);
        return res;
    }

    public static void SetFavorites(IEnumerable<string> list)
    {
        var o = LoadFile("settings.json");
        var arr = new JsonArray();
        foreach (var s in list.Where(s => s.Length is > 0 and < 200).Distinct().Take(50)) arr.Add(s);
        o["favorites"] = arr;
        StoreFile("settings.json", o);
    }
}

/// <summary>Znane urządzenia (do wykrywania nowych) i własne nazwy urządzeń.</summary>
internal static class Devices
{
    private const string KnownFile = "known.json", AliasFile = "aliases.json";

    /// <summary>Zbiór adresów MAC zatwierdzonych w danej sieci (scope = np. „192.168.1.0”).</summary>
    public static HashSet<string> Known(string scope)
    {
        var set = new HashSet<string>();
        if (AppSettings.LoadFile(KnownFile)[scope] is JsonArray a)
            foreach (var n in a) if (n is JsonValue v && v.TryGetValue<string>(out var s)) set.Add(s);
        return set;
    }

    public static bool HasBaseline(string scope) => AppSettings.LoadFile(KnownFile).ContainsKey(scope);

    public static void Approve(string scope, IEnumerable<string> macs)
    {
        var all = AppSettings.LoadFile(KnownFile);
        var set = Known(scope);
        foreach (var m in macs) if (m.Length == 17) set.Add(m);
        var arr = new JsonArray();
        foreach (var m in set.OrderBy(x => x, StringComparer.Ordinal)) arr.Add(m);
        all[scope] = arr;
        AppSettings.StoreFile(KnownFile, all);
    }

    private const string ScanFile = "lastscan.json";

    /// <summary>Ostatni zakończony skan danej sieci: lista {ip, mac, name} do porównania ze skanem następnym.</summary>
    public static JsonArray LastScan(string scope)
        => (AppSettings.LoadFile(ScanFile)[scope] as JsonArray)?.DeepClone() as JsonArray ?? new JsonArray();

    public static void SaveScan(string scope, IEnumerable<HostInfo> hosts)
    {
        var all = AppSettings.LoadFile(ScanFile);
        var arr = new JsonArray();
        foreach (var h in hosts.OrderBy(x => x.Ip, StringComparer.Ordinal).Take(2000))
            arr.Add(new JsonObject { ["ip"] = h.Ip, ["mac"] = h.Mac, ["name"] = h.Name });
        all[scope] = arr;
        AppSettings.StoreFile(ScanFile, all);
    }

    public static string? Alias(string key) => (string?)AppSettings.LoadFile(AliasFile)[key];

    public static Dictionary<string, string> Aliases()
    {
        var d = new Dictionary<string, string>();
        foreach (var kv in AppSettings.LoadFile(AliasFile))
            if (kv.Value is JsonValue v && v.TryGetValue<string>(out var s)) d[kv.Key] = s;
        return d;
    }

    public static void SetAlias(string key, string name)
    {
        var o = AppSettings.LoadFile(AliasFile);
        name = name.Trim();
        if (name.Length == 0) o.Remove(key); else o[key] = name.Length > 60 ? name[..60] : name;
        AppSettings.StoreFile(AliasFile, o);
    }
}
