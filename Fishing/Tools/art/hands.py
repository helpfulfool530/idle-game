#!/usr/bin/env python3
"""
Paints the skin of the player's own hands, which are always near the eye. The picture of the whole body (skin_tom) has only
12 dots for a centimetre there; this makes one of about 60, out of its colours and of what is known of the hand's shape:
nails, folds over the knuckles, creases inside the joints, tendons, veins and the fine net of the skin.

    hands.py             after person.py, because it reads arms.bytes and skin_tom.bytes

Writes to Assets/Resources/People:  hand_tom.bytes  colour,  hand_bump.bytes  slopes,  hand_wet.bytes  red: how open to the
light, green: how rough. All are for the right hand; the left one wears them mirrored (Person.Sleeved, which also has the
frame below). Needs numpy, scipy, opencv and Pillow.
"""
import io, json, os, struct
import numpy as np, cv2
from PIL import Image
from scipy.spatial import cKDTree

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Resources/People'); W = 2048
FRAME = (0.358, 0.008, 0.558, 0.200)         # the right hand's place on the picture of the body: from x, y to x, y

b = open(os.path.join(OUT, 'arms.bytes'), 'rb').read(); n = struct.unpack('<i', b[4:8])[0]; text = json.loads(b[8:8 + n]); v = text['vertices']; at = 8 + n
P = np.frombuffer(b, '<f4', v * 3, at).reshape(-1, 3).astype(np.float64); at += v * 12; N = np.frombuffer(b, 'i1', v * 4, at).reshape(-1, 4)[:, :3] / 127.0; at += v * 4; U = np.frombuffer(b, '<f4', v * 2, at).reshape(-1, 2).astype(np.float64); at += v * 16
F = np.frombuffer(b, '<i4', text['points'], at); part = [p for p in text['parts'] if p['kind'] == 'skin'][0]; F = F[part['first']:part['first'] + part['count']].reshape(-1, 3)
u0, v0, u1, v1 = FRAME; H = int(round(W * (v1 - v0) / (u1 - u0))); inside = ((U > (u0, v0)) & (U < (u1, v1))).all(axis=1); F = F[inside[F].all(axis=1)]
bone = {q['name']: (np.array(q['head']), np.array(q['tail'])) for q in text['bones']}; norm = lambda a: a / np.linalg.norm(a)

# Where on the hand every dot of the picture is.
xy = np.stack([(U[:, 0] - u0) / (u1 - u0) * W, (v1 - U[:, 1]) / (v1 - v0) * H], 1); place = np.zeros((H, W, 3)); face = np.zeros((H, W, 3)); on = np.zeros((H, W), bool); dot = np.ones((H, W)) * 1.7e-4
for t in F:
    a, p, q = xy[t]; x0, y0 = np.floor(np.minimum(np.minimum(a, p), q)).astype(int) - 1; x1, y1 = np.ceil(np.maximum(np.maximum(a, p), q)).astype(int) + 2; x0, y0 = max(x0, 0), max(y0, 0); X, Y = np.meshgrid(np.arange(x0, min(x1, W)) + 0.5, np.arange(y0, min(y1, H)) + 0.5)
    d = (p[0] - a[0]) * (q[1] - a[1]) - (q[0] - a[0]) * (p[1] - a[1])
    if abs(d) < 1e-9: continue
    s = ((X - a[0]) * (q[1] - a[1]) - (q[0] - a[0]) * (Y - a[1])) / d; r = ((p[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (p[1] - a[1])) / d; m = (s >= -0.02) & (r >= -0.02) & (s + r <= 1.02)
    w = np.stack([1 - s - r, s, r], 2)[m]; k = (Y[m] - 0.5).astype(int), (X[m] - 0.5).astype(int); place[k] = w @ P[t]; face[k] = w @ N[t]; on[k] = True; dot[k] = np.sqrt(np.linalg.norm(np.cross(P[t[1]] - P[t[0]], P[t[2]] - P[t[0]])) / abs(d))
far, near = cv2.distanceTransformWithLabels((~on).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); ys, xs = np.where(on); label = np.zeros(near.max() + 1, int); label[near[ys, xs]] = np.arange(len(ys)); pick = label[near]
place, face, dot = place[ys, xs][pick], face[ys, xs][pick], cv2.GaussianBlur(dot[ys, xs][pick], (0, 0), 12); print(W, H, 'dots for a centimetre', round(0.01 / np.median(dot[on]), 1))

rng = np.random.default_rng(4); smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1)); along = lambda q, w: q @ w
def noise(mm, seed):
    """Soft noise in the hand's own space, so that it has no seams: from -1 to 1, with spots of about so many millimetres."""
    g = np.random.default_rng(seed).normal(size=(64, 64, 64)); q = (place - place[on].min(axis=0)) / (mm / 1000); i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f); s = 0
    for c in range(8):
        k = np.array([c & 1, c >> 1 & 1, c >> 2 & 1]); j = (i + k) & 63; s = s + g[j[..., 0], j[..., 1], j[..., 2]] * np.prod(np.where(k, f, 1 - f), axis=2)
    return s * 0.9

hand = bone['wrist.R'][0]; row = np.mean([bone[f'finger{f}-1.R'][0] for f in range(2, 6)], axis=0); across = norm(bone['finger2-1.R'][0] - bone['finger5-1.R'][0]); palm = norm(np.cross(row - hand, across)); palm = palm if (bone['finger3-3.R'][1] - row) @ palm > 0 else -palm
height = np.zeros((H, W)); red = np.zeros((H, W)); nail = np.zeros((H, W)); pale = np.zeros((H, W)); tip = np.zeros((H, W)); shade = np.ones((H, W)); fine = np.ones((H, W)); mm = 1000.0
best = np.full((H, W), 9.0); mine = np.zeros((H, W), int)
for f in range(1, 6):
    for j in (1, 2, 3):
        a, e = bone[f'finger{f}-{j}.R']; w = e - a; t = np.clip(along(place - a, w) / (w @ w), 0, 1); d = np.linalg.norm(place - a - t[..., None] * w, axis=2); m = d < best; best[m] = d[m]; mine[m] = f * 10 + j
wob = noise(4, 1); wob2 = noise(1.8, 2)
for f in range(1, 6):
    inner = palm if f > 1 else norm(palm * 0.75 - across * 0.65); finger = (mine // 10) == f
    for j in (2, 3):
        # A joint: folds across its back, creases inside it.
        a, e = bone[f'finger{f}-{j}.R']; w = norm(e - a); back = -norm(inner - w * (inner @ w)); side = np.cross(w, back); q = place - a; z = along(q, w) * mm; x = along(q, side) * mm; r = q - (z / mm)[..., None] * w; r = r / np.maximum(np.linalg.norm(r, axis=2), 1e-6)[..., None]; up = along(r, back)
        big = 1.25 if f == 1 else 0.85 if f == 5 else 1.0; wide = (6.0 if j == 2 else 4.2) * big; step = (2.1 if j == 2 else 1.5) * big; over = np.exp(-(z / wide) ** 2) * smooth(-0.05, 0.75, up) * finger
        bent = z + wob * 0.75 + wob2 * 0.22 + np.sign(z) * (x / 6) ** 2 * 0.8; fold = np.power(0.5 + 0.5 * np.cos(bent / step * 2 * np.pi), 5); mild = 0.45 if f == 1 else 1; height -= over * fold * (0.26 if j == 2 else 0.16) * mild * (0.75 + 0.5 * noise(3, 10 + f)); height += over * 0.12 * mild; red += over * 0.75 * mild
        under = smooth(0.0, 0.7, -up) * finger
        for c, deep in ((-0.9, 0.30), (0.9, 0.24)): height -= under * deep * np.exp(-((z + wob * 0.35 - c * big) / 0.34) ** 2)
    a, e = bone[f'finger{f}-1.R']; w = norm(e - a); q = place - a; z = along(q, w) * mm; body = smooth(0.15, 0.7, -along(face, palm))
    if f > 1: red += np.exp(-((z + 1) / 7) ** 2 - (np.linalg.norm(q - (z / mm)[..., None] * w, axis=2) * mm / 11) ** 2) * body * 0.7
    # The nail.
    a, e = bone[f'finger{f}-3.R']; w = norm(e - a); back = -norm(inner - w * (inner @ w)); side = np.cross(w, back); here = mine == f * 10 + 3; q = place - a; z = along(q, w) * mm; x = along(q, side) * mm; up = along(q, back) * mm; end = np.percentile(z[here & on], 99.7); mid = np.median(x[here & on & (z > end - 9) & (z < end - 3)])
    x = x - mid; half = np.percentile(np.abs(x[here & on & (z > end - 9) & (z < end - 4)]), 97); hw = half * 0.74; long = {1: 14.0, 2: 11.0, 3: 11.5, 4: 11.0, 5: 8.8}[f]; d = end - z; k = np.clip(np.abs(x) / hw, 0, 1.4)
    edge = np.minimum(np.minimum(long - 2.0 * k ** 2 - d, (d - 0.5 - 1.7 * k ** 2)), (hw - np.abs(x)) * 0.9); top = here & (up > 0); plate = smooth(-0.05, 0.30, edge) * top
    ring = np.exp(-((edge + 0.05) / 0.28) ** 2) * top * (d > 1.6); lip = np.exp(-((edge + 0.85) / 0.55) ** 2) * top * (d > 1.6); height = height * (1 - plate) + plate * (0.05 + 0.006 * np.cos(x * 2 * np.pi / 0.55)) - ring * 0.16 + lip * 0.12; shade *= 1 - 0.13 * ring; nail = np.maximum(nail, plate)
    pale += plate * smooth(3.0, 0.6, (long - d) + 1.1 * k ** 2 * 3) * 0.55; tip += plate * smooth(1.35, 0.85, d - 0.5 - 1.7 * k ** 2); red += here * smooth(9, 2, d) * (1 - plate) * 0.55; fine *= 1 - plate

# The back of the hand: tendons to the four knuckles, and veins that wander.
back = smooth(0.25, 0.8, -along(face, palm)); ahead = norm(row - hand); lane = np.cross(ahead, palm); lane = lane if lane @ across > 0 else -lane; X = along(place - hand, lane) * mm; Z = along(place - hand, ahead) * mm; length = (row - hand) @ ahead * mm
for f in range(2, 6):
    k = bone[f'finger{f}-1.R'][0] - hand; kx, kz = k @ lane * mm, k @ ahead * mm; s = np.clip(Z / kz, 0, 1); height += 0.24 * np.exp(-((X - kx * (0.25 + 0.75 * s)) / 2.3) ** 2) * back * smooth(0.12, 0.4, Z / kz) * smooth(1.02, 0.8, Z / kz)
vein = np.zeros((H, W))
for path in ([(-14, 8), (-11, 28), (-15, 48), (-12, 70)], [(4, 5), (1, 26), (7, 46), (3, 72)], [(1, 26), (-11, 44)], [(17, 14), (12, 36), (16, 60)]):
    path = np.array(path, float); path[:, 1] *= length / 84; d = np.full((H, W), 99.0); zx = X + wob * 1.3 + noise(9, 5) * 1.6
    for a, e in zip(path[:-1], path[1:]): g = e - a; s = np.clip(((zx - a[0]) * g[0] + (Z - a[1]) * g[1]) / (g @ g), 0, 1); d = np.minimum(d, np.hypot(zx - a[0] - s * g[0], Z - a[1] - s * g[1]))
    vein = np.maximum(vein, np.exp(-(d / 1.55) ** 2))
vein *= back; height += 0.15 * vein

# The net of the skin: small cells between fine lines, and longer folds.
step = 0.85e-3 / np.median(dot[on]); gy, gx = np.mgrid[0:H + step:step, 0:W + step:step]; pts = np.stack([gx, gy], 2).reshape(-1, 2) + rng.uniform(-0.42, 0.42, (gx.size, 2)) * step; Y, X2 = np.mgrid[0:H, 0:W]; dd, _ = cKDTree(pts).query(np.stack([X2, Y], 2).reshape(-1, 2), k=2, workers=-1); net = np.clip((dd[:, 1] - dd[:, 0]) / step / 0.5, 0, 1).reshape(H, W)
fine *= 0.35 + 0.65 * smooth(5, 75, along(place - hand, ahead) * mm); height += fine * (0.026 * net + 0.022 * wob2 + 0.022 * noise(0.9, 7))

wrist = smooth(-0.012, 0.022, along(place - hand, ahead)); height *= wrist; wash = wrist[..., None]
skin = Image.open(io.BytesIO(open(os.path.join(OUT, 'skin_tom.bytes'), 'rb').read())).convert('RGB'); S = skin.width; c = np.asarray(skin.resize((W, H), Image.BICUBIC, box=(u0 * S, (1 - v1) * S, u1 * S, (1 - v0) * S))).astype(np.float64) / 255; plain = c.copy(); c = c[ys, xs][pick]
calm = cv2.GaussianBlur(c, (0, 0), 9); broad = cv2.GaussianBlur(c, (0, 0), 70); c = broad * 0.55 + calm * 0.45 + (c - calm) * 0.35; tone = c[on].mean(axis=0) * np.array([1.02, 1.0, 1.0]); c = c * 0.6 + tone * (c.mean(axis=2) / tone.mean())[..., None] * 0.4; red = np.clip(red, 0, 1.2)[..., None]; c = c * (1 - red * np.array([0.01, 0.11, 0.11])) * (1 + noise(6, 21)[..., None] * np.array([0.008, 0.022, 0.020])) * (1 + noise(2.2, 22)[..., None] * 0.010)
c *= 1 - vein[..., None] * np.array([0.075, 0.030, 0.010]); c *= np.clip(1 + ((height - cv2.GaussianBlur(height, (0, 0), 12)) * 0.75 * (1 - 0.85 * back * (1 - np.clip(red, 0, 1)[..., 0])) + (net - 0.6) * 0.05 * fine)[..., None] * np.array([0.8, 1.05, 1.1]), 0.72, 1.12)
for i in rng.choice(len(ys), 40, replace=False):
    if back[ys[i], xs[i]] > 0.6: r = rng.uniform(2.0, 4.0); g = np.exp(-((X2 - xs[i]) ** 2 + (Y - ys[i]) ** 2) / (2 * r * r)) * rng.uniform(0.08, 0.2); c *= 1 - g[..., None] * np.array([0.6, 1, 1.15])
bed = calm * np.array([1.03, 0.90, 0.88]) * 0.55 + np.array([0.93, 0.72, 0.65]) * 0.45; k = nail[..., None]; c = c * (1 - k) + bed * k; k = np.clip(pale, 0, 1)[..., None]; c = c * (1 - k * 0.45) + np.array([0.96, 0.84, 0.79]) * k * 0.45; k = np.clip(tip, 0, 1)[..., None]; c = c * (1 - k * 0.75) + np.array([0.95, 0.89, 0.80]) * k * 0.75
c *= shade[..., None] ** np.array([0.7, 1.0, 1.05]); c = c * wash + plain * (1 - wash) * on[..., None] + c * (1 - wash) * (~on)[..., None]
gx = cv2.Sobel(height, cv2.CV_64F, 1, 0, ksize=3) / 8 / (dot * mm); gy = cv2.Sobel(height, cv2.CV_64F, 0, 1, ksize=3) / 8 / (dot * mm); slope = np.stack([-gx, gy, np.ones((H, W))], 2); slope /= np.linalg.norm(slope, axis=2)[..., None]
hollow = np.clip(1 + (height - cv2.GaussianBlur(height, (0, 0), 10)) * 1.6, 0.45, 1) * (0.6 + 0.4 * shade); rough = np.clip(0.60 - 0.05 * (net - 0.5) * fine + 0.04 * noise(6, 30), 0.4, 0.8) * (1 - nail) + 0.34 * nail
def save(name, a, q, small=1):
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)); im = im.resize((W // small, H // small), Image.LANCZOS) if small > 1 else im; o = io.BytesIO(); im.save(o, 'JPEG', quality=q, subsampling=0); open(os.path.join(OUT, name + '.bytes'), 'wb').write(o.getvalue()); print(name, len(o.getvalue()) // 1024, 'KB')
save('hand_tom', c, 90); save('hand_bump', slope * 0.5 + 0.5, 90); save('hand_wet', np.stack([hollow, rough, np.zeros((H, W))], 2), 88, 2)
