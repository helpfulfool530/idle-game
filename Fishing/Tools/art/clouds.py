#!/usr/bin/env python3
"""
Makes Assets/Resources/Art/clouds.bytes: a cube of 64 x 64 x 64 points that tiles in every direction, two bytes a point.
The first is the billowing body of a cloud, the second the finer curls that eat into its rim. Clouds.shader marches
through it. Needs numpy.
"""
import os
import numpy as np

N = 64; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Resources/Art/clouds.bytes')
g = (np.stack(np.meshgrid(*[np.arange(N)] * 3, indexing='ij'), -1) + 0.5) / N


def worley(cells, seed):
    """1 in the middle of a cell, 0 at its rim."""
    r = np.random.default_rng(seed); at = r.random((cells,) * 3 + (3,)); p = g * cells; c = np.floor(p).astype(int); best = np.full((N,) * 3, 9.0)
    for i in (-1, 0, 1):
        for j in (-1, 0, 1):
            for k in (-1, 0, 1):
                q = c + (i, j, k); w = q % cells; best = np.minimum(best, ((q + at[w[..., 0], w[..., 1], w[..., 2]] - p) ** 2).sum(-1))
    return 1 - np.clip(np.sqrt(best), 0, 1)


def perlin(cells, seed):
    r = np.random.default_rng(seed); v = r.normal(size=(cells,) * 3 + (3,)); v /= np.linalg.norm(v, axis=-1, keepdims=True); p = g * cells; c = np.floor(p).astype(int); f = p - c; s = f ** 3 * (f * (f * 6 - 15) + 10); out = 0
    for i in (0, 1):
        for j in (0, 1):
            for k in (0, 1):
                w = (c + (i, j, k)) % cells; e = (v[w[..., 0], w[..., 1], w[..., 2]] * (f - (i, j, k))).sum(-1)
                out = out + e * (s[..., 0] if i else 1 - s[..., 0]) * (s[..., 1] if j else 1 - s[..., 1]) * (s[..., 2] if k else 1 - s[..., 2])
    return out


def even(a): lo, hi = np.percentile(a, (1, 99)); return np.clip((a - lo) / (hi - lo), 0, 1)


soft = even(sum(perlin(c, c) * a for c, a in ((3, 1), (6, 0.5), (12, 0.25), (24, 0.12)))); puffs = even(worley(4, 1) * 0.6 + worley(8, 2) * 0.28 + worley(16, 3) * 0.12)
body = even(soft * 0.45 + puffs * 0.55); curls = even(worley(8, 5) * 0.55 + worley(16, 6) * 0.3 + worley(26, 7) * 0.15)
np.stack([body, curls], -1).transpose(2, 1, 0, 3).__mul__(255).round().astype(np.uint8).tofile(OUT); print(os.path.getsize(OUT) // 1024, 'KB')
