## 0.3.6
- Aktualizator: obowiązkowa suma SHA-256 z API GitHuba, kontrola adresu, rozmiaru, wersji i przekierowań; anulowanie pobierania.
- Serwer interfejsu: losowy klucz sesji, limit połączeń, limit czasu, polityka CSP i weryfikacja Host; most przyjmuje wyłącznie żądania z kluczem sesji.
- Globalny limit 64 połączeń TCP, ograniczenie liczby kombinacji adresów i portów oraz poprawione anulowanie. Błędne skany nie nadpisują historii.
- Bezpieczniejsze CSV, instalator i deinstalator; zachowane nazwy plików i zgodność z Menedżerem Paker.
- Testy na Windows i Linux, pliki wydania z sumami SHA-256.
