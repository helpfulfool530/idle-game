#!/usr/bin/env python3
"""
Makes the anglers in Assets/Resources/People: bodies with bones down to the finger tips, dressed, with their pictures.

    person.py            all of them
    person.py tom        only this one

The bodies, clothes, hair and skins are MakeHuman's, which its authors put into the public domain (CC0) in 2020. They come
from the npm package ara3d-data (CC0 as well), which this script downloads once into build/art. Needs numpy and Pillow.

A person is two kinds of files. <name>.bytes holds, little endian: the letters FOLK, the length of a JSON text, the text, and
then for all vertices the places (3 floats, in metres), the normals (4 signed bytes), the texture places (2 floats), the four
bones (4 bytes) and their shares (4 bytes), and the triangles (32 bits). The text names the bones (name, parent, head, tail)
and the parts (name, picture, bumps, first triangle point, count, kind). Pictures are <picture>.bytes, JPEG or PNG.
x is right, y up, z forward, as Unity has it, and the feet stand on y = 0.
"""
import gzip, io, json, os, struct, sys, tarfile, urllib.request
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__)); GAME = os.path.normpath(os.path.join(HERE, '../..')); OUT = os.path.join(GAME, 'Assets/Resources/People')
PACK = 'https://registry.npmjs.org/ara3d-data/-/ara3d-data-1.4.0.tgz'; KEPT = os.environ.get('PEOPLE_DATA') or os.path.join(GAME, 'build/art/people')

# Who they are. Age: 0 is 25 years, 1 is 90. The numbers behind "shape" are MakeHuman's own sliders.
FOLK = json.load(open(os.path.join(HERE, 'person.json')))


def fetch():
    if os.path.exists(os.path.join(KEPT, 'base.pack')): return
    os.makedirs(KEPT, exist_ok=True); print('Downloading the bodies, 100 MB')
    with urllib.request.urlopen(PACK) as r, tarfile.open(fileobj=io.BytesIO(r.read())) as t:
        for m in t.getmembers():
            name = m.name.removeprefix('package/assets/')
            if m.isfile() and name != m.name and '..' not in name and not name.startswith('web/'):
                to = os.path.join(KEPT, name); os.makedirs(os.path.dirname(to), exist_ok=True); open(to, 'wb').write(t.extractfile(m).read())


def pack(name):
    b = gzip.decompress(open(os.path.join(KEPT, name), 'rb').read()); n = struct.unpack_from('<I', b, 4)[0]; h = json.loads(b[8:8 + n]); start = 8 + n
    kinds = {'Uint32Array': '<u4', 'Uint16Array': '<u2', 'Uint8Array': 'u1', 'Float32Array': '<f4', 'Int16Array': '<i2'}
    return h['meta'], {a['name']: np.frombuffer(b, kinds[a['type']], a['length'], start + a['offset']) for a in h['arrays']}


class Body:
    """The naked body in its own shape, still in MakeHuman's decimetres and axes."""
    def __init__(self, who):
        self.meta, a = pack('base.pack'); self.a = a; self.p = a['positions'].reshape(-1, 3).astype(np.float64).copy(); tm, t = pack('targets.pack'); self.names = tm['targets']; self.t = t
        g, race, old, fat, strong, tall = who['sex'], who['race'], who['age'], who.get('weight', 0), who.get('muscle', 0), who.get('tall', 0)
        ages = {'young': 1 - old, 'old': old}; weights = {'averageweight': 1 - abs(fat), 'maxweight' if fat > 0 else 'minweight': abs(fat)}; muscles = {'averagemuscle': 1 - abs(strong), 'maxmuscle' if strong > 0 else 'minmuscle': abs(strong)}
        for ag, x in ages.items():
            self.add(f'macrodetails/{race}-{g}-{ag}', x)
            for m, y in muscles.items():
                for w, z in weights.items():
                    self.add(f'macrodetails/universal-{g}-{ag}-{m}-{w}', x * y * z); self.add(f'macrodetails/height/{g}-{ag}-{m}-{w}-{"max" if tall > 0 else "min"}height', x * y * z * abs(tall)); self.add(f'macrodetails/proportions/{g}-{ag}-{m}-{w}-idealproportions', x * y * z * 0.6)
        for k, v in who.get('shape', {}).items():
            assert k in self.names, k; self.add(k, v)

    def add(self, name, share):
        if share < 1e-4: return
        if name not in self.names: raise SystemExit('There is no shape ' + name)
        at, n, unit = self.names[name]; s = slice(at, at + n); t = self.t; i = np.cumsum(t['idx'][s].astype(np.int64))  # all four numbers are steps from the ones before
        d = np.stack([np.cumsum(t[c + 'lo'][s].astype(np.int64) | t[c + 'hi'][s].astype(np.int64) << 8).astype(np.uint16).astype(np.int16) for c in 'xyz'], 1); self.p[i] += d * unit * share

    def joint(self, name): return self.p[self.meta['joints'][name]].mean(axis=0)

    def weights(self):
        """Every vertex's bones as a full table: few enough of both."""
        off, bone, val = self.a['wOff'], self.a['wBone'], self.a['wVal']; w = np.zeros((len(self.p), len(self.meta['bones'])), np.float32); at = np.repeat(np.arange(len(self.p)), np.diff(off)); w[at, bone] = val; return w / w.sum(axis=1, keepdims=True)


def faces(a):
    if 'faceSizes' in a: sizes = a['faceSizes'].astype(int)
    else: sizes = np.full(len(a['faceVerts']) // 4, 4)
    v, u = a['faceVerts'].astype(int), a['faceUVs'].astype(int); at = np.concatenate([[0], np.cumsum(sizes)[:-1]]); tri = []
    for k in range(3, sizes.max() + 1):
        s = at[sizes == k]
        for j in range(1, k - 1): tri.append(np.stack([s, s + j, s + j + 1], 1))
    tri = np.concatenate(tri); return v[tri], u[tri], a['uvs'].reshape(-1, 2)


def worn(body, w, file):
    """Something worn: every vertex hangs on three of the body's."""
    m, a = pack('proxies/' + file + '.pack'); refs = a['refs'].reshape(-1, 3).astype(int); share = a['weights'].reshape(-1, 3); off = a['offsets'].reshape(-1, 3); size = np.array([abs(body.p[i, k] - body.p[j, k]) / d for k, (i, j, d) in enumerate(m['scale'])])
    return m, a, (body.p[refs] * share[..., None]).sum(axis=1) + off * size, (w[refs] * share[..., None]).sum(axis=1)


def cap(body, w):
    """A cap with a peak, fitted to the head: MakeHuman has only hats."""
    names = [b['name'] for b in body.meta['bones']]; on = w[:, names.index('head')]; skull = body.p[:13380][on[:13380] > 0.3]; brow = body.joint('eye.L____head')[1] + 0.47; skull = skull[skull[:, 1] > brow - 0.4]
    mid = np.array([0, brow, (skull[:, 2].min() + skull[:, 2].max()) / 2]); around, up = 40, 12; P, V, U = [], [], []
    for j in range(up + 1):
        for i in range(around + 1):
            a = i * 2 * np.pi / around; e = j / up * np.pi / 2; d = np.array([np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e)]); q = skull - mid; far = q @ d; near = far > 0.90 * np.linalg.norm(q, axis=1); r = far[near].max() if near.any() else 0.9
            P.append(mid + d * (r + 0.10 + 0.05 * np.sin(2 * e)) + [0, -0.32 * (0.5 - 0.5 * np.cos(a)) * np.cos(e) ** 6, 0]); U.append([i / around * 2, 0.5 + 0.5 * j / up])
    P = np.array(P); g = P.reshape(up + 1, around + 1, 3)
    for _ in range(3): g[:, 1:-1] = (g[:, :-2] + g[:, 1:-1] * 2 + g[:, 2:]) / 4; g[:, 0] = g[:, -1] = (g[:, 1] + g[:, 0] * 2 + g[:, -2]) / 4; g[1:-1] = (g[:-2] + g[1:-1] * 2 + g[2:]) / 4
    row = around + 1; quads = [[j * row + i, j * row + i + 1, (j + 1) * row + i + 1, (j + 1) * row + i] for j in range(up) for i in range(around)]
    # The peak: curved down at its sides, a thin plate with an upper and a lower face.
    wide = 7
    for low in (0, 0.035):
        first = len(P); new = []
        for k in range(5):
            for i in range(-wide, wide + 1):
                rim = g[0][(i + row - 1) % (row - 1)]; x = i / wide; out = 0.74 * np.sqrt(max(0, 1 - x * x)) * k / 4; new.append(rim + [0.03 * x * k / 4, 0.05 - 0.17 * k / 4 - 0.16 * x * x * k / 4 - low, out - 0.02]); U.append([x, 0.42 * k / 4])
        P = np.concatenate([P, new]); n = 2 * wide + 1
        for k in range(4):
            for i in range(n - 1): q = [first + k * n + i, first + k * n + i + 1, first + (k + 1) * n + i + 1, first + (k + 1) * n + i]; quads.append(q if low else q[::-1])
    a = {'faceVerts': np.array(quads).reshape(-1), 'faceUVs': np.array(quads).reshape(-1), 'uvs': np.array(U, np.float32).reshape(-1)}; share = np.zeros((len(P), w.shape[1]), np.float32); share[:, names.index('head')] = 1; return a, P, share, g[0][:, 1].mean()


def under(hair, rim):
    """Which hair shows below a cap, whose rim lies lower at the back."""
    if np.isscalar(rim): return np.ones(len(hair), bool)
    a = np.arctan2(hair[:, 0], hair[:, 2] - 0.35) % (2 * np.pi); return hair[:, 1] < np.interp(a, np.linspace(0, 2 * np.pi, len(rim)), rim) + 0.04


def cloth(name, colour, size=256):
    """Woven cloth with six seams and a darker peak, for the cap."""
    r = np.random.default_rng(5); y, x = np.mgrid[0:size, 0:size]; c = 0.86 + 0.08 * ((x + y) // 2 % 2) + 0.06 * r.random((size, size)); seam = np.abs((x / size * 3) % 1 - 0.5) < 0.018; c = np.where((y < size / 2) & seam, c * 0.6, c); c = np.where(np.abs(y - size * 0.5) < 3, c * 0.55, c); c = np.where((y > size * 0.52) & (y // 7 % 5 == 0) & (y % 7 == 0), c * 0.7, c)
    b = io.BytesIO(); Image.fromarray((np.clip(c[..., None] * np.array(colour), 0, 1) * 255).astype(np.uint8)).save(b, 'JPEG', quality=88); open(os.path.join(OUT, name + '.bytes'), 'wb').write(b.getvalue())


def crop(name, how):
    """Hair cut close to the skin: painted on the picture of the skin wherever a hair style covers the head, and let go softly at its edge."""
    who = FOLK[name]; body = Body(who); w = body.weights(); _, a, hair, _ = worn(body, w, how['like']); p = body.p; head = np.where(p[:13380, 1] > body.joint('neck02____head')[1])[0]; near = np.full(len(p), 9.0)
    # Points all over the hair, where its picture is not clear.
    v, u, uv = faces(a); mix = np.array([(x, y, 6 - x - y) for x in range(7) for y in range(7 - x)]) / 6; at = np.einsum('mk,tkc->tmc', mix, hair[v]).reshape(-1, 3); q = np.einsum('mk,tkc->tmc', mix, uv[u]).reshape(-1, 2) % 1
    clear = np.asarray(Image.open(os.path.join(KEPT, 'textures', how['like'] + '.png')).convert('RGBA'))[..., 3]; at = at[clear[np.clip(((1 - q[:, 1]) * clear.shape[0]).astype(int), 0, clear.shape[0] - 1), np.clip((q[:, 0] * clear.shape[1]).astype(int), 0, clear.shape[1] - 1)] > 128]
    # A place on the skin is covered when hair lies straight above it. The distance to the side tells how far the edge is.
    out = smooth(p, faces(body.a)[0])
    for k in head:
        d = at - p[k]; up = d @ out[k]; ok = (up > -0.05) & (up < 0.7) & ((d * d).sum(axis=1) < 1)
        if ok.any(): near[k] = np.sqrt(np.maximum(0, (d[ok] ** 2).sum(axis=1) - up[ok] ** 2)).min()
    thick, ear = (near < how['far']).astype(np.float64), np.zeros(len(p), bool)
    for n in ('ears/l-ear-trans-backward', 'ears/r-ear-trans-backward'):
        b, c, unit = body.names[n]; t = body.t; i = np.cumsum(t['idx'][b:b + c].astype(np.int64)); d = np.stack([np.cumsum(t[x + 'lo'][b:b + c].astype(np.int64) | t[x + 'hi'][b:b + c].astype(np.int64) << 8).astype(np.uint16).astype(np.int16) for x in 'xyz'], 1); ear[i[np.abs(d).max(axis=1) > 0.93 * np.abs(d).max()]] = True
    # The edge is spread over the neighbours, so that the hair thins out.
    v, u, uv = faces(body.a); e = np.concatenate([v[:, [0, 1]], v[:, [1, 2]], v[:, [2, 0]]]); thick[ear] = 0
    for _ in range(how['soft']):
        total = np.zeros(len(p)); n = np.zeros(len(p)); [(np.add.at(total, e[:, x], thick[e[:, 1 - x]]), np.add.at(n, e[:, x], 1)) for x in (0, 1)]; thick = (thick + total / np.maximum(1, n)) / 2; thick[ear] = np.minimum(thick[ear], 0.15)
    path = os.path.join(OUT, who['skin'] + '.bytes'); im = np.asarray(Image.open(path).convert('RGB')).astype(np.float32) / 255; size = len(im); ok = (thick[v] > 0.02).any(axis=1) & (v < 13380).all(axis=1); full = np.zeros((size, size), np.float32)
    for a, b in zip(v[ok], u[ok]):
        q = uv[b] * [size, -size] + [0, size]; lo = np.maximum(0, np.floor(q.min(axis=0)).astype(int) - 1); hi = np.minimum(size - 1, np.ceil(q.max(axis=0)).astype(int) + 1); x, y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1)); d = (q[1, 1] - q[2, 1]) * (q[0, 0] - q[2, 0]) + (q[2, 0] - q[1, 0]) * (q[0, 1] - q[2, 1])
        if abs(d) < 1e-9: continue
        s0 = ((q[1, 1] - q[2, 1]) * (x + 0.5 - q[2, 0]) + (q[2, 0] - q[1, 0]) * (y + 0.5 - q[2, 1])) / d; s1 = ((q[2, 1] - q[0, 1]) * (x + 0.5 - q[2, 0]) + (q[0, 0] - q[2, 0]) * (y + 0.5 - q[2, 1])) / d; s2 = 1 - s0 - s1; into = np.minimum(np.minimum(s0, s1), s2) * abs(d) > -3 * np.sqrt(abs(d)); s0, s1, s2 = [np.clip(z, 0, 1) for z in (s0, s1, s2)]; z = s0 + s1 + s2; s0, s1, s2 = s0 / z, s1 / z, s2 / z
        full[y[into], x[into]] = np.maximum(full[y[into], x[into]], (s0 * thick[a[0]] + s1 * thick[a[1]] + s2 * thick[a[2]])[into])
    r = np.random.default_rng(3); fine = np.asarray(Image.fromarray((r.random((size, size)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.1))).astype(np.float32) / 255; fine = np.clip((fine - fine.mean()) / fine.std() * 0.22 + 0.5, 0, 1); curl = np.asarray(Image.fromarray((r.random((size, size)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3))).astype(np.float32); curl = np.clip((curl - curl.mean()) / curl.std() * 0.2 + 0.5, 0, 1)
    full = full * full * (3 - 2 * full); cover = np.clip(full * 1.5 - (1 - full) * fine * 1.2 - 0.15 * fine, 0, 1)[..., None] * 0.9; shade = (0.45 + 0.75 * fine) * (0.7 + 0.6 * curl); colour = np.array(how['colour'], np.float32) * shade[..., None]; im = im * (1 - cover) + colour * cover
    Image.fromarray((np.clip(im, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path, 'JPEG', quality=82)


def smooth(p, v):
    n = np.zeros_like(p); f = np.cross(p[v[:, 1]] - p[v[:, 0]], p[v[:, 2]] - p[v[:, 0]]); [np.add.at(n, v[:, k], f) for k in range(3)]; return n / np.maximum(1e-12, np.linalg.norm(n, axis=1))[:, None]


def washed(c, k):
    """Old jeans: takes the shout out of every strong blue and darkens it a little."""
    blue = np.clip((c[..., 2] - c[..., 0] - 0.10) / 0.12, 0, 1)[..., None] * k; g = (c @ np.array([0.3, 0.59, 0.11], np.float32))[..., None]; return c * (1 - blue) + (g * 0.72 + c * 0.28) * np.array([0.78, 0.82, 0.90], np.float32) * blue


def picture(name, source, size, **how):
    os.makedirs(OUT, exist_ok=True); im = Image.open(os.path.join(KEPT, 'textures', source)); clear = im.mode in ('RGBA', 'LA', 'P') and how.get('alpha')
    im = im.convert('RGBA' if clear else 'RGB').resize((size, size), Image.LANCZOS); a = np.asarray(im).astype(np.float32) / 255; c = a[..., :3]
    if 'tint' in how or 'grey' in how: g = c @ np.array([0.3, 0.59, 0.11], np.float32); k = how.get('grey', 0); c = (c * (1 - k) + g[..., None] * k) * np.array(how.get('tint', [1, 1, 1]), np.float32)
    if 'jeans' in how: c = washed(c, how['jeans'])
    c = np.clip(c + how.get('add', 0), 0, 1); a = np.dstack([c, a[..., 3]]) if clear else c; b = io.BytesIO(); im = Image.fromarray((a * 255 + 0.5).astype(np.uint8)); im.save(b, 'PNG', optimize=True) if clear else im.save(b, 'JPEG', quality=how.get('quality', 86)); open(os.path.join(OUT, name + '.bytes'), 'wb').write(b.getvalue())


def make(name):
    who = FOLK[name]; body = Body(who); w = body.weights(); hidden = np.zeros(len(body.p), bool); parts = []; P, N, U, W, T = [], [], [], [], []; count = 0; first = 0

    def part(called, p, w, a, kind, pic, bump='', keep=None):
        nonlocal count, first
        v, u, uv = faces(a)
        if keep is not None: ok = keep[v].all(axis=1) if called == 'hair' else keep[v].any(axis=1); v, u = v[ok], u[ok]
        n = smooth(p, faces(a)[0]); both, back = np.unique(v.reshape(-1).astype(np.int64) << 32 | u.reshape(-1), return_inverse=True); vi, ui = (both >> 32), (both & 0xffffffff); P.append(p[vi]); N.append(n[vi]); U.append(uv[ui]); W.append(w[vi]); T.append(back.reshape(-1, 3)[:, ::-1] + count); count += len(vi); parts.append(dict(name=called, kind=kind, picture=pic, bump=bump, first=first, count=v.size)); first += v.size

    rim = 1e9
    if 'cap' in who: a, p, q, rim = cap(body, w); part('cap', p, q, a, 'cloth', who['cap']); rim = p[:41, 1]
    sleeves = who.get('only') == 'arms'; names = [b['name'] for b in body.meta['bones']]

    def along(p, side):
        """How far down the forearm, 0 at the elbow and 1 at the wrist, and the way from its middle line."""
        e, f = body.joint(f'lowerarm01.{side}____head'), body.joint(f'wrist.{side}____head'); t = (p - e) @ (f - e) / ((f - e) @ (f - e)); return t, p - e - t[:, None] * (f - e), e, f
    for piece in who['wears']:
        m, a, p, q = worn(body, w, piece['file']); hidden[a['deleteVerts']] = True
        if sleeves:
            # The player's own arms: the sleeves are rolled up, or they would hide the hands from the eyes above them.
            v, u, uv = faces(a); at = np.zeros(len(p), int); at[v.reshape(-1)] = u.reshape(-1); keep = np.ones(len(p), bool)
            for side in 'LR':
                t, off, e, f = along(p, side); near = (p[:, 0] > 0) == (side == 'L'); arm = near & (q[:, [names.index(n + '.' + side) for n in ('lowerarm01', 'lowerarm02', 'wrist')]].sum(axis=1) > 0.3); keep &= ~(arm & (t > 0.36)); band = np.where(arm & (t > 0.2) & (t < 0.45))[0]
                z = (f - e) / np.linalg.norm(f - e); x = np.cross(z, [0, 0, 1]); x /= np.linalg.norm(x); y = np.cross(z, x); turn = np.arctan2(off[band] @ y, off[band] @ x); far = np.linalg.norm(off[band], axis=1); P2, Q2, U2, F2 = [], [], [], []; n = 28; prof = [(0.27, 0.95), (0.275, 1.10), (0.33, 1.15), (0.39, 1.14), (0.41, 1.07), (0.40, 0.80), (0.36, 0.70)]
                size = np.array([np.sort(far[np.abs((turn - k * 2 * np.pi / n + np.pi) % (2 * np.pi) - np.pi) < 0.5])[-3:].mean() for k in range(n)]); size = (np.roll(size, 1) + 2 * size + np.roll(size, -1)) / 4
                for j, (tt, big) in enumerate(prof):
                    for k in range(n + 1):
                        c = k * 2 * np.pi / n; g = e + (f - e) * tt + (x * np.cos(c) + y * np.sin(c)) * size[k % n] * big; i = band[np.argmin(((p[band] - g) ** 2).sum(axis=1))]; P2.append(g); Q2.append(q[i]); U2.append(uv[at[band[np.argmax(far)]]] + [0.03 * k / n, 0.006 * j])
                        if j and k: r0 = (j - 1) * (n + 1) + k; F2.append([r0 + n, r0 + n + 1, r0, r0 - 1])
                part('cuff', np.array(P2), np.array(Q2), {'faceVerts': np.array(F2).reshape(-1), 'faceUVs': np.array(F2).reshape(-1), 'uvs': np.array(U2, np.float32).reshape(-1)}, 'cloth', piece['picture'])
                bt, _, _, _ = along(body.p, side); hidden &= ~(((body.p[:, 0] > 0) == (side == 'L')) & (bt > 0.1) & (w[:, [names.index(n + '.' + side) for n in ('lowerarm01', 'lowerarm02', 'wrist')]].sum(axis=1) > 0.5))
            part(piece['name'], p, q, a, 'cloth', piece['picture'], piece.get('bump', ''), keep=keep); continue
        part(piece['name'], p, q, a, piece.get('kind', 'cloth'), piece['picture'], piece.get('bump', ''), keep=under(p, rim) if piece['name'] == 'hair' else None)
    part('skin', body.p, w, body.a, 'skin', who['skin'], keep=~hidden)
    P, N, U, W, T = [np.concatenate(x) for x in (P, N, U, W, T)]
    if sleeves:
        # Of the whole body only the arms are kept.
        ok = W[:, [i for i, n in enumerate(names) if n.split('0')[0].split('1')[0].rstrip('.LR').startswith(('upperarm', 'lowerarm', 'wrist', 'metacarpal', 'finger'))]].sum(axis=1) > 0.5; new = np.cumsum(ok) - 1; tri = []; first = 0
        for k in parts: t = T[k['first'] // 3:(k['first'] + k['count']) // 3]; t = t[ok[t].all(axis=1)]; k.update(first=first, count=int(t.size)); first += t.size; tri.append(new[t])
        T = np.concatenate(tri); P, N, U, W = P[ok], N[ok], U[ok], W[ok]
    ground = P[:, 1].min() if not sleeves else body.p[:13380, 1].min(); turn = np.array([-0.1, 0.1, 0.1]); at = lambda q: ((q - [0, ground, 0]) * turn).round(5).tolist(); P = ((P - [0, ground, 0]) * turn).astype('<f4'); N = N * [-1, 1, 1]
    # Bones nobody needs hand their share to the one they hang on.
    bones = body.meta['bones']; id = {b['name']: i for i, b in enumerate(bones)}; used = {b['name'] for b in bones if not any(b['name'].startswith(k) for k in ('breast', 'toe', 'special', 'oris', 'levator', 'risorius', 'temporalis', 'orbicularis', 'oculi', 'tongue', 'jaw', 'neck03', 'eye'))} | {'jaw'}
    order = []

    def place(b):
        if b in order: return
        if b['parent']: place(bones[id[b['parent']]])
        order.append(b)
    for b in bones: place(b)
    keep = [b for b in order if b['name'] in used]; new = {b['name']: i for i, b in enumerate(keep)}

    def heir(n):
        while n not in new: n = bones[id[n]]['parent']
        return n
    w = np.zeros((len(P), len(keep)), np.float32)
    for i, b in enumerate(bones): w[:, new[heir(b['name'])]] += W[:, i]
    best = np.argsort(-w, axis=1)[:, :4]; share = np.take_along_axis(w, best, 1); share = np.floor(share / share.sum(axis=1, keepdims=True) * 255 + 0.5).astype(int); share[:, 0] += 255 - share.sum(axis=1)
    head = dict(bones=[dict(name=b['name'], parent=new[heir(b['parent'])] if b['parent'] else -1, head=at(body.joint(b['head'])), tail=at(body.joint(b['tail']))) for b in keep], parts=parts, vertices=len(P), points=int(T.size))
    text = json.dumps(head, separators=(',', ':')).encode(); text += b' ' * (-len(text) % 4); os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, name + '.bytes'), 'wb') as f:
        f.write(b'FOLK' + struct.pack('<I', len(text)) + text + P.tobytes() + np.dstack([*(np.clip(np.round(N[:, k] * 127), -127, 127) for k in range(3)), np.zeros(len(N))])[0].astype('i1').tobytes() + U.astype('<f4').tobytes() + best.astype('u1').tobytes() + share.astype('u1').tobytes() + T.astype('<u4').tobytes())
    print(f'{name}: {P[:, 1].max():.2f} m, {len(P)} vertices, {T.size // 3} triangles, {len(keep)} bones')


def pictures():
    os.makedirs(OUT, exist_ok=True)
    for name, k in FOLK['pictures'].items():
        k = dict(k)
        if 'cloth' in k: cloth(name, k['cloth'])
        else: picture(name, k.pop('from'), k.pop('size'), **k)
    for name, who in FOLK.items():
        if 'crop' in who: crop(name, who['crop'])


if __name__ == '__main__':
    fetch()
    if not sys.argv[1:]: pictures()
    for n in sys.argv[1:] or [n for n in FOLK if n != 'pictures']: make(n) if n != 'pictures' else pictures()
