using System.Globalization;

namespace PakerIPScanner;

/// <summary>Producent karty sieciowej na podstawie pierwszych 3 bajtów adresu MAC (lista IEEE w pliku oui.txt).</summary>
internal static class Oui
{
    private static readonly Lazy<Dictionary<string, string>> Table = new(Load);

    private static Dictionary<string, string> Load()
    {
        var d = new Dictionary<string, string>(40000, StringComparer.Ordinal);
        try
        {
            string file = Path.Combine(AppContext.BaseDirectory, "oui.txt");
            if (!File.Exists(file)) return d;
            foreach (var line in File.ReadLines(file))
            {
                int i = line.IndexOf(';');
                if (i != 6) continue;
                d[line[..6]] = line[(i + 1)..].Trim();
            }
        }
        catch { }
        return d;
    }

    public static bool Available => Table.Value.Count > 0;

    /// <summary>mac w postaci AA:BB:CC:DD:EE:FF.</summary>
    public static string Lookup(string mac)
    {
        if (mac.Length != 17) return "";
        string key = (mac[0..2] + mac[3..5] + mac[6..8]).ToUpperInvariant();
        // drugi bit pierwszego bajtu = adres nadany lokalnie (telefony używają losowych adresów dla prywatności)
        bool local = byte.TryParse(mac[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b) && (b & 2) != 0;
        if (Table.Value.TryGetValue(key, out var name) && !local) return name;
        return local ? Lang.T("Adres prywatny / losowy", "Private / random address") : "";
    }
}
