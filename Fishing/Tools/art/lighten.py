#!/usr/bin/env python3
"""Makes light trees out of the scanned ones, which have millions of needles each.

    python3 lighten.py                  all trees
    python3 lighten.py pine_tree_01     only this one

It reads the glTF files that fetch.py put in Assets/External and writes, into Assets/External/light:
    <id>.bytes                          the meshes (see write() for the layout)
    <id>_leaves_diff/_nor/_arm.png      pictures of the real twigs and of the whole trees from two sides
    <id>_bark_diff/_nor/_arm.png        the foot of each trunk as it was scanned, and bark that repeats

How: a scanned tree is a few twigs, copied and turned hundreds of times. Each kind of twig is found, its picture
is taken from the front and from its edge, and every copy becomes a few flat cards with those pictures. Trunk and
branches keep their shape as plain tubes. Needs numpy and PIL.
"""
import heapq, json, struct, sys, time
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

ASSETS = Path(__file__).resolve().parents[2] / 'Assets'
EXT, OUT = ASSETS / 'External', ASSETS / 'External/light'
TILE = 1.2          # metres of bark in one repeat
FOOT = 2.2          # metres of the scanned foot of a trunk
SOLE = 0.35         # metres of trunk below the ground, for slopes
SOIL = 0.20         # up to this height the scan is soil and litter rather than trunk
SS = 4              # samples along each side of a pixel

# foliage: part of the material's name; stem: pieces with this many triangles are wood; green: mean colour of the leaves
# near/mid: how many copies are kept, how much each grows, cells across and along the front card, whether it has an edge card
TREES = {
    'fir_tree_01': dict(names='abc', wood=(98, 88, 77), foliage='twig', green=(56, 80, 40), trunk='trunk', scan=True, borrow='pine_tree_01',
                        bark=['_bark'], dead=['dead'], far=640,
                        near=dict(keep=1, grow=1.0, card=(2, 1), edge=1, tubes=(12, 24, 4, 2)), mid=dict(keep=1, grow=1.08, tubes=(6, 12, 3, 0)),
                        more=dict(c=dict(near=dict(keep=1, grow=1.0, card=(2, 2), edge=1, tubes=(12, 24, 4, 2))))),
    'pine_tree_01': dict(names='abc', wood=(116, 92, 71), foliage='twig', green=(72, 94, 52), trunk='trunk', scan=True, bark=['_bark'], dead=['dead'], far=640,
                         near=dict(keep=0.8, grow=1.04, card=(2, 1), edge=1, tubes=(12, 24, 4, 2)), mid=dict(keep=0.55, grow=1.3, tubes=(6, 12, 3, 0))),
    'fir_sapling_medium': dict(names='abc', foliage='twigs', green=(58, 84, 40), trunk=None, scan=False, bark=['_branches'], dead=['dead'], far=512,
                               near=dict(keep=1, grow=1.0, card=(3, 3), edge=1, tubes=(8, 14, 4, 2)), mid=dict(keep=1, grow=1.08, edge=1, tubes=(5, 6, 3, 0))),
    'fir_sapling': dict(names='abc', foliage='twigs', green=(66, 94, 44), trunk=None, scan=False, bark=['_branches'], dead=[], far=256,
                        near=dict(keep=1, grow=1.0, card=(3, 4), edge=2, tubes=(6, 8, 4, 3)), mid=dict(keep=1, grow=1.05, edge=1, tubes=(4, 4, 3, 1))),
    'pine_sapling_small': dict(names='abc', foliage='twig', green=(78, 102, 54), trunk=None, scan=False, bark=['_bark'], dead=[], far=256,
                               near=dict(keep=1, grow=1.0, card=(3, 3), edge=1, tubes=(6, 8, 4, 3)), mid=dict(keep=1, grow=1.05, edge=1, tubes=(4, 4, 3, 1))),
    'tree_small_02': dict(names=[''], same=0.02, foliage='leaves', green=None, trunk='trunk', scan=False, bark=['_branches'], dead=[], far=512, solid=1100,
                          near=dict(keep=0.68, grow=1.2, card=(1, 1), edge=0, tubes=(3, 3, 3, 1), limbs=470), mid=dict(keep=0.3, grow=1.75, tubes=(0, 0, 3, 1), limbs=110), solid_mid=320),
    'searsia_lucida': dict(names='ace', tint=(0.86, 0.92, 0.80), foliage='leaves', green=None, trunk=None, scan=False, bark=['searsia_lucida$'], dead=[], far=384, leaf=True,
                           near=dict(keep=3300, grow=1.15, card=(1, 1), edge=0, tubes=(4, 3, 3, 1)), mid=dict(keep=1500, grow=1.6, tubes=(3, 5, 3, 1), limbs=130, bend=3)),
}


# ---- reading

class Gltf:
    KIND = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}; WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}

    def __init__(self, i):
        self.id = i; self.g = json.load(open(EXT / i / (i + '.gltf'))); self.b = np.memmap(EXT / i / self.g['buffers'][0]['uri'], np.uint8, 'r')

    def read(self, k):
        a = self.g['accessors'][k]; v = self.g['bufferViews'][a['bufferView']]; n = self.WIDE[a['type']]
        r = np.frombuffer(self.b, self.KIND[a['componentType']], a['count'] * n, v.get('byteOffset', 0) + a.get('byteOffset', 0))
        return r.reshape(-1, n) if n > 1 else r

    def parts(self, name):
        """The pieces of one tree: name of the material -> points, normals, picture coordinates, triangles."""
        out = {}
        for node in self.g['nodes']:
            if 'mesh' not in node or name and f'_{name}_LOD0' not in node['name'] and not node['name'].endswith('_' + name): continue
            for p in self.g['meshes'][node['mesh']]['primitives']:
                a = p['attributes']; uv = self.read(a['TEXCOORD_0']) if 'TEXCOORD_0' in a else None
                out[self.g['materials'][p['material']]['name']] = (self.read(a['POSITION']), self.read(a['NORMAL']), uv, self.read(p['indices']).reshape(-1, 3).astype(np.int64))
        return out


def picture(i, name, kind, size=None):
    for s in ('4k', '2k', '1k'):
        for e in ('png', 'jpg'):
            f = EXT / i / f'{name}_{kind}_{s}.{e}'
            if f.exists():
                im = Image.open(f).convert('RGBA' if e == 'png' else 'RGB')
                return np.asarray(im.resize(size, Image.LANCZOS) if size else im)
    raise FileNotFoundError(f'{i}: {name}_{kind}')


def maps(i, name):
    """Colour, normals and occlusion-roughness-metal of one set of pictures."""
    for n in (name, name.replace('_twigs', '').replace('_leaves', ''), i):
        try: return [picture(i, n, k) for k in ('diff', 'nor_gl', 'arm')]
        except FileNotFoundError: pass
    raise FileNotFoundError(name)


def pick(im, uv):
    h, w = im.shape[:2]
    return im[np.floor(uv[:, 1] % 1 * h).astype(np.int64) % h, np.floor(uv[:, 0] % 1 * w).astype(np.int64) % w]


# ---- geometry

def islands(n, tri):
    lab = np.arange(n)
    while True:
        m = lab[tri].min(1); new = lab.copy()
        for c in range(3): np.minimum.at(new, tri[:, c], m)
        new = new[new]
        if (new == lab).all(): return lab
        lab = new


def weld(p):
    q = np.round(p * 1e5).astype(np.int64)
    _, inv = np.unique(q[:, 0] * 73856093 ^ q[:, 1] * 19349663 ^ q[:, 2] * 83492791, return_inverse=True)
    return inv


def unit(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def fit(a, b):
    """The turn, size and shift that take the points a to the points b: b = a @ R * k + t."""
    ca, cb = a.mean(0), b.mean(0); A, B = a - ca, b - cb; U, s, W = np.linalg.svd(A.T @ B); d = np.array([1, 1, np.sign(np.linalg.det(U @ W))])
    R = U @ np.diag(d) @ W; k = (s * d).sum() / (A ** 2).sum()
    return R, k, cb - ca @ R * k, float(np.abs(A @ R * k - B).max() / np.ptp(b, axis=0).max())


class Kind:
    """One kind of twig: its triangles, seen in its own frame (x along it, y across it, z through it)."""
    def __init__(self, P, N, uv, I, wood):
        lo = I.min(); self.I = I - lo; hi = I.max() + 1; self.P0 = P[lo:hi].astype(np.float64); self.uv = uv[lo:hi]; self.wood = wood
        c = self.P0[self.I]; area = np.linalg.norm(np.cross(c[:, 1] - c[:, 0], c[:, 2] - c[:, 0]), axis=1); mid = c.mean(1); self.c = (mid * area[:, None]).sum(0) / area.sum()
        d = mid - self.c; w, V = np.linalg.eigh((d * area[:, None]).T @ d); V = V[:, ::-1]; V[:, 2] = np.cross(V[:, 0], V[:, 1]); self.V = V
        self.P = (self.P0 - self.c) @ V; self.N = N[lo:hi] @ V; self.area = area; self.mid = d @ V; self.size = np.ptp(self.P, axis=0); self.cells = {}
        self.bare = bool(wood.all())


def twigs(part, spec, kinds):
    """Finds the copies: a list of (kind, R, k, t, size)."""
    P, N, uv, I = part; lab = islands(len(P), I); isl = lab[I[:, 0]]; st = np.r_[0, np.nonzero(np.diff(isl))[0] + 1]; cnt = np.diff(np.r_[st, len(isl)])
    if spec.get('leaf'): start = np.arange(len(st))
    else: big = cnt >= 30; start = np.nonzero(big & ~np.r_[False, big[:-1]])[0]; start[0] = 0
    end = np.r_[start[1:], len(cnt)]; out = []
    for s, e in zip(start, end):
        a, b = st[s], st[e] if e < len(st) else len(I); T = I[a:b]; key = (len(T), hash(cnt[s:e].tobytes()))
        if spec.get('leaf'): key = (len(T), tuple(np.round(uv[T].mean((0, 1)) * 12).astype(int)))
        pts = P[T.min():T.max() + 1].astype(np.float64); best = None
        for kd in kinds.setdefault(key, []):
            if len(kd.P0) == len(pts):
                R, k, t, err = fit(kd.P0, pts)
                if best is None or err < best[4]: best = (kd, R, k, t, err)
        if best is None or best[4] > spec.get('same', 0.15) and len(kinds[key]) < 4:
            kd = Kind(P, N, uv, T, np.repeat(cnt[s:e] >= 30, cnt[s:e]) if not spec.get('leaf') else np.zeros(len(T), bool))
            if spec.get('leaf') and best is not None: kd = None
            if kd: kinds[key].append(kd); best = (kd, np.eye(3), 1.0, np.zeros(3), 0)
        if spec.get('leaf') or best[4] < max(0.25 if 'same' not in spec else 0, spec.get('same', 0)) and 0.4 < best[2] < 1.8: out.append(best[:4])
    return out


# ---- drawing triangles into pictures

def raster(X, Z, W, H, W3=None, keep=None):
    """Nearest triangle for each pixel. X: corners in pixels [n,3,2], Z: how near [n,3]. Returns triangle or -1, weights, Z."""
    zb = np.full(W * H, -np.inf, np.float32); tb = np.full(W * H, -1, np.int64); bb = np.zeros((W * H, 2), np.float32)
    lo = np.ceil(X.min(1) - 0.5).astype(np.int64); hi = np.floor(X.max(1) - 0.5).astype(np.int64); np.clip(lo, 0, None, lo); hi[:, 0] = np.minimum(hi[:, 0], W - 1); hi[:, 1] = np.minimum(hi[:, 1], H - 1)
    w = hi[:, 0] - lo[:, 0] + 1; h = hi[:, 1] - lo[:, 1] + 1; n = np.where((w > 0) & (h > 0), w * h, 0); ids = np.nonzero(n)[0]
    if len(ids) == 0: return tb, bb, zb
    cum = np.cumsum(n[ids]); cuts = np.searchsorted(cum, np.arange(0, cum[-1], 6_000_000)); cuts = np.unique(np.r_[cuts, len(ids)])
    for a, b in zip(cuts[:-1], cuts[1:]):
        t = np.repeat(ids[a:b], n[ids[a:b]]); k = np.arange(len(t)) - np.repeat(np.r_[0, np.cumsum(n[ids[a:b]])[:-1]], n[ids[a:b]])
        px = lo[t, 0] + k % w[t]; py = lo[t, 1] + k // w[t]; x = px + 0.5; y = py + 0.5
        A, B, C = X[t, 0], X[t, 1], X[t, 2]; d = (B[:, 0] - A[:, 0]) * (C[:, 1] - A[:, 1]) - (B[:, 1] - A[:, 1]) * (C[:, 0] - A[:, 0]); d = np.where(np.abs(d) < 1e-12, np.nan, d)
        u = ((x - A[:, 0]) * (C[:, 1] - A[:, 1]) - (y - A[:, 1]) * (C[:, 0] - A[:, 0])) / d; v = ((B[:, 0] - A[:, 0]) * (y - A[:, 1]) - (B[:, 1] - A[:, 1]) * (x - A[:, 0])) / d
        with np.errstate(invalid='ignore'): ok = (u >= 0) & (v >= 0) & (u + v <= 1)
        t, u, v, pix = t[ok], u[ok], v[ok], (py * W + px)[ok]; z = Z[t, 0] * (1 - u - v) + Z[t, 1] * u + Z[t, 2] * v
        if W3 is not None:
            q = W3[t]; q = np.stack([(1 - u - v) * q[:, 0], u * q[:, 1], v * q[:, 2]], 1); q /= q.sum(1, keepdims=True); u, v = q[:, 1], q[:, 2]
        m = z > zb[pix]
        if keep is not None and m.any(): j = np.nonzero(m)[0]; m[j] = keep(t[j], np.stack([u[j], v[j]], 1))
        t, u, v, pix, z = t[m], u[m], v[m], pix[m], z[m]; o = np.argsort(z, kind='stable'); pix = pix[o]
        zb[pix] = z[o]; tb[pix] = t[o]; bb[pix, 0] = u[o]; bb[pix, 1] = v[o]
    return tb, bb, zb


def mix3(c, b): return c[:, 0] * (1 - b[:, :1] - b[:, 1:2]) + c[:, 1] * b[:, :1] + c[:, 2] * b[:, 1:2]


def shrink(a, W, H): return a.reshape(H, SS, W, SS, -1).mean((1, 3))


def blur(a, r):
    """A soft blur: the mean over 2r+1 pixels each way, twice."""
    a = np.asarray(a, np.float32); a = a[..., None] if a.ndim == 2 else a
    for _ in range(2):
        for ax in (0, 1):
            n = a.shape[ax]; c = np.concatenate([np.zeros_like(np.take(a, [0], ax), np.float64), np.cumsum(a, ax, np.float64)], ax); hi = np.minimum(np.arange(n) + r + 1, n); lo = np.maximum(np.arange(n) - r, 0)
            a = ((np.take(c, hi, ax) - np.take(c, lo, ax)) / (2 * r + 1)).astype(np.float32)
    return a


def spread(rgb, al):
    """Lets the colours run on past the edges of the shape, so that small copies get no dark rims."""
    acc, wt = rgb * al, al.copy()
    for r in (1, 3, 9, 27, 80):
        k = blur(al, r); miss = np.clip(1 - wt, 0, 1) * np.clip(k * 40, 0, 1); acc = acc + miss * blur(rgb * al, r) / np.maximum(k, 1e-4); wt = wt + miss
    return np.where(al > 0.98, rgb, acc + np.clip(1 - wt, 0, 1) * (rgb * al).sum((0, 1)) / max(al.sum(), 1))


def paint(X, Z, W, H, uv, N, wood, seed, tex, green, thick, gain, tint=(1, 1, 1)):
    """A picture of triangles: colour with alpha, normals and occlusion. N is in the picture's frame, z to the eye."""
    diff, nor, arm = tex; cut = diff.shape[2] == 4 and green is None
    keep = (lambda t, b: pick(diff, mix3(uv[t], b))[:, 3] > 110) if cut else None
    t, b, z = raster(X * SS, Z, W * SS, H * SS, keep=keep); on = t >= 0; q, b = t[on], b[on]; w = mix3(uv[q], b)
    c = pick(diff, w)[:, :3] / 255.0
    if green is not None:
        leaf = ~wood[q]; g = np.array(green) / 255.0; L = c.mean(1); lm = L[leaf].mean() if leaf.any() else 1; r = np.modf(np.sin(seed[q] * 12.9898) * 43758.5453)[0]
        tone = np.clip(L / lm, 0.35, 1.9)[:, None] ** 0.7 * (1 + 0.14 * r[:, None]) * (1 + 0.10 * r[:, None] * np.array([1, 0.2, -0.6])); c = np.where(leaf[:, None], np.clip(g * tone, 0, 1), c * 0.8)
    c = c if tint == (1, 1, 1) else (c * 0.68 + c.mean(1, keepdims=True) * 0.32) * np.array(tint); n = unit(mix3(N[q], b)); n *= np.where(n[:, 2:] < 0, -1, 1); full = np.zeros((W * H * SS * SS, 3), np.float32); al = on.astype(np.float32)[:, None]
    full[on] = c; col = shrink(full * al, W, H); a = shrink(al, W, H); full[on] = n; nn = shrink(full, W, H)
    dz = np.zeros((W * H * SS * SS, 1), np.float32); dz[on, 0] = z[on]; zz = shrink(dz, W, H) / np.maximum(a, 1e-4)
    col = col / np.maximum(a, 1e-4); nn = nn / np.maximum(a, 1e-4); r = max(2, int(0.06 * max(W, H))); front = blur(zz * a, r) / np.maximum(blur(a, r), 1e-3) + 0.15 * thick
    ao = np.clip(1 - 0.75 * np.clip((front - zz) / (0.6 * thick + 1e-6), 0, 1), 0.3, 1); dens = np.clip(blur(a, r) * 1.2, 0, 1); ao = 1 - (1 - ao) * dens
    full[on] = pick(arm, w)[:, :3] / 255.0; m = shrink(full, W, H) / np.maximum(a, 1e-4)
    a = 1 - (1 - np.clip(a, 0, 1)) ** gain
    nn = unit(np.concatenate([nn[..., :2] * 0.7, np.maximum(nn[..., 2:], 0.05) + 0.35], -1))
    rgb = spread(col, a); nn = unit(spread(nn, a)); ao = spread(ao, a); rough = spread(m[..., 1:2], a)
    return np.concatenate([rgb, a], -1), nn * 0.5 + 0.5, np.concatenate([ao, rough, np.zeros_like(ao)], -1)


# ---- meshes

class Mesh:
    """Points, normals, tangents, picture coordinates and how deep in the crown; triangles in two groups: bark, leaves."""
    def __init__(self): self.v = [[], [], [], [], []]; self.t = [[], []]; self.n = 0

    def add(self, group, P, N, T, uv, shade, tri):
        for l, a in zip(self.v, (P, N, T, uv, np.broadcast_to(shade, (len(P),)))): l.append(np.asarray(a, np.float32))
        self.t[group].append(np.asarray(tri, np.int64) + self.n); self.n += len(P)

    def done(self):
        v = [np.concatenate(l) if l else np.zeros((0, d), np.float32) for l, d in zip(self.v, (3, 3, 4, 2, 1))]
        return v, [np.concatenate(t).reshape(-1, 3) if t else np.zeros((0, 3), np.int64) for t in self.t]


def tangents(P, N, uv, tri):
    d1, d2 = P[tri[:, 1]] - P[tri[:, 0]], P[tri[:, 2]] - P[tri[:, 0]]; e1, e2 = uv[tri[:, 1]] - uv[tri[:, 0]], uv[tri[:, 2]] - uv[tri[:, 0]]
    det = e1[:, 0] * e2[:, 1] - e2[:, 0] * e1[:, 1]; det = np.where(np.abs(det) < 1e-14, 1e-14, det)[:, None]
    tu = (d1 * e2[:, 1:] - d2 * e1[:, 1:]) / det; tv = (d2 * e1[:, :1] - d1 * e2[:, :1]) / det; U, V = np.zeros_like(P), np.zeros_like(P)
    for c in range(3): np.add.at(U, tri[:, c], tu); np.add.at(V, tri[:, c], tv)
    t = unit(U - N * (U * N).sum(1, keepdims=True)); w = np.where((np.cross(N, t) * V).sum(1) < 0, -1.0, 1.0)
    return np.concatenate([t, w[:, None]], 1)


def tube(m, rings, along, u0, u1, vmap, shade=1.0):
    """Skin over rings of points [K,S,3]; along: metres at each ring; vmap: metres -> list of pieces (from, to, v at both)."""
    K, S = rings.shape[:2]; c = np.concatenate([rings, rings[:, :1]], 1); s = np.linspace(u0, u1, S + 1)
    for a, b, va, vb in vmap(along[0], along[-1]):
        l = np.r_[a, along[(along > a + 1e-4) & (along < b - 1e-4)], b]; j = np.clip(np.searchsorted(along, l, 'right') - 1, 0, K - 2); f = ((l - along[j]) / np.maximum(along[j + 1] - along[j], 1e-9)).clip(0, 1)[:, None, None]
        g = c[j] * (1 - f) + c[j + 1] * f; k = len(l); P = g.reshape(-1, 3)
        # Normals from the whole tube, so that the joints between pieces do not show.
        wide = np.roll(c[:, :-1], -1, 1) - np.roll(c[:, :-1], 1, 1); wide = np.concatenate([wide, wide[:, :1]], 1); far = np.gradient(c, along, axis=0); n0 = unit(np.cross(far, wide))
        if (n0 * (c - c[:, :-1].mean(1, keepdims=True))).sum() < 0: n0 = -n0
        N = unit(n0[j] * (1 - f) + n0[j + 1] * f).reshape(-1, 3)
        uv = np.stack([np.tile(s, k), np.repeat(va + (vb - va) * (l - a) / max(b - a, 1e-9), S + 1)], 1)
        q = (np.arange(k - 1)[:, None] * (S + 1) + np.arange(S)).reshape(-1); tri = np.concatenate([np.stack([q, q + 1, q + S + 2], 1), np.stack([q, q + S + 2, q + S + 1], 1)])
        fn = np.cross(P[tri[:, 1]] - P[tri[:, 0]], P[tri[:, 2]] - P[tri[:, 0]])
        if (fn * N[tri[:, 0]]).sum() < 0: tri = tri[:, ::-1]
        m.add(0, P, N, tangents(P, N, uv, tri), uv, shade, tri)


def limb(pts, sides, steps, stem=False):
    """Rings of a thinner tube through the middle of a branch's points."""
    c = pts.mean(0); w, V = np.linalg.eigh((pts - c).T @ (pts - c)); ax = V[:, 2]; t = (pts - c) @ ax; lo, hi = t.min(), t.max(); at = np.linspace(lo, hi, steps + 1); C, r = [], []
    for k in at:
        j = np.argsort(np.abs(t - k))[:10 if stem else 5]; o = np.median(pts[j], 0); C.append(o + ax * (k - o @ ax + c @ ax)); d = pts[j] - o; d = d - np.outer(d @ ax, ax); r.append(np.median(np.linalg.norm(d, axis=1)))
    C, r = np.array(C), np.array(r); r = r if stem else np.minimum(r, np.median(r) * 2); along = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; T = unit(np.gradient(C, axis=0)); up = np.array([0, 1.0, 0]) if abs(ax[1]) < 0.9 else np.array([1.0, 0, 0])
    a = unit(np.cross(T, up)); b = np.cross(a, T); th = np.arange(sides) / sides * 2 * np.pi - np.pi / 2; r = r * (1.12 if sides < 6 else 1.03)
    return C[:, None] + r[:, None, None] * (np.cos(th)[None, :, None] * a[:, None] + np.sin(th)[None, :, None] * b[:, None]), along, float(r.mean())


def slice_at(c, y):
    """Where a level plane cuts the triangles c [n,3,3]: pieces of line [m,2,2] in x and z."""
    s = c[:, :, 1] > y; k = s.any(1) & ~s.all(1); c, s = c[k], s[k]; odd = np.where(s.sum(1) == 1, s.argmax(1), (~s).argmax(1)); i = np.arange(len(c)); a = c[i, odd]; out = []
    for d in (1, 2): b = c[i, (odd + d) % 3]; f = (y - a[:, 1]) / (b[:, 1] - a[:, 1]); out.append((a + (b - a) * f[:, None])[:, [0, 2]])
    return np.stack(out, 1)


def trunk_rings(c, ys, sides):
    """Outline of a trunk at the heights ys. c: corners. Returns the middle [K,2] and radius [K,sides]."""
    mid, rad = [], []; th = np.arange(sides) / sides * 2 * np.pi; D = np.stack([np.cos(th), np.sin(th)], 1)
    top = c[:, :, 1].max()
    for y in ys:
        q = slice_at(c, float(np.clip(y, 0.02, top - 0.03))); L = np.linalg.norm(q[:, 1] - q[:, 0], axis=1); mid.append((q.mean(1) * L[:, None]).sum(0) / L.sum())
    ys = np.maximum(ys, SOIL); mid = np.array(mid); low = ys < 0.8
    if low.any() and not low.all(): mid[low] = mid[~low][0]
    for y, o in zip(ys, mid):
        q = slice_at(c, float(np.clip(y, 0.02, top - 0.03))) - o; e = q[:, 1] - q[:, 0]; cr = lambda a, b: a[..., 0] * b[..., 1] - a[..., 1] * b[..., 0]
        with np.errstate(divide='ignore', invalid='ignore'): s = -cr(D[:, None], q[None, :, 0]) / cr(D[:, None], e[None])
        r = (D[:, None] * (q[None, :, 0] + s[..., None] * e[None])).sum(-1); r = np.where((s >= 0) & (s <= 1) & (r > 0), r, np.nan); bad = np.isnan(r).all(1); r[bad, 0] = 0; r = np.nanmax(r, 1)
        if bad.any() and not bad.all(): j = np.arange(sides); r = np.interp(j, j[~bad], r[~bad], period=sides)
        rad.append(r)
    return mid, np.array(rad)


def thin(P, N, uv, I, target):
    """Takes away the points that matter least until target triangles are left. Seams of the picture stay whole."""
    w = weld(P); nv = w.max() + 1; pos = np.zeros((nv, 3)); pos[w] = P; T = [list(map(int, t)) for t in I if len({w[t[0]], w[t[1]], w[t[2]]}) == 3]; w = w.tolist(); alive = [True] * len(T); at = [set() for _ in range(nv)]
    Q = np.zeros((nv, 4, 4)); edges = {}
    for i, t in enumerate(T):
        a, b, c = (pos[w[x]] for x in t); n = np.cross(b - a, c - a); L = np.linalg.norm(n) + 1e-12; p = np.r_[n / L, -n @ a / L]; q = np.outer(p, p) * L
        for x in t: at[w[x]].add(i); Q[w[x]] += q
        for j in range(3): e = (w[t[j]], w[t[(j + 1) % 3]]); edges.setdefault((min(e), max(e)), []).append(i)
    for (a, b), f in edges.items():
        if len(f) == 1:
            t = T[f[0]]; n = np.cross(pos[w[t[1]]] - pos[w[t[0]]], pos[w[t[2]]] - pos[w[t[0]]]); d = pos[b] - pos[a]; m = np.cross(d, n); L = np.linalg.norm(m) + 1e-12; p = np.r_[m / L, -m @ pos[a] / L]; q = np.outer(p, p) * (d @ d) * 20; Q[a] += q; Q[b] += q
    hom = np.c_[pos, np.ones(nv)]; stamp = [0] * nv; heap = []
    def push(a, b): h = hom[b]; d = pos[a] - pos[b]; heapq.heappush(heap, (float(h @ (Q[a] + Q[b]) @ h) + 1e-7 * float(d @ d), a, b, stamp[a], stamp[b]))
    for a, b in edges: push(a, b); push(b, a)
    left = len(T)
    while heap and left > target:
        _, a, b, sa, sb = heapq.heappop(heap)
        if stamp[a] != sa or stamp[b] != sb: continue
        both = at[a] & at[b]
        if not both: continue
        na = {w[x] for i in at[a] for x in T[i]}; nb = {w[x] for i in at[b] for x in T[i]}
        if len(na & nb) != len(both) + 2: continue
        go = {}
        for i in both:
            x = next(x for x in T[i] if w[x] == a); y = next(y for y in T[i] if w[y] == b); go.setdefault(x, y)
        ok = True
        for i in at[a] - both:
            t = T[i]; x = next(x for x in t if w[x] == a)
            if x not in go: ok = False; break
            p = [pos[w[y]] for y in t]; q = [pos[b] if w[y] == a else pos[w[y]] for y in t]; n0 = np.cross(p[1] - p[0], p[2] - p[0]); n1 = np.cross(q[1] - q[0], q[2] - q[0])
            if n0 @ n1 < 0.2 * np.linalg.norm(n0) * np.linalg.norm(n1): ok = False; break
        if not ok: continue
        for i in both:
            alive[i] = False; left -= 1
            for x in T[i]: at[w[x]].discard(i)
        for i in list(at[a]): T[i] = [go[x] if w[x] == a else x for x in T[i]]; at[b].add(i)
        at[a].clear(); Q[b] += Q[a]; stamp[a] += 1; stamp[b] += 1
        for c in {w[x] for i in at[b] for x in T[i]} - {b}: push(b, c); push(c, b)
    T = np.array([t for t, a in zip(T, alive) if a]); u, inv = np.unique(T, return_inverse=True)
    return P[u], N[u], uv[u], inv.reshape(-1, 3)


# ---- one tree after another

def pack(sizes, W, H):
    """Shelves: where each picture goes, or None."""
    o = sorted(range(len(sizes)), key=lambda i: -sizes[i][1]); at = [None] * len(sizes); x = y = row = 0
    for i in o:
        w, h = sizes[i]
        if x + w > W: x, y, row = 0, y + row, 0
        if y + h > H or w > W: return None
        at[i] = (x, y); x += w; row = max(row, h)
    return at


def far_view(job):
    """A picture of the whole tree from one side."""
    i, name, side, ppm, box, green, foot = job; spec = TREES[i]; g = Gltf(i); X, Z, U, N, wood, seed, sets, off = [], [], [], [], [], [], [], 0
    parts = g.parts(name); W, H = box[2], box[3]; layers = []
    for mat, (P, Nn, uv, I) in parts.items():
        P = P - np.array([foot[0], 0, foot[1]], np.float32)
        ax, sg = ((0, 1), (2, 1)) if side == 0 else ((2, -1), (0, 1))
        c = P[I]; x = c[..., ax[0]] * ax[1]; z = c[..., sg[0]] * sg[1]; px = np.stack([(x - box[0]) * ppm, (box[1] - c[..., 1]) * ppm], -1).astype(np.float32)
        n = np.stack([Nn[:, ax[0]] * ax[1], Nn[:, 1], Nn[:, sg[0]] * sg[1]], 1)[I]; leaf = spec['foliage'] in mat
        if leaf: lab = islands(len(P), I)[I[:, 0]]; cut = np.nonzero(np.r_[True, np.diff(lab) != 0])[0]; cnt = np.diff(np.r_[cut, len(lab)]); wd = np.repeat(cnt >= 30, cnt); sd = np.repeat(np.arange(len(cnt)), cnt)
        else: wd = np.ones(len(I), bool); sd = np.zeros(len(I))
        if uv is None: uv = np.zeros((len(P), 2), np.float32) + 0.5
        tx = maps(i, mat if not mat.endswith('dead_branches') and not mat.endswith('branches_dead') else i + ('_bark' if 'tree' in i else '_branches'))
        if 'trunk' in mat and spec['scan']: tx = maps(i, i + '_bark'); uv = np.stack([np.arctan2(P[:, 2], P[:, 0]) / 6.2832, P[:, 1] / TILE], 1)
        layers.append((px, z.astype(np.float32), uv[I], n, wd, sd, tx, leaf))
    # Leaves and wood have different pictures: draw each, then put them together by which is nearer.
    done = []
    for px, z, uv, n, wd, sd, tx, leaf in layers:
        t, b, zb = raster(px * SS, z, W * SS, H * SS, keep=(lambda t, b: pick(tx[0], mix3(uv[t], b))[:, 3] > 110) if leaf and green is None and tx[0].shape[2] == 4 else None)
        on = t >= 0; q, b = t[on], b[on]; w = mix3(uv[q], b); c = pick(tx[0], w)[:, :3] / 255.0
        if leaf and green is not None:
            lf = ~wd[q]; L = c.mean(1); r = np.modf(np.sin(sd[q] * 12.9898) * 43758.5453)[0]
            c = np.where(lf[:, None], np.clip(np.array(green) / 255 * np.clip(L / L[lf].mean(), 0.35, 1.9)[:, None] ** 0.7 * (1 + 0.14 * r[:, None]), 0, 1), c * 0.8)
        if leaf: c = c if 'tint' not in spec else (c * 0.68 + c.mean(1, keepdims=True) * 0.32) * np.array(spec['tint'])
        elif 'wood' in spec: c = np.clip(c * np.array(spec['wood']) / 255.0 / (tx[0][::8, ::8, :3].mean((0, 1)) / 255.0), 0, 1)
        nn = unit(mix3(n[q], b)); nn *= np.where(nn[:, 2:] < 0, -1, 1); c = c if leaf else c * 0.8; done.append((on, zb, c.astype(np.float32), nn.astype(np.float32)))
    size = W * H * SS * SS; Zb = np.full(size, -np.inf, np.float32); C = np.zeros((size, 3), np.float32); Nn = np.zeros((size, 3), np.float32)
    for on, zb, c, nn in done:
        k = zb > Zb; Zb[k] = zb[k]; f = np.zeros((size, 3), np.float32); f[on] = c; C[k] = f[k]; f[on] = nn; Nn[k] = f[k]
    on = np.isfinite(Zb).astype(np.float32)[:, None]; a = shrink(on, W, H); div = np.maximum(a, 1e-4); col = shrink(C, W, H) / div; nn = shrink(Nn, W, H) / div; zz = shrink(np.where(on > 0, Zb[:, None], 0), W, H) / div
    r = max(3, W // 14); front = blur(zz * a, r) / np.maximum(blur(a, r), 1e-3); half = W / ppm * 0.18; ao = np.clip(0.75 + 0.5 * (zz - front) / half, 0.3, 1)
    # The depth of the crown is painted in a little, since a flat card cannot shade itself.
    a = 1 - (1 - np.clip(a, 0, 1)) ** 1.15; col = col * (0.62 + 0.38 * ao); u = np.linspace(-1, 1, W)[None, :, None] * np.ones((H, 1, 1)); nn = np.concatenate([nn[..., :1] * 0.45 + u * 0.5, nn[..., 1:2] * 0.45 + 0.1, np.maximum(nn[..., 2:], 0) * 0.5 + 0.5], -1)
    rgb = spread(col, a); nn = unit(spread(unit(nn), a)); ao = spread(ao, a)
    return np.concatenate([rgb, a], -1), nn * 0.5 + 0.5, np.concatenate([ao, np.full_like(ao, 0.8), np.zeros_like(ao)], -1)


def foot_bake(i, name, part, uvs, mid_of, rad_of, bark, size=1024):
    """The scanned foot of a trunk, unrolled: one turn wide, from below the ground up to FOOT."""
    P, N, _, I = part; c = P[I].astype(np.float64); k = (c[..., 1].min(1) < FOOT + 0.2); c, uv, nn = c[k], uvs[k], N[I[k]]; diff, nor, arm = maps(i, f'{i}_trunk_{name}')
    o = mid_of(c[..., 1]); d = c[..., [0, 2]] - o; th = np.arctan2(d[..., 1], d[..., 0]) / (2 * np.pi); r = np.hypot(d[..., 0], d[..., 1]); th = th - np.round(th - th[:, :1]); th -= np.floor(th.min(1))[:, None]
    good = (uv.max((1, 2)) <= 1.001) & (uv.min((1, 2)) >= -0.001) & (np.ptp(th, axis=1) < 0.5); c, uv, nn, th, r = c[good], uv[good], nn[good], th[good], r[good]
    e1, e2 = c[:, 1] - c[:, 0], c[:, 2] - c[:, 0]; f1, f2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]; det = f1[:, 0] * f2[:, 1] - f2[:, 0] * f1[:, 1]; det = np.where(np.abs(det) < 1e-14, 1e-14, det)[:, None]
    tu = unit((e1 * f2[:, 1:] - e2 * f1[:, 1:]) / det); tv = -unit((e2 * f1[:, :1] - e1 * f2[:, :1]) / det)
    y = (FOOT - c[..., 1]) / (FOOT + SOLE) * size; X = np.concatenate([np.stack([(th - s) * size, y], -1) for s in (0, 1)]); n = len(c)
    t, b, z = raster(X * 2, np.concatenate([r, r]), size * 2, size * 2); on = t >= 0; q = t[on] % n; b = b[on]; w = mix3(uv[q], b)
    m = pick(nor, w)[:, :3] / 127.5 - 1; nw = unit(tu[q] * m[:, :1] + tv[q] * m[:, 1:2] + unit(mix3(nn[q], b)) * m[:, 2:3])
    yy, xx = np.divmod(np.nonzero(on)[0], size * 2); ang = (xx + 0.5) / (size * 2) * 2 * np.pi; h = FOOT - (yy + 0.5) / (size * 2) * (FOOT + SOLE); base, up, side = rad_of(ang, h)
    loc = np.stack([(nw * side).sum(1), (nw * up).sum(1), (nw * base).sum(1)], 1); loc[:, 2] = np.maximum(loc[:, 2], 0.15)
    near = pick(diff, w)[:, :3][(h > FOOT - 0.9)].mean(0) / 255.0; like = np.clip(bark[0].mean((0, 1)) / near, 0.4, 1.6); up_ = np.clip((np.linspace(FOOT, -SOLE, size) - 0.2) / (FOOT - 0.8), 0, 1)[:, None, None]
    out = []; al = on.astype(np.float32).reshape(size, 2, size, 2, 1).mean((1, 3)); bl = np.clip((np.linspace(FOOT, -SOLE, size) - (FOOT - 0.55)) / 0.5, 0, 1)[:, None, None]; bl = bl * bl * (3 - 2 * bl)
    for v, tile in ((pick(diff, w)[:, :3] / 255.0, bark[0]), (unit(loc) * 0.5 + 0.5, bark[1]), (pick(arm, w)[:, :3] / 255.0, bark[2])):
        f = np.zeros((size * size * 4, 3), np.float32); f[on] = v; f = f.reshape(size, 2, size, 2, 3).mean((1, 3)) / np.maximum(al, 1e-4); rows = np.round((FOOT - np.linspace(FOOT, -SOLE, size)) / TILE * size).astype(int) % size
        f = spread(f, al); f = f * (1 - up_ + up_ * like) if not out else f; out.append(f * (1 - bl) + tile[rows] * bl)
    return out


def make(i):
    t0 = time.time(); spec = TREES[i]; g = Gltf(i); names = list(spec['names']); rng = np.random.default_rng(7); kinds = {}; trees = {}
    for n in names:
        parts = g.parts(n); leaf = next(p for m, p in parts.items() if spec['foliage'] in m); T = twigs(leaf, spec, kinds); trees[n] = dict(parts=parts, twigs=T)
        lo = np.min([p[0].min(0) for p in parts.values()], 0); hi = np.max([p[0].max(0) for p in parts.values()], 0); trees[n]['box'] = (lo, hi)
        low = [p for m, p in parts.items() if spec['trunk'] and spec['trunk'] in m] or [p for m, p in parts.items() if any(m.endswith(b.strip('$')) for b in spec['bark'])]
        q = np.concatenate([p[0] for p in low]); y0 = q[:, 1].min(); near = q[q[:, 1] < max(0.12, y0 + 0.12)]; trees[n]['foot'] = ((near.min(0) + near.max(0)) / 2)[[0, 2]]
    every = [k for l in kinds.values() for k in l]; print(f'{i}: {len(every)} kinds of twig, copies {[len(trees[n]["twigs"]) for n in names]}, {time.time() - t0:.0f} s', flush=True)

    # Pictures: the whole trees at the bottom, the twigs above them in the largest size that fits.
    A = 2048; Hf = spec['far']; tall = max(t['box'][1][1] for t in trees.values()); ppm = (Hf - 12) / (tall * 1.02); views = []
    for n in names:
        lo, hi = trees[n]['box']; f = trees[n]['foot']; top = hi[1] * 1.01
        for side in (0, 1):
            a, b = (lo[0] - f[0], hi[0] - f[0]) if side == 0 else (f[1] - hi[2], f[1] - lo[2]); w = int(np.ceil((b - a) * 1.03 * ppm)) + 6; h = int(np.ceil((top + 0.1) * ppm)) + 6
            views.append((i, n, side, ppm, ((a + b) / 2 - w / ppm / 2, top + 3 / ppm, w, h), spec['green'], f))
    where = pack([(v[4][2], v[4][3]) for v in views], A, A); strip = max(y + v[4][3] for (x, y), v in zip(where, views)); room = A - strip
    faces = []
    for k in every:
        for v in ('front', 'edge') if not spec.get('leaf') and i != 'tree_small_02' else ('front',):
            a = [0, 1, 2] if v == 'front' else [0, 2, 1]; q = k.P[:, a]; k.cells[v] = dict(lo=q[:, :2].min(0), hi=q[:, :2].max(0), ax=a); faces.append((k, v))
    scale = 4000.0
    while True:
        px = [tuple(np.ceil((k.cells[v]['hi'] - k.cells[v]['lo']) * scale).astype(int) + 8) for k, v in faces]; at = pack(px, A, room)
        if at: break
        scale *= 0.985
    colour, normal, mask = np.zeros((A, A, 4), np.float32), np.zeros((A, A, 3), np.float32) + [0.5, 0.5, 1], np.ones((A, A, 3), np.float32); tex = maps(i, next(m for m in trees[names[0]]['parts'] if spec['foliage'] in m))
    for (k, v), (w, h), (x, y) in zip(faces, px, at):
        c = k.cells[v]; q = k.P[:, c['ax']]; n = k.N[:, c['ax']]; X = np.stack([(q[:, 0] - c['lo'][0]) * scale + 4, (c['hi'][1] - q[:, 1]) * scale + 4], 1)[k.I].astype(np.float32); isl = islands(len(k.P), k.I)[k.I[:, 0]]
        o = paint(X, q[:, 2][k.I].astype(np.float32), w, h, k.uv[k.I], n[k.I], k.wood, isl, tex, spec['green'], float(np.ptp(q[:, 2])), 1.0 if spec['green'] is None else 1.7, spec.get('tint', (1, 1, 1)))
        for full, part in zip((colour, normal, mask), o): full[y:y + h, x:x + w] = part
        c['uv'] = ((x + 4) / A, 1 - (y + 4 + (c['hi'][1] - c['lo'][1]) * scale) / A, (x + 4 + (c['hi'][0] - c['lo'][0]) * scale) / A, 1 - (y + 4) / A)
    print(f'  twigs at {scale:.0f} pixels a metre, whole trees at {ppm:.0f}, {time.time() - t0:.0f} s', flush=True)
    with ProcessPoolExecutor(3) as ex:
        for (x, y), v, o in zip(where, views, ex.map(far_view, views)):
            w, h = v[4][2:]; y += room
            for full, part in zip((colour, normal, mask), o): full[y:y + h, x:x + w] = part
            trees[v[1]].setdefault('far', []).append((v[4], (x / A, 1 - (y + h) / A, (x + w) / A, 1 - y / A)))
    empty = ~(colour[..., :3].any(-1)); colour[empty, :3] = colour[~empty][:, :3].mean(0); save(i, 'leaves', colour, normal, mask); print(f'  pictures, {time.time() - t0:.0f} s', flush=True)

    # Bark: the feet of the trunks from the top down, then the repeating piece.
    sets = {m for t in trees.values() for m in t['parts']}; bn = next((m for m in sets if any(m.endswith(b.strip('$')) for b in spec['bark']))); S = 1024
    src = picture_set(i, bn, S, spec); src[0] = src[0] if 'wood' not in spec else np.clip(src[0] * (np.array(spec['wood']) / 255.0 / src[0].mean((0, 1))), 0, 1); feet = len(names) if spec['scan'] else 1 if spec['trunk'] else 0; rows = feet + 1
    bark = [np.zeros((S * rows, S, 3), np.float32) for _ in range(3)]
    for full, s in zip(bark, src): full[S * feet:] = s
    if spec['trunk'] and not spec['scan']:
        for full, k in zip(bark, ('diff', 'nor_gl', 'arm')): full[:S] = picture(i, i, k, (S, S))[..., :3] / 255.0
    pad = 3 / (S * rows)

    def repeats(a, b):
        if rows == 1: return [(a, b, a / TILE, b / TILE)]
        out = []; x = a
        while x < b - 1e-4: e = min(b, (np.floor(x / TILE + 1e-6) + 1) * TILE); f0 = x / TILE - np.floor(x / TILE + 1e-6); f1 = f0 + (e - x) / TILE; h = 1 / rows - 2 * pad; out.append((x, e, pad + f0 * h, pad + f1 * h)); x = e
        return out

    out = []
    for ti, n in enumerate(names):
        t = trees[n]; parts = t['parts']; foot = np.array([t['foot'][0], 0, t['foot'][1]]); lo, hi = t['box']; levels = []
        ext = np.array([o[3] + (k.c @ o[1]) * o[2] for o in t['twigs'] for k in [o[0]]]) - foot; clo, chi = ext.min(0), ext.max(0); mid = (clo + chi) / 2; mid[1] = clo[1] + 0.38 * (chi[1] - clo[1]); axes = np.maximum((chi - clo) / 2, 0.05) * [1, 1.25, 1]
        rounded = lambda p: unit((p - mid) / axes ** 1.4)
        depth = lambda p: np.clip(0.35 + 0.75 * np.linalg.norm((p - mid) / axes, axis=-1) ** 1.3, 0.35, 1)
        tr = next((p for m, p in parts.items() if spec['trunk'] and spec['trunk'] in m), None); limbs = []
        for m, p in parts.items():
            if not any(m.endswith(b.strip('$')) for b in spec['bark']) and not any(d in m for d in spec['dead']): continue
            w = weld(p[0]); lab = islands(w.max() + 1, w[p[3]]); pos = np.zeros((w.max() + 1, 3)); pos[w] = p[0]; tl = lab[w[p[3][:, 0]]]; dead = any(d in m for d in spec['dead'])
            for u, c in zip(*np.unique(tl, return_counts=True)):
                if c >= (27 if spec.get('leaf') else 14): limbs.append((int(c), pos[np.unique(w[p[3][tl == u]])] - foot, dead))
        limbs.sort(key=lambda l: -np.linalg.norm(np.ptp(l[1], axis=0)) * np.sqrt(l[0])); main = limbs.pop(0) if not spec['trunk'] else None
        if tr is not None and spec['scan']:
            c = tr[0][tr[3]] - foot; uvs = tr[2][tr[3]] if tr[2] is not None else Gltf(spec['borrow']).parts(n)[f'{spec["borrow"]}_trunk_{n}']
            if tr[2] is None: uvs = uvs[2][uvs[3]]
            fy = np.linspace(-SOLE, FOOT, 40); fm, fr = trunk_rings(c, fy, 48)

            def mid_of(y): return np.stack([np.interp(y, fy, fm[:, 0]), np.interp(y, fy, fm[:, 1])], -1)
            ring = np.stack([fm[:, None, 0] + fr * np.cos(np.arange(48) / 48 * 2 * np.pi), np.repeat(fy[:, None], 48, 1), fm[:, None, 1] + fr * np.sin(np.arange(48) / 48 * 2 * np.pi)], -1)
            a_ = np.roll(ring, -1, 1) - np.roll(ring, 1, 1); b_ = np.gradient(ring, fy, axis=0); nr = unit(np.cross(b_, a_))

            def rad_of(ang, h):
                s = ang / (2 * np.pi) * 48; j = np.floor(s).astype(int); f = (s - j)[:, None]; r = np.clip((h + SOLE) / (FOOT + SOLE) * 39, 0, 38.999); q = r.astype(int); e = (r - q)[:, None]
                v = unit((nr[q, j % 48] * (1 - f) + nr[q, (j + 1) % 48] * f) * (1 - e) + (nr[q + 1, j % 48] * (1 - f) + nr[q + 1, (j + 1) % 48] * f) * e); up = np.array([0, 1.0, 0]); up = unit(up - v * v[:, 1:2]); s = np.stack([-np.sin(ang), 0 * ang, np.cos(ang)], 1); s = unit(s - v * (s * v).sum(1, keepdims=True) - up * (s * up).sum(1, keepdims=True)); return v, up, s
            pics = foot_bake(i, n, (tr[0] - foot.astype(np.float32), tr[1], None, tr[3]), uvs, mid_of, rad_of, src)
            for full, p in zip(bark, pics): full[S * ti:S * (ti + 1)] = p
        for lv in ('near', 'mid'):
            m = Mesh(); L = {**spec[lv], **spec.get('more', {}).get(n, {}).get(lv, {})}; (sides, rings, bs, small) = L['tubes']
            if tr is not None and spec['scan']:
                top = c[..., 1].max(); yl = np.r_[-SOLE, 0.0, 0.12, 0.3, 0.55, 0.9, 1.4, FOOT] if lv == 'near' else np.r_[-SOLE, 0.0, 0.5, FOOT]; ns = sides * 2 if lv == 'near' else sides; o, r = trunk_rings(c, yl, ns); r[0] *= 0.8; th = np.arange(ns) / ns * 2 * np.pi
                skin = lambda o, r, y, th: np.stack([o[:, None, 0] + r * np.cos(th), np.repeat(y[:, None], len(th), 1), o[:, None, 1] + r * np.sin(th)], -1)
                tube(m, skin(o, r, yl, th), yl, 0, 1, lambda a, b: [(a, b, 1 - (ti + 1) / rows + pad, 1 - ti / rows - pad)])
                yu = np.linspace(FOOT, top - 0.02, max(3, rings - len(yl))); th = np.arange(sides) / sides * 2 * np.pi; o, r = trunk_rings(c, yu, sides); r = np.maximum(r, 0.012); tube(m, skin(o, r, yu, th), yu - FOOT, 0, 1, repeats)
            elif tr is not None:
                p = thin(tr[0] - foot.astype(np.float32), tr[1], tr[2], tr[3], spec['solid' if lv == 'near' else 'solid_mid']); uv = np.stack([p[2][:, 0], 1 - p[2][:, 1] / rows], 1); nn = unit(p[1]); m.add(0, p[0], nn, tangents(p[0], nn, uv, p[3]), uv, 1.0, p[3])
            if main:
                R, al, r = limb(main[1], sides, rings, True)
                if R[0, :, 1].mean() > R[-1, :, 1].mean(): R, al = R[::-1], al[-1] - al[::-1]
                R = np.concatenate([R[:1] - [0, SOLE * 0.5, 0], R]); al = np.r_[0, al + SOLE * 0.5]; tube(m, R, al, 0, max(1, round(2 * np.pi * r / TILE * 4)) / 4, repeats)
            for q, (cnt, p, dead) in enumerate(limbs):
                ln = np.linalg.norm(np.ptp(p, axis=0)); big = cnt >= (50 if spec['green'] else 200 if i == 'tree_small_02' else 60); s, k = (bs, 3 if lv == 'near' else L.get('bend', 2)) if big else (3, small)
                if lv == 'mid' and dead or k == 0 or q >= L.get('limbs', 9999): continue
                if i == 'tree_small_02': k = min(k, 2 if lv == 'near' else 1)
                if big and lv == 'near' and ln < 1.0 and i in ('fir_tree_01', 'pine_tree_01'): k = 2
                R, al, r = limb(p, s, k); st = rng.uniform(0, max(0, TILE - al[-1])) if al[-1] < TILE else 0; u = rng.uniform(); tube(m, R, al + st, u, u + max(0.08, min(1, 2 * np.pi * r / TILE)), repeats, depth(p.mean(0)[None])[0])
            T = t['twigs']; order = np.lexsort((np.round(ext[:, 0]), np.round(ext[:, 2]), np.round(ext[:, 1] * 2))); share = L['keep'] if L['keep'] <= 1 else min(1, L['keep'] / len(T)); grow = L['grow'] if share < 1 or L['keep'] == 1 else 1.0
            size = np.array([o[0].size[:2].prod() * o[2] ** 2 for o in T]); picks = np.zeros(len(T), bool); picks[order[np.floor(np.arange(int(len(T) * share)) / share).astype(int)]] = True
            if share < 1 and not spec.get('leaf') and i != 'tree_small_02': picks = size >= np.quantile(size, 1 - share)
            turn = 0
            for j in np.nonzero(picks)[0]:
                kd, R, k, tt = T[j]; turn += 1
                if lv == 'near': cards = [('front', L['card'] if not kd.bare else (1, 1))] + ([('edge', (1, L['edge']))] if L['edge'] and not kd.bare and kd.size[2] > 0.12 * kd.size[1] else [])
                elif L.get('edge'):
                    if kd.bare: continue
                    cards = [('front', (2, 1)), ('edge', (1, 1))]
                else:
                    if kd.bare: continue
                    cards = [('edge' if 'edge' in kd.cells and turn % 3 == 0 else 'front', (1, 1))]
                for v, (na, nl) in cards:
                    c_ = kd.cells[v]; a0, a1 = c_['lo'], c_['hi']; gx, gy = np.meshgrid(np.linspace(0, 1, nl + 1), np.linspace(0, 1, na + 1)); gx, gy = gx.ravel(), gy.ravel(); p = np.zeros((len(gx), 3)); p[:, 0] = a0[0] + gx * (a1[0] - a0[0]); p[:, 1] = a0[1] + gy * (a1[1] - a0[1])
                    key = (na, nl)
                    if key not in c_:
                        q = kd.mid[:, c_['ax']]; rr = np.array([(a1[0] - a0[0]) / max(nl, 1), (a1[1] - a0[1]) / max(na, 1)]) * 0.45 + 1e-6; w = np.exp(-(((q[None, :, :2] - p[:, None, :2]) / rr) ** 2).sum(-1)) * kd.area + 1e-9 * kd.area; c_[key] = (w * q[None, :, 2]).sum(1) / w.sum(1)
                    p[:, 2] = c_[key] if na * nl > 1 else 0; local = np.zeros_like(p); local[:, c_['ax']] = p; P = ((local * grow) @ kd.V.T + kd.c) @ R * k + tt - foot
                    face = (np.eye(3)[c_['ax'][2]] @ kd.V.T) @ R; o = rounded(P); face = face * (np.sign((face * o.mean(0)).sum()) or 1); N = unit(o * 0.8 + face * 0.28 + [0, 0.25, 0]); uv = np.stack([c_['uv'][0] + gx * (c_['uv'][2] - c_['uv'][0]), c_['uv'][1] + gy * (c_['uv'][3] - c_['uv'][1])], 1)
                    e = (np.arange(na)[:, None] * (nl + 1) + np.arange(nl)).ravel(); tri = np.concatenate([np.stack([e, e + 1, e + nl + 2], 1), np.stack([e, e + nl + 2, e + nl + 1], 1)]); m.add(1, P, N, tangents(P, N, uv, tri), uv, depth(P), tri)
            levels.append(m.done())
        m = Mesh()
        for side, (b, uv) in enumerate(t['far']):
            x0, y1, w, h = b; x1, y0 = x0 + w / ppm, y1 - h / ppm; q = np.array([[x0, y0], [x1, y0], [x1, y1], [x0, y1]]); P = np.zeros((4, 3)); P[:, 0 if side == 0 else 2] = q[:, 0] * (1 if side == 0 else -1); P[:, 1] = q[:, 1]
            N = unit(np.stack([P[:, 0] / max(abs(x0), 0.1) * 0.8, np.array([0.25, 0.25, 0.9, 0.9]), P[:, 2] / max(abs(x0), 0.1) * 0.8], 1)); U = np.array([[uv[0], uv[1]], [uv[2], uv[1]], [uv[2], uv[3]], [uv[0], uv[3]]]); tri = np.array([[0, 1, 2], [0, 2, 3]]); m.add(1, P, N, tangents(P, N, U, tri), U, 1.0, tri)
        levels.append(m.done()); out.append((n, levels)); print('  %s: ' % (n or i), ', '.join(f'{len(l[1][0])} + {len(l[1][1])}' for l in levels), 'triangles of bark + leaves', f'{time.time() - t0:.0f} s', flush=True)
    save(i, 'bark', *bark); write(OUT / f'{i}.bytes', out)


def picture_set(i, name, S, spec):
    """The repeating bark as three pictures of S by S."""
    if i == 'searsia_lucida':     # its bark is a strip of the one picture
        out = []
        for k in ('diff', 'nor_gl', 'arm'):
            im = picture(i, i, k)[..., :3]; h, w = im.shape[:2]; im = im[int(0.30 * h):int(0.95 * h), int(0.67 * w):int(0.98 * w)]; im = np.concatenate([im, im[:, ::-1]], 1); im = np.concatenate([im, im[::-1]], 0); out.append(np.asarray(Image.fromarray(im).resize((S, S), Image.LANCZOS)) / 255.0)
        return out
    n = name
    for old, new in (('_branches', '_branch'),):
        if not list((EXT / i).glob(f'{n}_diff_*')): n = n.replace(old, new)
    return [picture(i, n, k, (S, S))[..., :3] / 255.0 for k in ('diff', 'nor_gl', 'arm')]


def save(i, what, colour, normal, mask):
    OUT.mkdir(parents=True, exist_ok=True)
    for a, k in ((colour, 'diff'), (normal, 'nor'), (mask, 'arm')): Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(OUT / f'{i}_{what}_{k}.png', compress_level=4)


def write(f, trees):
    """Little endian. int trees; for each: string name (int length, bytes), int levels; for each level: int points; points, normals
    (3 floats), tangents (4), picture coordinates (2), shade (1), each as one run of floats; int groups; for each: int count, ints.
    Turned into Unity's left-handed space by a flip of x."""
    b = [struct.pack('<i', len(trees))]
    for name, levels in trees:
        s = name.encode(); b.append(struct.pack('<i', len(s)) + s + struct.pack('<i', len(levels)))
        for (P, N, T, uv, sh), tris in levels:
            P, N, T = P * [-1, 1, 1], N * [-1, 1, 1], T * [-1, 1, 1, -1]; b.append(struct.pack('<i', len(P)))
            for a in (P, N, T, uv, sh): b.append(a.astype('<f4').tobytes())
            b.append(struct.pack('<i', len(tris)))
            for t in tris: b.append(struct.pack('<i', t.size) + t[:, ::-1].astype('<i4').tobytes())
    f.write_bytes(b''.join(b)); print(f'  {f.name}: {f.stat().st_size / 1e6:.1f} MB', flush=True)


if __name__ == '__main__':
    for i in sys.argv[1:] or TREES: make(i)
