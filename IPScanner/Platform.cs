#if WIN7
using Photino.NET;
#endif
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PakerIPScanner;

/// <summary>Rzeczy zależne od systemu: otwieranie linków i programów.</summary>
internal static class Platform
{
    public static void OpenFolder(string dir)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true }); } catch { }
    }

    /// <summary>Zwraca adres IPv4 w postaci kanonicznej albo null – wszystko, co trafia do poleceń systemu, przechodzi tędy.</summary>
    public static string? CleanIp(string? s)
    {
        if (s == null || s.Length > 15) return null;
        return IPAddress.TryParse(s, out var a) && a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? a.ToString() : null;
    }

    public static void OpenExternalLink(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == "https" && u.IsDefaultPort && u.UserInfo.Length == 0 &&
            (u.Host == "pakersoft.com" || u.Host == "jkusa87-art.github.io" || u.Host == "github.com" && u.AbsolutePath.StartsWith("/jkusa87-art/", StringComparison.Ordinal))) OpenUrl(u.AbsoluteUri);
    }

    public static void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length != 0) return;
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

/// <summary>Teksty okien systemowych i błędów: język wybrany w programie, inaczej systemowy, a gdy go nie ma – angielski.</summary>
internal static class Lang
{
    // kolejność w tablicach jak w web/texts-more.js
    private static readonly string[] Codes = { "de", "fr", "es", "it", "pt", "nl", "cs", "sk", "uk", "ru", "tr", "zh" };
    private static readonly Dictionary<string, string[]> Texts = new()
    {
        ["Adres prywatny / losowy"] = new[] { "Private / zufällige Adresse", "Adresse privée / aléatoire", "Dirección privada / aleatoria", "Indirizzo privato / casuale", "Endereço privado / aleatório", "Privé / willekeurig adres", "Soukromá / náhodná adresa", "Súkromná / náhodná adresa", "Приватна / випадкова адреса", "Частный / случайный адрес", "Özel / rastgele adres", "私有 / 随机地址" },
        ["Nieprawidłowe porty."] = new[] { "Ungültige Ports.", "Ports non valides.", "Puertos no válidos.", "Porte non valide.", "Portas inválidas.", "Ongeldige poorten.", "Neplatné porty.", "Neplatné porty.", "Неприпустимі порти.", "Недопустимые порты.", "Geçersiz portlar.", "端口无效。" },
        ["Plik CSV (Excel)"] = new[] { "CSV-Datei (Excel)", "Fichier CSV (Excel)", "Archivo CSV (Excel)", "File CSV (Excel)", "Arquivo CSV (Excel)", "CSV-bestand (Excel)", "Soubor CSV (Excel)", "Súbor CSV (Excel)", "Файл CSV (Excel)", "Файл CSV (Excel)", "CSV dosyası (Excel)", "CSV 文件(Excel)" },
        ["Skanowanie już trwa."] = new[] { "Ein Scan läuft bereits.", "Une analyse est déjà en cours.", "Ya hay un escaneo en curso.", "Una scansione è già in corso.", "Já há uma varredura em andamento.", "Er loopt al een scan.", "Skenování už probíhá.", "Skenovanie už prebieha.", "Сканування вже триває.", "Сканирование уже идёт.", "Tarama zaten sürüyor.", "扫描已在进行中。" },
        ["Suma kontrolna się nie zgadza – plik jest uszkodzony."] = new[] { "Prüfsumme stimmt nicht – die Datei ist beschädigt.", "Somme de contrôle incorrecte – le fichier est endommagé.", "La suma de comprobación no coincide: el archivo está dañado.", "Checksum errato – il file è danneggiato.", "A soma de verificação não confere – o arquivo está danificado.", "Controlegetal klopt niet – het bestand is beschadigd.", "Kontrolní součet nesouhlasí – soubor je poškozený.", "Kontrolný súčet nesedí – súbor je poškodený.", "Контрольна сума не збігається — файл пошкоджено.", "Контрольная сумма не совпадает — файл повреждён.", "Sağlama toplamı uyuşmuyor – dosya bozuk.", "校验和不匹配,文件已损坏。" },
        ["To urządzenie nie ma znanego adresu MAC."] = new[] { "Für dieses Gerät ist keine MAC-Adresse bekannt.", "Cet appareil n’a pas d’adresse MAC connue.", "Este dispositivo no tiene una dirección MAC conocida.", "Questo dispositivo non ha un indirizzo MAC noto.", "Este aparelho não tem um endereço MAC conhecido.", "Van dit apparaat is geen MAC-adres bekend.", "Toto zařízení nemá známou adresu MAC.", "Toto zariadenie nemá známu adresu MAC.", "Для цього пристрою немає відомої MAC-адреси.", "У этого устройства нет известного MAC-адреса.", "Bu cihazın bilinen bir MAC adresi yok.", "此设备没有已知的 MAC 地址。" },
        ["Wpisz zakres adresów, np. 192.168.1.0/24."] = new[] { "Geben Sie einen Adressbereich ein, z. B. 192.168.1.0/24.", "Saisissez une plage d’adresses, p. ex. 192.168.1.0/24.", "Escribe un rango de direcciones, p. ej. 192.168.1.0/24.", "Inserisci un intervallo di indirizzi, ad es. 192.168.1.0/24.", "Digite um intervalo de endereços, ex.: 192.168.1.0/24.", "Voer een adresbereik in, bijv. 192.168.1.0/24.", "Zadejte rozsah adres, např. 192.168.1.0/24.", "Zadajte rozsah adries, napr. 192.168.1.0/24.", "Введіть діапазон адрес, напр. 192.168.1.0/24.", "Введите диапазон адресов, напр. 192.168.1.0/24.", "Bir adres aralığı girin, ör. 192.168.1.0/24.", "请输入地址范围,例如 192.168.1.0/24。" },
        ["Zapisz wyniki skanowania"] = new[] { "Scanergebnisse speichern", "Enregistrer les résultats de l’analyse", "Guardar los resultados del escaneo", "Salva i risultati della scansione", "Salvar os resultados da varredura", "Scanresultaten opslaan", "Uložit výsledky skenování", "Uložiť výsledky skenovania", "Зберегти результати сканування", "Сохранить результаты сканирования", "Tarama sonuçlarını kaydet", "保存扫描结果" },
        ["Nieprawidłowe porty: {0}"] = new[] { "Ungültige Ports: {0}", "Ports non valides : {0}", "Puertos no válidos: {0}", "Porte non valide: {0}", "Portas inválidas: {0}", "Ongeldige poorten: {0}", "Neplatné porty: {0}", "Neplatné porty: {0}", "Неприпустимі порти: {0}", "Недопустимые порты: {0}", "Geçersiz portlar: {0}", "端口无效:{0}" },
        ["Nieprawidłowy adres: {0}"] = new[] { "Ungültige Adresse: {0}", "Adresse non valide : {0}", "Dirección no válida: {0}", "Indirizzo non valido: {0}", "Endereço inválido: {0}", "Ongeldig adres: {0}", "Neplatná adresa: {0}", "Neplatná adresa: {0}", "Неприпустима адреса: {0}", "Недопустимый адрес: {0}", "Geçersiz adres: {0}", "地址无效:{0}" },
        ["Nieprawidłowy zakres: {0}"] = new[] { "Ungültiger Bereich: {0}", "Plage non valide : {0}", "Rango no válido: {0}", "Intervallo non valido: {0}", "Intervalo inválido: {0}", "Ongeldig bereik: {0}", "Neplatný rozsah: {0}", "Neplatný rozsah: {0}", "Неприпустимий діапазон: {0}", "Недопустимый диапазон: {0}", "Geçersiz aralık: {0}", "范围无效:{0}" },
        ["Zakres jest za duży (najwyżej {0} adresów)."] = new[] { "Der Bereich ist zu groß (höchstens {0} Adressen).", "La plage est trop grande ({0} adresses au maximum).", "El rango es demasiado grande (como máximo {0} direcciones).", "L’intervallo è troppo grande (al massimo {0} indirizzi).", "O intervalo é grande demais (no máximo {0} endereços).", "Het bereik is te groot (maximaal {0} adressen).", "Rozsah je příliš velký (nejvýše {0} adres).", "Rozsah je príliš veľký (najviac {0} adries).", "Діапазон завеликий (не більше {0} адрес).", "Диапазон слишком велик (не более {0} адресов).", "Aralık çok büyük (en fazla {0} adres).", "范围过大(最多 {0} 个地址)。" },
        ["Do działania programu potrzebny jest darmowy składnik Windows – Microsoft Edge WebView2, którego brakuje na tym komputerze.\n\nKliknij OK, aby pobrać go od Microsoftu i zainstalować. Zaraz potem program się uruchomi."] = new[] { "Dieses Programm benötigt die kostenlose Windows-Komponente Microsoft Edge WebView2, die auf diesem Computer fehlt.\n\nKlicken Sie auf OK, um sie von Microsoft herunterzuladen und zu installieren. Danach startet das Programm.", "Ce programme a besoin du composant Windows gratuit Microsoft Edge WebView2, absent de cet ordinateur.\n\nCliquez sur OK pour le télécharger depuis Microsoft et l’installer. Le programme démarrera ensuite.", "Este programa necesita el componente gratuito de Windows Microsoft Edge WebView2, que falta en este equipo.\n\nHaz clic en Aceptar para descargarlo de Microsoft e instalarlo. Después se abrirá el programa.", "Questo programma richiede il componente gratuito di Windows Microsoft Edge WebView2, assente su questo computer.\n\nFai clic su OK per scaricarlo da Microsoft e installarlo. Il programma si avvierà subito dopo.", "Este programa precisa do componente gratuito do Windows Microsoft Edge WebView2, que não está neste computador.\n\nClique em OK para baixá-lo da Microsoft e instalá-lo. O programa abrirá em seguida.", "Dit programma heeft het gratis Windows-onderdeel Microsoft Edge WebView2 nodig, dat op deze computer ontbreekt.\n\nKlik op OK om het bij Microsoft te downloaden en te installeren. Daarna start het programma.", "Tento program potřebuje bezplatnou součást Windows Microsoft Edge WebView2, která v tomto počítači chybí.\n\nKliknutím na OK ji stáhnete od Microsoftu a nainstalujete. Program se pak spustí.", "Tento program potrebuje bezplatnú súčasť Windows Microsoft Edge WebView2, ktorá v tomto počítači chýba.\n\nKliknutím na OK ju stiahnete od Microsoftu a nainštalujete. Program sa potom spustí.", "Для роботи програми потрібен безкоштовний компонент Windows Microsoft Edge WebView2, якого немає на цьому комп’ютері.\n\nНатисніть OK, щоб завантажити його з сайту Microsoft і встановити. Потім програма запуститься.", "Для работы программы нужен бесплатный компонент Windows Microsoft Edge WebView2, которого нет на этом компьютере.\n\nНажмите OK, чтобы скачать его с сайта Microsoft и установить. Затем программа запустится.", "Bu program, bu bilgisayarda bulunmayan ücretsiz Windows bileşeni Microsoft Edge WebView2’ye ihtiyaç duyar.\n\nMicrosoft’tan indirip kurmak için Tamam’a tıklayın. Ardından program açılır.", "本程序需要免费的 Windows 组件 Microsoft Edge WebView2,但此电脑上没有该组件。\n\n单击“确定”从 Microsoft 下载并安装,随后程序将启动。" },
        ["Nie udało się zainstalować składnika WebView2. Sprawdź połączenie z internetem i uruchom program ponownie.\n\nKliknij OK, aby otworzyć stronę Microsoftu, z której można go pobrać."] = new[] { "WebView2 konnte nicht installiert werden. Prüfen Sie die Internetverbindung und starten Sie das Programm erneut.\n\nMit OK öffnen Sie die Downloadseite von Microsoft.", "Impossible d’installer WebView2. Vérifiez la connexion Internet et relancez le programme.\n\nCliquez sur OK pour ouvrir la page de téléchargement de Microsoft.", "No se pudo instalar WebView2. Comprueba la conexión a Internet y vuelve a abrir el programa.\n\nHaz clic en Aceptar para abrir la página de descarga de Microsoft.", "Impossibile installare WebView2. Controlla la connessione a Internet e riavvia il programma.\n\nFai clic su OK per aprire la pagina di download di Microsoft.", "Não foi possível instalar o WebView2. Verifique a conexão com a Internet e abra o programa novamente.\n\nClique em OK para abrir a página de download da Microsoft.", "WebView2 kon niet worden geïnstalleerd. Controleer de internetverbinding en start het programma opnieuw.\n\nKlik op OK om de downloadpagina van Microsoft te openen.", "WebView2 se nepodařilo nainstalovat. Zkontrolujte připojení k internetu a spusťte program znovu.\n\nKliknutím na OK otevřete stránku Microsoftu ke stažení.", "WebView2 sa nepodarilo nainštalovať. Skontrolujte pripojenie na internet a spustite program znova.\n\nKliknutím na OK otvoríte stránku Microsoftu na stiahnutie.", "Не вдалося встановити WebView2. Перевірте підключення до інтернету й запустіть програму знову.\n\nНатисніть OK, щоб відкрити сторінку завантаження Microsoft.", "Не удалось установить WebView2. Проверьте подключение к интернету и запустите программу снова.\n\nНажмите OK, чтобы открыть страницу загрузки Microsoft.", "WebView2 kurulamadı. İnternet bağlantısını denetleyip programı yeniden başlatın.\n\nMicrosoft indirme sayfasını açmak için Tamam’a tıklayın.", "无法安装 WebView2。请检查网络连接并重新启动程序。\n\n单击“确定”打开 Microsoft 下载页面。" },
    };

    private static string _code = Detect();

    private static string Detect()
    {
        string c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        if (c != "iv") return c;
        string env = Environment.GetEnvironmentVariable("LANG") ?? "";
        return env.Length >= 2 ? env[..2].ToLowerInvariant() : "en";
    }

    /// <summary>Język wybrany w programie (kod z interfejsu).</summary>
    public static void Set(string code) { if (!string.IsNullOrEmpty(code)) _code = code; }

    public static string T(string pl, string en)
    {
        if (_code == "pl") return pl;
        int i = Array.IndexOf(Codes, _code);
        return i >= 0 && Texts.TryGetValue(pl, out var t) ? t[i] : en;
    }

    public static string F(string pl, string en, params object[] a) => string.Format(T(pl, en), a);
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
