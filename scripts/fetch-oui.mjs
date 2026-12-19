// Pobiera listę producentów kart sieciowych (rejestr IEEE MA-L) do IPScanner/oui.txt – format: AABBCC;Nazwa producenta.
// Uruchamiane przy budowaniu (GitHub Actions). Bez tego pliku program działa, tylko kolumna „Producent” jest pusta.
import { createHash } from "node:crypto";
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

const res = await fetch(URL_OUI, { redirect: "error", signal: AbortSignal.timeout(90000), headers: { "User-Agent": "IPScannerByPaker-build" } });
if (!res.ok) throw new Error(`Nie udało się pobrać ${URL_OUI}: HTTP ${res.status}`);
const chunks = []; let bytes = 0;
for await (const chunk of res.body) {
  bytes += chunk.length;
  if (bytes > 32 * 1024 * 1024) throw new Error("OUI source exceeds 32 MiB");
  chunks.push(chunk);
}
const raw = Buffer.concat(chunks);
const rows = parseCsv(raw.toString("utf8").replace(/^\uFEFF/, ""));
if (rows[0]?.[0] !== "Registry" || rows[0]?.[1] !== "Assignment" || rows[0]?.[2] !== "Organization Name") throw new Error("Unexpected IEEE CSV header");
const lines = [];
const seen = new Map();
for (const r of rows.slice(1)) {
  const code = (r[1] || "").trim().toUpperCase();
  const name = (r[2] || "").replace(/[;\r\n]/g, " ").trim();
  if (r[0] === "MA-L" && /^[0-9A-F]{6}$/.test(code) && name) {
    if (seen.has(code) && seen.get(code) !== name) throw new Error(`Conflicting assignment ${code}`);
    seen.set(code, name);
  }
}
for (const [code, name] of [...seen].sort(([a],[b]) => a.localeCompare(b))) lines.push(`${code};${name}`);
if (lines.length < 10000) throw new Error(`Podejrzanie mało wpisów (${lines.length}) – przerywam.`);
writeFileSync(out, lines.join("\n") + "\n", "utf8");
writeFileSync(join(dirname(out), "oui-source.json"), JSON.stringify({source: URL_OUI, downloadedAt: new Date().toISOString(), sourceSha256: createHash("sha256").update(raw).digest("hex"), lastModified: res.headers.get("last-modified"), records: lines.length}, null, 2) + "\n");
console.log(`Zapisano ${lines.length} producentów do ${out}`);
