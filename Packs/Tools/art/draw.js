// Runs in a browser page. Each entry draws one picture at the given size in layout units (doubled in pixels).
const C = { ink: '#2a1a10', gold: '#d9a83a', goldLight: '#f7dc8a', goldDark: '#9a6b1c', blue: '#27448c', blueDark: '#1a2e63',
  red: '#b3322a', redDark: '#7c1f1b', green: '#4c7a3a', greenDark: '#2e5130', white: '#f8f0dc', page: '#ecdcb6', rose: '#d98a7a' };
let seed = 7;
const rnd = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; };
const R = (a, b) => a + (b - a) * rnd();

function leaf(g, x, y, a, s, fill, ink = C.ink) { // three-lobed ivy leaf
  g.save(); g.translate(x, y); g.rotate(a); g.scale(s, s);
  g.beginPath(); g.moveTo(0, 0);
  g.bezierCurveTo(1, -5, 5, -8, 7, -5); g.bezierCurveTo(8, -3.6, 8, -3, 8.4, -2.4);
  g.bezierCurveTo(11, -3, 14, -1.5, 17, 0); g.bezierCurveTo(14, 1.5, 11, 3, 8.4, 2.4);
  g.bezierCurveTo(8, 3, 8, 3.6, 7, 5); g.bezierCurveTo(5, 8, 1, 5, 0, 0); g.closePath();
  g.fillStyle = fill; g.fill(); g.lineWidth = 0.8 / s; g.strokeStyle = ink; g.stroke(); g.restore();
}
function gilt(g, x, y, w, h) { // burnished gold for the area being filled
  const l = g.createLinearGradient(x, y, x + w, y + h);
  [[0, '#c18f2b'], [.18, '#f3d47c'], [.32, '#d9a83a'], [.5, '#f9e6a4'], [.64, '#cf9c33'], [.82, '#efcf76'], [1, '#b17f22']].forEach(s => l.addColorStop(...s));
  return l;
}
function bezant(g, x, y, r) { // gold dot with pen rays
  g.strokeStyle = C.ink; g.lineWidth = .6;
  for (let i = 0; i < 3; i++) { const a = -Math.PI / 2 + (i - 1) * .5; g.beginPath(); g.moveTo(x + Math.cos(a) * r, y + Math.sin(a) * r); g.lineTo(x + Math.cos(a) * r * 2.3, y + Math.sin(a) * r * 2.3); g.stroke(); }
  g.beginPath(); g.arc(x, y, r, 0, 7); g.fillStyle = gilt(g, x - r, y - r, 2 * r, 2 * r); g.fill(); g.lineWidth = .8; g.stroke();
}
function flower(g, x, y, r, col) {
  for (let i = 0; i < 5; i++) { const a = i * 1.2566 - 1.57; g.beginPath(); g.arc(x + Math.cos(a) * r * .62, y + Math.sin(a) * r * .62, r * .46, 0, 7); g.fillStyle = col; g.fill(); g.strokeStyle = C.ink; g.lineWidth = .7; g.stroke(); }
  g.beginPath(); g.arc(x, y, r * .34, 0, 7); g.fillStyle = C.gold; g.fill(); g.stroke();
}
// A running vine along a line, curling to alternate sides, as in fourteenth-century borders.
function vine(g, x0, y0, x1, y1, amp, step) {
  const len = Math.hypot(x1 - x0, y1 - y0), a = Math.atan2(y1 - y0, x1 - x0), n = Math.round(len / step);
  g.save(); g.translate(x0, y0); g.rotate(a);
  const st = len / n, cols = [C.blue, C.red, C.green, C.gold];
  g.strokeStyle = C.ink; g.lineWidth = 1.1; g.beginPath(); g.moveTo(0, 0);
  for (let i = 0; i < n; i++) { const s = i % 2 ? 1 : -1; g.bezierCurveTo(st * (i + .33), s * amp * .75, st * (i + .67), s * amp * .75, st * (i + 1), 0); }
  g.stroke();
  for (let i = 0; i < n; i++) {
    const s = i % 2 ? 1 : -1, cx = st * (i + .5), cy = -s * amp * .12, r = Math.min(st * .33, amp * .62);
    g.strokeStyle = C.ink; g.lineWidth = .9; g.beginPath(); // the curl
    for (let t = 0; t <= 26; t++) { const q = t / 26, rr = r * (1 - q * .72), b = s * (1.2 - q * 5.6); const px = cx + Math.cos(b) * rr, py = cy + Math.sin(b) * rr; t ? g.lineTo(px, py) : g.moveTo(px, py); }
    g.stroke();
    if (i % 3 === 1) flower(g, cx, cy, r * .5, [C.blue, C.red, C.white][(i / 3 | 0) % 3]); else leaf(g, cx - r * .3, cy, R(-.5, .5), r / 13, i % 2 ? C.gold : cols[i % 3]);
    for (let k = 0; k < 4; k++) {
      const b = s * (1.0 - k * 1.25) , rr = r * (1 - k * .1), px = cx + Math.cos(b) * rr, py = cy + Math.sin(b) * rr;
      leaf(g, px, py, b + .5 * s, amp / 34, k % 2 ? cols[(i + k) % 3] : C.gold);
    }
    bezant(g, st * (i + 1) - st * .02, s * amp * .62, Math.max(1.7, amp / 13));
  }
  g.restore();
}
function noise(g, w, h, strength, blotches, tone) {
  for (let i = 0; i < blotches; i++) { const x = R(0, w), y = R(0, h), r = R(20, 170); const q = g.createRadialGradient(x, y, 0, x, y, r); q.addColorStop(0, `rgba(${tone},${R(.01, .05)})`); q.addColorStop(1, `rgba(${tone},0)`); g.fillStyle = q; g.fillRect(x - r, y - r, 2 * r, 2 * r); }
  for (let i = 0; i < w * h * strength; i++) { g.fillStyle = rnd() < .5 ? 'rgba(90,60,25,.07)' : 'rgba(255,250,230,.10)'; g.fillRect(R(0, w), R(0, h), R(.4, 2.2), .5); }
}
function badge(g, fill, shape) { // ink outside, a pale line inside, then the colour
  const p = new Path2D(); shape(p); p.closePath();
  g.save(); g.lineJoin = 'round'; g.strokeStyle = C.ink; g.lineWidth = 6; g.stroke(p); g.fillStyle = C.white; g.fill(p); g.strokeStyle = C.white; g.lineWidth = 2.4; g.stroke(p);
  g.translate(32, 32); g.scale(.88, .88); g.translate(-32, -32); g.fillStyle = fill; g.fill(p); g.restore();
}
function star(g, x, y, r, n = 8, k = .42) { g.beginPath(); for (let i = 0; i < n * 2; i++) { const a = i * Math.PI / n - 1.57, q = i % 2 ? r * k : r; g[i ? 'lineTo' : 'moveTo'](x + Math.cos(a) * q, y + Math.sin(a) * q); } g.closePath(); }
const spriteBox = (g, w, h, fill, rim) => { g.fillStyle = C.ink; g.beginPath(); g.roundRect(1, 1, w - 2, h - 2, 5); g.fill(); g.fillStyle = rim; g.beginPath(); g.roundRect(2.5, 2.5, w - 5, h - 5, 4); g.fill(); g.fillStyle = fill; g.beginPath(); g.roundRect(6, 6, w - 12, h - 12, 2.5); g.fill(); g.strokeStyle = C.ink; g.lineWidth = .8; g.stroke(); };
const line = (g, w = 1.6, c = C.ink) => { g.strokeStyle = c; g.lineWidth = w; g.lineJoin = g.lineCap = 'round'; };
const spot = (g, r, stops) => { const q = g.createRadialGradient(r, r, 0, r, r, r); stops.forEach(s => q.addColorStop(...s)); g.fillStyle = q; g.fillRect(0, 0, 2 * r, 2 * r); };

// A folded parchment packet with a wax seal. Each kind has its own cord and seal.
function packet(cord, wax, sign) {
  return (g, w, h) => {
    g.save(); g.translate(w / 2, h / 2); g.rotate(-.03); g.translate(-w / 2, -h / 2);
    g.shadowColor = 'rgba(20,10,5,.55)'; g.shadowBlur = 10; g.shadowOffsetY = 5; g.fillStyle = '#ead7aa'; g.beginPath(); g.roundRect(10, 8, w - 20, h - 18, 4); g.fill(); g.shadowColor = 'transparent';
    g.save(); g.clip(); g.translate(10, 8); noise(g, w - 20, h - 18, .05, 50, '150,100,40'); g.restore();
    line(g, 2); g.stroke();
    // the folds
    line(g, 1.2, 'rgba(90,60,30,.7)'); g.beginPath(); g.moveTo(11, 9); g.lineTo(w / 2, h * .52); g.lineTo(w - 11, 9); g.moveTo(11, h - 11); g.lineTo(w * .4, h * .56); g.moveTo(w - 11, h - 11); g.lineTo(w * .6, h * .56); g.stroke();
    for (const [c, k] of [[C.ink, 5.4], [cord, 3.2]]) { line(g, k, c); g.beginPath(); g.moveTo(w / 2, 8); g.lineTo(w / 2, h - 10); g.moveTo(10, h * .53); g.lineTo(w - 10, h * .53); g.stroke(); }
    // the seal
    const x = w / 2, y = h * .53, r = w * .23; g.beginPath(); for (let i = 0; i <= 40; i++) { const a = i / 40 * 6.2832, q = r * (1 + .06 * Math.sin(a * 5) + .05 * Math.sin(a * 3 + 1)); g[i ? 'lineTo' : 'moveTo'](x + Math.cos(a) * q, y + Math.sin(a) * q); } g.closePath();
    const q = g.createRadialGradient(x - r * .35, y - r * .4, r * .1, x, y, r * 1.1); q.addColorStop(0, wax[0]); q.addColorStop(1, wax[1]); g.fillStyle = q; g.fill(); line(g, 2); g.stroke();
    g.beginPath(); g.arc(x, y, r * .74, 0, 7); line(g, 1.2, 'rgba(30,5,5,.5)'); g.stroke();
    g.fillStyle = g.strokeStyle = 'rgba(40,8,6,.75)'; sign(g, x, y, r * .6);
    g.restore();
  };
}
const SIGNS = {
  sprout(g, x, y, r) { g.lineWidth = r * .16; g.beginPath(); g.moveTo(x, y + r); g.lineTo(x, y - r * .1); g.stroke(); for (const m of [-1, 1]) { g.beginPath(); g.moveTo(x, y); g.quadraticCurveTo(x + m * r * .3, y - r, x + m * r, y - r * .8); g.quadraticCurveTo(x + m * r * .9, y + r * .1, x, y); g.fill(); } },
  water(g, x, y, r) { g.lineWidth = r * .2; for (const k of [-.5, 0, .5]) { g.beginPath(); for (let t = 0; t <= 20; t++) g[t ? 'lineTo' : 'moveTo'](x - r + 2 * r * t / 20, y + k * r * 1.1 + Math.sin(t / 20 * 12.56) * r * .16); g.stroke(); } },
  oak(g, x, y, r) { g.beginPath(); g.ellipse(x, y + r * .25, r * .5, r * .7, 0, 0, 7); g.fill(); g.beginPath(); g.ellipse(x, y - r * .4, r * .62, r * .34, 0, 0, 7); g.fill(); g.fillRect(x - r * .08, y - r, r * .16, r * .4); },
  crown(g, x, y, r) { g.beginPath(); g.moveTo(x - r, y + r * .6); g.lineTo(x - r, y - r * .6); g.lineTo(x - r * .45, y); g.lineTo(x, y - r); g.lineTo(x + r * .45, y); g.lineTo(x + r, y - r * .6); g.lineTo(x + r, y + r * .6); g.fill(); },
};

window.ART = {
  // The upright page of a phone. It is stretched to the height of the window.
  page_tall: { w: 720, h: 1400, scale: 1.25, jpg: true, draw(g, w, h) {
    g.fillStyle = '#5b2018'; g.fillRect(0, 0, w, h);
    g.strokeStyle = C.goldDark; g.lineWidth = 1.6; g.strokeRect(3.5, 3.5, w - 7, h - 7);
    const X = 6, Y = 6, W = w - 12, H = h - 12; g.save(); g.beginPath(); g.rect(X, Y, W, H); g.clip(); g.fillStyle = C.page; g.fillRect(X, Y, W, H);
    noise(g, w, h, .05, 200, '150,100,40'); noise(g, w, h, .01, 70, '255,248,225');
    for (const [x0, y0, x1, y1] of [[X, 0, X + 40, 0], [X + W, 0, X + W - 40, 0], [0, Y, 0, Y + 40], [0, Y + H, 0, Y + H - 40]]) { const q = g.createLinearGradient(x0, y0, x1, y1); q.addColorStop(0, 'rgba(120,75,30,.3)'); q.addColorStop(1, 'rgba(120,75,30,0)'); g.fillStyle = q; g.fillRect(X, Y, W, H); }
    g.restore();
  } },
  page: { w: 1600, h: 900, jpg: true, draw(g, w, h) {
    g.fillStyle = '#23160f'; g.fillRect(0, 0, w, h);
    g.shadowColor = 'rgba(0,0,0,.8)'; g.shadowBlur = 24; g.fillStyle = '#5b2018'; g.beginPath(); g.roundRect(8, 6, w - 16, h - 12, 10); g.fill(); g.shadowColor = 'transparent';
    for (let i = 4; i >= 0; i--) { g.fillStyle = i % 2 ? '#cbb585' : '#e2d0a4'; g.fillRect(14 + (4 - i) * 1.5, 11 + (4 - i), w - 28 - (4 - i) * 3, h - 22 - (4 - i) * 2); }
    const X = 20, Y = 15, W = w - 40, H = h - 30; g.save(); g.beginPath(); g.rect(X, Y, W, H); g.clip(); g.fillStyle = C.page; g.fillRect(X, Y, W, H);
    g.translate(X, Y); noise(g, W, H, .05, 280, '150,100,40'); noise(g, W, H, .01, 90, '255,248,225'); g.translate(-X, -Y);
    for (const [x0, y0, x1, y1] of [[X, 0, X + 60, 0], [X + W, 0, X + W - 60, 0], [0, Y, 0, Y + 40], [0, Y + H, 0, Y + H - 40]]) { const q = g.createLinearGradient(x0, y0, x1, y1); q.addColorStop(0, 'rgba(120,75,30,.32)'); q.addColorStop(1, 'rgba(120,75,30,0)'); g.fillStyle = q; g.fillRect(X, Y, W, H); }
    g.strokeStyle = 'rgba(150,80,60,.16)'; g.lineWidth = .8; for (const x of [1211, 1572]) { g.beginPath(); g.moveTo(x, Y); g.lineTo(x, Y + H); g.stroke(); }
    g.restore();
  } },
  glade_frame: { w: 1180, h: 632, draw(g, w, h) { // goes round the glade; the middle is open
    g.fillStyle = C.ink; g.fillRect(0, 0, w, h); g.fillStyle = gilt(g, 0, 0, w, h); g.fillRect(1.5, 1.5, w - 3, h - 3); g.fillStyle = C.ink; g.fillRect(4, 4, w - 8, h - 8);
    const seg = (x, y, sw, sh, i) => { g.fillStyle = i % 2 ? C.red : C.blue; g.fillRect(x, y, sw, sh); };
    for (let i = 0; i < 20; i++) { seg(5 + i * 58.5, 5, 57, 4, i); seg(5 + i * 58.5, h - 9, 57, 4, i); } for (let i = 0; i < 10; i++) { seg(5, 5 + i * 62.2, 4, 60, i); seg(w - 9, 5 + i * 62.2, 4, 60, i); }
    g.clearRect(10, 10, w - 20, h - 20);
  } },
  btn_gold: { w: 80, h: 48, draw: (g, w, h) => spriteBox(g, w, h, (() => { const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, '#fae7a6'); q.addColorStop(.5, '#e6bd55'); q.addColorStop(1, '#cf9a35'); return q; })(), '#a8302a') },
  btn_dim: { w: 80, h: 48, draw: (g, w, h) => { g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 5); g.fillStyle = 'rgba(200,175,125,.55)'; g.fill(); g.strokeStyle = 'rgba(70,45,25,.65)'; g.lineWidth = 1.4; g.stroke(); } },
  plate: { w: 80, h: 48, draw: (g, w, h) => { g.fillStyle = 'rgba(250,240,212,.55)'; g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 4); g.fill(); g.strokeStyle = 'rgba(70,40,20,.55)'; g.lineWidth = 1; g.stroke(); } },
  leaf_page: { w: 120, h: 120, draw: (g, w, h) => { g.fillStyle = C.ink; g.fillRect(0, 0, w, h); g.fillStyle = gilt(g, 0, 0, w, h); g.fillRect(2, 2, w - 4, h - 4); g.fillStyle = C.ink; g.fillRect(9, 9, w - 18, h - 18); g.fillStyle = C.blue; g.fillRect(10, 10, w - 20, h - 20); g.fillStyle = C.ink; g.fillRect(17, 17, w - 34, h - 34); g.fillStyle = '#f0e2be'; g.fillRect(18.5, 18.5, w - 37, h - 37); } },
  banner: { w: 120, h: 80, draw: (g, w, h) => { g.shadowColor = 'rgba(0,0,0,.5)'; g.shadowBlur = 8; g.shadowOffsetY = 3; g.fillStyle = '#f0e2be'; g.beginPath(); g.roundRect(8, 6, w - 16, h - 16, 5); g.fill(); g.shadowColor = 'transparent'; line(g, 1.8); g.stroke(); g.beginPath(); g.roundRect(12, 10, w - 24, h - 24, 3); line(g, 1.6, C.gold); g.stroke(); } },
  desk: { w: 120, h: 80, draw: (g, w, h) => { g.fillStyle = C.ink; g.beginPath(); g.roundRect(1, 1, w - 2, h - 2, 5); g.fill(); g.fillStyle = '#5a3a22'; g.beginPath(); g.roundRect(3, 3, w - 6, h - 6, 4); g.fill(); g.save(); g.clip(); for (let i = 0; i < 60; i++) { g.strokeStyle = `rgba(${rnd() < .5 ? '120,80,45' : '30,15,8'},${R(.08, .25)})`; g.lineWidth = R(.5, 2); const y = R(0, h); g.beginPath(); g.moveTo(0, y); g.lineTo(w, y + R(-3, 3)); g.stroke(); } g.restore(); g.strokeStyle = C.goldDark; g.lineWidth = 1; g.beginPath(); g.roundRect(5, 5, w - 10, h - 10, 3); g.stroke(); } },
  card: { w: 112, h: 158, draw(g, w, h) { g.fillStyle = C.ink; g.beginPath(); g.roundRect(0, 0, w, h, 8); g.fill(); g.fillStyle = '#efe0b8'; g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 7); g.fill(); g.save(); g.clip(); noise(g, w, h, .06, 24, '150,100,40'); g.restore(); } },
  card_back: { w: 112, h: 158, draw(g, w, h) { g.fillStyle = C.green; g.beginPath(); g.roundRect(7, 7, w - 14, h - 14, 4); g.fill(); line(g, 1.4); g.stroke(); g.strokeStyle = C.gold; g.lineWidth = 1.2; g.beginPath(); g.roundRect(12, 12, w - 24, h - 24, 3); g.stroke(); for (const [x, y, a] of [[56, 58, -1.57], [56, 100, 1.57], [42, 79, 3.14], [70, 79, 0]]) leaf(g, x, y, a, 1.5, C.gold); bezant(g, 56, 79, 8); } },
  card_edge: { w: 112, h: 158, draw(g, w, h) { g.lineWidth = 5; g.strokeStyle = '#fff'; g.beginPath(); g.roundRect(5, 5, w - 10, h - 10, 5); g.stroke(); g.fillStyle = 'rgba(255,255,255,.95)'; g.fillRect(12, 101, w - 24, 1.6); } },
  card_gold: { w: 112, h: 158, draw(g, w, h) { g.lineWidth = 6; g.strokeStyle = gilt(g, 0, 0, w, h); g.beginPath(); g.roundRect(4.5, 4.5, w - 9, h - 9, 6); g.stroke(); line(g, 1); g.beginPath(); g.roundRect(8, 8, w - 16, h - 16, 4); g.stroke(); for (const [x, y] of [[8, 8], [w - 8, 8], [8, h - 8], [w - 8, h - 8]]) flower(g, x, y, 8, C.red); } },
  packet_0: { w: 124, h: 150, draw: packet('#5c8a46', ['#e0685a', '#8f1f1a'], SIGNS.sprout) },
  packet_1: { w: 124, h: 150, draw: packet('#4a7cc0', ['#7ea6e6', '#22407e'], SIGNS.water) },
  packet_2: { w: 124, h: 150, draw: packet('#7a4a26', ['#74a868', '#234a2a'], SIGNS.oak) },
  packet_3: { w: 124, h: 150, draw: packet('#b3322a', ['#f9e6a4', '#b17f22'], SIGNS.crown) },
  packet_top: { w: 110, h: 60, draw(g, w, h) { g.beginPath(); g.moveTo(6, 6); g.lineTo(w - 6, 6); g.lineTo(w - 6, 40); for (let i = 0; i <= 12; i++) g.lineTo(w - 6 - i * (w - 12) / 12, 40 + (i % 2 ? 12 : -2) + R(-4, 4)); g.closePath(); g.fillStyle = '#ead7aa'; g.fill(); line(g, 2); g.stroke(); } },
  packet_foot: { w: 110, h: 90, draw(g, w, h) { g.beginPath(); g.moveTo(6, h - 6); g.lineTo(w - 6, h - 6); g.lineTo(w - 6, 24); for (let i = 0; i <= 12; i++) g.lineTo(w - 6 - i * (w - 12) / 12, 20 + (i % 2 ? 10 : -4) + R(-4, 4)); g.closePath(); g.fillStyle = '#e2cb98'; g.fill(); line(g, 2); g.stroke(); } },
  wax: { w: 20, h: 20, draw(g) { g.beginPath(); g.moveTo(4, 5); g.lineTo(14, 3); g.lineTo(17, 12); g.lineTo(9, 17); g.lineTo(3, 12); g.closePath(); g.fillStyle = '#b3322a'; g.fill(); line(g, 1.3); g.stroke(); } },
  mote: { w: 24, h: 24, draw(g) { star(g, 12, 12, 11, 4, .32); g.fillStyle = '#f7dc8a'; g.fill(); g.strokeStyle = C.goldDark; g.lineWidth = 1; g.stroke(); } },
  drop_gold: { w: 48, h: 48, draw(g) { g.beginPath(); g.moveTo(24, 3); g.bezierCurveTo(30, 16, 40, 22, 40, 31); g.arc(24, 30, 15.8, .05, Math.PI - .05); g.bezierCurveTo(8, 22, 18, 16, 24, 3); g.fillStyle = gilt(g, 8, 3, 32, 44); g.fill(); line(g, 2.2); g.stroke(); g.beginPath(); g.ellipse(18, 30, 3, 6, .3, 0, 7); g.fillStyle = 'rgba(255,255,255,.7)'; g.fill(); } },
  shadow: { w: 100, h: 28, draw(g) { g.save(); g.scale(1, .28); spot(g, 50, [[0, 'rgba(20,14,6,.55)'], [.6, 'rgba(20,14,6,.35)'], [1, 'rgba(20,14,6,0)']]); g.restore(); } },
  earth: { w: 130, h: 46, draw(g, w, h) { // the dug ground under a seedling
    for (const [k, c] of [[1, '#2f1c10'], [.93, '#6a4428'], [.68, '#7d5433']]) { g.beginPath(); for (let i = 0; i <= 90; i++) { const a = i / 90 * 6.2832, r = k * (.92 + .05 * Math.sin(a * 3 + 1) + .03 * Math.sin(a * 8)); g.lineTo(w / 2 + Math.cos(a) * r * 60, h / 2 + Math.sin(a) * r * 20); } g.closePath(); g.fillStyle = c; g.fill(); }
    line(g, 1.2, 'rgba(47,28,16,.75)'); for (let i = 0; i < 22; i++) { const a = R(0, 6.28), r = R(.2, .82), x = w / 2 + Math.cos(a) * r * 56, y = h / 2 + Math.sin(a) * r * 17; g.beginPath(); g.moveTo(x - 4, y + 1); g.quadraticCurveTo(x, y - 2.5, x + 4, y + 1); g.stroke(); } } },
  // ---------- what a card is for: each badge has its own colour, its own outline and its own sign ----------
  role_attack: { w: 64, h: 64, draw(g) { badge(g, '#b3322a', p => { p.moveTo(32, 3); p.lineTo(61, 32); p.lineTo(32, 61); p.lineTo(3, 32); });
    g.save(); g.translate(32, 32); g.rotate(Math.PI / 4); for (const [k, c] of [[3.6, '#2a1a10'], [0, '#fbf3dc']]) { g.beginPath(); g.moveTo(0, -23 - k); g.lineTo(4.4 + k, -16); g.lineTo(4.4 + k, 8 - k / 2); g.lineTo(11 + k, 8 - k / 2); g.lineTo(11 + k, 13 + k); g.lineTo(3 + k, 13 + k); g.lineTo(3 + k, 21 + k); g.lineTo(-3 - k, 21 + k); g.lineTo(-3 - k, 13 + k); g.lineTo(-11 - k, 13 + k); g.lineTo(-11 - k, 8 - k / 2); g.lineTo(-4.4 - k, 8 - k / 2); g.lineTo(-4.4 - k, -16); g.closePath(); g.fillStyle = c; g.fill(); } g.restore(); } },
  role_defense: { w: 64, h: 64, draw(g) { badge(g, '#2b5096', p => { p.moveTo(6, 6); p.lineTo(58, 6); p.lineTo(58, 30); p.bezierCurveTo(58, 46, 44, 56, 32, 61); p.bezierCurveTo(20, 56, 6, 46, 6, 30); });
    g.beginPath(); g.moveTo(9, 33); g.lineTo(32, 16); g.lineTo(55, 33); g.lineTo(55, 43); g.lineTo(32, 27); g.lineTo(9, 43); g.closePath(); g.save(); g.clip(); g.fillStyle = '#fbf3dc'; g.fillRect(8, 8, 48, 48); g.restore(); line(g, 2.4); g.stroke(); } },
  role_sugar: { w: 64, h: 64, draw(g) { badge(g, '#4f8a3c', p => p.arc(32, 32, 28.5, 0, 7));
    g.beginPath(); g.moveTo(32, 9); g.bezierCurveTo(37, 21, 47, 28, 47, 39); g.bezierCurveTo(47, 48, 40, 53.5, 32, 53.5); g.bezierCurveTo(24, 53.5, 17, 48, 17, 39); g.bezierCurveTo(17, 28, 27, 21, 32, 9); g.closePath(); g.fillStyle = '#f6c84a'; g.fill(); line(g, 3); g.stroke();
    g.beginPath(); g.arc(32, 39, 9.5, 1.9, 3.1); line(g, 3.4, '#fff6cf'); g.stroke(); } },
  role_support: { w: 64, h: 64, draw(g) { badge(g, '#7a4a94', p => { for (const [x, y] of [[32, 17], [47, 32], [32, 47], [17, 32]]) { p.moveTo(x + 14, y); p.arc(x, y, 14, 0, 7); } });
    for (const [k, c] of [[3, '#2a1a10'], [0, '#fbf3dc']]) { g.beginPath(); g.rect(27 - k, 14 - k, 10 + 2 * k, 36 + 2 * k); g.rect(14 - k, 27 - k, 36 + 2 * k, 10 + 2 * k); g.fillStyle = c; g.fill(); } } },
  plot_ring: { w: 120, h: 44, draw(g, w, h) { g.beginPath(); g.ellipse(w / 2, h / 2, w / 2 - 5, h / 2 - 5, 0, 0, 7); g.fillStyle = 'rgba(255,255,255,.22)'; g.fill(); line(g, 6, 'rgba(30,16,8,.5)'); g.stroke(); line(g, 3.4, '#fff'); g.setLineDash([12, 8]); g.stroke(); } },
  threads: { w: 100, h: 42, draw(g, w, h) { for (let i = 0; i < 13; i++) { const a = i / 13 * 6.28, r = R(.7, 1); for (const [c, k] of [['rgba(42,26,16,.7)', 3], ['#f3cf66', 1.6]]) { line(g, k, c); g.beginPath(); g.moveTo(50, 20); g.quadraticCurveTo(50 + Math.cos(a + .5) * 26 * r, 21 + Math.sin(a + .5) * 10 * r, 50 + Math.cos(a) * 47 * r, 21 + Math.sin(a) * 18 * r); g.stroke(); } } } },
  glow: { w: 100, h: 100, draw(g) { spot(g, 50, [[0, 'rgba(255,255,255,1)'], [.35, 'rgba(255,255,255,.55)'], [1, 'rgba(255,255,255,0)']]); } },
  blot: { w: 64, h: 64, draw(g) { g.fillStyle = '#fff'; g.beginPath(); for (let i = 0; i <= 60; i++) { const a = i / 60 * 6.2832, r = 17 + 6 * Math.sin(a * 5 + 1) + 4 * Math.sin(a * 9); g[i ? 'lineTo' : 'moveTo'](32 + Math.cos(a) * r, 32 + Math.sin(a) * r); } g.fill(); for (let i = 0; i < 12; i++) { const a = R(0, 7), r = R(22, 30); g.beginPath(); g.arc(32 + Math.cos(a) * r, 32 + Math.sin(a) * r, R(.8, 2.6), 0, 7); g.fill(); } } },
  scratch: { w: 48, h: 48, draw(g) { line(g, 2.4, '#fff'); for (const k of [-9, 0, 9]) { g.beginPath(); g.moveTo(8 + k * .6, 40 + k * .4); g.quadraticCurveTo(22 + k, 22, 40 + k * .5, 8 + k * .5); g.stroke(); } } },
  leaf_fall: { w: 30, h: 30, draw(g) { leaf(g, 6, 22, -.7, 1.25, '#ffffff'); } },
  shot_resin: { w: 24, h: 24, draw(g) { g.beginPath(); g.arc(12, 13, 8, 0, 7); const q = g.createRadialGradient(9, 9, 1, 12, 13, 9); q.addColorStop(0, '#fff3b8'); q.addColorStop(.5, '#e9a52c'); q.addColorStop(1, '#a85c10'); g.fillStyle = q; g.fill(); line(g, 1.6); g.stroke(); } },
  shot_nut: { w: 20, h: 20, draw(g) { g.beginPath(); g.moveTo(10, 2); g.bezierCurveTo(19, 6, 18, 17, 10, 18); g.bezierCurveTo(2, 17, 1, 6, 10, 2); g.fillStyle = '#a9692f'; g.fill(); line(g, 1.5); g.stroke(); g.beginPath(); g.ellipse(10, 15.5, 5, 2.2, 0, 0, 7); g.fillStyle = '#dcb67a'; g.fill(); } },
  shot_acorn: { w: 32, h: 32, draw(g) { g.save(); g.translate(16, 16); g.beginPath(); g.ellipse(0, 4, 7.5, 10, 0, 0, 7); g.fillStyle = '#c98f3a'; g.fill(); line(g, 1.8); g.stroke(); g.beginPath(); g.ellipse(0, -4, 9.5, 5.6, 0, 0, 7); g.fillStyle = '#6d4520'; g.fill(); g.stroke(); g.beginPath(); g.moveTo(0, -9); g.lineTo(1, -14); g.stroke(); g.restore(); } },
  compost: { w: 104, h: 118, draw(g, w, h) { g.beginPath(); g.moveTo(4, h - 8); g.quadraticCurveTo(16, 54, 40, 44); g.quadraticCurveTo(54, 34, 68, 46); g.quadraticCurveTo(92, 60, w - 4, h - 8); g.closePath(); g.fillStyle = '#5a3b22'; g.fill(); line(g, 2.2); g.stroke(); const cols = [C.green, '#b5702a', '#8a4a20', C.gold, '#7c8a3a']; for (let i = 0; i < 26; i++) { const y = R(52, h - 16), s = (y - 40) / (h - 50) * 40; leaf(g, 52 + R(-s, s), y, R(0, 6.3), R(.7, 1.15), cols[i % 5]); } line(g, 2); g.beginPath(); g.moveTo(52, 46); g.quadraticCurveTo(50, 32, 53, 22); g.stroke(); leaf(g, 53, 26, -.6, 1.1, C.green); leaf(g, 52, 30, -2.5, 1, C.green); } },
  knot: { w: 80, h: 80, draw(g) { g.beginPath(); g.arc(40, 40, 36, 0, 7); g.fillStyle = C.ink; g.fill(); g.beginPath(); g.arc(40, 40, 34, 0, 7); g.fillStyle = '#e9d6a8'; g.fill(); line(g, 3.4, '#a8752a'); g.beginPath(); g.arc(40, 40, 31.5, 0, 7); g.stroke(); line(g, 1); g.beginPath(); g.arc(40, 40, 29, 0, 7); g.stroke(); } },
  trunk: { w: 844, h: 844, scale: 1.2, draw(g, w) { const c = w / 2; // the cut end of a trunk
    const ring = (r, wob, ph) => { g.beginPath(); for (let i = 0; i <= 180; i++) { const a = i / 180 * 6.28319, q = r * (1 + wob * (Math.sin(a * 3 + ph) * .5 + Math.sin(a * 7 + ph * 2) * .3 + Math.sin(a * 13) * .2)); g[i ? 'lineTo' : 'moveTo'](c + Math.cos(a) * q, c + Math.sin(a) * q); } g.closePath(); };
    ring(414, .022, 1); g.fillStyle = C.ink; g.fill(); ring(410, .022, 1); g.fillStyle = '#6b4226'; g.fill();
    for (let i = 0; i < 150; i++) { const a = R(0, 6.28); line(g, R(1, 3), 'rgba(35,18,8,.6)'); g.beginPath(); g.moveTo(c + Math.cos(a) * 394, c + Math.sin(a) * 394); g.lineTo(c + Math.cos(a) * R(402, 414), c + Math.sin(a) * R(402, 414)); g.stroke(); }
    ring(393, .014, 1); g.fillStyle = '#e6c38a'; g.fill(); line(g, 2); g.stroke();
    const q = g.createRadialGradient(c, c, 20, c, c, 390); q.addColorStop(0, 'rgba(150,72,36,.75)'); q.addColorStop(.32, 'rgba(176,100,52,.5)'); q.addColorStop(.6, 'rgba(210,150,86,.25)'); q.addColorStop(1, 'rgba(240,210,150,0)'); ring(392, .014, 1); g.fillStyle = q; g.fill();
    for (let r = 14; r < 386; r += R(6, 13)) { ring(r, .012 + r / 40000, r / 60); line(g, R(.7, 1.9), `rgba(110,62,26,${R(.35, .75)})`); g.stroke(); }
    for (const r of [127, 224, 319]) { ring(r, .014, r / 60); line(g, 5, 'rgba(90,46,18,.8)'); g.stroke(); line(g, 2, C.gold); g.stroke(); }
    for (const [a, l] of [[.6, 330], [2.4, 250], [4.4, 300]]) { line(g, 3, 'rgba(60,30,12,.55)'); g.beginPath(); g.moveTo(c + Math.cos(a) * 386, c + Math.sin(a) * 386); g.lineTo(c + Math.cos(a + .05) * (386 - l * .5), c + Math.sin(a + .05) * (386 - l * .5)); g.stroke(); }
  } },
  trunk_icon: { w: 64, h: 64, draw(g) { line(g, 2); g.beginPath(); g.arc(32, 32, 28, 0, 7); g.fillStyle = '#7a4326'; g.fill(); g.stroke(); g.beginPath(); g.arc(32, 32, 23, 0, 7); g.fillStyle = '#e2b878'; g.fill(); g.stroke(); for (const r of [17, 12, 7.5, 3.4]) { g.beginPath(); g.ellipse(31.5, 32, r, r * .93, .3, 0, 7); line(g, 1.3, '#8a5528'); g.stroke(); } } },
};
