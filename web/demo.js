// Tryb pokazowy: gdy interfejs otwarto w zwykłej przeglądarce (bez programu), udajemy skanowanie na przykładowych danych.
// Prawdziwy skaner działa tylko w programie na komputerze – przeglądarka nie może skanować sieci.

// „Adres prywatny / losowy” w języku interfejsu (jak w programie na komputerze)
const PRIVATE = { pl: "Adres prywatny / losowy", en: "Private / random address", de: "Private / zufällige Adresse", fr: "Adresse privée / aléatoire", es: "Dirección privada / aleatoria", it: "Indirizzo privato / casuale", pt: "Endereço privado / aleatório", nl: "Privé / willekeurig adres", cs: "Soukromá / náhodná adresa", sk: "Súkromná / náhodná adresa", uk: "Приватна / випадкова адреса", ru: "Частный / случайный адрес", tr: "Özel / rastgele adres", zh: "私有 / 随机地址" };
const priv = () => PRIVATE[document.documentElement.lang] || PRIVATE.en;

const SAMPLE = [
  { ip: "192.168.1.1", name: "router.lan", mac: "3C:52:A1:10:2B:7E", vendor: "TP-Link Systems Inc", ms: 1, ports: [53, 80, 443] },
  { ip: "192.168.1.10", name: "NAS-DOM", mac: "00:11:32:4A:90:C2", vendor: "Synology Incorporated", ms: 2, ports: [22, 80, 139, 443, 445, 5000] },
  { ip: "192.168.1.12", name: "DESKTOP-JACEK", mac: "A8:5E:45:0C:7D:11", vendor: "ASUSTek COMPUTER INC.", ms: 1, ports: [135, 139, 445, 3389] },
  { ip: "192.168.1.15", name: "drukarka-biuro", mac: "00:1B:A9:6E:33:F0", vendor: "Brother industries, LTD.", ms: 4, ports: [80, 515, 631, 9100] },
  { ip: "192.168.1.21", name: "homeassistant", mac: "DC:A6:32:81:AA:05", vendor: "Raspberry Pi Trading Ltd", ms: 3, ports: [22, 8123] },
  { ip: "192.168.1.23", name: "", mac: "9A:2F:44:1E:C0:6B", vendor: null, ms: 38, ports: [] },
  { ip: "192.168.1.31", name: "kamera-wejscie", mac: "EC:71:DB:5D:12:9A", vendor: "Shenzhen Baichuan Digital Technology Co., Ltd.", ms: 9, ports: [80, 554, 8000] },
  { ip: "192.168.1.34", name: "LAPTOP-ANIA", mac: "F4:6D:3F:77:0B:2D", vendor: "Intel Corporate", ms: 6, ports: [135, 139, 445] },
  { ip: "192.168.1.40", name: "", mac: "B8:27:EB:02:6C:99", vendor: "Raspberry Pi Foundation", ms: 5, ports: [22], isNew: true },
  { ip: "192.168.1.52", name: "smart-tv", mac: "34:E1:2D:90:5F:A3", vendor: "Samsung Electronics Co.,Ltd", ms: 22, ports: [8001, 8002] },
  { ip: "192.168.1.60", name: "", mac: "7E:B1:9C:55:20:F8", vendor: null, ms: 55, ports: [], isNew: true },
  { ip: "192.168.1.77", name: "serwer-plikow", mac: "00:15:5D:01:AA:42", vendor: "Microsoft Corporation", ms: 1, ports: [22, 445, 3389] },
];

export function startDemo(emit) {
  const svcs = { 22: "ssh", 53: "dns", 80: "http", 135: "rpc", 139: "netbios", 443: "https", 445: "smb", 515: "lpd", 554: "rtsp", 631: "ipp", 3389: "rdp", 5000: "http", 8000: "http", 8001: "http", 8002: "https", 8123: "home-assistant", 9100: "jetdirect" };
  const aliases = {};
  let timer = null, scope = "192.168.1.0";

  const item = (h, pending) => ({
    ip: h.ip, ms: h.ms, name: h.name, mac: h.mac, vendor: h.vendor ?? priv(), pending,
    alias: aliases[h.mac] || "", isNew: !!h.isNew,
    ports: pending ? [] : h.ports.map(p => ({ p, s: svcs[p] || "" })),
  });

  function receive(m) {
    switch (m.cmd) {
      case "ready":
        setTimeout(() => emit({
          event: "info", version: "demo", platform: "windows", vendors: true, lastPorts: "quick", lastRange: "192.168.1.0/24",
          nets: [{ name: "Ethernet", ip: "192.168.1.12", cidr: "192.168.1.0/24", gateway: true }, { name: "VPN", ip: "10.8.0.4", cidr: "10.8.0.0/24", gateway: false }],
          favorites: ["192.168.1.1-50"], aliases: {},
        }), 0);
        break;
      case "scan": {
        clearInterval(timer);
        emit({ event: "scanStart", total: 254, scope, baseline: false,
          prev: [...SAMPLE.filter(h => !h.isNew).map(({ ip, mac, name }) => ({ ip, mac, name })), { ip: "192.168.1.99", mac: "AA:BB:CC:DD:EE:01", name: "stary-telefon" }] });
        let i = 0, done = 0;
        timer = setInterval(() => {
          done = Math.min(254, done + 20);
          emit({ event: "progress", stage: "discover", done, total: 254 });
          const step = SAMPLE.slice(i, i + 2); i += 2;
          if (step.length) emit({ event: "hosts", items: step.map(h => item(h, true)) });
          if (done >= 254) {
            clearInterval(timer);
            let k = 0;
            timer = setInterval(() => {
              const h = SAMPLE[k++];
              if (!h) {
                clearInterval(timer);
                emit({ event: "scanEnd", found: SAMPLE.length, ms: 4300, cancelled: false, newCount: 2, baseline: false, scope });
                return;
              }
              emit({ event: "hosts", items: [item(h, false)] });
              emit({ event: "progress", stage: "details", done: k, total: SAMPLE.length });
            }, 120);
          }
        }, 160);
        break;
      }
      case "stop":
        clearInterval(timer);
        emit({ event: "scanEnd", found: 0, ms: 0, cancelled: true, newCount: 0, baseline: false, scope });
        break;
      case "portscan":
        emit({ event: "portScanStart", ip: m.ip, total: 1024 });
        setTimeout(() => {
          const h = SAMPLE.find(x => x.ip === m.ip);
          emit({ event: "portScanEnd", ip: m.ip, cancelled: false, ports: (h ? h.ports : []).map(p => ({ p, s: svcs[p] || "" })) });
        }, 800);
        break;
      case "alias": aliases[m.key] = m.name; break;
      case "approve": emit({ event: "approved", macs: m.macs }); break;
      case "export": emit({ event: "exported", name: "skan-sieci.csv" }); break;
      case "wake": emit({ event: "woke", mac: m.mac }); break;
      default: break;
    }
  }
  return { receive };
}
