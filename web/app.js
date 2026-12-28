import { host } from "./bridge.js";
import { LANG_NAMES, moreTexts } from "./texts-more.js";

// ───────────── teksty ─────────────
const TEXT = {
  pl: {
    howTo: "Jak to działa", howOffline: "Do obejrzenia instrukcji potrzebny jest internet.",
    appShort: "Skaner IP", language: "Język",
    scan: "Skanuj", stop: "Zatrzymaj", stopping: "Zatrzymuję…",
    portsQuick: "Popularne porty", portsNone: "Bez portów (szybko)", portsTop: "Rozszerzone (ok. 90 portów)", portsCustom: "Własne porty…",
    filter: "Szukaj…", favAdd: "Zapisz zakres w ulubionych", favDel: "Usuń zakres z ulubionych", rangeHint: "Zakres, np. 192.168.1.0/24",
    colIp: "Adres IP", colName: "Nazwa", colMac: "Adres MAC", colVendor: "Producent", colPorts: "Otwarte porty", colPing: "Ping",
    sBrowser: "Przeglądarka", sRdp: "RDP", sFolder: "Udziały", sWake: "Obudź", sPorts: "Porty…", sName: "Nazwij", sCopy: "Kopiuj IP", sCopyMac: "Kopiuj MAC",
    actBrowser: "Otwórz w przeglądarce", actRdp: "Pulpit zdalny (RDP)", actPing: "Ping", actFolder: "Udziały sieciowe", actSsh: "SSH",
    actWake: "Obudź (Wake-on-LAN)", actPorts: "Skanuj porty…", actName: "Nazwij", actCopy: "Kopiuj IP", actCopyMac: "Kopiuj MAC", actTracert: "Trasa (tracert)",
    emptyTitle: "Gotowy do skanowania", emptyText: "Kliknij „Skanuj”, aby znaleźć urządzenia w tej sieci.",
    scanningEmpty: "Szukam urządzeń…", nothing: "Nie znaleziono żadnych urządzeń.", nothingHint: "Sprawdź zakres adresów. Zapora sieciowa lub sieć gości mogą blokować skanowanie.",
    stDiscover: "Szukam urządzeń", stDetails: "Sprawdzam nazwy i porty", stPorts: "Skanuję porty",
    found: n => `Znaleziono: ${n}`, newN: n => `nowe: ${n}`, took: s => `skan: ${s} s`, cancelled: "Skanowanie przerwane",
    active: n => `aktywne: ${n}`, silent: n => `bez odpowiedzi na ping: ${n}`,
    changes: (a, g) => `Od ostatniego skanu: ${a.length ? `doszło ${a.length} (${listIps(a)})` : ""}${a.length && g.length ? ", " : ""}${g.length ? `zniknęło ${g.length} (${listIps(g)})` : ""}.`,
    total: n => `Urządzeń: ${n}`, shown: (a, b) => `Widocznych: ${a} z ${b}`,
    vendorsMissing: "Brak listy producentów – kolumna „Producent” będzie pusta.",
    newBanner: n => `Nowe urządzenia w sieci: ${n}. Nie było ich przy poprzednim skanowaniu.`, approve: "Znam je – zatwierdź",
    baseline: "To pierwsze skanowanie tej sieci – zapisano urządzenia jako znane. Kolejne skany pokażą tylko nowe.",
    isNew: "NOWE", noPing: "brak odpowiedzi na ping (wykryte przez ARP)",
    copied: v => `Skopiowano: ${v}`, woke: "Wysłano pakiet budzący.", exported: n => `Zapisano: ${n}`, approved: "Zatwierdzono.",
    noMac: "Brak adresu MAC – urządzenie jest w innej sieci lub nie odpowiedziało na ARP.",
    portScanTitle: "Skanowanie portów", portScanFor: ip => `Urządzenie: ${ip}`, scanPorts: "Skanuj porty", cancel: "Anuluj", save: "Zapisz", close: "Zamknij",
    portScanHint: "Wpisz porty po przecinku lub zakres, np. 22,80,8000-8100.", nameTitle: "Własna nazwa urządzenia", nameFor: ip => `Urządzenie: ${ip}`,
    menuExport: "Eksportuj do CSV (Excel)", menuApprove: "Zatwierdź wszystkie nowe", menuUpdate: "Sprawdź aktualizacje", menuSite: "Strona programu", menuAbout: "O programie",
    aboutText: "Darmowy skaner sieci lokalnej z rodziny programów Paker – bez konta. Skanuje tylko to, co sam wskażesz.",
    aboutVersion: v => `Wersja ${v}`, demoBanner: "Tryb pokazowy: przykładowe dane. Prawdziwe skanowanie działa w programie na komputerze.",
    upToDate: v => `Masz najnowszą wersję (${v}).`, updateFailed: "Nie udało się sprawdzić aktualizacji.",
    updateAvail: v => `Dostępna nowa wersja ${v}.`, install: "Zaktualizuj", releasePage: "Pokaż stronę wydania", updating: p => `Pobieram aktualizację… ${p}%`,
    csvHead: ["Adres IP", "Nazwa", "Własna nazwa", "Adres MAC", "Producent", "Otwarte porty", "Ping (ms)", "Nowe"], yes: "tak",
    themeDark: "Ciemny motyw", themeLight: "Jasny motyw", err: m => m,
  },
  en: {
    howTo: "How it works", howOffline: "You need an internet connection to view the guide.",
    appShort: "IP Scanner", language: "Language",
    scan: "Scan", stop: "Stop", stopping: "Stopping…",
    portsQuick: "Common ports", portsNone: "No ports (fast)", portsTop: "Extended (about 90 ports)", portsCustom: "Custom ports…",
    filter: "Search…", favAdd: "Save range to favorites", favDel: "Remove range from favorites", rangeHint: "Range, e.g. 192.168.1.0/24",
    colIp: "IP address", colName: "Name", colMac: "MAC address", colVendor: "Vendor", colPorts: "Open ports", colPing: "Ping",
    sBrowser: "Browser", sRdp: "RDP", sFolder: "Shares", sWake: "Wake", sPorts: "Ports…", sName: "Rename", sCopy: "Copy IP", sCopyMac: "Copy MAC",
    actBrowser: "Open in browser", actRdp: "Remote Desktop (RDP)", actPing: "Ping", actFolder: "Network shares", actSsh: "SSH",
    actWake: "Wake (Wake-on-LAN)", actPorts: "Scan ports…", actName: "Rename", actCopy: "Copy IP", actCopyMac: "Copy MAC", actTracert: "Trace route (tracert)",
    emptyTitle: "Ready to scan", emptyText: "Click “Scan” to find the devices on this network.",
    scanningEmpty: "Looking for devices…", nothing: "No devices found.", nothingHint: "Check the address range. A firewall or a guest network may block scanning.",
    stDiscover: "Looking for devices", stDetails: "Checking names and ports", stPorts: "Scanning ports",
    found: n => `Found: ${n}`, newN: n => `new: ${n}`, took: s => `scan: ${s} s`, cancelled: "Scan stopped",
    active: n => `active: ${n}`, silent: n => `not answering ping: ${n}`,
    changes: (a, g) => `Since the last scan: ${a.length ? `${a.length} appeared (${listIps(a)})` : ""}${a.length && g.length ? ", " : ""}${g.length ? `${g.length} gone (${listIps(g)})` : ""}.`,
    total: n => `Devices: ${n}`, shown: (a, b) => `Showing ${a} of ${b}`,
    vendorsMissing: "No vendor list – the “Vendor” column will be empty.",
    newBanner: n => `New devices on the network: ${n}. They were not there at the previous scan.`, approve: "I know them – approve",
    baseline: "This is the first scan of this network – the devices were saved as known. Later scans will show only new ones.",
    isNew: "NEW", noPing: "no reply to ping (found by ARP)",
    copied: v => `Copied: ${v}`, woke: "Wake-up packet sent.", exported: n => `Saved: ${n}`, approved: "Approved.",
    noMac: "No MAC address – the device is on another network or did not answer ARP.",
    portScanTitle: "Port scan", portScanFor: ip => `Device: ${ip}`, scanPorts: "Scan ports", cancel: "Cancel", save: "Save", close: "Close",
    portScanHint: "Enter ports separated by commas or a range, e.g. 22,80,8000-8100.", nameTitle: "Custom device name", nameFor: ip => `Device: ${ip}`,
    menuExport: "Export to CSV (Excel)", menuApprove: "Approve all new", menuUpdate: "Check for updates", menuSite: "Program website", menuAbout: "About",
    aboutText: "A free local network scanner from the Paker family of programs – no account needed. It scans only what you point it at.",
    aboutVersion: v => `Version ${v}`, demoBanner: "Demo mode: sample data. Real scanning works in the desktop program.",
    upToDate: v => `You have the latest version (${v}).`, updateFailed: "Could not check for updates.",
    updateAvail: v => `Version ${v} is available.`, install: "Update", releasePage: "Show release page", updating: p => `Downloading update… ${p}%`,
    csvHead: ["IP address", "Name", "Custom name", "MAC address", "Vendor", "Open ports", "Ping (ms)", "New"], yes: "yes",
    themeDark: "Dark theme", themeLight: "Light theme", err: m => m,
  },
};
Object.assign(TEXT, moreTexts(a => listIps(a)));
// Język: wybrany ręcznie, inaczej systemowy, a gdy go nie ma na liście – angielski.
function pickLang() {
  let saved = null;
  try { saved = localStorage.getItem("lang"); } catch { /* brak dostępu do pamięci przeglądarki */ }
  if (TEXT[saved]) return saved;
  for (const tag of navigator.languages?.length ? navigator.languages : [navigator.language || "en"]) {
    const c = String(tag).toLowerCase().split(/[-_]/)[0];
    if (TEXT[c]) return c;
  }
  return "en";
}
let lang = pickLang();
let T = TEXT[lang];
document.documentElement.lang = lang;

// ───────────── stan ─────────────
const hosts = new Map();        // ip → host
let info = { nets: [], favorites: [], aliases: {}, platform: "windows", vendors: true };
let sortKey = "ip", sortDir = 1;
let selected = null;
let scanning = false, stopping = false, portScanning = false;
let scope = "", lastScanMs = null, newInScan = 0, lastCancelled = false, hasScanned = false;
let pendingBanner = null;
let updateInfo = null;

const $ = id => document.getElementById(id);
const esc = s => String(s ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
const ipNum = ip => ip.split(".").reduce((a, b) => a * 256 + (+b), 0);
const isWin = () => info.platform === "windows";

function toast(text, ms = 2600) {
  const el = $("toast");
  el.textContent = text; el.hidden = false;
  clearTimeout(toast.t);
  toast.t = setTimeout(() => { el.hidden = true; }, ms);
}

// ───────────── tłumaczenie statycznych elementów ─────────────
function applyStatic() {
  document.documentElement.lang = lang;
  document.title = `${T.appShort} by Paker`;
  $("langSel").title = T.language;
  $("langSel").setAttribute("aria-label", T.language);
  $("range").setAttribute("aria-label", T.rangeHint);
  $("ports").setAttribute("aria-label", T.colPorts);
  document.querySelectorAll("[data-i]").forEach(el => { const v = T[el.dataset.i]; if (typeof v === "string") el.textContent = v; });
  $("range").placeholder = T.rangeHint;
  $("filter").placeholder = T.filter;
  $("scanLabel").textContent = T.scan;
  $("fav").title = T.favAdd;
}


// ───────────── zakres i ulubione ─────────────
function fillRangeList() {
  const dl = $("rangeList");
  dl.innerHTML = "";
  for (const n of info.nets) dl.insertAdjacentHTML("beforeend", `<option value="${esc(n.cidr)}">${esc(n.name)} (${esc(n.ip)})</option>`);
  for (const f of info.favorites) dl.insertAdjacentHTML("beforeend", `<option value="${esc(f)}">★</option>`);
}
function updateFavButton() {
  const on = info.favorites.includes($("range").value.trim());
  $("fav").classList.toggle("on", on);
  $("fav").title = on ? T.favDel : T.favAdd;
}
$("fav").addEventListener("click", () => {
  const v = $("range").value.trim();
  if (!v) return;
  const i = info.favorites.indexOf(v);
  if (i >= 0) info.favorites.splice(i, 1); else info.favorites.push(v);
  host.send({ cmd: "favorites", list: info.favorites });
  fillRangeList(); updateFavButton();
});
$("range").addEventListener("input", updateFavButton);
$("range").addEventListener("keydown", e => { if (e.key === "Enter") startOrStop(); });

$("ports").addEventListener("change", () => {
  $("customPorts").hidden = $("ports").value !== "custom";
  if (!$("customPorts").hidden) $("customPorts").focus();
});

function portsSpec() {
  const v = $("ports").value;
  if (v !== "custom") return v;
  return $("customPorts").value.trim() || "quick";
}

// ───────────── skanowanie ─────────────
function startOrStop() {
  if (portScanning) { host.send({ cmd: "stop" }); return; }
  if (scanning) { stopping = true; host.send({ cmd: "stop" }); renderScanButton(); return; }
  const range = $("range").value.trim();
  host.send({ cmd: "scan", range, ports: portsSpec(), names: true });
}
$("scan").addEventListener("click", startOrStop);

function renderScanButton() {
  const b = $("scan");
  const busy = scanning || portScanning;
  b.classList.toggle("stop", busy);
  b.querySelector("use").setAttribute("href", busy ? "#i-stop" : "#i-play");
  $("scanLabel").textContent = stopping ? T.stopping : busy ? T.stop : T.scan;
  b.disabled = stopping;
}

let prevScan = [];
const listIps = a => a.slice(0, 3).map(h => h.ip).join(", ") + (a.length > 3 ? ", …" : "");

// porównanie z poprzednim pełnym skanem tej sieci: urządzenie rozpoznajemy po MAC (a bez MAC – po IP)
function diffScan() {
  const key = h => (h.mac && h.mac.length === 17) ? h.mac : "ip:" + h.ip;
  const before = new Map(prevScan.map(h => [key(h), h]));
  const now = new Map([...hosts.values()].map(h => [key(h), h]));
  return {
    appeared: [...now].filter(([k]) => !before.has(k)).map(([, h]) => h),
    gone: [...before].filter(([k]) => !now.has(k)).map(([, h]) => h),
  };
}

host.on("scanStart", m => {
  scanning = true; stopping = false; hasScanned = true; lastScanMs = null; newInScan = 0;
  scope = m.scope || ""; prevScan = Array.isArray(m.prev) ? m.prev : [];
  hosts.clear(); selected = null; pendingBanner = null;
  $("banner").hidden = true;
  $("progress").hidden = false; $("bar").style.width = "0";
  $("progressText").textContent = T.stDiscover;
  renderScanButton(); renderAll();
});

host.on("hosts", m => {
  for (const h of m.items) {
    const old = hosts.get(h.ip);
    // szybki odczyt z pierwszego etapu nie może skasować wyników, które już mamy
    if (old && h.pending) { h.name = h.name || old.name; h.ports = old.ports; h.alias = h.alias || old.alias; h.mac = h.mac || old.mac; h.vendor = h.vendor || old.vendor; }
    hosts.set(h.ip, h);
  }
  renderRows();
});

host.on("progress", m => {
  const pct = m.total ? Math.min(100, Math.round(m.done * 100 / m.total)) : 0;
  $("progress").hidden = false;
  $("bar").style.width = pct + "%";
  const label = m.stage === "details" ? T.stDetails : m.stage === "ports" ? T.stPorts : T.stDiscover;
  $("progressText").textContent = `${label} – ${m.done} / ${m.total}`;
});

host.on("scanEnd", m => {
  scanning = false; stopping = false;
  $("progress").hidden = true;
  lastCancelled = !!m.cancelled;
  lastScanMs = m.ms ?? null;
  newInScan = m.newCount || 0;
  scope = m.scope || scope;
  for (const h of hosts.values()) h.pending = false;
  if (!m.cancelled && !m.error) {
    const d = (!m.baseline && prevScan.length) ? diffScan() : { appeared: [], gone: [] };
    const ch = (d.appeared.length || d.gone.length) ? T.changes(d.appeared, d.gone) : "";
    if (m.baseline) showBanner("info", T.baseline);
    else if (newInScan > 0) showBanner("new", T.newBanner(newInScan) + (ch ? " " + ch : ""), true);
    else if (ch) showBanner("info", ch);
  }
  renderScanButton(); renderAll();
});

host.on("portScanStart", m => {
  portScanning = true;
  $("progress").hidden = false; $("bar").style.width = "0"; $("progressText").textContent = T.stPorts;
  renderScanButton();
});
host.on("portScanEnd", m => {
  portScanning = false; stopping = false;
  $("progress").hidden = true;
  const h = hosts.get(m.ip);
  if (h && !m.cancelled && Array.isArray(m.ports)) { h.ports = m.ports; }
  renderScanButton(); renderRows();
});

host.on("error", m => { toast(T.err(m.message), 5000); });
host.on("woke", () => toast(T.woke));
host.on("exported", m => toast(T.exported(m.name)));
host.on("approved", m => {
  for (const h of hosts.values()) if (m.macs.includes(h.mac)) h.isNew = false;
  newInScan = [...hosts.values()].filter(h => h.isNew).length;
  if (!newInScan) $("banner").hidden = true;
  toast(T.approved); renderAll();
});

function showBanner(kind, text, withApprove = false) {
  const b = $("banner");
  b.className = kind === "info" ? "info" : "";
  b.innerHTML = `<span>${esc(text)}</span>`;
  if (withApprove) {
    const btn = document.createElement("button");
    btn.className = "primary"; btn.textContent = T.approve;
    btn.addEventListener("click", approveAllNew);
    b.appendChild(btn);
  }
  const x = document.createElement("button");
  x.className = "icon"; x.innerHTML = '<svg><use href="#i-close"/></svg>';
  x.addEventListener("click", () => { b.hidden = true; });
  b.appendChild(x);
  b.hidden = false;
}

function approveAllNew() {
  const macs = [...hosts.values()].filter(h => h.isNew && h.mac).map(h => h.mac);
  if (macs.length) host.send({ cmd: "approve", macs, scope });
}

// ───────────── tabela ─────────────
const COLS = [
  { key: "ip", label: () => T.colIp },
  { key: "name", label: () => T.colName },
  { key: "mac", label: () => T.colMac },
  { key: "vendor", label: () => T.colVendor },
  { key: "ports", label: () => T.colPorts },
  { key: "ms", label: () => T.colPing },
];

function renderHead() {
  const tr = $("head");
  tr.innerHTML = "";
  for (const c of COLS) {
    const th = document.createElement("th");
    th.innerHTML = esc(c.label()) + (sortKey === c.key ? `<span class="arrow">${sortDir > 0 ? "▲" : "▼"}</span>` : "");
    th.addEventListener("click", () => { if (sortKey === c.key) sortDir = -sortDir; else { sortKey = c.key; sortDir = 1; } renderHead(); renderRows(); });
    tr.appendChild(th);
  }
}

function sortVal(h, key) {
  switch (key) {
    case "ip": return ipNum(h.ip);
    case "ms": return h.ms >= 0 ? h.ms : 1e9;
    case "ports": return h.ports.length;
    case "name": return (h.alias || h.name || "￿").toLowerCase();
    default: return (h[key] || "￿").toLowerCase();
  }
}

function visibleHosts() {
  const q = $("filter").value.trim().toLowerCase();
  let list = [...hosts.values()];
  if (q) {
    list = list.filter(h => [h.ip, h.name, h.alias, h.mac, h.vendor, h.ports.map(p => p.p + " " + p.s).join(" ")].join(" ").toLowerCase().includes(q));
  }
  list.sort((a, b) => {
    const x = sortVal(a, sortKey), y = sortVal(b, sortKey);
    return (x < y ? -1 : x > y ? 1 : ipNum(a.ip) - ipNum(b.ip)) * sortDir;
  });
  return list;
}

function pingCell(h) {
  if (h.ms < 0) return `<span class="dot none" title="${esc(T.noPing)}"></span><span class="muted">–</span>`;
  const cls = h.ms < 15 ? "good" : h.ms < 60 ? "mid" : "slow";
  return `<span class="dot ${cls}"></span>${h.ms} ms`;
}

// zgadywanie rodzaju urządzenia z producenta, portów i nazwy (to tylko podpowiedź)
const TYPES = {
  router: ["🌐", "Router / punkt dostępu", "Router / access point"],
  camera: ["📷", "Kamera", "Camera"],
  printer: ["🖨️", "Drukarka", "Printer"],
  nas: ["🗄️", "Serwer / NAS", "Server / NAS"],
  pc: ["🖥️", "Komputer", "Computer"],
  tv: ["📺", "Telewizor / multimedia", "TV / media"],
  iot: ["💡", "Urządzenie smart / IoT", "Smart device / IoT"],
  phone: ["📱", "Telefon / tablet (adres losowy)", "Phone / tablet (random address)"],
  unknown: ["❔", "Nieznany rodzaj", "Unknown type"],
};
function guessType(h) {
  const ports = new Set((h.ports || []).map(p => p.p));
  const text = `${h.vendor || ""} ${h.name || ""} ${h.alias || ""}`.toLowerCase();
  const has = (...xs) => xs.some(x => ports.has(x));
  if (has(554) || /hikvision|dahua|camera|kamera|reolink|ezviz|axis comm/.test(text)) return "camera";
  if (has(9100, 515, 631) || /printer|drukark|canon|epson|brother|xerox|lexmark|kyocera|ricoh/.test(text)) return "printer";
  if (/synology|qnap|nas\b|western digital|asustor/.test(text) || (has(5000, 5001) && has(139, 445))) return "nas";
  if (/tp-link|mercusys|netgear|d-link|ubiquiti|mikrotik|zyxel|tenda|router|huawei tech|routerboard|keenetic|linksys|cisco/.test(text) || (/\.(1|254)$/.test(h.ip) && has(53, 80, 443))) return "router";
  if (/espressif|tuya|shelly|sonoff|home-?assistant|lcfc|xiaomi mi|yeelight|philips lighting/.test(text) || has(1883, 8123)) return "iot";
  if (/roku|vizio|samsung|lg elec|lg innotek|sony|\btv\b|chromecast|android tv/.test(text) && !has(445, 3389) || has(8001, 8002, 8008, 8009)) return "tv";
  if (has(3389, 445, 135) || /microsoft|intel|dell|lenovo|desktop|laptop|asus|msi|gigabyte|hewlett|hp inc/.test(text)) return "pc";
  if (/prywatn|losow|random|private|privat|privé|aleatori|casual|willekeurig|soukrom|súkrom|náhodn|приват|частн|випадков|случайн|özel|rastgele|私有|随机/i.test(text) || /apple/.test(text)) return "phone";
  return "unknown";
}
function typeIcon(h) {
  const key = guessType(h);
  const label = T.types?.[key] ?? (lang === "pl" ? TYPES[key][1] : TYPES[key][2]);
  return `<span class="dt" title="${esc(label)}">${TYPES[key][0]}</span>`;
}

function nameCell(h) {
  const badge = h.isNew ? `<span class="badge">${esc(T.isNew)}</span>` : "";
  if (h.alias) return `<span class="alias">${esc(h.alias)}</span>${h.name ? ` <span class="muted">(${esc(h.name)})</span>` : ""}${badge}`;
  return (h.name ? esc(h.name) : '<span class="muted">—</span>') + badge;
}

function portsCell(h) {
  if (!h.ports.length) return h.pending ? '<span class="muted">…</span>' : '<span class="muted">—</span>';
  return h.ports.map(p => `<span class="port" data-ip="${esc(h.ip)}" data-port="${p.p}" >${p.p}${p.s ? ` <small>${esc(p.s)}</small>` : ""}</span>`).join("");
}

function renderRows() {
  const list = visibleHosts();
  const tb = $("rows");
  tb.innerHTML = list.map(h => `<tr data-ip="${esc(h.ip)}" class="${h.ip === selected ? "sel" : ""}${h.pending ? " pending" : ""}">
    <td class="ip">${typeIcon(h)}${esc(h.ip)}</td>
    <td>${nameCell(h)}</td>
    <td class="mac">${esc(h.mac)}</td>
    <td>${esc(h.vendor)}</td>
    <td>${portsCell(h)}</td>
    <td class="ms">${pingCell(h)}</td></tr>`).join("");
  renderEmpty(list.length);
  renderStatus(list.length);
  renderActions();
}

function renderEmpty(shown) {
  const el = $("empty");
  if (shown > 0) { el.hidden = true; return; }
  el.hidden = false;
  if (scanning) el.innerHTML = `<h3>${esc(T.scanningEmpty)}</h3>`;
  else if (!hasScanned) el.innerHTML = `<h3>${esc(T.emptyTitle)}</h3><div>${esc(T.emptyText)}</div>`;
  else if (hosts.size === 0 && !lastCancelled) el.innerHTML = `<h3>${esc(T.nothing)}</h3><div>${esc(T.nothingHint)}</div>`;
  else el.innerHTML = "";
}

function renderStatus(shown) {
  const parts = [];
  if (hosts.size) parts.push(shown === hosts.size ? T.total(hosts.size) : T.shown(shown, hosts.size));
  if (hosts.size && !scanning) {
    const quiet = [...hosts.values()].filter(h => h.ms < 0).length;
    parts.push(T.active(hosts.size - quiet));
    if (quiet) parts.push(T.silent(quiet));
  }
  if (newInScan > 0) parts.push(T.newN(newInScan));
  if (lastScanMs != null && !lastCancelled) parts.push(T.took((lastScanMs / 1000).toLocaleString(lang, { minimumFractionDigits: 1, maximumFractionDigits: 1 })));
  if (lastCancelled) parts.push(T.cancelled);
  $("statusText").textContent = parts.join("  •  ");
  $("statusRight").textContent = host.demo ? T.demoBanner : (!info.vendors ? T.vendorsMissing : "");
}

function renderAll() { renderHead(); renderRows(); }

$("filter").addEventListener("input", renderRows);

// zaznaczanie, podwójne kliknięcie, menu kontekstowe
$("rows").addEventListener("click", e => {
  const chip = e.target.closest(".port");
  if (chip) { portClick(chip.dataset.ip, +chip.dataset.port); return; }
  const tr = e.target.closest("tr");
  if (!tr) return;
  selected = tr.dataset.ip;
  for (const r of $("rows").children) r.classList.toggle("sel", r.dataset.ip === selected);
  renderActions();
});
$("rows").addEventListener("dblclick", e => {
  const tr = e.target.closest("tr");
  if (!tr) return;
  const h = hosts.get(tr.dataset.ip);
  if (!h) return;
  const web = h.ports.find(p => [80, 443, 8080, 8443].includes(p.p));
  if (web) doAction("browser", h.ip, web.p); else copy(h.ip);
});
$("rows").addEventListener("contextmenu", e => {
  const tr = e.target.closest("tr");
  if (!tr) return;
  e.preventDefault();
  selected = tr.dataset.ip;
  for (const r of $("rows").children) r.classList.toggle("sel", r.dataset.ip === selected);
  renderActions();
  showContext(e.clientX, e.clientY);
});

// ───────────── działania na urządzeniu ─────────────
function actionList(h) {
  const web = h.ports.find(p => [80, 8080, 8000, 8123, 5000].includes(p.p)) || h.ports.find(p => [443, 8443].includes(p.p));
  const list = [
    { id: "browser", icon: "globe", label: T.actBrowser, short: T.sBrowser, enabled: true, run: () => doAction("browser", h.ip, web ? web.p : 80) },
  ];
  if (isWin()) list.push(
    { id: "rdp", icon: "monitor", label: T.actRdp, short: T.sRdp, enabled: true, run: () => doAction("rdp", h.ip) },
    { id: "folder", icon: "folder", label: T.actFolder, short: T.sFolder, enabled: true, run: () => doAction("folder", h.ip) },
    { id: "ping", icon: "pulse", label: T.actPing, enabled: true, run: () => doAction("ping", h.ip) },
  );
  list.push({ id: "ssh", icon: "terminal", label: T.actSsh, enabled: isWin() ? true : false, run: () => doAction("ssh", h.ip) });
  list.push({ sep: true });
  list.push(
    { id: "wake", icon: "power", label: T.actWake, short: T.sWake, enabled: true, run: () => wake(h) },
    { id: "ports", icon: "ports", label: T.actPorts, short: T.sPorts, enabled: true, run: () => openPortDialog(h) },
    { id: "name", icon: "edit", label: T.actName, short: T.sName, enabled: true, run: () => openNameDialog(h) },
    { id: "copy", icon: "copy", label: T.actCopy, short: T.sCopy, enabled: true, run: () => copy(h.ip) },
  );
  if (h.mac) list.push({ id: "copymac", icon: "copy", label: T.actCopyMac, short: T.sCopyMac, enabled: true, run: () => copy(h.mac) });
  return list.filter(a => a.sep || a.enabled);
}

function renderActions() {
  const nav = $("actions");
  const h = selected ? hosts.get(selected) : null;
  nav.innerHTML = "";
  const list = actionList(h || { ip: "", ports: [], mac: "" });
  for (const a of list) {
    if (a.sep) { const s = document.createElement("span"); s.className = "sep"; nav.appendChild(s); continue; }
    const b = document.createElement("button");
    b.type = "button";
    b.innerHTML = `<svg><use href="#i-${a.icon}"/></svg>${esc(a.short || a.label)}`;
    b.title = a.label;
    b.disabled = !h || scanning || (a.id === "ports" && portScanning);
    b.addEventListener("click", () => a.run());
    nav.appendChild(b);
  }
  const how = document.createElement("button");
  how.type = "button"; how.id = "howTo"; how.textContent = T.howTo;
  how.addEventListener("click", openGuide);
  nav.appendChild(how);
}

// ───────────── instrukcja „Jak to działa” (wspólna: pakersoft.com/pomoc) ─────────────
function openGuide() {
  if (!navigator.onLine) { toast(T.howOffline); return; }
  const g = newInScan ? 1 : selected ? 2 : 0, d = document.createElement("dialog");
  d.id = "dlgGuide";
  d.innerHTML = `<div class="ghead"><b>${esc(T.howTo)}</b><button type="button" class="gx" title="${esc(T.close)}" aria-label="${esc(T.close)}">×</button></div><iframe title="${esc(T.howTo)}" src="https://pakersoft.com/pomoc/?app=ip-scanner&amp;embed=1&amp;g=${g}&amp;lang=${lang}&amp;theme=${document.documentElement.dataset.theme || "light"}"></iframe>`;
  d.addEventListener("click", e => { if (e.target === d || e.target.closest(".gx")) d.close(); });
  d.addEventListener("close", () => { d.remove(); $("howTo")?.focus(); });
  document.body.appendChild(d); d.showModal();
}

function showContext(x, y) {
  const h = hosts.get(selected);
  if (!h) return;
  const m = $("ctx");
  m.innerHTML = "";
  for (const a of actionList(h)) {
    if (a.sep) { m.appendChild(document.createElement("hr")); continue; }
    const b = document.createElement("button");
    b.innerHTML = `<svg><use href="#i-${a.icon}"/></svg>${esc(a.label)}`;
    b.addEventListener("click", () => { m.hidden = true; a.run(); });
    m.appendChild(b);
  }
  m.hidden = false;
  const r = m.getBoundingClientRect();
  m.style.left = Math.min(x, innerWidth - r.width - 8) + "px";
  m.style.top = Math.min(y, innerHeight - r.height - 8) + "px";
}
document.addEventListener("click", e => {
  if (!$("ctx").contains(e.target)) $("ctx").hidden = true;
  if (!$("menu").contains(e.target) && e.target.closest("#menuBtn") == null) $("menu").hidden = true;
});
document.addEventListener("keydown", e => { if (e.key === "Escape") { $("ctx").hidden = true; $("menu").hidden = true; } });

function portClick(ip, port) {
  if (port === 3389 && isWin()) doAction("rdp", ip);
  else if (port === 22 && isWin()) doAction("ssh", ip);
  else if ([445, 139].includes(port) && isWin()) doAction("folder", ip);
  else if ([80, 81, 443, 3000, 4443, 5000, 5001, 8000, 8001, 8002, 8008, 8080, 8081, 8123, 8443, 8888, 9000, 9090, 9443, 10000].includes(port)) doAction("browser", ip, port);
  else copy(`${ip}:${port}`);
}

function doAction(type, ip, port = 0) {
  host.send({ cmd: "action", type, ip, port });
}

function wake(h) {
  if (!h.mac) { toast(T.noMac, 4000); return; }
  host.send({ cmd: "wake", mac: h.mac, ip: h.ip });
}

async function copy(text) {
  try { await navigator.clipboard.writeText(text); }
  catch {
    const ta = document.createElement("textarea");
    ta.value = text; document.body.appendChild(ta); ta.select();
    try { document.execCommand("copy"); } catch { /* nic więcej nie zrobimy */ }
    ta.remove();
  }
  toast(T.copied(text));
}

// ───────────── okna ─────────────
function openPortDialog(h) {
  $("portScanFor").textContent = T.portScanFor(h.ip);
  $("portGo").dataset.ip = h.ip;
  $("dlgPorts").showModal();
}
document.querySelectorAll("#dlgPorts .chips button").forEach(b => b.addEventListener("click", () => { $("portSpec").value = b.dataset.spec; }));
$("dlgPorts").addEventListener("close", () => {
  if ($("dlgPorts").returnValue === "ok") host.send({ cmd: "portscan", ip: $("portGo").dataset.ip, ports: $("portSpec").value.trim() });
});

function nameKey(h) { return h.mac || ("ip:" + h.ip); }
function openNameDialog(h) {
  $("nameFor").textContent = T.nameFor(h.ip) + (h.mac ? ` • ${h.mac}` : "");
  $("nameInput").value = h.alias || "";
  $("nameGo").dataset.ip = h.ip;
  $("dlgName").showModal();
  $("nameInput").focus();
}
$("dlgName").addEventListener("close", () => {
  if ($("dlgName").returnValue !== "ok") return;
  const h = hosts.get($("nameGo").dataset.ip);
  if (!h) return;
  h.alias = $("nameInput").value.trim();
  host.send({ cmd: "alias", key: nameKey(h), name: h.alias });
  renderRows();
});

// ───────────── menu ─────────────
function buildMenu() {
  const m = $("menu");
  m.innerHTML = "";
  const items = [
    [T.menuExport, exportCsv, hosts.size === 0],
    [T.menuApprove, approveAllNew, ![...hosts.values()].some(h => h.isNew)],
    "-",
    [T.menuUpdate, () => host.send({ cmd: "checkUpdate" }), host.demo],
    [T.menuSite, () => host.send({ cmd: "link", url: "https://jkusa87-art.github.io/" }), host.demo],
    [T.menuAbout, () => { $("aboutVersion").textContent = T.aboutVersion(info.version || "?"); $("dlgAbout").showModal(); }, false],
  ];
  for (const it of items) {
    if (it === "-") { m.appendChild(document.createElement("hr")); continue; }
    const b = document.createElement("button");
    b.textContent = it[0]; b.disabled = it[2];
    b.addEventListener("click", () => { m.hidden = true; it[1](); });
    m.appendChild(b);
  }
}
$("menuBtn").addEventListener("click", () => { buildMenu(); $("menu").hidden = !$("menu").hidden; });
$("aboutSite").addEventListener("click", e => { e.preventDefault(); host.send({ cmd: "link", url: "https://jkusa87-art.github.io/" }); });

// ───────────── eksport CSV ─────────────
// Nazwy urządzeń pochodzą z sieci, więc komórki zaczynające się od = + - @ są zabezpieczone przed wykonaniem jako formuła w Excelu.
function csvCell(v) {
  let s = String(v ?? "");
  if (/^[\s\uFEFF]*[=+\-@]|^[\t\r\n]/.test(s)) s = "'" + s;
  return /[;"\n\r]/.test(s) ? '"' + s.replace(/"/g, '""') + '"' : s;
}
function exportCsv() {
  const rows = [T.csvHead];
  for (const h of visibleHosts()) {
    rows.push([h.ip, h.name, h.alias, h.mac, h.vendor, h.ports.map(p => p.p + (p.s ? " " + p.s : "")).join(", "), h.ms >= 0 ? h.ms : "", h.isNew ? T.yes : ""]);
  }
  host.send({ cmd: "export", csv: rows.map(r => r.map(csvCell).join(";")).join("\r\n") + "\r\n" });
}

// ───────────── aktualizacje ─────────────
host.on("update", m => {
  updateInfo = m;
  const run = () => host.send(m.canInstall ? { cmd: "installUpdate" } : { cmd: "link", url: m.url });
  if (window.PakerWersja) { window.PakerWersja.ask(m.version, m.current, run, m.manual); return; } // „Aktualizuj / Pomiń”, wspólne dla programów Paker
  const b = $("banner");
  b.className = "info";
  b.innerHTML = `<span>${esc(T.updateAvail(m.version))}</span>`;
  const btn = document.createElement("button");
  btn.className = "primary";
  btn.textContent = m.canInstall ? T.install : T.releasePage;
  btn.addEventListener("click", run);
  b.appendChild(btn);
  const x = document.createElement("button");
  x.className = "icon"; x.innerHTML = '<svg><use href="#i-close"/></svg>';
  x.addEventListener("click", () => { b.hidden = true; });
  b.appendChild(x);
  b.hidden = false;
});
host.on("upToDate", m => toast(T.upToDate(m.version)));
host.on("updateFailed", () => toast(T.updateFailed, 4000));
host.on("updateProgress", m => {
  const b = $("banner"); b.hidden = false; b.innerHTML = `<span>${esc(T.updating(m.percent))}</span>`;
  const cancel = document.createElement("button"); cancel.textContent = T.stop;
  cancel.addEventListener("click", () => { cancel.disabled = true; host.send({ cmd: "cancelUpdate" }); });
  b.appendChild(cancel);
});
host.on("updateError", m => { $("banner").hidden = true; toast(m.message, 6000); });
host.on("updateCancelled", () => { $("banner").hidden = true; });

// ───────────── start ─────────────
host.on("info", m => {
  info = { ...info, ...m };
  fillRangeList();
  const def = m.lastRange || (m.nets.find(n => n.gateway) || m.nets[0] || {}).cidr || "192.168.1.0/24";
  if (!$("range").value) $("range").value = def;
  const lp = m.lastPorts || "quick";
  if (["quick", "none", "top"].includes(lp)) $("ports").value = lp;
  else { $("ports").value = "custom"; $("customPorts").value = lp; $("customPorts").hidden = false; }
  updateFavButton();
  if (host.demo) showBanner("info", T.demoBanner);
  renderAll();
});

// ───────────── wybór języka (14 języków) ─────────────
for (const [code, name] of Object.entries(LANG_NAMES)) $("langSel").add(new Option(name, code));
$("langSel").value = lang;
$("langSel").addEventListener("change", e => {
  lang = e.target.value; T = TEXT[lang];
  try { localStorage.setItem("lang", lang); } catch { /* ignoruj */ }
  applyStatic();
  updateFavButton();
  renderAll();
  renderScanButton();
  host.send({ cmd: "lang", lang, title: document.title });
});

applyStatic();
renderAll();
renderScanButton();
host.start();
host.send({ cmd: "lang", lang, title: document.title });
host.send({ cmd: "ready" });
/* Okno programu: menu pod prawym przyciskiem (Wklej) tylko w polach tekstowych. */
if (window.external && window.external.sendMessage) window.addEventListener('contextmenu', (e) => { const t = e.target; if (!(t && t.closest && t.closest('input,textarea,[contenteditable="true"]'))) e.preventDefault(); });
