// Most między interfejsem a programem-gospodarzem (Photino). Wiadomości to JSON.
//
// strona → program:  {cmd:"ready"} {cmd:"scan",range,ports,names} {cmd:"stop"} {cmd:"portscan",ip,ports}
//                    {cmd:"action",type:"browser|rdp|ping|tracert|ssh|folder",ip,port?} {cmd:"wake",mac,ip}
//                    {cmd:"export",csv} {cmd:"favorites",list} {cmd:"alias",key,name} {cmd:"approve",macs,scope}
//                    {cmd:"link",url} {cmd:"setting",key,value} {cmd:"checkUpdate"} {cmd:"installUpdate"} {cmd:"cancelUpdate"}
// program → strona:  {event:"info",version,platform,nets,favorites,aliases,lastRange,lastPorts,vendors}
//                    {event:"scanStart",total,scope,baseline} {event:"hosts",items:[…]} {event:"progress",stage,done,total}
//                    {event:"scanEnd",found,ms,cancelled,newCount,baseline,scope,error?}
//                    {event:"portScanStart",ip,total} {event:"portScanEnd",ip,ports,cancelled}
//                    {event:"woke",mac} {event:"exported",name} {event:"approved",macs} {event:"error",message}
//                    {event:"update",…} {event:"upToDate"} {event:"updateFailed"} {event:"updateProgress",percent}
//                    {event:"updateError",message} {event:"updateCancelled"}

import { startDemo } from "./demo.js";

function detect() {
  if (window.external && typeof window.external.sendMessage === "function") {
    return { kind: "photino", send: s => window.external.sendMessage(s), listen: cb => window.external.receiveMessage(cb) };
  }
  if (window.chrome?.webview) {
    return {
      kind: "webview2",
      send: s => window.chrome.webview.postMessage(s),
      listen: cb => window.chrome.webview.addEventListener("message", e => cb(e.data)),
    };
  }
  return { kind: "demo", send: null, listen: null };
}

const transport = detect();
const handlers = new Map();
let demo = null;

function dispatch(raw) {
  let msg;
  try { msg = typeof raw === "string" ? JSON.parse(raw) : raw; } catch { return; }
  if (!msg || !msg.event) return;
  const fn = handlers.get(msg.event);
  if (fn) fn(msg);
}

export const host = {
  kind: transport.kind,
  get demo() { return transport.kind === "demo"; },
  on(event, fn) { handlers.set(event, fn); },
  send(msg) {
    if (transport.send) { transport.send(JSON.stringify({ ...msg, token: location.pathname.split("/")[1] })); return true; }
    if (demo) { demo.receive(msg); return true; }
    return false;
  },
  start() {
    if (transport.listen) transport.listen(dispatch);
    else demo = startDemo(dispatch);
  },
};

/* Folder zapisu w oknie ustawień (rysuje go paker-theme.js). */
if (transport.send && transport.kind !== "android") {
  const wait = new Map();
  let last = 0;
  handlers.set("pakerFolder", m => { const ok = wait.get(m.id); wait.delete(m.id); if (ok) ok(m); });
  window.pakerFolder = act => new Promise(ok => { wait.set(++last, ok); transport.send(JSON.stringify({ cmd: "pakerFolder", act, id: last })); });
}
