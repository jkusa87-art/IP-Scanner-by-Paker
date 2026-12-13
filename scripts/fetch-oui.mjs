// Pobiera listę producentów kart sieciowych (rejestr IEEE MA-L) do IPScanner/oui.txt – format: AABBCC;Nazwa producenta.
// Uruchamiane przy budowaniu (GitHub Actions). Bez tego pliku program działa, tylko kolumna „Producent” jest pusta.
import { writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { dirname, join } from "node:path";

const URL_OUI = "https://standards-oui.ieee.org/oui/oui.csv";
const out = join(dirname(fileURLToPath(import.meta.url)), "..", "IPScanner", "oui.txt");

// minimalny parser CSV z cudzysłowami
function parseCsv(text) {
  const rows = []; let row = [], cur = "", q = false;
  for (let i = 0; i < text.length; i++) {
    const c = text[i];
    if (q) {
      if (c === '"') { if (text[i + 1] === '"') { cur += '"'; i++; } else q = false; }
      else cur += c;
    } else if (c === '"') q = true;
    else if (c === ",") { row.push(cur); cur = ""; }
    else if (c === "\n") { row.push(cur.replace(/\r$/, "")); rows.push(row); row = []; cur = ""; }
    else cur += c;
  }
  if (cur || row.length) { row.push(cur); rows.push(row); }
  return rows;
}

const res = await fetch(URL_OUI, { headers: { "User-Agent": "IPScannerByPaker-build" } });
if (!res.ok) throw new Error(`Nie udało się pobrać ${URL_OUI}: HTTP ${res.status}`);
const rows = parseCsv(await res.text());
const lines = [];
for (const r of rows.slice(1)) {
  const code = (r[1] || "").trim().toUpperCase();
  const name = (r[2] || "").replace(/[;\r\n]/g, " ").trim();
  if (/^[0-9A-F]{6}$/.test(code) && name) lines.push(`${code};${name}`);
}
if (lines.length < 10000) throw new Error(`Podejrzanie mało wpisów (${lines.length}) – przerywam.`);
writeFileSync(out, lines.join("\n") + "\n", "utf8");
console.log(`Zapisano ${lines.length} producentów do ${out}`);
