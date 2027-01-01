#!/usr/bin/env python3
"""
Cuts single trees and shrubs out of pictures that FLUX made of them before white, and puts them side by side into two
sheets:  Assets/Resources/Art/trees.bytes  for the trees that are too far away to be shapes, and  shrubs.bytes  for what
grows under them (PNG, shape in alpha), each with a list  *_places.json  (for each plant: its place on the sheet, and its
width as a share of its height).

    trees.py <folder with the pictures> [trees] [shrubs]

Needs the same Python as cutouts.py.
"""
import json, os, sys
import numpy as np, cv2
from PIL import Image
from cutouts import white, spread, OUT

# Name, picture, what it is used for, how much of the picture's foot goes (the little mound of earth), tint.
TREES = [('fir1', 'far_fir1_v1_s11', 'fir', 0.012, (0.92, 1, 0.98)), ('fir2', 'far_fir2_v1_s11', 'fir', 0.018, (0.92, 1, 0.98)), ('fir3', 'far_fir3_v1_s11', 'pine', 0.0, (0.92, 1, 0.95)),
         ('fir4', 'far_fir4_v1_s11', 'spire', 0.012, (0.98, 1.05, 0.84)), ('fir5', 'far_fir5_v1_s11', 'old', 0.012, (0.92, 1, 0.98)), ('cedar', 'far_cedar2_v1_s11', 'cedar', 0.012, (0.80, 0.98, 0.84)),
         ('hemlock1', 'far_hemlock2_v1_s11', 'hemlock', 0.014, (0.92, 1, 1)), ('hemlock2', 'far_hemlock3_v1_s11', 'bent', 0.014, (0.92, 1, 1)), ('snag', 'far_snag1_v1_s11', 'snag', 0.012, (1, 1, 1)),
         ('young', 'far_young1_v1_s11', 'young', 0.01, (0.95, 1, 0.98)), ('alder', 'far_alder1_v1_s11', 'broadleaf', 0.012, (0.92, 1, 0.92))]
SHRUBS = [('salal1', 'salal_v1_s11', 'salal', 0.03, (0.80, 0.92, 0.86)), ('salal2', 'salal_v1_s23', 'salal', 0.03, (0.80, 0.92, 0.86)), ('fern1', 'swordfern_v1_s11', 'fern', 0.02, (0.92, 1, 0.80)), ('fern2', 'swordfern_v1_s23', 'fern', 0.02, (0.92, 1, 0.80)),
          ('huckle1', 'huckle_v1_s11', 'huckle', 0.03, (0.55, 0.62, 0.52)), ('huckle2', 'huckle_v1_s23', 'huckle', 0.03, (0.55, 0.62, 0.52)), ('maple1', 'vinemaple_v1_s11', 'maple', 0.0, (0.50, 0.58, 0.44)), ('maple2', 'vinemaple_v1_s23', 'maple', 0.0, (0.50, 0.58, 0.44))]


def sheet(title, plants, TALL, GAP=12, ROWS=2):
    cut = []
    for name, file, use, foot, tint in plants:
        p = os.path.join(sys.argv[1], file + '.png')
        if not os.path.exists(p): print('no picture yet:', file); continue
        a, c = white(np.asarray(Image.open(p).convert('RGB')).astype(np.float32) / 255); n, lab, st, _ = cv2.connectedComponentsWithStats((a > 0.35).astype(np.uint8), connectivity=8); big = 1 + int(np.argmax(st[1:, cv2.CC_STAT_AREA])); a = a * (cv2.dilate((lab == big).astype(np.uint8), np.ones((9, 9), np.uint8)))
        ys, xs = np.where(a > 0.4); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; y1 -= int((y1 - y0) * foot); a, c = a[y0:y1, x0:x1], c[y0:y1, x0:x1]
        # The trunk stands in the middle, or the tree would jump to the side when it turns to the eye.
        low = a[int(a.shape[0] * 0.965):].sum(axis=0); mid = int((low * np.arange(len(low))).sum() / max(low.sum(), 1)); half = max(mid, a.shape[1] - mid); left = half - mid; a = np.pad(a, ((0, 0), (left, 2 * half - a.shape[1] - left))); c = np.pad(c, ((0, 0), (left, 2 * half - c.shape[1] - left), (0, 0)))
        w = max(8, int(round(a.shape[1] * TALL / a.shape[0]))); a, c = cv2.resize(a, (w, TALL), interpolation=cv2.INTER_AREA), cv2.resize(c, (w, TALL), interpolation=cv2.INTER_AREA); cut.append((name, use, a, np.clip(c * np.array(tint, np.float32), 0, 1), w))
    total = sum(q[4] + 2 * GAP for q in cut); rows, wide = [[]], 0
    for q in sorted(cut, key=lambda q: -q[4]):
        if wide + q[4] / 2 > total / ROWS and len(rows) < ROWS: rows.append([]); wide = 0
        rows[-1].append(q); wide += q[4] + 2 * GAP
    W = (max(sum(q[4] + 2 * GAP for q in r) for r in rows) + 3) // 4 * 4; H = len(rows) * (TALL + 2 * GAP); A = np.zeros((H, W), np.float32); C = np.zeros((H, W, 3), np.float32); out = []
    for j, r in enumerate(rows):
        x = 0
        for name, use, a, c, w in r:
            y = j * (TALL + 2 * GAP); s = spread(np.pad(c, ((GAP, GAP), (GAP, GAP), (0, 0)), 'edge'), np.pad(a, GAP)); C[y:y + s.shape[0], x:x + s.shape[1]] = s; A[y + GAP:y + GAP + TALL, x + GAP:x + GAP + w] = a
            out.append(dict(name=name, use=use, x=(x + GAP) / W, y=1 - (y + GAP + TALL) / H, w=w / W, h=TALL / H, aspect=w / TALL)); x += w + 2 * GAP
    Image.fromarray((np.dstack([C, A]) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, title + '.bytes'), 'PNG', optimize=True); json.dump(dict(plants=out), open(os.path.join(OUT, title + '_places.json'), 'w'), indent=1); print(W, H, os.path.getsize(os.path.join(OUT, title + '.bytes')) // 1024, 'KB', [(q['name'], round(q['aspect'], 2)) for q in out])


for name in sys.argv[2:] or ['trees', 'shrubs']: sheet(name, *{'trees': (TREES, 1000), 'shrubs': (SHRUBS, 640)}[name])
