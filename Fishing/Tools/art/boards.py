#!/usr/bin/env python3
"""
Takes two pictures that FLUX made of an old dock from straight above, finds the single boards in them, and lays the
boards side by side, their grain upward, each running on into itself:  Assets/Resources/Art/boards.bytes  (16 boards) and
boards_normal.bytes  (how the grain stands up). The dock, the hut, its roof and the driftwood wear them.

    boards.py <folder with the pictures>
"""
import os, sys
import numpy as np, cv2
from PIL import Image
from cutouts import OUT, blur

WIDE, LONG, MEET = 128, 2048, 260; boards = []
for seed, count in ((11, 8), (23, 7)):
    c = np.asarray(Image.open(os.path.join(sys.argv[1], f'board_v1_s{seed}.png')).convert('RGB')).astype(np.float32) / 255; h, w, _ = c.shape; g = c.mean(axis=2)
    # The gaps are the darkest rows. They may run a little askew, so each side of the picture is asked by itself.
    def gaps(part):
        row = blur(part.mean(axis=1).reshape(-1, 1), 2.5)[:, 0]; deep = blur(row.reshape(-1, 1), 40)[:, 0] - row; out = []
        for y in np.argsort(-deep):
            if 10 < y < h - 10 and all(abs(y - o) > h / count * 0.7 for o in out): out.append(int(y))
            if len(out) == count - 1: break
        return sorted(out)
    a, b = gaps(g[:, :w // 4]), gaps(g[:, -w // 4:]); print(seed, a, b); assert len(a) == len(b), 'boards are not even'
    a, b = [-6] + a + [h + 6], [-6] + b + [h + 6]
    for k in range(len(a) - 1):
        if a[k + 1] - a[k] < h / count * 0.7: continue
        rim = 9; src = np.float32([[0, a[k] + rim], [w, b[k] + rim], [w, b[k + 1] - rim], [0, a[k + 1] - rim]]); L = LONG + MEET
        s = cv2.warpPerspective(c, cv2.getPerspectiveTransform(src, np.float32([[0, 0], [L, 0], [L, WIDE], [0, WIDE]])), (L, WIDE), flags=cv2.INTER_AREA, borderMode=cv2.BORDER_REPLICATE)
        # The end fades into the beginning. Broad stains and shades go down, or the same stain would come back on every board.
        t = np.linspace(0, 1, MEET)[None, :, None]; s = np.concatenate([s[:, LONG:] * (1 - t) + s[:, :MEET] * t, s[:, MEET:LONG]], axis=1); wide = blur(np.concatenate([s] * 3, axis=1), 60)[:, LONG:2 * LONG]; s = s * (s.mean(axis=(0, 1)) / wide) ** 0.6; boards.append(np.clip(s, 0, 1))
boards.append(boards[3][::-1, ::-1]); print(len(boards), 'boards'); assert len(boards) == 16
mean = np.mean([b.mean(axis=(0, 1)) for b in boards], axis=0); boards = [b * (mean / b.mean(axis=(0, 1))) ** 0.6 for b in boards]
sheet = np.clip(np.rot90(np.concatenate(boards, axis=0)), 0, 1); Image.fromarray((sheet * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, 'boards.bytes'), 'JPEG', quality=88)
g = sheet.mean(axis=2); high = blur(g, 0.8) - blur(g, 14); dx = np.gradient(high, axis=1); dy = -np.gradient(high, axis=0); n = np.dstack([-dx * 9, -dy * 9, np.ones_like(g)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, 'boards_normal.bytes'), 'JPEG', quality=88, subsampling=0); print(sheet.shape, [os.path.getsize(os.path.join(OUT, f)) // 1024 for f in ('boards.bytes', 'boards_normal.bytes')], 'KB')
