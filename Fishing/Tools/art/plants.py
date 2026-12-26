#!/usr/bin/env python3
"""Paints the leaves that the game's own plants wear: fir boughs, a fern, grass and sedge. Reeds, water weed and lily pads: cutouts.py.

    python3 Tools/art/plants.py Assets/Resources/Art

Needs PIL and numpy. Each picture is a PNG with its shape in alpha, saved as <name>.bytes so that Unity leaves it alone.
Colours spread past the edges of the shape, so that small copies of the picture get no dark rims.
"""
import io, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw

S = 2  # painted at twice the size


def canvas(w, h):
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def soft(a, r):
    """Two box blurs, on numbers of any size."""
    for axis in (0, 1, 0, 1):
        p = np.pad(a, [(r + 1, r) if i == axis else (0, 0) for i in range(a.ndim)])
        c = np.cumsum(p, axis, dtype=np.float64)
        n = a.shape[axis]
        a = ((np.take(c, range(2 * r + 1, 2 * r + 1 + n), axis) - np.take(c, range(0, n), axis)) / (2 * r + 1)).astype(np.float32)
    return a


def finish(im, w, h, name, out):
    im = im.resize((w, h), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32)
    rgb, al = a[..., :3], a[..., 3:4] / 255
    # Spread the colours outward.
    col, wt = rgb * al, al.copy()
    full = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
    acc, w8 = col.copy(), wt.copy()
    for r in (2, 6, 18, 50):
        c, k = soft(col, r), soft(wt, r)
        miss = np.clip(1 - w8, 0, 1) * np.clip(k * 30, 0, 1)
        acc += miss * c / np.maximum(k, 1e-4); w8 += miss
    mean = (col.sum((0, 1)) / wt.sum())
    acc = acc + np.clip(1 - w8, 0, 1) * mean
    res = np.concatenate([np.clip(acc, 0, 255), al * 255], -1).astype(np.uint8)
    b = io.BytesIO(); Image.fromarray(res, 'RGBA').save(b, 'PNG')
    open(os.path.join(out, name + '.bytes'), 'wb').write(b.getvalue())


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def twig(d, r, x, y, ang, length, wide, dark, light, needle, dense, brown=(74, 58, 40)):
    """One twig with needles on both sides, drawn from the tip back so that the inner needles lie below."""
    n = int(length / dense)
    pts = []
    for i in range(n + 1):
        t = i / n
        pts.append((x + math.cos(ang) * length * t, y + math.sin(ang) * length * t))
    d.line(pts, fill=brown + (255,), width=max(1, int(wide)))
    for i in range(n, -1, -1):
        t = i / n
        px, py = pts[i]
        for side in (-1, 1):
            for _ in range(2):
                a = ang + side * r.uniform(0.75, 1.15) * (1 - 0.45 * t)
                l = needle * r.uniform(0.75, 1.1) * (1 - 0.35 * t)
                c = mix(dark, light, min(1, max(0, 0.25 + 0.55 * t + r.gauss(0, 0.16) + (0.12 if side < 0 else -0.05))))
                d.line([(px, py), (px + math.cos(a) * l, py + math.sin(a) * l)], fill=c + (255,), width=max(1, int(1.5 * S)))


def bough(out, name, seed, dark, light, droop):
    w, h = 512, 512
    im, d = canvas(w, h); r = random.Random(seed)
    W, H = w * S, h * S
    # The main stem runs from the left edge to the right.
    L = W * 0.96
    stem = lambda t: (L * t, H * 0.5 + math.sin(t * 2.6) * H * 0.02 * droop)
    twigs = []
    n = 25
    for i in range(n):
        t = 0.03 + 0.93 * i / n
        for side in (-1, 1):
            tt = t + r.uniform(-0.012, 0.012)
            reach = H * 0.47 * (math.sin(min(1, tt * 1.7 + 0.22) * math.pi / 2) * (1 - tt) ** 0.62 + 0.05) * r.uniform(0.82, 1.08)
            twigs.append((tt, side, reach))
    r.shuffle(twigs)
    for tt, side, reach in twigs:
        x, y = stem(tt); a = side * r.uniform(0.78, 1.0)
        shade = r.uniform(0, 0.25)
        dk, lt = mix(dark, light, shade * 0.4), mix(dark, light, 0.75 + shade)
        # Smaller twigs fork off each one.
        k = max(1, int(reach / (30 * S)))
        for j in range(k, 0, -1):
            s = j / (k + 1)
            sx, sy = x + math.cos(a) * reach * s, y + math.sin(a) * reach * s
            for sd in (-1, 1):
                twig(d, r, sx, sy, a + sd * r.uniform(0.6, 0.85), reach * (1 - s) * 0.52 + 9 * S, 1.6 * S, dk, lt, 10.5 * S, 2.6 * S)
        twig(d, r, x, y, a, reach, 2.2 * S, dk, lt, 11 * S, 2.4 * S)
    d.line([stem(i / 40) for i in range(41)], fill=(70, 55, 40, 255), width=int(4.5 * S))
    twig(d, r, *stem(0.5), 0.0, L * 0.49, 3 * S, dark, light, 11 * S, 2.4 * S)
    finish(im, w, h, name, out)


def fern(out):
    w, h = 256, 512
    im, d = canvas(w, h); r = random.Random(4); W, H = w * S, h * S
    dark, light = (38, 66, 22), (112, 150, 58)
    n = 44
    for i in range(n, -1, -1):
        t = i / n; y = H * (0.985 - 0.95 * t)
        reach = W * 0.47 * math.sin(min(1, 0.32 + t * 2.4) * math.pi / 2) * (1 - t) ** 0.72
        for side in (-1, 1):
            a = -0.32 - 0.35 * t; m = int(reach / (4.2 * S))
            for j in range(m, 0, -1):
                s = j / max(1, m); px = W / 2 + side * reach * s * math.cos(a); py = y + reach * s * math.sin(a)
                size = (10 * (1 - s) + 5) * S * (0.6 + 0.4 * (1 - t))
                c = mix(dark, light, min(1, max(0, 0.35 + 0.35 * t + 0.25 * s + r.gauss(0, 0.09))))
                for u in (-1, 1):
                    q = a + u * 1.05
                    tipx, tipy = px + side * math.cos(q) * size, py + math.sin(q) * size
                    d.polygon([(px, py - 3 * S), (px, py + 3 * S), (tipx, tipy)], fill=c + (255,))
            d.line([(W / 2, y), (W / 2 + side * reach * math.cos(a), y + reach * math.sin(a))], fill=mix(dark, light, 0.6) + (255,), width=int(1.3 * S))
    d.line([(W / 2, H), (W / 2, H * 0.03)], fill=(104, 104, 48, 255), width=int(3 * S))
    finish(im, w, h, 'fern', out)


def blades(out, name, seed, count, width, dark, light, lean, tall=(0.55, 1.0)):
    w, h = 512, 512
    im, d = canvas(w, h); r = random.Random(seed); W, H = w * S, h * S
    for k in range(count):
        x = W * r.uniform(0.12, 0.88); top = H * r.uniform(*tall) * (1 - 0.35 * abs(x / W - 0.5) * 2); b = r.gauss(0, lean) * W
        wd = width * S * r.uniform(0.7, 1.2); base = mix(dark, light, r.uniform(0, 0.6)); tip = mix(base, light, 0.7)
        m = 18; left, right = [], []
        for i in range(m + 1):
            t = i / m; cx = x + b * t * t; y = H - top * t * 0.985; e = wd * (1 - t) ** 0.6 * (0.7 + 0.6 * t)
            left.append((cx - e, y)); right.append((cx + e, y))
        for i in range(m):
            c = mix(base, tip, i / m)
            d.polygon([left[i], right[i], right[i + 1], left[i + 1]], fill=c + (255,))
            d.line([((left[i][0] + right[i][0]) / 2, left[i][1]), ((left[i + 1][0] + right[i + 1][0]) / 2, left[i + 1][1])], fill=mix(c, (255, 255, 220), 0.16) + (255,), width=max(1, int(0.8 * S)))
    finish(im, w, h, name, out)


if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    bough(out, 'bough_fir', 1, (22, 40, 22), (84, 116, 58), 1)
    bough(out, 'bough_hemlock', 2, (34, 50, 20), (112, 134, 62), 2)
    fern(out)
    blades(out, 'grass', 5, 150, 3.0, (52, 76, 26), (142, 158, 74), 0.13, (0.35, 1.0))
    blades(out, 'sedge', 6, 90, 4.0, (44, 70, 26), (120, 146, 62), 0.09, (0.5, 1.0))
