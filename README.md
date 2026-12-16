# IP Scanner by Paker

Darmowy skaner sieci lokalnej z rodziny programów Paker – bez konta.
Skanuje tylko to, co sam wskażesz. **Używaj wyłącznie we własnych sieciach lub tam, gdzie skanowanie jest dozwolone.**

## Co potrafi

- **Szybki skan sieci** – wykrywa urządzenia pingiem oraz przez tablicę ARP (znajdzie też te, które nie odpowiadają na ping).
- **Dane urządzeń** – adres IP, nazwa (DNS i NetBIOS), adres MAC, producent karty sieciowej, czas odpowiedzi.
- **Porty** – popularne (domyślnie), rozszerzone, własne lub pełny skan jednego urządzenia (np. 1–65535). Kliknięcie portu otwiera właściwą usługę: stronę WWW, RDP, SSH lub udziały.
- **Nowe urządzenia** – po pierwszym skanie program zapamiętuje sieć. Kolejne skany oznaczają obce urządzenia plakietką „NOWE”, a przycisk „Znam je” zatwierdza je.
- **Akcje jednym kliknięciem** – przeglądarka, pulpit zdalny (RDP), udziały sieciowe, ping, SSH, Wake-on-LAN, własne nazwy urządzeń, kopiowanie IP i MAC.
- **Zakresy** – `192.168.1.0/24`, `192.168.1.10-50`, `192.168.1.10-192.168.1.80`, pojedyncze adresy, kilka pozycji po przecinku. Ulubione zakresy zapisują się gwiazdką.
- **Eksport do CSV** (Excel; polskie znaki, separator `;`) z zabezpieczeniem przed formułami w nazwach z sieci.
- **Zmiany od ostatniego skanu** – które urządzenia doszły, a które zniknęły; w pasku stanu liczba aktywnych i niemych (bez odpowiedzi na ping).
- **Ikony rodzaju urządzenia** – router, kamera, drukarka, NAS, komputer, telewizor, IoT, telefon (zgadywane z producenta i portów).
- Jasny i ciemny motyw, 14 języków (język systemu, a gdy go brak – angielski; przełącznik na górnym pasku), automatyczne aktualizacje z GitHub Releases.

## Budowanie

Stack jak w pozostałych programach Paker: .NET 8 + Photino (WebView2) + wspólny interfejs w `web/`, instalator NSIS.

```
node scripts/fetch-oui.mjs         # lista producentów kart sieciowych (IEEE) → IPScanner/oui.txt
dotnet publish IPScanner/IPScanner.csproj -c Release -r win-x64 -o publish
makensis /DVERSION=0.1.0 /DSRCDIR=..\publish installer\ipscanner.nsi
```

- Wersja testowa (bez publikacji): wypchnij gałąź `test-0.1.0` albo uruchom „Wersja testowa” w zakładce Actions – gotowy instalator będzie w Artifacts.
- Wydanie: `git tag v0.1.0 && git push origin v0.1.0`. Menedżer aplikacji Paker pobiera plik `IPScanner-Windows.exe`.
- Interfejs można obejrzeć w zwykłej przeglądarce (np. `python -m http.server` w folderze `web/`) – działa wtedy tryb pokazowy z przykładowymi danymi.

## Prywatność

Program nie wysyła wyników skanowania nigdzie. Połączenie z internetem służy do sprawdzania nowych wersji na GitHubie i pobrania baneru z innymi programami Paker.
Ustawienia, ulubione zakresy, znane urządzenia i własne nazwy leżą lokalnie w `%LOCALAPPDATA%\Paker\IPScanner`.

## Licencja

GPL v3 – patrz `LICENSE.txt`. Lista producentów pochodzi z publicznego rejestru IEEE.

## Standard

Program trzyma się [standardu programów Paker](https://jkusa87-art.github.io/STANDARD.md): instalator, ikona i animacja, 14 języków, motyw, pasek banerowy.
