// Loads a WebGL build in Chrome over DevTools, holds the picture, buys a trunk, saves screenshots.
// Start Chrome first: flatpak run com.google.Chrome --headless=new --use-angle=vulkan --enable-gpu --remote-debugging-port=9333 --user-data-dir=<repo>/build/local/chrome --no-first-run about:blank
// BUY=1115,306 node Tools/local/play.mjs 9333 "http://127.0.0.1:8765/?speed=20" build/local/shots
import fs from 'fs';
const [port, url, out] = process.argv.slice(2);
fs.mkdirSync(out, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
let t; for (let i = 0; i < 40; i++) { try { t = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(x => x.type == 'page'); if (t) break; } catch {} await sleep(500); }
const ws = new WebSocket(t.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r);
let id = 0; const wait = {}; const logs = [];
ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id) wait[d.id]?.(d); else if (d.method == 'Runtime.consoleAPICalled') logs.push(d.params.type + ': ' + d.params.args.map(a => a.value ?? a.description).join(' ')); else if (d.method == 'Runtime.exceptionThrown') logs.push('EXCEPTION ' + d.params.exceptionDetails.text + ' ' + (d.params.exceptionDetails.exception?.description ?? '')); };
const cmd = (method, params = {}) => new Promise(r => { wait[++id] = r; ws.send(JSON.stringify({ id, method, params })); });
const js = async e => (await cmd('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true })).result.result?.value;
const shot = async n => fs.writeFileSync(`${out}/${n}.png`, Buffer.from((await cmd('Page.captureScreenshot')).result.data, 'base64'));
await cmd('Runtime.enable'); await cmd('Page.enable');
await cmd('Emulation.setDeviceMetricsOverride', { width: 1280, height: 800, deviceScaleFactor: 1, mobile: false });
const t0 = Date.now(); await cmd('Page.navigate', { url });
let ok = false; for (let i = 0; i < 120; i++) { await sleep(500); if (await js("document.readyState=='complete' && !document.getElementById('loading')")) { ok = true; break; } }
console.log('loaded', ok, ((Date.now() - t0) / 1000).toFixed(1) + 's');
console.log('gpu', await js("(()=>{const g=document.createElement('canvas').getContext('webgl2');if(!g)return 'no webgl2';const e=g.getExtension('WEBGL_debug_renderer_info');return g.getParameter(e?e.UNMASKED_RENDERER_WEBGL:g.RENDERER)})()"));
await sleep(3000); await shot('1-start');
const mouse = (type, x, y) => cmd('Input.dispatchMouseEvent', { type, x, y, button: 'left', buttons: type == 'mouseReleased' ? 0 : 1, clickCount: 1 });
const [hx, hy] = (process.env.HOLD ?? '400,350').split(',').map(Number);
await cmd('Page.bringToFront'); await cmd('Input.dispatchMouseEvent',{type:'mouseMoved',x:hx,y:hy}); await sleep(200); await mouse('mousePressed', hx, hy); await sleep(12000); await mouse('mouseReleased', hx, hy); await sleep(500); await shot('2-held');
if (process.env.BUY) { const [x, y] = process.env.BUY.split(',').map(Number); await cmd('Input.dispatchMouseEvent',{type:'mouseMoved',x,y}); await sleep(200); await mouse('mousePressed', x, y); await sleep(100); await mouse('mouseReleased', x, y); await sleep(2500); await shot('3-bought'); }
console.log('fps', await js("new Promise(r=>{let n=0,t=performance.now();(function f(){n++;performance.now()-t>2000?r((n/2).toFixed(0)):requestAnimationFrame(f)})()})"));
console.log(logs.slice(0, 40).join('\n')); ws.close(); process.exit(0);
