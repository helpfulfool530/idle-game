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

// The open book on its desk. What is written or painted on the vellum is drawn by inner.
function onVellum(g, w, h, inner) {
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
  inner(X, Y, W, H);
  g.restore();
}
function gutter(g, Y, H) {
  const gut = g.createLinearGradient(740, 0, 860, 0); [[0, 0], [.42, .22], [.5, .62], [.58, .22], [1, 0]].forEach(([p, a]) => gut.addColorStop(p, `rgba(60,32,12,${a})`)); g.fillStyle = gut; g.fillRect(740, Y, 120, H);
}
// A gilded frame with painted bars and flowers at its corners. nx and ny are how many bars run along each side.
function frame(g, fx, fy, fw, fh, b, nx, ny) {
  g.fillStyle = C.ink; g.fillRect(fx - 2, fy - 2, fw + 4, fh + 4); g.fillStyle = gilt(g, fx, fy, fw, fh); g.fillRect(fx, fy, fw, fh);
  const bar = (x, y, len, vert, n) => { for (let i = 0; i < n; i++) { const s = len / n, col = i % 2 ? C.red : C.blue; g.save(); g.translate(x, y); if (vert) { g.rotate(Math.PI / 2); g.translate(0, -b); }
    g.translate(i * s, 0); g.fillStyle = C.ink; g.fillRect(3, 5, s - 6, b - 10); g.fillStyle = col; g.fillRect(4.2, 6.2, s - 8.4, b - 12.4);
    g.strokeStyle = 'rgba(248,240,220,.85)'; g.lineWidth = 1; g.beginPath(); for (let t = 0; t <= 40; t++) { const px = 7 + (s - 14) * t / 40; g[t ? 'lineTo' : 'moveTo'](px, b / 2 + Math.sin(t / 40 * Math.PI * 6) * 3.4); } g.stroke();
    g.fillStyle = C.white; for (let t = 0; t < 6; t++) { g.beginPath(); g.arc(7 + (s - 14) * (t + .5) / 6, b / 2 + (t % 2 ? -3 : 3), 1, 0, 7); g.fill(); } g.restore(); } };
  bar(fx + b, fy, fw - 2 * b, false, nx); bar(fx + b, fy + fh - b, fw - 2 * b, false, nx); bar(fx, fy + b, fh - 2 * b, true, ny); bar(fx + fw - b, fy + b, fh - 2 * b, true, ny);
  for (const [x, y] of [[fx, fy], [fx + fw - b, fy], [fx, fy + fh - b], [fx + fw - b, fy + fh - b]]) { g.fillStyle = C.ink; g.fillRect(x - 6, y - 6, b + 12, b + 12); g.fillStyle = gilt(g, x, y, b, b); g.fillRect(x - 4.5, y - 4.5, b + 9, b + 9); flower(g, x + b / 2, y + b / 2, 13, C.blue); }
  g.fillStyle = C.ink; g.fillRect(fx + b - 1.5, fy + b - 1.5, fw - 2 * b + 3, fh - 2 * b + 3);
}

window.ART = {
  // One picture on the left, writing on the right.
  book: { w: 1600, h: 900, jpg: true, draw(g, w, h) {
    onVellum(g, w, h, (X, Y, W, H) => {
      gutter(g, Y, H);
      // ruled lines of the scribe, very faint
      g.strokeStyle = 'rgba(150,80,60,.16)'; g.lineWidth = .8; for (const x of [846, 1484]) { g.beginPath(); g.moveTo(x, Y); g.lineTo(x, Y + H); g.stroke(); }
      // borders
      vine(g, 70, 846, 748, 846, 17, 46); vine(g, 70, 60, 70, 826, 14, 44);
      vine(g, 836, 846, 1500, 846, 17, 46); vine(g, 824, 58, 824, 832, 13, 44);
    });
    frame(g, 88, 50, 664, 720, 26, 7, 8);
  } },
  // Writing on both pages.
  book_plain: { w: 1600, h: 900, jpg: true, draw(g, w, h) {
    onVellum(g, w, h, (X, Y, W, H) => {
      gutter(g, Y, H);
      vine(g, 70, 846, 748, 846, 17, 46); vine(g, 70, 60, 70, 826, 14, 44);
      vine(g, 836, 846, 1500, 846, 17, 46); vine(g, 1530, 60, 1530, 826, 14, 44);
    });
  } },
  // One wide picture across the whole leaf.
  book_wide: { w: 1600, h: 900, jpg: true, draw(g, w, h) {
    onVellum(g, w, h, () => {});
    frame(g, 64, 94, 1472, 546, 22, 15, 5);
  } },
  // A shaft of light, a table of water in the earth, black soil, and the shade under a tree.
  ray: { w: 48, h: 128, draw(g, w, h) {
    const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, 'rgba(255,232,150,.95)'); q.addColorStop(.75, 'rgba(255,226,140,.55)'); q.addColorStop(1, 'rgba(255,226,140,0)'); g.fillStyle = q; g.fillRect(0, 0, w, h);
    g.globalCompositeOperation = 'destination-in'; const e = g.createLinearGradient(0, 0, w, 0); [[0, 0], [.3, .8], [.5, 1], [.7, .8], [1, 0]].forEach(([p, a]) => e.addColorStop(p, `rgba(0,0,0,${a})`)); g.fillStyle = e; g.fillRect(0, 0, w, h);
  } },
  water: { w: 208, h: 128, draw(g, w, h) {
    g.beginPath(); g.moveTo(0, h); g.lineTo(0, 9); for (let x = 0; x <= w; x += 4) g.lineTo(x, 8 + 3.4 * Math.sin(x / w * Math.PI * 6)); g.lineTo(w, h); g.closePath();
    const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, 'rgba(86,150,214,.82)'); q.addColorStop(1, 'rgba(38,84,160,.72)'); g.fillStyle = q; g.fill();
    g.lineWidth = 2; g.strokeStyle = 'rgba(214,236,250,.85)'; for (const dy of [0, 12, 30]) { g.globalAlpha = 1 - dy / 40; g.beginPath(); for (let x = 0; x <= w; x += 4) g[x ? 'lineTo' : 'moveTo'](x, 8 + dy + 3.4 * Math.sin((x / w * 6 + dy * .05) * Math.PI)); g.stroke(); }
  } },
  humus: { w: 208, h: 72, draw(g, w, h) {
    const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, 'rgba(22,13,8,.95)'); q.addColorStop(.6, 'rgba(22,13,8,.7)'); q.addColorStop(1, 'rgba(22,13,8,0)'); g.fillStyle = q; g.fillRect(0, 0, w, h);
  } },
  shade: { w: 160, h: 32, draw(g, w, h) { g.translate(w / 2, h / 2); g.scale(1, h / w); const q = g.createRadialGradient(0, 0, 4, 0, 0, w / 2); q.addColorStop(0, 'rgba(20,28,12,.7)'); q.addColorStop(.6, 'rgba(20,28,12,.35)'); q.addColorStop(1, 'rgba(20,28,12,0)'); g.fillStyle = q; g.fillRect(-w / 2, -w / 2, w, w); } },
  // Grass and snow to stand before the foot of a trunk.
  ...Object.fromEntries([['tuft', ['#3c6a34', '#5c8a3e', '#2c5030']], ['tuft_snow', ['#eef3f7', '#d5e0ea', '#b4c6d8']]].map(([name, cols]) => [name, { w: 120, h: 28, draw(g, w, h) {
    for (let i = 0; i < 74; i++) { const x = 8 + (w - 16) * i / 73 + R(-2, 2), k = 1 - Math.abs(x / w - .5) * 1.7, l = 7 + 13 * k * R(.6, 1.1), c = cols[i % 3]; g.beginPath(); g.moveTo(x - 1.8, h); g.quadraticCurveTo(x - .6, h - l * .6, x + R(-4, 4), h - l); g.quadraticCurveTo(x + 1.2, h - l * .5, x + 1.8, h); g.fillStyle = c; g.fill(); g.lineWidth = .6; g.strokeStyle = 'rgba(30,30,20,.55)'; g.stroke(); }
  } }])),
  // Cards to choose from.
  card: { w: 120, h: 120, draw(g, w, h) {
    g.fillStyle = C.ink; g.beginPath(); g.roundRect(0, 0, w, h, 9); g.fill(); g.fillStyle = gilt(g, 0, 0, w, h); g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 8); g.fill();
    g.fillStyle = C.ink; g.beginPath(); g.roundRect(8, 8, w - 16, h - 16, 4); g.fill(); g.fillStyle = '#f3e6c4'; g.beginPath(); g.roundRect(9.5, 9.5, w - 19, h - 19, 3); g.fill();
  } },
  card_back: { w: 260, h: 412, jpg: true, draw(g, w, h) {
    g.fillStyle = C.ink; g.beginPath(); g.roundRect(0, 0, w, h, 9); g.fill(); g.fillStyle = gilt(g, 0, 0, w, h); g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 8); g.fill();
    g.save(); g.beginPath(); g.roundRect(9, 9, w - 18, h - 18, 4); g.clip(); sky('#7a2a24', '#4a1512', 'rgba(222,178,72,.5)', (g, x, y) => fleur(g, x, y, .9))(g, w, h); g.restore();
    g.strokeStyle = C.ink; g.lineWidth = 1.5; g.beginPath(); g.roundRect(9, 9, w - 18, h - 18, 4); g.stroke();
    g.beginPath(); g.arc(w / 2, h / 2, 52, 0, 7); g.fillStyle = gilt(g, w / 2 - 52, h / 2 - 52, 104, 104); g.fill(); g.stroke(); g.beginPath(); g.arc(w / 2, h / 2, 44, 0, 7); g.fillStyle = C.blueDark; g.fill(); g.stroke();
    for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4; leaf(g, w / 2 + Math.cos(a) * 8, h / 2 + Math.sin(a) * 8, a, 1.7, i % 2 ? C.gold : C.green); } bezant(g, w / 2, h / 2, 8);
  } },
  badge: { w: 56, h: 56, draw(g) { g.beginPath(); g.arc(28, 28, 25, 0, 7); g.fillStyle = '#f3e6c4'; g.fill(); g.lineWidth = 2; g.strokeStyle = C.ink; g.stroke(); } },
  badge_gold: { w: 56, h: 56, draw(g) { g.beginPath(); g.arc(28, 28, 25, 0, 7); g.fillStyle = gilt(g, 3, 3, 50, 50); g.fill(); g.lineWidth = 2; g.strokeStyle = C.ink; g.stroke(); g.beginPath(); g.arc(28, 28, 20.5, 0, 7); g.fillStyle = '#fbf0d2'; g.fill(); g.lineWidth = 1; g.stroke(); } },
  halo: { w: 80, h: 80, draw(g) { const q = g.createRadialGradient(40, 40, 3, 40, 40, 40); q.addColorStop(0, 'rgba(255,236,160,.9)'); q.addColorStop(.35, 'rgba(255,220,120,.42)'); q.addColorStop(1, 'rgba(255,215,110,0)'); g.fillStyle = q; g.fillRect(0, 0, 80, 80); } },
  sun_rays: { w: 150, h: 150, draw(g, w) { const c = w / 2; for (let i = 0; i < 16; i++) { g.save(); g.translate(c, c); g.rotate(i * Math.PI / 8); g.beginPath(); if (i % 2) { g.moveTo(-8, -40); g.lineTo(0, -72); g.lineTo(8, -40); } else { g.moveTo(-7, -38); g.bezierCurveTo(-13, -52, 6, -54, -2, -70); g.bezierCurveTo(16, -58, 4, -50, 8, -38); } g.fillStyle = i % 2 ? '#f3cf66' : '#e0842e'; g.fill(); g.strokeStyle = C.ink; g.lineWidth = 1.6; g.lineJoin = 'round'; g.stroke(); g.restore(); } } },
  sun_face: { w: 150, h: 150, draw(g, w) { const c = w / 2; g.beginPath(); g.arc(c, c, 42, 0, 7); g.fillStyle = gilt(g, c - 42, c - 42, 84, 84); g.fill(); g.lineWidth = 2.2; g.strokeStyle = C.ink; g.stroke(); g.beginPath(); g.arc(c, c, 38, 0, 7); g.lineWidth = .8; g.stroke(); face(g, c, c, 36); } },
  btn_gold: { w: 80, h: 48, draw: (g, w, h) => spriteBox(g, w, h, (() => { const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, '#fae7a6'); q.addColorStop(.5, '#e6bd55'); q.addColorStop(1, '#cf9a35'); return q; })(), '#a8302a') },
  btn_dim: { w: 80, h: 48, draw: (g, w, h) => { g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 5); g.fillStyle = 'rgba(200,175,125,.55)'; g.fill(); g.strokeStyle = 'rgba(70,45,25,.65)'; g.lineWidth = 1.4; g.stroke(); } },
  plate: { w: 80, h: 48, draw: (g, w, h) => { g.fillStyle = 'rgba(250,240,212,.5)'; g.beginPath(); g.roundRect(2, 2, w - 4, h - 4, 4); g.fill(); g.strokeStyle = 'rgba(70,40,20,.55)'; g.lineWidth = 1; g.stroke(); } },
  leaf_page: { w: 120, h: 120, draw: (g, w, h) => { g.fillStyle = C.ink; g.fillRect(0, 0, w, h); g.fillStyle = gilt(g, 0, 0, w, h); g.fillRect(2, 2, w - 4, h - 4); g.fillStyle = C.ink; g.fillRect(9, 9, w - 18, h - 18); g.fillStyle = C.blue; g.fillRect(10, 10, w - 20, h - 20); g.fillStyle = C.ink; g.fillRect(17, 17, w - 34, h - 34); g.fillStyle = '#f0e2be'; g.fillRect(18.5, 18.5, w - 37, h - 37); } },
  initial_blue: { w: 80, h: 80, draw: initial(C.blue) },
  ribbon: { w: 80, h: 56, draw(g, w, h) { g.beginPath(); g.moveTo(1.5, 2); g.lineTo(w - 2, 2); g.lineTo(w - 14, h / 2); g.lineTo(w - 2, h - 2); g.lineTo(1.5, h - 2); g.closePath(); const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, '#fff'); q.addColorStop(1, '#c8c0b4'); g.fillStyle = q; g.fill(); g.lineWidth = 1.6; g.strokeStyle = C.ink; g.stroke(); g.setLineDash([4, 3]); g.lineWidth = 1; g.strokeStyle = 'rgba(255,235,170,.9)'; for (const y of [7, h - 7]) { g.beginPath(); g.moveTo(4, y); g.lineTo(w - 12, y); g.stroke(); } } },
  icon_trunk: { w: 64, h: 64, draw(g) { g.strokeStyle = C.ink; g.lineWidth = 2; g.beginPath(); g.ellipse(32, 32, 27, 25, 0, 0, 7); g.fillStyle = '#7a4326'; g.fill(); g.stroke(); g.beginPath(); g.ellipse(32, 32, 22.5, 20.5, 0, 0, 7); g.fillStyle = '#e2b878'; g.fill(); g.lineWidth = 1.2; g.stroke(); for (const r of [17, 12, 7.5, 3.4]) { g.beginPath(); g.ellipse(31.5, 32, r, r * .9, .3, 0, 7); g.strokeStyle = '#8a5528'; g.stroke(); } } },
  icon_branch: { w: 64, h: 64, draw(g) { g.translate(2, 7); g.scale(.86, .86); const s = (c, w) => { g.strokeStyle = c; g.lineCap = 'round'; for (const [a, k] of [[[6, 52, 24, 46, 40, 34, 58, 12], 7], [[27, 43, 26, 30, 22, 22, 18, 14], 4.5], [[40, 32, 48, 34, 53, 35, 58, 40], 4]]) { g.lineWidth = k + w; g.beginPath(); g.moveTo(a[0], a[1]); g.bezierCurveTo(...a.slice(2)); g.stroke(); } }; s(C.ink, 3); s('#a2623a', 0); leaf(g, 18, 14, -2.2, .9, C.green); leaf(g, 57, 12, -.9, .75, C.green); leaf(g, 56, 40, .8, .75, C.gold); } },
  icon_leaf: { w: 64, h: 64, draw(g) { g.save(); g.translate(8, 56); g.rotate(-.785); g.beginPath(); g.moveTo(8, 0); g.bezierCurveTo(18, -24, 46, -20, 66, 0); g.bezierCurveTo(46, 20, 18, 24, 8, 0); g.fillStyle = '#4f8a3c'; g.fill(); g.strokeStyle = C.ink; g.lineWidth = 2; g.stroke(); g.beginPath(); g.moveTo(-4, 0); g.lineTo(58, 0); g.stroke(); g.strokeStyle = '#d9e6a0'; g.lineWidth = 1.3; for (let i = 0; i < 5; i++) for (const m of [-1, 1]) { g.beginPath(); g.moveTo(14 + i * 9, 0); g.lineTo(22 + i * 9, m * (10 - Math.abs(i - 1.5) * 1.6)); g.stroke(); } g.restore(); } },
  mote: { w: 24, h: 24, draw(g) { star(g, 12, 12, 11, 4, .32); g.fillStyle = '#f7dc8a'; g.fill(); g.strokeStyle = C.goldDark; g.lineWidth = 1; g.stroke(); } },
  icon_root: { w: 64, h: 64, draw(g) { g.lineCap = 'round'; const paths = [[32, 6, 31, 24, 34, 40, 32, 59], [31, 16, 26, 30, 18, 34, 9, 48], [33, 16, 38, 30, 46, 34, 55, 46], [31, 26, 26, 38, 22, 46, 21, 57], [33, 26, 38, 38, 42, 46, 44, 57]]; for (const [c, w] of [[C.ink, 3], ['#c08a55', 0]]) { g.strokeStyle = c; paths.forEach((a, i) => { g.lineWidth = (i ? 4 : 7) + w; g.beginPath(); g.moveTo(a[0], a[1]); g.bezierCurveTo(...a.slice(2)); g.stroke(); }); } g.strokeStyle = C.green; g.lineWidth = 4; g.beginPath(); g.moveTo(12, 8); g.lineTo(52, 8); g.stroke(); } },
  // What each kind bears.
  glow: { w: 100, h: 100, draw(g) { const q = g.createRadialGradient(50, 50, 8, 50, 50, 50); q.addColorStop(0, 'rgba(255,150,50,.95)'); q.addColorStop(.4, 'rgba(235,95,35,.6)'); q.addColorStop(1, 'rgba(225,80,30,0)'); g.fillStyle = q; g.fillRect(0, 0, 100, 100); } },
  drop: { w: 20, h: 20, draw(g) { const q = g.createRadialGradient(8, 7, 1, 10, 10, 8); q.addColorStop(0, '#d8f0ff'); q.addColorStop(.45, '#5fb0f0'); q.addColorStop(1, '#2c74c4'); g.beginPath(); g.arc(10, 10, 7.6, 0, 7); g.fillStyle = q; g.fill(); g.strokeStyle = '#12305e'; g.lineWidth = 1.5; g.stroke(); } },
  pip_full: { w: 28, h: 28, draw(g) { g.beginPath(); g.arc(14, 14, 11.5, 0, 7); g.fillStyle = gilt(g, 2, 2, 24, 24); g.fill(); g.strokeStyle = C.ink; g.lineWidth = 1.8; g.stroke(); g.beginPath(); g.arc(14, 14, 5, 0, 7); g.fillStyle = C.red; g.fill(); g.lineWidth = 1; g.stroke(); } },
  pip_empty: { w: 28, h: 28, draw(g) { g.beginPath(); g.arc(14, 14, 10.5, 0, 7); g.fillStyle = 'rgba(200,175,125,.5)'; g.fill(); g.strokeStyle = 'rgba(70,45,25,.7)'; g.lineWidth = 1.4; g.stroke(); } },
  cloud: { w: 190, h: 92, draw(g) { // curled in the manner of the painters
    const puffs = [[44, 58, 26], [78, 40, 32], [118, 42, 30], [150, 60, 24], [96, 62, 28]]; g.fillStyle = C.ink; puffs.forEach(([x, y, r]) => { g.beginPath(); g.arc(x, y, r + 2.2, 0, 7); g.fill(); }); g.fillRect(40, 60, 114, 28); g.fillStyle = '#e4e8ee'; puffs.forEach(([x, y, r]) => { g.beginPath(); g.arc(x, y, r, 0, 7); g.fill(); }); g.fillRect(40, 58, 114, 27);
    g.strokeStyle = '#5f7fb0'; g.lineWidth = 2.6; g.lineCap = 'round'; puffs.forEach(([x, y, r], i) => { g.beginPath(); for (let t = 0; t <= 30; t++) { const q = t / 30, a = 3.4 + q * 6 * (i % 2 ? 1 : 1), rr = r * .72 * (1 - q * .85); g[t ? 'lineTo' : 'moveTo'](x + Math.cos(a) * rr, y + Math.sin(a) * rr); } g.stroke(); }); } },
  // A slice through a leaf, labelled, for the Lessons page.
  sky_lessons: { w: 612, h: 668, jpg: true, draw(g, w, h) {
    sky('#3a5fae', '#1d3576', 'rgba(222,178,72,.35)', (g, x, y) => { g.beginPath(); g.arc(x, y, 2, 0, 7); g.fill(); })(g, w, h);
    const ink = (lw = 1.6) => { g.strokeStyle = C.ink; g.lineWidth = lw; };
    const cell = (x, y, cw, ch, fill, r = 8) => { g.beginPath(); g.roundRect(x, y, cw, ch, r); g.fillStyle = fill; g.fill(); ink(); g.stroke(); };
    const label = (t, x, y, size = 23, col = C.ink, align = 'center') => { g.font = `${size}px Fell`; g.textAlign = align; g.textBaseline = 'middle'; g.fillStyle = col; g.fillText(t, x, y); };
    const plaque = (t, x, y) => { g.font = '23px Fell'; const bw = g.measureText(t).width + 26; g.beginPath(); g.roundRect(x - bw / 2, y - 17, bw, 34, 4); g.fillStyle = '#f0e2be'; g.fill(); ink(1.4); g.stroke(); label(t, x, y); };
    const arrow = (pts, col, lw) => { for (const [c, k] of [[C.ink, lw + 3], [col, lw]]) { g.strokeStyle = c; g.fillStyle = c; g.lineWidth = k; g.lineCap = 'butt'; g.lineJoin = 'round'; g.beginPath(); g.moveTo(pts[0], pts[1]); g.bezierCurveTo(...pts.slice(2)); g.stroke(); const [x2, y2, x, y] = pts.slice(4), a = Math.atan2(y - y2, x - x2), e = k === lw ? 0 : 2.2; g.save(); g.translate(x, y); g.rotate(a); g.beginPath(); g.moveTo(17 + e * 1.6, 0); g.lineTo(-2 - e, -11 - e); g.lineTo(-2 - e, 11 + e); g.closePath(); g.fill(); g.restore(); } };
    const top = 196, bot = 520;
    g.fillStyle = '#dfe9bf'; g.fillRect(0, top, w, bot - top);
    // waxy skin and upper cells
    g.fillStyle = '#f4e6a8'; g.fillRect(0, top - 9, w, 11); ink(2); g.strokeRect(-3, top - 9, w + 6, 11);
    for (let i = 0; i < 9; i++) cell(i * 69 - 4, top + 2, 68, 30, '#eef0cf');
    const plast = (x, y, a) => { g.save(); g.translate(x, y); g.rotate(a); g.beginPath(); g.ellipse(0, 0, 9.5, 6.2, 0, 0, 7); g.fillStyle = '#3f7f36'; g.fill(); ink(1); g.stroke(); g.strokeStyle = '#a9cf6a'; g.lineWidth = 1; for (const k of [-2, 1.6]) { g.beginPath(); g.moveTo(-6, k); g.lineTo(6, k); g.stroke(); } g.restore(); };
    for (let i = 0; i < 15; i++) { cell(i * 41 - 1, top + 35, 38, 116, '#b9d68a', 14); for (let k = 0; k < 5; k++) { plast(i * 41 + 9 + R(-1, 1), top + 52 + k * 20, 1.4); plast(i * 41 + 28 + R(-1, 1), top + 56 + k * 20, 1.7); } }
    // spongy cells with air between
    for (const [x, y, r] of [[34, 385, 28], [92, 372, 24], [70, 432, 26], [140, 415, 25], [24, 460, 22], [452, 378, 26], [512, 370, 24], [574, 384, 27], [488, 426, 25], [548, 436, 26], [596, 452, 20], [196, 372, 20], [404, 432, 22]]) { g.beginPath(); g.ellipse(x, y, r, r * .85, R(-.5, .5), 0, 7); g.fillStyle = '#c4dc96'; g.fill(); ink(); g.stroke(); for (let k = 0; k < 4; k++) plast(x + Math.cos(k * 1.6 + x) * r * .55, y + Math.sin(k * 1.6 + x) * r * .45, k); }
    // the vein
    g.beginPath(); g.ellipse(300, 404, 74, 50, 0, 0, 7); g.fillStyle = '#e9d9a8'; g.fill(); ink(2); g.stroke();
    for (const [x, y, r] of [[262, 386, 12], [288, 380, 14], [317, 381, 13], [342, 388, 11]]) { g.beginPath(); g.arc(x, y, r, 0, 7); g.fillStyle = '#7fb1dd'; g.fill(); ink(); g.stroke(); }
    for (const [x, y, r] of [[266, 420, 9], [288, 427, 10], [311, 427, 9], [333, 420, 9]]) { g.beginPath(); g.arc(x, y, r, 0, 7); g.fillStyle = '#e2a83c'; g.fill(); ink(); g.stroke(); }
    // lower cells and the pore
    for (const [x, cw] of [[-4, 62], [59, 62], [122, 38], [246, 60], [307, 60], [368, 60], [429, 62], [492, 62], [555, 62]]) cell(x, bot - 32, cw, 30, '#eef0cf');
    g.fillStyle = '#4a6db3'; g.beginPath(); g.moveTo(184, bot - 34); g.lineTo(220, bot - 34); g.lineTo(222, bot + 3); g.lineTo(182, bot + 3); g.fill();
    for (const m of [-1, 1]) { g.save(); g.translate(202 + m * 26, bot - 17); g.beginPath(); g.moveTo(-m * 12, -13); g.quadraticCurveTo(-m * 2, 0, -m * 12, 13); g.bezierCurveTo(m * 4, 22, m * 17, 14, m * 17, 0); g.bezierCurveTo(m * 17, -14, m * 4, -22, -m * 12, -13); g.fillStyle = '#9cc56a'; g.fill(); ink(2); g.stroke(); plast(m * 6, -5, 0); plast(m * 6, 6, 0); g.restore(); }
    // what comes and goes
    for (const x of [92, 190, 470, 552]) arrow([x - 26, 62, x - 18, 90, x - 6, 130, x + 2, 168], '#f3cf66', 9);
    arrow([116, 634, 150, 610, 192, 590, 197, 528], '#cfd8e6', 8); arrow([197, 480, 195, 440, 184, 380, 170, 352], '#cfd8e6', 7);
    arrow([213, 480, 214, 530, 226, 570, 268, 590], '#d9604c', 8);
    arrow([440, 356, 420, 358, 400, 364, 372, 378], '#7fb1dd', 8); arrow([326, 432, 340, 452, 360, 458, 388, 460], '#e2a83c', 7);
    plaque('Sunlight', 330, 70); plaque('Carbon dioxide in', 104, 640); plaque('Oxygen and water vapour out', 448, 612);
    plaque('Water from the roots', 492, 364); plaque('Sugar to the tree', 498, 462);
    plaque('Chloroplasts', 306, 290); plaque('Vein', 300, 404); plaque('Pore', 120, 552);
  } },
};
