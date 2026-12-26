#!/usr/bin/env python3
"""
Turns side pictures of fish into what the game builds its fish from (class FishPicture in FishView.cs):

    Assets/Resources/Fish/<id>.json          the tracing
    Assets/Resources/Fish/<id>_colour.bytes  JPEG, head to the right, colours spread past the outline
    Assets/Resources/Fish/<id>_mask.bytes    grey PNG of the outline; fins are thinner than the body
                                             (below the fish in each of them: the fins that are pairs, cut out along their own outline and rays)
    Assets/Resources/Fish/<id>_bump.bytes    JPEG: red = slope toward the head, green = slope toward the back, blue = silver

Where the pictures come from and that they are free: fish-sources.md.

    fish.py <folder with the pictures> [ids]          makes the files above
    fish.py <folder> --look <out> [ids]               makes pictures with a grid and the tracing drawn in, to check by eye

Needs numpy, Pillow and opencv (the Python of ComfyUI has them).
"""
import json, os, sys
import numpy as np, cv2
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, '../../Assets/Resources/Fish'))
LONG = 1536

# For each fish: the picture, whether it must be turned round, how far to turn it level (degrees, counter-clockwise after
# turning round), and the colour behind it. The tracing counts in thousandths of the finished picture's WIDTH, from the
# upper left, because it was read off the grid of --look: back and belly without the fins, from the root of the tail to
# the snout, the fin behind the gills and that under the belly, their roots first, and the eye (middle and size).
FISH = json.load(open(os.path.join(HERE, 'fish.json')))


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def blur(a, s):
    return cv2.GaussianBlur(a, (0, 0), s) if s > 0 else a


def level(k, folder):
    """The picture, turned so that the fish lies level with its head to the right."""
    im = Image.open(os.path.join(folder, k['file'])).convert('RGB')
    if k.get('flip'): im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    back = tuple(k.get('back', [0, 0, 0]))
    if k.get('turn'): im = im.rotate(k['turn'], resample=Image.Resampling.BICUBIC, expand=True, fillcolor=back)
    return np.asarray(im).astype(np.float32) / 255


def grab(rgb):
    """The fish on a studio background that is dark, though not black, and brighter below: its back is hardly lighter than what is behind it."""
    h, w = rgb.shape[:2]; behind = np.zeros((h, w), bool); e = max(4, h // 40); behind[:e] = behind[-e:] = True; behind[:, :e] = behind[:, -e:] = True
    for _ in range(4):
        m = behind.astype(np.float32); s = h * 0.12; sheet = blur(rgb * m[..., None], s) / np.maximum(blur(m, s), 1e-3)[..., None]; sheet = np.where((blur(m, s) > 0.01)[..., None], sheet, rgb[behind].mean(axis=0)); d = (blur(rgb, 1.0) - sheet).max(axis=2); behind = d < 0.035
    seed = np.full((h, w), cv2.GC_PR_BGD, np.uint8); far = cv2.morphologyEx((d > 0.05).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8)); seed[filled(largest(far > 0))] = cv2.GC_PR_FGD; seed[d > 0.16] = cv2.GC_FGD; seed[:e] = seed[-e:] = cv2.GC_BGD; seed[:, :e] = seed[:, -e:] = cv2.GC_BGD
    # What is darker than the background is the shadow of the fish. Darkness is stretched, so that the difference between a dark back and the background counts.
    cv2.setRNGSeed(1); cv2.grabCut((np.clip(rgb, 0, 1) ** 0.5 * 255).astype(np.uint8), seed, None, np.zeros((1, 65)), np.zeros((1, 65)), 6, cv2.GC_INIT_WITH_MASK); return filled(largest((seed == cv2.GC_FGD) | (seed == cv2.GC_PR_FGD)))


def matte(rgb, k):
    """How far each pixel differs from the background: 0 is background, 1 is surely fish."""
    if k.get('grab'): return blur(grab(rgb).astype(np.float32), 1.2)
    dark = sum(k.get('back', [0, 0, 0])) < 300
    lo, hi = k.get('key', [0.035, 0.12])
    if dark:
        # The background is not quite black everywhere: take the brightest channel over the darkest pixels of its row.
        v = rgb.max(axis=2); floor = np.convolve(np.pad(np.percentile(v, 2, axis=1), 20, 'edge'), np.ones(41) / 41, 'valid').astype(np.float32)[:, None]
        return smooth(floor + lo, floor + hi, blur(v, 1.2))
    d = np.abs(rgb - np.array(k['back'], np.float32) / 255).max(axis=2)
    return smooth(lo, hi, blur(d, 1.2))


def largest(b):
    n, lab, st, _ = cv2.connectedComponentsWithStats(b.astype(np.uint8), connectivity=8)
    if n < 2: return b
    return lab == 1 + np.argmax(st[1:, cv2.CC_STAT_AREA])


def filled(b):
    """Without holes."""
    h, w = b.shape; f = np.zeros((h + 2, w + 2), np.uint8); a = np.pad(b.astype(np.uint8), 1); m = np.zeros((h + 4, w + 4), np.uint8)
    cv2.floodFill(a, m, (0, 0), 2); return (a != 2)[1:-1, 1:-1]


def cut(rgb, k):
    """Crops to the fish and brings it to its final size. Returns the picture and its outline."""
    a = matte(rgb, k); solid = cv2.morphologyEx((a > 0.5).astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (k.get('close', 9),) * 2)) > 0
    solid = filled(largest(solid)); ys, xs = np.where(solid); pad = int((xs.max() - xs.min()) * 0.018)
    x0, x1, y0, y1 = xs.min() - pad, xs.max() + pad, ys.min() - pad, ys.max() + pad
    H, W = solid.shape; border = max(0, -x0, -y0, x1 - W + 1, y1 - H + 1)
    if border:
        rgb = cv2.copyMakeBorder(rgb, border, border, border, border, cv2.BORDER_CONSTANT, value=[c / 255 for c in k.get('back', [0, 0, 0])])
        solid = np.pad(solid, border); a = np.pad(a, border); x0 += border; x1 += border; y0 += border; y1 += border
    rgb, solid, a = rgb[y0:y1, x0:x1], solid[y0:y1, x0:x1], a[y0:y1, x0:x1]
    w = LONG; h = int(round((y1 - y0) * w / (x1 - x0) / 4)) * 4; size = (w, h)
    small = lambda q: cv2.resize(q.astype(np.float32), size, interpolation=cv2.INTER_AREA if rgb.shape[1] > w else cv2.INTER_CUBIC)
    return np.clip(small(rgb), 0, 1), small(solid), np.clip(small(a), 0, 1)


def curve(points, n, w):
    """A smooth line through the points (thousandths of the width), read at n even steps."""
    p = np.array(points, np.float64).reshape(-1, 2) * w / 1000; x, y = p[:, 0], p[:, 1]
    # A cubic that never overshoots between two points (Fritsch-Carlson).
    d = np.diff(y) / np.diff(x); m = np.concatenate([[d[0]], np.where(d[1:] * d[:-1] > 0, 2 * d[1:] * d[:-1] / np.where(d[1:] + d[:-1] == 0, 1, d[1:] + d[:-1]), 0), [d[-1]]])
    q = np.linspace(x[0], x[-1], n); i = np.clip(np.searchsorted(x, q) - 1, 0, len(x) - 2); hh = x[i + 1] - x[i]; t = (q - x[i]) / hh
    return (2 * t**3 - 3 * t**2 + 1) * y[i] + (t**3 - 2 * t**2 + t) * hh * m[i] + (-2 * t**3 + 3 * t**2) * y[i + 1] + (t**3 - t**2) * hh * m[i + 1]


def trace(k, w, solid, n=41):
    """Back and belly at even steps. Where no fin stands on it the line is pulled to the true edge of the cut-out."""
    top, bottom = curve(k['top'], n, w), curve(k['bottom'], n, w); x = np.linspace(k['top'][0], k['top'][-2], n) * w / 1000; reach = 0.012 * w
    for a, first in ((top, True), (bottom, False)):
        for i in range(n):
            col = np.where(solid[:, int(np.clip(x[i], 0, w - 1))] > 0.5)[0]
            if len(col) and abs((edge := col[0] if first else col[-1]) - a[i]) < reach: a[i] = edge
    s = lambda a: np.concatenate([[a[0]], np.convolve(a, [0.25, 0.5, 0.25], 'valid'), [a[-1]]]); return x, s(top), s(bottom)


def inside(x, top, bottom, w, h):
    q = np.arange(w); t = np.interp(q, x, top, left=1e9, right=1e9); b = np.interp(q, x, bottom, left=-1e9, right=-1e9); y = np.arange(h)[:, None]
    return (y >= t[None]) & (y <= b[None])


def grade(rgb, k, body):
    """Evens out the light of the studio and mends the colours, as far as each fish asks for it."""
    rgb = rgb ** k.get('gamma', 1.0); lum = rgb.mean(axis=2); m = body.astype(np.float32); s = LONG * 0.09
    slow = blur(lum * m, s) / np.maximum(blur(m, s), 0.02); mean = (lum * m).sum() / max(1, m.sum()); even = k.get('even', 0.35)
    gain = (mean / np.maximum(slow, 0.05)) ** even; gain = gain * m + (1 - m) * 1.0; rgb = rgb * blur(gain, 6)[..., None]
    # Hard glints of the lamps: the game makes its own.
    fine = blur(rgb.mean(axis=2), 9); over = np.maximum(0, rgb.mean(axis=2) - fine * k.get('glint', 1.5) - 0.06); rgb = rgb * (1 - np.clip(over / np.maximum(rgb.mean(axis=2), 0.05), 0, 0.6))[..., None]
    g = rgb.mean(axis=2, keepdims=True); rgb = g + (rgb - g) * k.get('colour', 1.0); rgb = rgb * k.get('light', 1.0) * np.array(k.get('tint', [1, 1, 1]), np.float32)
    if 'backtint' in k:
        # A wash over the back only, strongest at the ridge.
        h = rgb.shape[0]; ys, xs = np.where(body); t = np.full(rgb.shape[1], 0.0); b = np.full(rgb.shape[1], float(h))
        for x in range(rgb.shape[1]):
            c = np.where(body[:, x])[0]
            if len(c): t[x], b[x] = c[0], c[-1]
        up = 1 - np.clip((np.arange(h)[:, None] - t) / np.maximum(1, b - t), 0, 1); wash = smooth(k.get('backfrom', 0.35), 0.8, up)[..., None]
        rgb = rgb * (1 + (np.array(k['backtint'], np.float32) - 1) * wash)
    if 'mauve' in k:
        # A lavender sheen that no such fish has: what is bluer than green turns to silver with a breath of olive.
        over = np.clip((rgb[..., 2] - rgb[..., 1] * 0.90) / 0.10, 0, 1) * k['mauve'] * body; g = rgb[..., 1]; warm = np.stack([g * 1.03, g, g * 0.83], 2); rgb = rgb * (1 - over[..., None]) + warm * over[..., None]
    for x0, y0, x1, y1, wide, much in k.get('soften', []):
        # A hard dark edge, given as a line: there the darkest parts rise toward their surroundings.
        w = rgb.shape[1]; line = np.zeros(rgb.shape[:2], np.uint8); cv2.line(line, (int(x0 * w / 1000), int(y0 * w / 1000)), (int(x1 * w / 1000), int(y1 * w / 1000)), 1, max(1, int(wide * w / 1000))); m = blur(line.astype(np.float32), 5); soft = blur(rgb, 11); dark = np.clip(1 - rgb.mean(axis=2) / np.maximum(soft.mean(axis=2), 0.02), 0, 1) * 2.2; rgb = rgb + (soft - rgb) * (np.clip(dark, 0, 1) * m * much)[..., None]
    return np.clip(rgb, 0, 1)


def spread(rgb, sure):
    """Carries the colours of the fish outward past its edge, so that no background shows at the rim."""
    out = rgb * sure[..., None]; have = sure.astype(np.float32); acc, wgt = np.zeros_like(rgb), np.zeros_like(have)
    for s in (2, 5, 12, 30, 80):
        c, m = blur(out, s), blur(have, s); w = np.where(wgt < 1e-3, 1, 0) * (m > 0.02); acc += np.where((w > 0)[..., None], c / np.maximum(m, 1e-4)[..., None], 0); wgt += w
    acc = np.where((wgt > 0)[..., None], acc / np.maximum(wgt, 1)[..., None], rgb[sure > 0.5].mean(axis=0)); return np.where((sure > 0.5)[..., None], rgb, acc)


def scales(w, h, x, top, bottom, k):
    """Heights of scales in rows that follow the body, each lying over the next one toward the tail."""
    size = k['scales'][0]; q = np.arange(w); t = np.interp(q, x, top); b = np.interp(q, x, bottom); deep = (bottom - top).max(); rows = deep / size
    v = (np.arange(h)[:, None] - t[None]) / np.maximum(1, b - t)[None] * rows; u = np.repeat(q[None].astype(np.float32), h, 0) / size; hgt = np.zeros((h, w), np.float32)
    for shift in (0, 1):
        r = np.floor((v + shift) / 2); cv = v + shift - (r * 2 + 1); uu = u + 0.5 * shift; cu = uu - np.floor(uu) - 0.5
        # Round toward the tail (left), covered toward the head.
        d = np.sqrt(np.clip((cu * 1.55 - 0.12) ** 2 + (cv * 0.62) ** 2, 0, 4)); hgt = np.maximum(hgt, np.clip(1 - d * 1.35, 0, 1) * (0.75 + 0.5 * np.clip(0.5 - cu, 0, 1)))
    return hgt


def rounded(points, w, n=30):
    """A fin's outline: its root (two points), then a smooth line from the root's second point around the fin and back to the first."""
    p = np.array(points, np.float64).reshape(-1, 2) * w / 1000; q = np.concatenate([p[1:], p[:1]]); q = np.concatenate([[2 * q[0] - q[1]], q, [2 * q[-1] - q[-2]]]); out = []
    for i in range(1, len(q) - 2):
        a, b, c, d = q[i - 1:i + 3]; k = [np.linalg.norm(v) ** 0.5 + 1e-6 for v in (b - a, c - b, d - c)]; t = np.linspace(0, 1, 12, endpoint=False)[:, None]
        m0 = ((b - a) / k[0] - (c - a) / (k[0] + k[1]) + (c - b) / k[1]) * k[1]; m1 = ((c - b) / k[1] - (d - b) / (k[1] + k[2]) + (d - c) / k[2]) * k[1]
        out.append((2 * t**3 - 3 * t**2 + 1) * b + (t**3 - 2 * t**2 + t) * m0 + (-2 * t**3 + 3 * t**2) * c + (t**3 - t**2) * m1)
    o = np.concatenate(out + [q[-2:-1]]); g = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(o, axis=0), axis=1))]); e = np.linspace(0, g[-1], n); o = np.stack([np.interp(e, g, o[:, j]) for j in (0, 1)], 1)
    return np.concatenate([p[:1], o[:-1]])


def patch(shape, points):
    m = np.zeros(shape, np.uint8); cv2.fillPoly(m, [np.round(np.array(points) * 16).astype(np.int32)], 255, cv2.LINE_AA, 4); return m.astype(np.float32) / 255


def loose(c, points, real, body):
    """One fin of a pair, cut out of the finished colours: its colours spread past its outline, and how thick it is. Where the picture shows it before the background, the true edge counts."""
    m = patch(c.shape[:2], points); m = m * np.maximum(blur(real.astype(np.float32), 0.8), cv2.dilate(body.astype(np.uint8), np.ones((5, 5), np.uint8))); on = m > 0.5; v = c.max(axis=2); near = blur(v, 9); ray = np.clip(0.5 + (blur(v, 1) - near) / np.maximum(near, 0.06) * 1.3, 0, 1)
    far = cv2.distanceTransform(on.astype(np.uint8), cv2.DIST_L2, 5); root = (np.array(points[0]) + points[1]) / 2; y, x = np.mgrid[:c.shape[0], :c.shape[1]]; out = np.hypot(x - root[0], y - root[1]); out = smooth(0.55, 0.95, out / max(1, out[on].max()))
    # The skin between the rays ends a little before them, so the edge is not a straight cut.
    thin = (0.60 + 0.28 * ray) * (0.62 + 0.38 * smooth(1, 14, far)) * smooth(0, 1.5, far - out * (1 - ray) * 5); sure = cv2.erode(on.astype(np.uint8), np.ones((3, 3), np.uint8), iterations=2) > 0
    # Where it crosses the edge of the belly, the part before the skin takes the tone of the part before the dark.
    over, free = on & body, on & ~body
    if free.sum() > 0.2 * on.sum() and over.sum() > 0.05 * on.sum():
        # Each part is measured by itself, or the bright edge of the belly stays behind as a streak.
        tone = c[free & sure].mean(axis=0); o = over.astype(np.float32); low = blur(c * o[..., None], 5) / np.maximum(blur(o, 5), 0.02)[..., None]; k = blur(cv2.dilate(over.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(np.float32), 1)[..., None] * 0.9; c = np.clip(c * (1 + (tone / np.maximum(low, 0.03) - 1) * k), 0, 1)
    return spread(c, sure), thin


def healed(c, points, x, top, bottom, w, more=19):
    """The body without a fin that lies on it: the skin from further toward the tail, laid along the body's own lines, takes its place."""
    m = patch(c.shape[:2], points) > 0.4; m = cv2.dilate(m.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (more, more))); root = np.array(points[:2]); q = np.arange(c.shape[1]); h = c.shape[0]
    m[:, int(max(root[0][0], root[1][0])) - 6 + (more - 19):] = 0; y, z = np.mgrid[:h, :c.shape[1]].astype(np.float32); t, b = np.interp(q, x, top), np.interp(q, x, bottom); m[(y < t + 6) | (y > b - 2)] = 0
    if m.sum() < 60: return c
    xs = np.where(m.any(axis=0))[0]; back = xs.max() - xs.min() + 14; from_ = np.clip(z - back, x[0] + 4, None); t2, b2 = np.interp(from_, x, top), np.interp(from_, x, bottom); v = (y - t) / np.maximum(1, b - t)
    src = cv2.remap(c.astype(np.float32), from_.astype(np.float32), (t2 + v * (b2 - t2)).astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE); u8 = lambda a: (np.clip(a, 0, 1) * 255).round().astype(np.uint8); ys = np.where(m.any(axis=1))[0]
    new = cv2.seamlessClone(u8(src), u8(c), m * 255, (int(xs.min() + xs.max()) // 2, int(ys.min() + ys.max()) // 2), cv2.NORMAL_CLONE).astype(np.float32) / 255; soft = blur(cv2.erode(m, np.ones((3, 3), np.uint8)).astype(np.float32), 2)[..., None]; return c * (1 - soft) + new * soft


def mended(c, places, x, top, bottom, w):
    """Stains that a fin of the picture left on the skin. A place goes from one x to another (thousandths of the width) and between two depths (0 is the back, 1 the belly); the skin so far beside it takes its place, laid along the body's own lines."""
    h = c.shape[0]; y, z = np.mgrid[:h, :c.shape[1]].astype(np.float32); q = np.arange(c.shape[1]); t, b = np.interp(q, x, top), np.interp(q, x, bottom); v = (y - t) / np.maximum(1, b - t)
    for x0, x1, v0, v1, beside in places:
        m = (z > x0 * w / 1000) & (z < x1 * w / 1000) & (v > (-0.03 if v0 <= 0 else v0)) & (v < (9 if v1 >= 1 else v1)); soft = blur(m.astype(np.float32), 5)[..., None]; a = np.clip(z + beside * w / 1000, 0, c.shape[1] - 1); t2, b2 = np.interp(a, x, top), np.interp(a, x, bottom)
        c = c * (1 - soft) + cv2.remap(c.astype(np.float32), a.astype(np.float32), (t2 + v * (b2 - t2)).astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE) * soft
    return np.clip(c, 0, 1)


def stump(c, place, x, top, bottom, w):
    """Where the scales end at the tail the picture can be glaring and torn. The skin from further on takes that place, laid along the body's own lines, and runs out softly into the rays, further out in the middle than at the edges.
    From where to where (thousandths of the width), how far beside it the skin is taken, and how wide the change is."""
    x0, x1, beside, wide = [q * w / 1000 for q in place]; h = c.shape[0]; y, z = np.mgrid[:h, :c.shape[1]].astype(np.float32); q = np.arange(c.shape[1]); t, b = np.interp(q, x, top), np.interp(q, x, bottom); v = (y - t) / np.maximum(1, b - t)
    a = np.clip(z + beside, 0, c.shape[1] - 1); t2, b2 = np.interp(a, x, top), np.interp(a, x, bottom); skin = cv2.remap(c.astype(np.float32), a.astype(np.float32), (t2 + np.clip(v, 0.04, 0.92) * (b2 - t2)).astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    # White scraps along the back and the belly come down to what lies around them.
    g = c.max(axis=2); calm = cv2.medianBlur((np.clip(g, 0, 1) * 255).astype(np.uint8), 41).astype(np.float32) / 255; rim = np.maximum(smooth(0.16, 0.08, v), smooth(0.95, 1.0, v)) * smooth(x0, x0 + 20, z) * smooth(x1 + 60, x1 + 30, z); c = c * (1 - blur(rim * np.clip(1 - 1.12 * calm / np.maximum(g, 0.02), 0, 0.8), 0.8))[..., None]
    # Toward the tail the skin takes the tone of the rays, and their fine lines go on into it.
    lum = c.mean(axis=2); far = int(x0 - 2.2 * wide); rays = lum[:, far - 14:far].mean(axis=1, keepdims=True); tone = blur(np.repeat(rays, 3, 1), 8)[:, 1:2]; line = np.clip(rays / np.maximum(blur(np.repeat(rays, 3, 1), 4)[:, 1:2], 0.02), 0.6, 1.6)
    edge = x0 + wide * 1.6 * np.clip(2 * v - 1, -1, 1) ** 2; near = smooth(edge + 4.5 * wide, edge, z)[..., None]; low = blur(skin.mean(axis=2), 6)[..., None]; skin = skin * (1 + (np.clip(tone[..., None] / np.maximum(low, 0.02), 0.3, 1.3) * line[..., None] - 1) * near * 0.8)
    much = smooth(edge - wide, edge + wide, z) * smooth(x1 + 6, x1 - 6, z) * smooth(-0.04, 0.04, v) * smooth(1.04, 0.96, v); return np.clip(c * (1 - much[..., None]) + skin * much[..., None], 0, 1)


def in_rows(t, b, h):
    """1 between two heights, running out softly."""
    return (smooth(t - 4, t + 14, np.arange(h)) * smooth(b + 4, b - 14, np.arange(h)))[:, None]


def nape(c, line, w):
    """Where the scales of the back end at the head the colours of both run into each other. The line runs from the ridge to the gill cover, in thousandths of the width; then how far it reaches into the head."""
    x0, y0, x1, y1, reach = [q * w / 1000 for q in line]; h = c.shape[0]; y, x = np.mgrid[:h, :c.shape[1]].astype(np.float32); long = np.hypot(x1 - x0, y1 - y0); nx, ny = (y1 - y0) / long, (x0 - x1) / long
    s = (x - x0) * nx + (y - y0) * ny; along = ((x - x0) * (x1 - x0) + (y - y0) * (y1 - y0)) / long ** 2; there = smooth(1.15, 0.75, along)
    def tone(side, shift):
        # What lies on one side of the line, without its spots, carried across to the other.
        m = ((side * s > 5) & (side * s < reach)).astype(np.float32); low = blur(c * m[..., None], 16) / np.maximum(blur(m, 16), 0.01)[..., None]; return cv2.remap(low.astype(np.float32), (x + nx * shift).astype(np.float32), (y + ny * shift).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    back, head = tone(-1, np.where(s > 0, -s - 14, np.minimum(0, -14 - s)).astype(np.float32)), tone(1, np.where(s < 0, -s + 14, np.maximum(0, 14 - s)).astype(np.float32)); rate = np.clip(back / np.maximum(head, 0.02), 0.4, 2.6)
    much = np.where(s >= 0, 0.72 * smooth(reach, 0, s), -0.28 * smooth(-0.6 * reach, 0, s)) * there; out = np.clip(c * rate ** much[..., None], 0, 1)
    thin = (np.exp(-(s / 3.0) ** 2) * there)[..., None] * 0.7; return out * (1 - thin) + blur(out, 3) * thin


def make(id, folder, look=None):
    k = FISH[id]; rgb, solid, a = cut(level(k, folder), k); h, w = solid.shape
    if look:
        os.makedirs(look, exist_ok=True); im = np.clip(rgb * 0.75 + 0.25 * solid[..., None], 0, 1) ** 0.8
        for q in range(0, 1001, 25):
            for axis in (0, 1):
                p = int(q * w / 1000); lim = w if axis == 0 else h
                if p < lim:
                    s = (slice(None), p) if axis == 0 else (p, slice(None)); im[s] = im[s] * 0.6 + 0.4 * np.array([1, 1, 0] if q % 100 == 0 else [0.45, 0.45, 0.45])
        im = (im * 255).astype(np.uint8).copy()
        for q in range(0, 1001, 50):
            p = int(q * w / 1000); cv2.putText(im, str(q), (p + 2, 12), 0, 0.42, (120, 255, 120), 1, cv2.LINE_AA)
            if p < h: cv2.putText(im, str(q), (2, p + 14), 0, 0.42, (120, 255, 120), 1, cv2.LINE_AA)
    if 'top' in k:
        x, top, bottom = trace(k, w, solid); body = inside(x, top, bottom, w, h)
    if look:
        if 'top' in k:
            for line, col in ((top, (255, 60, 60)), (bottom, (60, 200, 255))): cv2.polylines(im, [np.stack([x, line], 1).round().astype(np.int32)], False, col, 2, cv2.LINE_AA)
            for f in ('pectoral', 'pelvic'):
                if f in k: cv2.polylines(im, [(np.array(k[f]).reshape(-1, 2) * w / 1000).round().astype(np.int32)], True, (255, 0, 255), 2, cv2.LINE_AA)
        Image.fromarray(im).save(os.path.join(look, id + '.png'));
    if 'top' not in k: print(id, w, h, 'not traced yet'); return
    outline = filled(solid > 0.5); real = outline.copy(); pairs = {f: rounded(k[f], w) for f in ('pectoral', 'pelvic') if len(k.get(f, [])) >= 6}
    for f in k.get('erase', []):
        # Fins of the far side that peep out: the game makes its own.
        gone = np.zeros((h, w), np.uint8); cv2.fillPoly(gone, [(np.array(f).reshape(-1, 2) * w / 1000).round().astype(np.int32)], 1); outline = outline & (gone == 0)
    for f in pairs.values(): outline = outline & (cv2.dilate((patch((h, w), f) > 0.1).astype(np.uint8), np.ones((19, 19), np.uint8)) == 0)
    # Slivers along the back and the belly are no fins: they would stand out as a pale rim when the fish is turned.
    apart = (outline & ~body).astype(np.uint8); fins = cv2.morphologyEx(apart, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (17, 17))); outline = outline & (cv2.dilate(fins, np.ones((9, 9), np.uint8)) > 0)
    fins = outline & ~body; outline = outline | body; skin = blur(body.astype(np.float32), 2)
    # Fins: bright rays let less light through than the skin between them. Thin edges fade.
    v = rgb.max(axis=2); near = blur(v, 14); ray = np.clip(0.5 + (blur(v, 1) - near) / np.maximum(near, 0.06) * 0.9, 0, 1); far = cv2.distanceTransform(outline.astype(np.uint8), cv2.DIST_L2, 5)
    thin = (0.62 + 0.26 * ray) * (0.62 + 0.38 * smooth(1, 16, far)); mask = np.where(outline, thin, 0); mask = mask * (1 - skin) + skin; mask = mask * np.maximum(smooth(0.35, 0.65, blur(outline.astype(np.float32), 0.8)), skin)
    # Nothing of the body's soft edge stands out where there is no fin.
    mask[~(body | (cv2.dilate(fins.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0))] = 0
    if 'stump' in k: x0, _, _, wide = [q * w / 1000 for q in k['stump']]; mask = np.maximum(mask, np.where(outline & (cv2.erode(outline.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0), smooth(x0 - 1.5 * wide, x0 + 2.5 * wide, np.arange(w)) * (np.arange(w) < x[0] + 3), 0) * in_rows(top[0], bottom[0], h))
    sure = cv2.erode(outline.astype(np.uint8), np.ones((3, 3), np.uint8), iterations=2) > 0
    # The rim of the body turns away from the lamp and darkens: there the colours come from further in.
    sure &= ~((skin > 0.5) & (cv2.distanceTransform(outline.astype(np.uint8), cv2.DIST_L2, 5) < k.get('rim', 8)))
    c = grade(rgb, k, body)
    if sum(k.get('back', [0, 0, 0])) < 300:
        # Fins before black are darker than fins in daylight: give them back what the background took.
        f = k.get('fins', 1.5); lift = 1 + (f - 1) * (1 - skin); c = np.clip(c * lift[..., None], 0, 1)
    if 'stump' in k: c = stump(c, k['stump'], x, top, bottom, w)
    # The root of the tail: whatever evened out the body stops there. The tail takes it up and lets it fade.
    e = int(x[0]); reach = 0.07 * w; a0, a1 = blur(c[:, e + 3:e + 15].mean(axis=1, keepdims=True), 5), blur(c[:, e - 15:e - 3].mean(axis=1, keepdims=True), 5); in_ = smooth(-4, 8, np.arange(h) - top[0]) * smooth(-4, 8, bottom[0] - np.arange(h)); rate = 1 + (np.clip(a0 / np.maximum(a1, 0.02), 0.35, 1.7) - 1) * blur(in_[:, None].astype(np.float32), 3)[..., None]
    fade = smooth(e - reach, e, np.arange(w)) * (np.arange(w) < e); fade = np.where(np.arange(w) < e, fade, 0)[None, :, None]; c = c * (1 + (rate - 1) * fade); m = np.exp(-((np.arange(w) - e) / 5.0) ** 2)[None, :, None] * in_[:, None, None]; c = c * (1 - m) + cv2.GaussianBlur(c, (0, 0), sigmaX=5, sigmaY=0.6) * m
    c = np.clip(c, 0, 1); cells = {}
    for f, o in pairs.items(): cells[f] = (o, *loose(np.clip(c * np.array(k.get('fintint', [1, 1, 1]), np.float32), 0, 1), o, real, body))
    for f in ('pectoral', 'pelvic'):
        if f + '_from' not in k: continue
        # The picture hides this fin, or shows only its edge: a near relative lends it.
        other, px, py, size, light = k[f + '_from']; k2 = FISH[other]; c2, s2, _ = cut(level(k2, folder), k2); x2, t2, b2 = trace(k2, w, s2); body2 = inside(x2, t2, b2, w, len(c2)); o2 = rounded(k2[f], w); c2 = grade(c2, k2, body2); c2 = np.clip(c2 * (1 + 0.5 * (1 - blur(body2.astype(np.float32), 2)))[..., None], 0, 1); c2, thin2 = loose(c2, o2, filled(s2 > 0.5), body2)
        g2 = c2.mean(axis=2, keepdims=True); c2 = g2 + (c2 - g2) * k.get('lent', 1)
        A = np.float32([[size, 0, px * w / 1000 - o2[0][0] * size], [0, size, py * w / 1000 - o2[0][1] * size]]); to = lambda q: cv2.warpAffine(q.astype(np.float32), A, (w, h + 240), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT); cells[f] = (o2 * size + A[:, 2], np.clip(to(c2) * np.array(light, np.float32), 0, 1), to(thin2))
    for o in pairs.values(): c = healed(c, o, x, top, bottom, w, k.get('heal', 19))
    c = mended(c, k.get('mend', []), x, top, bottom, w)
    c = spread(c, sure)
    if 'nape' in k: c = nape(c, k['nape'], w)
    # The relief: the fine detail of the picture, and scales where the picture is too soft for them.
    g = blur(c.mean(axis=2), 1.0); detail = g - blur(g, 7); amount = k.get('relief', 3.0); hgt = detail * amount * 6
    sx, sy = np.gradient(blur(hgt, 0.8), axis=1), np.gradient(blur(hgt, 0.8), axis=0); r, gr = -sx, sy
    if 'scales' in k:
        on = inside(x, top, bottom, w, h) & (np.arange(w)[None] < k['scales'][2] * w / 1000); on = blur(on.astype(np.float32), 8); q = blur(scales(w, h, x, top, bottom, k), max(0.8, k['scales'][0] * 0.05)) * k['scales'][0] * k['scales'][1]
        r = r + -np.gradient(q, axis=1) * on; gr = gr + np.gradient(q, axis=0) * on
    enc = lambda s: np.clip(0.5 + 0.5 * np.tanh(s), 0, 1)
    t, b = np.interp(np.arange(w), x, top), np.interp(np.arange(w), x, bottom); down = np.clip((np.arange(h)[:, None] - t) / np.maximum(1, b - t), 0, 1); lo, hi = k.get('silver', [0.2, 0.5])
    lum = c.mean(axis=2); bright = np.clip(blur(lum, 3) / max(0.05, np.percentile(lum[body], 80)), 0, 1.15); silver = (lo + (hi - lo) * smooth(0.12, 0.45, down) * (1 - 0.5 * smooth(0.82, 1, down))) * bright * np.where(body, 1, 0.5 + 0.5 * fade[..., 0] * in_[:, None])
    # The eye is wet and smooth.
    if 'eye' in k:
        ex, ey, er = [q * w / 1000 for q in k['eye']]; e = smooth(1.15, 0.85, np.hypot(np.arange(w)[None] - ex, np.arange(h)[:, None] - ey) / er); r, gr = r * (1 - 0.9 * e), gr * (1 - 0.9 * e); dx, dy = (np.arange(w)[None] - ex) / er, (np.arange(h)[:, None] - ey) / er; r = r + e * dx * 0.55; gr = gr - e * dy * 0.55; silver = silver * (1 - e) + e * 0.9
    os.makedirs(OUT, exist_ok=True); u8 = lambda q: (np.clip(q, 0, 1) * 255 + 0.5).astype(np.uint8); p = os.path.join(OUT, id)
    bump = np.stack([enc(r), enc(gr), silver], 2); left, row, tall, at = 8, h + 8, 0, {}
    for f, (o, ink, thin) in cells.items():
        # Each loose fin gets a place of its own below the fish.
        x0, y0 = np.floor(o.min(axis=0)).astype(int) - 10; x1, y1 = np.ceil(o.max(axis=0)).astype(int) + 10; bw, bh = x1 - x0, y1 - y0
        if left + bw > w - 8: left, row, tall = 8, row + tall + 8, 0
        need = int(np.ceil((row + bh + 8) / 4)) * 4 - len(c)
        if need > 0: c, bump = [np.pad(q, ((0, need), (0, 0), (0, 0)), 'edge') for q in (c, bump)]; mask = np.pad(mask, ((0, need), (0, 0)))
        take = lambda q: q[np.clip(np.arange(y0, y1), 0, len(q) - 1)][:, np.clip(np.arange(x0, x1), 0, w - 1)]; ink, thin = take(ink), take(thin); g = blur(ink.mean(axis=2), 0.8); up = blur((g - blur(g, 5)) * amount * 6, 0.6)
        c[row:row + bh, left:left + bw] = ink; mask[row:row + bh, left:left + bw] = thin; bump[row:row + bh, left:left + bw] = np.stack([enc(-np.gradient(up, axis=1)), enc(np.gradient(up, axis=0)), np.full(up.shape, 0.12)], 2); at[f] = (o, [float(left - x0), float(row - y0)]); left += bw + 8; tall = max(tall, bh)
    Image.fromarray(u8(c)).save(p + '_colour.bytes', 'JPEG', quality=90, subsampling=0); Image.fromarray(u8(mask)).save(p + '_mask.bytes', 'PNG', optimize=True)
    Image.fromarray(u8(bump)).save(p + '_bump.bytes', 'JPEG', quality=90, subsampling=0)
    ys, xs = np.where(outline); R = lambda s: [round(float(q), 1) for q in s]
    json.dump(dict(w=w, h=len(c), deep=h, x0=float(xs.min()), x1=float(max(xs.max(), x[-1])), body0=round(float(x[0]), 1), body1=round(float(x[-1]), 1), top=R(top), bottom=R(bottom), wide=k['wide'], **{f: R(at[f][0].ravel()) if f in at else [] for f in ('pectoral', 'pelvic')}, **{f + 'At': at[f][1] if f in at else [] for f in ('pectoral', 'pelvic')}, eye=R(np.array(k.get('eye', [])) * w / 1000)), open(p + '.json', 'w'))
    print(id, w, h, 'KB', [os.path.getsize(p + e) // 1024 for e in ('_colour.bytes', '_mask.bytes', '_bump.bytes')])


if __name__ == '__main__':
    a = sys.argv[1:]; folder = a.pop(0); look = None
    if a and a[0] == '--look': a.pop(0); look = a.pop(0)
    for id in a or FISH: make(id, folder, look)
