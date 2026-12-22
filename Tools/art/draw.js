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
function star(g, x, y, r, n = 8, k = .42) { g.beginPath(); for (let i = 0; i < n * 2; i++) { const a = i * Math.PI / n - 1.57, q = i % 2 ? r * k : r; g[i ? 'lineTo' : 'moveTo'](x + Math.cos(a) * q, y + Math.sin(a) * q); } g.closePath(); }
function fleur(g, x, y, s) { // fleur-de-lis
  g.save(); g.translate(x, y); g.scale(s, s); g.beginPath(); g.moveTo(0, -10); g.bezierCurveTo(5, -4, 3, 1, 1.4, 4); g.lineTo(-1.4, 4); g.bezierCurveTo(-3, 1, -5, -4, 0, -10);
  for (const m of [1, -1]) { g.moveTo(m * 1.8, 4); g.bezierCurveTo(m * 3, -3, m * 9, -6, m * 9, 0); g.bezierCurveTo(m * 9, 3, m * 6, 2, m * 6.4, 0); g.bezierCurveTo(m * 4.5, 0, m * 3.5, 3, m * 2.6, 4); g.closePath(); }
  g.rect(-4.5, 4, 9, 1.8); g.moveTo(1.4, 6); g.lineTo(2.6, 10); g.lineTo(-2.6, 10); g.lineTo(-1.4, 6); g.fill(); g.restore();
}
function sky(base, dark, line, motif) {
  return (g, w, h) => {
    const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, dark); q.addColorStop(1, base); g.fillStyle = q; g.fillRect(0, 0, w, h);
    const s = 51; g.lineWidth = 1.5; g.strokeStyle = line;
    for (let i = -20; i < 40; i++) { g.beginPath(); g.moveTo(i * s, 0); g.lineTo(i * s + h, h); g.moveTo(i * s, 0); g.lineTo(i * s - h, h); g.stroke(); }
    for (let j = 0; j * s / 2 < h + s; j++) for (let i = -1; i * s < w + s; i++) {
      const x = i * s + (j % 2 ? s / 2 : 0), y = j * s / 2;
      g.fillStyle = line; motif(g, x, y + s / 2 * 0, (i + j) % 2, i, j);
      g.beginPath(); g.arc(x + s / 2, y, 2.6, 0, 7); g.fillStyle = C.goldLight; g.fill();
    }
    noise(g, w, h, .02, 40, '0,0,0');
    const v = g.createRadialGradient(w / 2, h * .55, h * .25, w / 2, h / 2, h * .75); v.addColorStop(0, 'rgba(255,235,180,.10)'); v.addColorStop(1, 'rgba(10,5,20,.34)'); g.fillStyle = v; g.fillRect(0, 0, w, h);
  };
}
const spriteBox = (g, w, h, fill, rim) => { g.fillStyle = C.ink; g.beginPath(); g.roundRect(1, 1, w - 2, h - 2, 5); g.fill(); g.fillStyle = rim; g.beginPath(); g.roundRect(2.5, 2.5, w - 5, h - 5, 4); g.fill(); g.fillStyle = fill; g.beginPath(); g.roundRect(6, 6, w - 12, h - 12, 2.5); g.fill(); g.strokeStyle = C.ink; g.lineWidth = .8; g.stroke(); };
function initial(base) {
  return (g, w, h) => {
    g.fillStyle = C.ink; g.fillRect(0, 0, w, h); g.fillStyle = gilt(g, 0, 0, w, h); g.fillRect(2, 2, w - 4, h - 4);
    g.fillStyle = C.ink; g.fillRect(8, 8, w - 16, h - 16); g.fillStyle = base; g.fillRect(9.5, 9.5, w - 19, h - 19);
    g.save(); g.beginPath(); g.rect(9.5, 9.5, w - 19, h - 19); g.clip(); g.strokeStyle = 'rgba(248,240,220,.75)'; g.lineWidth = 1.2;
    for (const [x, y, r, d] of [[24, 24, 14, 1], [w - 24, h - 24, 14, 1], [w - 24, 24, 14, -1], [24, h - 24, 14, -1]]) { g.beginPath(); for (let t = 0; t < 30; t++) { const q = t / 29, b = d * q * 7, rr = r * (1 - q * .8); g[t ? 'lineTo' : 'moveTo'](x + Math.cos(b) * rr, y + Math.sin(b) * rr); } g.stroke(); }
    g.restore();
  };
}
function face(g, x, y, r) {
  g.strokeStyle = C.ink; g.lineWidth = r * .045; g.lineCap = 'round';
  for (const m of [-1, 1]) {
    g.beginPath(); g.moveTo(x + m * r * .16, y - r * .30); g.quadraticCurveTo(x + m * r * .38, y - r * .46, x + m * r * .60, y - r * .26); g.stroke();
    g.beginPath(); g.ellipse(x + m * r * .36, y - r * .12, r * .16, r * .09, 0, 0, 7); g.fillStyle = C.white; g.fill(); g.stroke();
    g.beginPath(); g.arc(x + m * r * .36, y - r * .12, r * .065, 0, 7); g.fillStyle = C.ink; g.fill();
    g.beginPath(); g.arc(x + m * r * .5, y + r * .2, r * .15, 0, 7); g.fillStyle = 'rgba(200,70,40,.4)'; g.fill();
  }
  g.beginPath(); g.moveTo(x - r * .1, y - r * .22); g.quadraticCurveTo(x - r * .06, y + r * .1, x - r * .14, y + r * .2); g.quadraticCurveTo(x, y + r * .28, x + r * .12, y + r * .19); g.stroke();
  g.beginPath(); g.moveTo(x - r * .26, y + r * .44); g.quadraticCurveTo(x, y + r * .6, x + r * .26, y + r * .44); g.stroke();
  g.beginPath(); g.moveTo(x - r * .2, y + r * .455); g.quadraticCurveTo(x, y + r * .4, x + r * .2, y + r * .455); g.lineWidth = r * .07; g.strokeStyle = C.red; g.stroke();
}

window.ART = {
  book: { w: 1600, h: 900, jpg: true, draw(g, w, h) {
    // the desk
    g.fillStyle = '#23160f'; g.fillRect(0, 0, w, h);
    for (let i = 0; i < 500; i++) { g.strokeStyle = `rgba(${rnd() < .5 ? '80,50,30' : '8,4,2'},${R(.03, .14)})`; g.lineWidth = R(.5, 3); const y = R(0, h); g.beginPath(); g.moveTo(0, y); g.bezierCurveTo(w * .3, y + R(-12, 12), w * .7, y + R(-12, 12), w, y + R(-5, 5)); g.stroke(); }
    // fade to the flat colour that surrounds the picture on odd-shaped screens
    for (const [x0, y0, x1, y1] of [[0, 0, 60, 0], [w, 0, w - 60, 0], [0, 0, 0, 30], [0, h, 0, h - 30]]) { const q = g.createLinearGradient(x0, y0, x1, y1); q.addColorStop(0, '#23160f'); q.addColorStop(1, 'rgba(35,22,15,0)'); g.fillStyle = q; g.fillRect(0, 0, w, h); }
    // boards and page edges
    g.shadowColor = 'rgba(0,0,0,.8)'; g.shadowBlur = 40; g.shadowOffsetY = 12; g.fillStyle = '#5b2018'; g.beginPath(); g.roundRect(26, 14, w - 52, h - 28, 12); g.fill(); g.shadowColor = 'transparent';
    g.strokeStyle = C.goldDark; g.lineWidth = 2; g.beginPath(); g.roundRect(32, 20, w - 64, h - 40, 8); g.stroke();
    for (let i = 6; i >= 0; i--) { g.fillStyle = i % 2 ? '#cbb585' : '#e2d0a4'; g.fillRect(40 + (6 - i) * 1.6, 26 + (6 - i), w - 80 - (6 - i) * 3.2, h - 52 - (6 - i) * 2); }
    // vellum
    const X = 50, Y = 32, W = w - 100, H = h - 64; g.save(); g.beginPath(); g.rect(X, Y, W, H); g.clip(); g.fillStyle = C.page; g.fillRect(X, Y, W, H);
    g.translate(X, Y); noise(g, W, H, .05, 260, '150,100,40'); noise(g, W, H, .01, 90, '255,248,225'); g.translate(-X, -Y);
    for (const [x0, x1] of [[X, X + 70], [X + W, X + W - 70]]) { const q = g.createLinearGradient(x0, 0, x1, 0); q.addColorStop(0, 'rgba(120,75,30,.35)'); q.addColorStop(1, 'rgba(120,75,30,0)'); g.fillStyle = q; g.fillRect(X, Y, W, H); }
    for (const [y0, y1] of [[Y, Y + 40], [Y + H, Y + H - 40]]) { const q = g.createLinearGradient(0, y0, 0, y1); q.addColorStop(0, 'rgba(120,75,30,.28)'); q.addColorStop(1, 'rgba(120,75,30,0)'); g.fillStyle = q; g.fillRect(X, Y, W, H); }
    const gut = g.createLinearGradient(740, 0, 860, 0); [[0, 0], [.42, .22], [.5, .62], [.58, .22], [1, 0]].forEach(([p, a]) => gut.addColorStop(p, `rgba(60,32,12,${a})`)); g.fillStyle = gut; g.fillRect(740, Y, 120, H);
    // ruled lines of the scribe, very faint
    g.strokeStyle = 'rgba(150,80,60,.16)'; g.lineWidth = .8; for (const x of [846, 1484]) { g.beginPath(); g.moveTo(x, Y); g.lineTo(x, Y + H); g.stroke(); }
    // borders
    vine(g, 70, 846, 748, 846, 17, 46); vine(g, 70, 60, 70, 826, 14, 44);
    vine(g, 836, 846, 1500, 846, 17, 46); vine(g, 824, 58, 824, 832, 13, 44);
    g.restore();
    // frame of the miniature
    const fx = 88, fy = 50, fw = 664, fh = 720, b = 26;
    g.fillStyle = C.ink; g.fillRect(fx - 2, fy - 2, fw + 4, fh + 4); g.fillStyle = gilt(g, fx, fy, fw, fh); g.fillRect(fx, fy, fw, fh);
    const bar = (x, y, len, vert, n) => { for (let i = 0; i < n; i++) { const s = len / n, col = i % 2 ? C.red : C.blue; g.save(); g.translate(x, y); if (vert) { g.rotate(Math.PI / 2); g.translate(0, -b); }
      g.translate(i * s, 0); g.fillStyle = C.ink; g.fillRect(3, 5, s - 6, b - 10); g.fillStyle = col; g.fillRect(4.2, 6.2, s - 8.4, b - 12.4);
      g.strokeStyle = 'rgba(248,240,220,.85)'; g.lineWidth = 1; g.beginPath(); for (let t = 0; t <= 40; t++) { const px = 7 + (s - 14) * t / 40; g[t ? 'lineTo' : 'moveTo'](px, b / 2 + Math.sin(t / 40 * Math.PI * 6) * 3.4); } g.stroke();
      g.fillStyle = C.white; for (let t = 0; t < 6; t++) { g.beginPath(); g.arc(7 + (s - 14) * (t + .5) / 6, b / 2 + (t % 2 ? -3 : 3), 1, 0, 7); g.fill(); } g.restore(); } };
    bar(fx + b, fy, fw - 2 * b, false, 7); bar(fx + b, fy + fh - b, fw - 2 * b, false, 7); bar(fx, fy + b, fh - 2 * b, true, 8); bar(fx + fw - b, fy + b, fh - 2 * b, true, 8);
    for (const [x, y] of [[fx, fy], [fx + fw - b, fy], [fx, fy + fh - b], [fx + fw - b, fy + fh - b]]) { g.fillStyle = C.ink; g.fillRect(x - 6, y - 6, b + 12, b + 12); g.fillStyle = gilt(g, x, y, b, b); g.fillRect(x - 4.5, y - 4.5, b + 9, b + 9); flower(g, x + b / 2, y + b / 2, 13, C.blue); }
    g.fillStyle = C.ink; g.fillRect(fx + b - 1.5, fy + b - 1.5, fw - 2 * b + 3, fh - 2 * b + 3);
  } },
  sky_pine: { w: 612, h: 668, jpg: true, draw: sky('#3a5fae', '#1d3576', 'rgba(222,178,72,.75)', (g, x, y) => fleur(g, x, y, .95)) },
  sky_birch: { w: 612, h: 668, jpg: true, draw: sky('#c1432f', '#8c231f', 'rgba(236,190,90,.72)', (g, x, y, k) => { k ? (star(g, x, y, 10, 4, .3), g.fill()) : (g.beginPath(), g.arc(x, y, 8, 0, 7), g.lineWidth = 2, g.stroke(), g.lineWidth = 1.5); }) },
  sky_oak: { w: 612, h: 668, jpg: true, draw: sky('#efcf7a', '#c9952f', 'rgba(130,80,20,.55)', (g, x, y) => { for (let i = 0; i < 4; i++) { const a = i * 1.5708; g.beginPath(); g.arc(x + Math.cos(a) * 5, y + Math.sin(a) * 5, 4.6, 0, 7); g.stroke(); } }) },
  sky_willow: { w: 612, h: 668, jpg: true, draw: sky('#4f8f8c', '#205058', 'rgba(228,205,120,.7)', (g, x, y) => { g.lineWidth = 2; for (let i = -1; i < 2; i++) { g.beginPath(); g.moveTo(x - 11, y + i * 6); g.quadraticCurveTo(x - 5.5, y + i * 6 - 6, x, y + i * 6); g.quadraticCurveTo(x + 5.5, y + i * 6 + 6, x + 11, y + i * 6); g.stroke(); } g.lineWidth = 1.5; }) },
  sky_yew: { w: 612, h: 668, jpg: true, draw: sky('#8a4466', '#3f1b3e', 'rgba(226,182,84,.7)', (g, x, y) => { star(g, x, y, 11, 6, .5); g.fill(); }) },
  sky_forest: { w: 612, h: 668, jpg: true, draw(g, w, h) {
    const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, '#14235a'); q.addColorStop(.55, '#3a5fae'); q.addColorStop(.8, '#e6c98a'); g.fillStyle = q; g.fillRect(0, 0, w, h);
    for (let i = 0; i < 90; i++) { const y = R(10, h * .62); star(g, R(0, w), y, R(3, 9), 6, .45); g.fillStyle = `rgba(247,220,138,${.95 - y / h})`; g.fill(); }
    noise(g, w, h, .02, 40, '0,0,0');
  } },
  sun_rays: { w: 150, h: 150, draw(g, w) { const c = w / 2; for (let i = 0; i < 16; i++) { g.save(); g.translate(c, c); g.rotate(i * Math.PI / 8); g.beginPath(); if (i % 2) { g.moveTo(-8, -40); g.lineTo(0, -72); g.lineTo(8, -40); } else { g.moveTo(-7, -38); g.bezierCurveTo(-13, -52, 6, -54, -2, -70); g.bezierCurveTo(16, -58, 4, -50, 8, -38); } g.fillStyle = i % 2 ? '#f3cf66' : '#e0842e'; g.fill(); g.strokeStyle = C.ink; g.lineWidth = 1.6; g.lineJoin = 'round'; g.stroke(); g.restore(); } } },
  sun_face: { w: 150, h: 150, draw(g, w) { const c = w / 2; g.beginPath(); g.arc(c, c, 42, 0, 7); g.fillStyle = gilt(g, c - 42, c - 42, 84, 84); g.fill(); g.lineWidth = 2.2; g.strokeStyle = C.ink; g.stroke(); g.beginPath(); g.arc(c, c, 38, 0, 7); g.lineWidth = .8; g.stroke(); face(g, c, c, 36); } },
  btn_gold: { w: 80, h: 48, draw: (g, w, h) => spriteBox(g, w, h, (() => { const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, '#fae7a6'); q.addColorStop(.5, '#e6bd55'); q.addColorStop(1, '#cf9a35'); return q; })(), '#a8302a') },
  btn_dim: { w: 80, h: 48, draw: (g, w, h) => { g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 5); g.fillStyle = 'rgba(200,175,125,.55)'; g.fill(); g.strokeStyle = 'rgba(70,45,25,.65)'; g.lineWidth = 1.4; g.stroke(); } },
  plate: { w: 80, h: 48, draw: (g, w, h) => { g.fillStyle = 'rgba(250,240,212,.5)'; g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 4); g.fill(); g.strokeStyle = 'rgba(70,40,20,.55)'; g.lineWidth = 1; g.stroke(); } },
  leaf_page: { w: 120, h: 120, draw: (g, w, h) => { g.fillStyle = C.ink; g.fillRect(0, 0, w, h); g.fillStyle = gilt(g, 0, 0, w, h); g.fillRect(2, 2, w - 4, h - 4); g.fillStyle = C.ink; g.fillRect(9, 9, w - 18, h - 18); g.fillStyle = C.blue; g.fillRect(10, 10, w - 20, h - 20); g.fillStyle = C.ink; g.fillRect(17, 17, w - 34, h - 34); g.fillStyle = '#f0e2be'; g.fillRect(18.5, 18.5, w - 37, h - 37); } },
  initial_blue: { w: 80, h: 80, draw: initial(C.blue) },
  initial_red: { w: 80, h: 80, draw: initial(C.red) },
  ribbon: { w: 80, h: 56, draw(g, w, h) { g.beginPath(); g.moveTo(1.5, 2); g.lineTo(w - 2, 2); g.lineTo(w - 14, h / 2); g.lineTo(w - 2, h - 2); g.lineTo(1.5, h - 2); g.closePath(); const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, '#fff'); q.addColorStop(1, '#c8c0b4'); g.fillStyle = q; g.fill(); g.lineWidth = 1.6; g.strokeStyle = C.ink; g.stroke(); g.setLineDash([4, 3]); g.lineWidth = 1; g.strokeStyle = 'rgba(255,235,170,.9)'; for (const y of [7, h - 7]) { g.beginPath(); g.moveTo(4, y); g.lineTo(w - 12, y); g.stroke(); } } },
  icon_trunk: { w: 64, h: 64, draw(g) { g.strokeStyle = C.ink; g.lineWidth = 2; g.beginPath(); g.ellipse(32, 32, 27, 25, 0, 0, 7); g.fillStyle = '#7a4326'; g.fill(); g.stroke(); g.beginPath(); g.ellipse(32, 32, 22.5, 20.5, 0, 0, 7); g.fillStyle = '#e2b878'; g.fill(); g.lineWidth = 1.2; g.stroke(); for (const r of [17, 12, 7.5, 3.4]) { g.beginPath(); g.ellipse(31.5, 32, r, r * .9, .3, 0, 7); g.strokeStyle = '#8a5528'; g.stroke(); } } },
  icon_branch: { w: 64, h: 64, draw(g) { g.translate(2, 7); g.scale(.86, .86); const s = (c, w) => { g.strokeStyle = c; g.lineCap = 'round'; for (const [a, k] of [[[6, 52, 24, 46, 40, 34, 58, 12], 7], [[27, 43, 26, 30, 22, 22, 18, 14], 4.5], [[40, 32, 48, 34, 53, 35, 58, 40], 4]]) { g.lineWidth = k + w; g.beginPath(); g.moveTo(a[0], a[1]); g.bezierCurveTo(...a.slice(2)); g.stroke(); } }; s(C.ink, 3); s('#a2623a', 0); leaf(g, 18, 14, -2.2, .9, C.green); leaf(g, 57, 12, -.9, .75, C.green); leaf(g, 56, 40, .8, .75, C.gold); } },
  icon_leaf: { w: 64, h: 64, draw(g) { g.save(); g.translate(8, 56); g.rotate(-.785); g.beginPath(); g.moveTo(8, 0); g.bezierCurveTo(18, -24, 46, -20, 66, 0); g.bezierCurveTo(46, 20, 18, 24, 8, 0); g.fillStyle = '#4f8a3c'; g.fill(); g.strokeStyle = C.ink; g.lineWidth = 2; g.stroke(); g.beginPath(); g.moveTo(-4, 0); g.lineTo(58, 0); g.stroke(); g.strokeStyle = '#d9e6a0'; g.lineWidth = 1.3; for (let i = 0; i < 5; i++) for (const m of [-1, 1]) { g.beginPath(); g.moveTo(14 + i * 9, 0); g.lineTo(22 + i * 9, m * (10 - Math.abs(i - 1.5) * 1.6)); g.stroke(); } g.restore(); } },
  mote: { w: 24, h: 24, draw(g) { star(g, 12, 12, 11, 4, .32); g.fillStyle = '#f7dc8a'; g.fill(); g.strokeStyle = C.goldDark; g.lineWidth = 1; g.stroke(); } },
  snail: { w: 96, h: 64, draw(g) { g.lineJoin = 'round'; g.strokeStyle = C.ink; g.lineWidth = 2;
    g.beginPath(); g.moveTo(4, 59); g.bezierCurveTo(16, 50, 26, 50, 48, 50); g.bezierCurveTo(62, 50, 64, 40, 68, 30); g.bezierCurveTo(71, 22, 82, 22, 85, 29); g.bezierCurveTo(88, 37, 82, 44, 79, 50); g.bezierCurveTo(77, 57, 72, 60, 64, 60); g.lineTo(4, 60.5); g.closePath(); g.fillStyle = '#d9b98a'; g.fill(); g.stroke();
    for (const [x, y] of [[74, 6], [90, 9]]) { g.beginPath(); g.moveTo(77 + (x - 77) * .1, 25); g.quadraticCurveTo(x - 1, 17, x, y); g.stroke(); g.beginPath(); g.arc(x, y, 2.6, 0, 7); g.fillStyle = C.ink; g.fill(); }
    g.beginPath(); g.arc(79, 32, 1.8, 0, 7); g.fillStyle = C.ink; g.fill(); g.beginPath(); g.arc(80, 37, 4, .3, 1.7); g.lineWidth = 1.2; g.stroke(); g.lineWidth = 2;
    g.beginPath(); g.arc(37, 30, 24, 0, 7); g.fillStyle = C.blue; g.fill(); g.stroke();
    g.lineCap = 'round'; for (const [c, k] of [[C.ink, 8], [C.gold, 5]]) { g.strokeStyle = c; g.lineWidth = k; g.beginPath(); for (let t = 0; t <= 80; t++) { const q = t / 80, a = 1.4 + q * 13, r = 18.5 * (1 - q); g[t ? 'lineTo' : 'moveTo'](37 + Math.cos(a) * r, 30 + Math.sin(a) * r); } g.stroke(); }
  } },
};
