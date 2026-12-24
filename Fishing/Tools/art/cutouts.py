#!/usr/bin/env python3
"""
Cuts plants and a hand out of the pictures that FLUX made of them before a plain colour, and writes them to
Assets/Resources/Art (PNG with the shape in alpha, colours spread past the edge).

    cutouts.py <folder with the pictures> [names]

Needs numpy, Pillow and opencv (the Python of ComfyUI has them).
"""
import json, os, sys
import numpy as np, cv2
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.normpath(os.path.join(HERE, '../../Assets/Resources/Art'))
JOBS = json.load(open(os.path.join(HERE, 'cutouts.json')))


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def blur(a, s): return cv2.GaussianBlur(a, (0, 0), s)


def magenta(c):
    """Before a flat magenta: how far a pixel is redder and bluer than it is green. Skin, cloth and leather never are both."""
    k = np.minimum(c[..., 0] - c[..., 1], c[..., 2] - c[..., 1]); a = 1 - smooth(0.045, 0.11, k); spill = np.maximum(0, k)[..., None] * np.array([1, 0, 1], np.float32)
    return a, np.clip(c - spill, 0, 1)


def face(c):
    """A portrait before plain light grey: only the background goes, so that hair and skin can run on around the head."""
    d = np.abs(c - np.median(c[:60, :60].reshape(-1, 3), axis=0)).max(axis=2); m = (blur(d, 1.5) > 0.13).astype(np.uint8); m = cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
    # What the background reaches from the sides is background; bright spots inside the head are not.
    q = np.pad(m, ((1, 0), (1, 1))); cv2.floodFill(q, None, (0, 0), 2); m = (q[1:, 1:-1] != 2).astype(np.uint8); return cv2.erode(m, np.ones((5, 5), np.uint8), iterations=4).astype(np.float32), c


def white(c):
    """Before white: the darker or the more coloured, the surer. The white that shines through is taken out again."""
    c = np.clip(c / np.median(np.concatenate([c[:40, :40], c[:40, -40:]]).reshape(-1, 3), axis=0), 0, 1); lo, hi = c.min(axis=2), c.max(axis=2); a = np.clip((1 - lo) * 1.25 - 0.06, 0, 1) ** 0.8; a = np.maximum(a, smooth(0.05, 0.2, hi - lo)); a = smooth(0.10, 0.62, a)
    return a, np.clip((c - (1 - a[..., None])) / np.maximum(a, 0.25)[..., None], 0, 1)


def spread(c, a):
    have = (a > 0.85).astype(np.float32); out = c * have[..., None]; acc = np.zeros_like(c); done = np.zeros_like(have)
    for s in (1.5, 4, 12, 40, 120):
        v, m = blur(out, s), blur(have, s); w = (done < 0.5) & (m > 0.02); acc[w] = v[w] / m[w][:, None]; done[w] = 1
    acc[done < 0.5] = c[have > 0.5].mean(axis=0); return np.where((have > 0.5)[..., None], c, acc)


def make(name, folder):
    k = JOBS[name]; c = np.asarray(Image.open(os.path.join(folder, k['file'])).convert('RGB')).astype(np.float32) / 255
    a, c = {'magenta': magenta, 'white': white, 'grey': face}[k['back']](c); h, w = a.shape
    if 'crop' in k: x0, y0, x1, y1 = k['crop']; a, c = a[y0:y1, x0:x1], c[y0:y1, x0:x1]; h, w = a.shape
    for x0, y0, x1, y1 in k.get('erase', []): a[y0:y1, x0:x1] = 0
    n, lab, st, _ = cv2.connectedComponentsWithStats((a > 0.4).astype(np.uint8), connectivity=8); keep = np.isin(lab, [i for i in range(1, n) if st[i, cv2.CC_STAT_AREA] > k.get('specks', 0.02) * h * w]); a = a * cv2.dilate(keep.astype(np.uint8), np.ones((3, 3), np.uint8))
    if k.get('fit'):
        # The plant fills the card: its foot on the lower edge, its tips just below the upper one.
        ys, xs = np.where(a > 0.4); x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1; W, H = k['size']; pad = 0.015
        a, c = [cv2.resize(q[y0:y1, x0:x1], (int(W * (1 - 2 * pad)), int(H * (1 - 1 * pad))), interpolation=cv2.INTER_AREA) for q in (a, c)]; px = int(W * pad); full = np.zeros((H, W), np.float32); fc = np.zeros((H, W, 3), np.float32) + c.mean(axis=(0, 1))
        full[H - a.shape[0]:, px:px + a.shape[1]] = a; fc[H - a.shape[0]:, px:px + a.shape[1]] = c; a, c = full, fc; h, w = a.shape
        if k.get('foot'):
            # Into the mud or the water: the foot darkens and ends raggedly, not on a line.
            y = np.arange(h)[:, None] / h; c = c * (1 - k['foot'] * smooth(0.84, 1, y))[..., None]
    elif 'size' in k: W, H = k['size']; a, c = [cv2.resize(q, (W, H), interpolation=cv2.INTER_AREA) for q in (a, c)]
    c = spread(c, a); g = c.mean(axis=2, keepdims=True); c = np.clip((g + (c - g) * k.get('colour', 1)) * k.get('light', 1) * np.array(k.get('tint', [1, 1, 1]), np.float32), 0, 1); c = c ** k.get('gamma', 1)
    if 'heads' in k:
        # Seed heads and dead leaves are redder than green: in the sun of the game they would glow like rust.
        red = smooth(1.02, 1.25, c[..., 0] / np.maximum(c[..., 1], 0.02))[..., None]; c = c * (1 - red + red * np.array(k['heads'], np.float32))
    if k.get('fuller'): a = np.clip(a * k['fuller'], 0, 1)
    p = os.path.join(OUT, name + '.bytes'); im = Image.fromarray((np.dstack([c, a]) * 255 + 0.5).astype(np.uint8))
    if k['back'] == 'grey': im.convert('RGB').save(p, 'JPEG', quality=88)
    else: im.save(p, 'PNG', optimize=True)
    print(name, im.size, os.path.getsize(p) // 1024, 'KB, covers', round(float((a > 0.5).mean()), 2))


if __name__ == '__main__':
    for n in sys.argv[2:] or JOBS: make(n, sys.argv[1])
