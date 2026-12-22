// Plays a WebGL build in Chrome over DevTools and saves screenshots.
// Start Chrome first: flatpak run com.google.Chrome --headless=new --use-angle=vulkan --enable-gpu --remote-debugging-port=9333 --user-data-dir=<repo>/build/local/chrome --no-first-run about:blank
// Then: node Tools/local/play.mjs 9333 "http://127.0.0.1:8765/?speed=20" build/local/shots "click 1167,769; wait 10; shot spring"
// Steps, separated by semicolons. Positions are page units: 1600 across, 900 down.
//   click X,Y [times]    drag X,Y X,Y    wait SECONDS    shot NAME    reload    fps
//   fresh   forgets every save of the page and starts again
import fs from 'fs';
const [port, url, out, script = 'shot start; fps'] = process.argv.slice(2);
fs.mkdirSync(out, { recursive: true });
const sleep = s => new Promise(r => setTimeout(r, s * 1000));
let tab;
for (let i = 0; i < 40 && !tab; i++) {
  try { tab = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(x => x.type == 'page'); } catch { }
  if (!tab) await sleep(0.5);
}
if (!tab) { console.log('No Chrome answers on port ' + port); process.exit(1); }
const ws = new WebSocket(tab.webSocketDebuggerUrl);
await new Promise(r => ws.onopen = r);
let id = 0;
const waiting = {}, logs = [];
ws.onmessage = m => {
  const d = JSON.parse(m.data);
  if (d.id) waiting[d.id]?.(d);
  else if (d.method == 'Runtime.consoleAPICalled') logs.push(d.params.type + ': ' + d.params.args.map(a => a.value ?? a.description).join(' '));
  else if (d.method == 'Runtime.exceptionThrown') logs.push('EXCEPTION ' + d.params.exceptionDetails.text + ' ' + (d.params.exceptionDetails.exception?.description ?? ''));
};
const cmd = (method, params = {}) => new Promise(r => { waiting[++id] = r; ws.send(JSON.stringify({ id, method, params })); });
const js = async e => (await cmd('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true })).result.result?.value;
const mouse = (type, [x, y], buttons) => cmd('Input.dispatchMouseEvent', { type, x, y, button: type == 'mouseMoved' && !buttons ? 'none' : 'left', buttons, clickCount: 1 });
const at = s => s.split(',').map(Number);

async function ready() {
  const t0 = Date.now();
  for (let i = 0; i < 120; i++) {
    await sleep(0.5);
    if (await js("document.readyState=='complete' && !document.getElementById('loading')")) break;
    if (i == 119) console.log('did not finish loading');
  }
  console.log('loaded in ' + ((Date.now() - t0) / 1000).toFixed(1) + 's');
  await sleep(2.5);
}

const does = {
  // Unity only notices a press after it has seen the mouse arrive.
  async click(p, times = 1) {
    p = at(p);
    await mouse('mouseMoved', p, 0); await sleep(0.08);
    for (let i = 0; i < times; i++) { await mouse('mousePressed', p, 1); await sleep(0.06); await mouse('mouseReleased', p, 0); await sleep(0.1); }
  },
  async drag(a, b) {
    a = at(a); b = at(b);
    await mouse('mouseMoved', a, 0); await sleep(0.08); await mouse('mousePressed', a, 1);
    for (let i = 1; i <= 10; i++) { await mouse('mouseMoved', [a[0] + (b[0] - a[0]) * i / 10, a[1] + (b[1] - a[1]) * i / 10], 1); await sleep(0.03); }
    await mouse('mouseReleased', b, 0); await sleep(0.1);
  },
  wait: s => sleep(Number(s)),
  async shot(name) { fs.writeFileSync(`${out}/${name}.png`, Buffer.from((await cmd('Page.captureScreenshot')).result.data, 'base64')); },
  async fresh() {
    await cmd('Page.navigate', { url: 'about:blank' }); await sleep(0.5);
    await cmd('Storage.clearDataForOrigin', { origin: new URL(url).origin, storageTypes: 'all' });
    await cmd('Page.navigate', { url }); await sleep(0.5); await ready();
  },
  async reload() { await cmd('Page.reload'); await ready(); },
  async fps() { console.log('fps ' + await js("new Promise(r=>{let n=0,t=performance.now();(function f(){n++;performance.now()-t>2000?r((n/2).toFixed(0)):requestAnimationFrame(f)})()})")); },
};

await cmd('Runtime.enable'); await cmd('Page.enable');
await cmd('Emulation.setDeviceMetricsOverride', { width: 1600, height: 900, deviceScaleFactor: Number(process.env.SCALE ?? 1), mobile: false });
await cmd('Page.navigate', { url });
await cmd('Page.bringToFront');
await ready();
for (const step of script.split(';').map(s => s.trim()).filter(Boolean)) {
  const [name, ...args] = step.split(/\s+/);
  if (!does[name]) { console.log('No such step: ' + step); process.exit(1); }
  await does[name](...args);
}
const trouble = logs.filter(l => !l.startsWith('log: '));
console.log(trouble.length ? trouble.slice(0, 40).join('\n') : 'no warnings or errors in the console');
ws.close();
process.exit(0);
