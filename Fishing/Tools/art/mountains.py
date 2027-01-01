#!/usr/bin/env python3
"""
Makes the mountains around the lake out of true heights: the land around Baker Lake in the North Cascades of Washington,
with Mount Baker as the snowy peak. The heights are the terrain tiles on Amazon Web Services; here they are data of the
U.S. Geological Survey's 3D Elevation Program (3DEP), which is in the public domain. Notes: scenery-sources.md.

    mountains.py <folder to keep the tiles in>

Writes to Assets/Resources/Art, all of them as rings around the lake (across: the compass; down: from the inner ring to
the outer one):  mountains.bytes          heights, 16 bits, quarter metres above the lake
                 mountains_colour.bytes   JPEG: forest, meadow, rock and snow
                 mountains_normal.bytes   JPEG: which way the slope faces, in the axes of the game
Needs numpy, scipy and Pillow.
"""
import math, os, sys, time, urllib.request
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../Assets/Resources/Art'); KEEP = sys.argv[1]
ZOOM, LAT, LON = 12, 48.715, -121.655      # the middle of Baker Lake
TURN = 82                                  # degrees by which the land is turned, so that the peak stands beyond the dock
NEAR, FAR = 5200.0, 19500.0                # metres from the lake, true size
AROUND, OUTWARD = 1800, 96                 # points of the mesh; Landscape.cs knows them too
WIDE, HIGH = 8192, 512                     # the pictures

n = 2 ** ZOOM; r = math.radians(LAT); px, py = (LON + 180) / 360 * n, (1 - math.asinh(math.tan(r)) / math.pi) / 2 * n
metres = 40075016.7 * math.cos(r) / n / 256; x0, y0 = int(px) - 4, int(py) - 4; land = np.zeros((9 * 256, 9 * 256), np.float64)
os.makedirs(KEEP, exist_ok=True)
for i in range(9):
    for j in range(9):
        p = os.path.join(KEEP, f'{ZOOM}_{x0 + i}_{y0 + j}.png')
        if not os.path.exists(p):
            q = urllib.request.Request(f'https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{ZOOM}/{x0 + i}/{y0 + j}.png', headers={'User-Agent': 'scenery-fetch/1.0'})
            open(p, 'wb').write(urllib.request.urlopen(q, timeout=60).read()); time.sleep(0.15)
        a = np.asarray(Image.open(p).convert('RGB')).astype(np.float64); land[j * 256:j * 256 + 256, i * 256:i * 256 + 256] = a[..., 0] * 256 + a[..., 1] + a[..., 2] / 256 - 32768
cx, cy = (px - x0) * 256, (py - y0) * 256; lake = land[int(cy), int(cx)]; land = gaussian_filter(land - lake, 0.6); print('lake at', round(lake), 'm, highest', round(land.max() + lake), 'm')

# True slopes, then everything read off in rings.
sy, sx = np.gradient(land, metres); rise = np.sqrt(sx ** 2 + sy ** 2); hollow = gaussian_filter(land, 6) - land


def rings(a, around, outward):
    """Across: the angle in the game, from x toward z. Down: outward, in steps that grow with the distance."""
    ang = np.arange(around) / around * 2 * math.pi; far = NEAR * (FAR / NEAR) ** (np.arange(outward) / (outward - 1)); bearing = math.pi / 2 - ang - math.radians(TURN)
    X = cx + np.sin(bearing)[None] * far[:, None] / metres; Y = cy - np.cos(bearing)[None] * far[:, None] / metres; return map_coordinates(a, [Y, X], order=1, mode='nearest')


h = rings(land, AROUND, OUTWARD); np.clip(np.round(h * 4), 0, 65535).astype('<u2').tofile(os.path.join(OUT, 'mountains.bytes'))
H, S, C = rings(land, WIDE, HIGH) + lake, rings(rise, WIDE, HIGH), rings(hollow, WIDE, HIGH); E, N = rings(sx, WIDE, HIGH), -rings(sy, WIDE, HIGH)
rng = np.random.default_rng(3); noise = sum(gaussian_filter(rng.normal(size=(HIGH, WIDE)), s, mode='wrap') * s * w for s, w in ((1, 0.8), (3, 1), (9, 1.2), (30, 1.5))); noise /= noise.std()
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))[..., None]
rgb = lambda *c: np.array(c)[None, None]
# Colours in linear light.
forest = rgb(0.030, 0.050, 0.030) * (1 + 0.22 * noise[..., None]); meadow = rgb(0.105, 0.115, 0.055) * (1 + 0.15 * noise[..., None]); rock = rgb(0.17, 0.16, 0.15) * (1 + 0.22 * noise[..., None]); snow = rgb(0.86, 0.90, 0.96)
c = forest * (1 - smooth(1450, 1720, H + 90 * noise)) + meadow * smooth(1450, 1720, H + 90 * noise)
bare = np.maximum(smooth(0.85, 1.15, S + 0.08 * noise), smooth(1750, 2000, H + 60 * noise)); c = c * (1 - bare) + rock * bare
# Snow stays high up, in hollows and on the gentler slopes. The steep walls show their rock.
lies = smooth(1750, 2130, H + 70 * noise + 9 * np.clip(C, -30, 45)) * (1 - 0.92 * smooth(0.95, 1.35, S + 0.10 * noise - 0.22 * smooth(2300, 2900, H)[..., 0])); c = c * (1 - lies) + snow * lies
enc = np.clip(c, 0, 1) ** (1 / 2.2); Image.fromarray((enc * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, 'mountains_colour.bytes'), 'JPEG', quality=88)
# The slope turns with the land. Steeper than true by STEEP, like the mesh in the game.
STEEP = 1.5; a = math.radians(TURN); e, no = -E * STEEP, -N * STEEP; gx, gz = e * math.cos(a) + no * math.sin(a), -e * math.sin(a) + no * math.cos(a); v = np.stack([gx, np.ones_like(gx), gz], -1); v /= np.linalg.norm(v, axis=-1, keepdims=True)
Image.fromarray(((v * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, 'mountains_normal.bytes'), 'JPEG', quality=90, subsampling=0)
print({f: os.path.getsize(os.path.join(OUT, f)) // 1024 for f in ('mountains.bytes', 'mountains_colour.bytes', 'mountains_normal.bytes')}, 'KB')
