#!/usr/bin/env python3
"""Turns the picked FLUX pictures into the game's art files.

    python3 export.py [folder with picks.csv and candidates/, normally ~/AI/workflows/liber_silvae]
    python3 export.py --trees [the same folder]    cuts out the picked trees into trees/<kind>_<age>_summer.png there
    python3 export.py --game [the same folder]     makes everything for the shared glade, in game/ there

Reads the rows of picks.csv (name,status,seed,file,notes) whose status is "picked". Needs Pillow, numpy and OpenCV, which
ComfyUI's own Python has. Pictures are cut to the shapes in Miniature.cs and saved as JPEG; emblems and creatures lose
their cream ground and become PNG. Unity reads both from .bytes files.
"""
import csv, hashlib, io, os, re, sys
from concurrent.futures import ProcessPoolExecutor

import cv2
import numpy as np
from PIL import Image

cv2.setNumThreads(1)  # the pictures are shared out among processes instead

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ART = "Assets/Resources/Art/"
CREATURES = {"owl", "hare", "squirrel", "fox", "deer", "knight"}
EDGE = 0.022       # the thin gold line FLUX paints round most pictures
FRAMED = {"lesson_nurse", "lesson_siege", "lesson_workshops", "scene_gap", "scene_nurse", "scene_purse", "scene_threads", "scene_raise", "scene_siege", "scene_storeys2", "scene_sunshade", "wood_hollow", "wood_mist", "wood_rock", "card_veil"}
# These were painted with a dark frame a little further in, so more is trimmed, from both pictures of a scene alike.
LAND_FOOT = 0.02   # how much of a land's empty meadow is cut away below; the game's own earth hides most of the rest
CLEAR, SOLID, OWN = 10, 26, 7  # how far a colour lies from a tree's ground: still ground; all tree; not a mix of the two
TREE_TALL = {"mature": 1000, "ancient": 1000, "young": 800}  # pixels; saplings and sprouts are 600
GAME_TALL = {"mature": 640, "ancient": 640, "young": 480, "sapling": 320}  # and sprouts are 200
EARTH_LINE, EARTH_TALL = 72, 456
FOREST_ZOOM = 0.92  # brings the night hills up to where the trees stand


def picture(im, shape, foot=None, zoom=1.0, edge=EDGE, width=968):
    """Trims the painted edge and cuts to a shape. foot: the part of the height to lose at the bottom; None cuts evenly."""
    w, h = im.size
    im = im.crop((round(w * edge), round(h * edge), round(w * (1 - edge)), round(h * (1 - edge))))
    w, h = im.size
    cw = min(w, h * shape[0] / shape[1]) * zoom
    ch = cw * shape[1] / shape[0]
    x = (w - cw) / 2
    y = (h - ch) / 2 if foot is None else max(0, h * (1 - foot) - ch)
    im = im.crop((round(x), round(y), round(x + cw), round(y + ch)))
    width = min(width, im.width)
    return im.resize((width, round(width * shape[1] / shape[0])), Image.LANCZOS)


def cutout(im, size, standing):
    """Lifts an object with a dark outline off its cream ground."""
    rgb = np.asarray(im.convert("RGB")).astype(np.float32) / 255
    h, w = rgb.shape[:2]
    lab = cv2.cvtColor(rgb, cv2.COLOR_RGB2LAB)
    # The ground is not quite even, so fit a gentle curve through it.
    yy, xx = np.mgrid[-1:1:h * 1j, -1:1:w * 1j].astype(np.float32)
    terms = np.stack([np.ones_like(xx), xx, yy, xx * yy, xx * xx, yy * yy], -1)
    rim = np.concatenate([lab[:20].reshape(-1, 3), lab[-20:].reshape(-1, 3), lab[:, :20].reshape(-1, 3), lab[:, -20:].reshape(-1, 3)])
    flat = np.linalg.norm(lab - np.median(rim, 0), axis=2) < 9
    fit = np.linalg.lstsq(terms[flat][::7], np.concatenate([lab, rgb], 2)[flat][::7], rcond=None)[0]
    ground = terms @ fit
    away = cv2.GaussianBlur(np.linalg.norm(lab - ground[..., :3], axis=2), (0, 0), 0.8)
    # Only what joins the rim is ground: cream inside an outline belongs to the object.
    _, parts = cv2.connectedComponents((away < 9).astype(np.uint8), connectivity=4)
    outside = np.isin(parts, np.unique(np.concatenate([parts[0], parts[-1], parts[:, 0], parts[:, -1]]))) & (away < 9)
    count, parts, stats, _ = cv2.connectedComponentsWithStats((~outside).astype(np.uint8), connectivity=8)
    for i in range(1, count):  # specks of the paper
        if stats[i, cv2.CC_STAT_AREA] < w * h * 0.0004:
            outside[parts == i] = True
    near = cv2.dilate(outside.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
    alpha = np.where(outside, 0, np.where(near, np.clip((away - 7) / 38, 0, 1), 1)).astype(np.float32)
    clean = np.clip((rgb - ground[..., 3:] * (1 - alpha[..., None])) / np.maximum(alpha[..., None], 0.05), 0, 1)  # no cream halo
    out = Image.fromarray((np.dstack([clean, alpha]) * 255).round().astype(np.uint8), "RGBA")
    ys, xs = np.nonzero(alpha > 0.1)
    out = out.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    side = round(max(out.size) * (1.0 if standing else 1.03))
    square = Image.new("RGBA", (side, side))
    square.paste(out, ((side - out.width) // 2, side - out.height if standing else (side - out.height) // 2))
    return square.convert("RGBa").resize((size, size), Image.LANCZOS).convert("RGBA")


def joined(mask):
    """The parts of a mask that reach the edge of the picture."""
    _, parts = cv2.connectedComponents(mask.astype(np.uint8), connectivity=4)
    ends = np.unique(np.concatenate([parts[14], parts[-15], parts[:, 14], parts[:, -15]]))
    return np.isin(parts, ends[ends > 0])


def lift(im, loose=False, skin=False):
    """Lifts whatever is painted off its plain pink ground. Same size as the picture, clear where the ground was.
    Ground that shows through, as in a crown, goes too.
    loose: small things that stand apart, as bees round a hive, stay. skin: a person, whose rosy cheeks are no ground, so only the edge loses the ground's hue."""
    rgb = np.asarray(im.convert("RGB")).astype(np.float32) / 255
    h, w = rgb.shape[:2]
    lab = cv2.cvtColor(rgb, cv2.COLOR_RGB2LAB)
    # Shade in a gap darkens the ground but keeps its hue, and no bark or leaf has that hue: so hue counts for more than light.
    hue = np.array([0.45, 1, 1], np.float32)
    rim = np.concatenate([lab[12:32].reshape(-1, 3), lab[:, 12:32].reshape(-1, 3), lab[:, -32:-12].reshape(-1, 3)])
    ground = np.broadcast_to(np.concatenate([np.median(rim, 0), np.zeros(3, np.float32)]), (h, w, 6))
    both = np.concatenate([lab, rgb], 2)
    for blur in (60, 25):  # the ground is painted, so it drifts: follow it from place to place
        flat = joined(np.linalg.norm((lab - ground[..., :3]) * hue, axis=2) < 9).astype(np.float32)
        flat = cv2.erode(flat, np.ones((3, 3), np.uint8))
        near = [cv2.GaussianBlur(np.dstack([both * flat[..., None], flat]), (0, 0), s) for s in (blur, blur * 5)]
        near = near[0] + near[1] * 0.02 + 1e-6 * np.append(both[flat > 0].mean(0), 1)  # far from any ground, lean on the wider view
        ground = near[..., :6] / near[..., 6:]
    away = np.linalg.norm((lab - ground[..., :3]) * hue, axis=2)
    tint = ground[..., 1:3]
    cast = (lab[..., 1:] * tint).sum(2) / (tint * tint).sum(2)
    smear = (cast > 0.75) & (cast < 1.8) & (np.linalg.norm(lab[..., 1:] - cast[..., None] * tint, axis=2) < 7) & (lab[..., 0] > ground[..., 0] - 14)
    clear = cv2.GaussianBlur(np.where(smear, np.minimum(away, 5), away), (0, 0), 0.8) < CLEAR  # a deeper pink is a smear on the ground
    outside = joined(clear)
    count, parts = cv2.connectedComponents(clear.astype(np.uint8), connectivity=4)
    mean = np.bincount(parts.ravel(), away.ravel(), count) / np.maximum(np.bincount(parts.ravel(), minlength=count), 1)
    clear = outside | (clear & (mean[parts] < 7.5))  # pale bark comes near the ground's colour, a real gap is the ground's colour
    _, parts, stats, _ = cv2.connectedComponentsWithStats(clear.astype(np.uint8), connectivity=4)
    dots = clear & (stats[parts, cv2.CC_STAT_AREA] < 25)  # too small for a gap: paint them over from what stands around
    if dots.any():
        wide = cv2.dilate(dots.astype(np.uint8), np.ones((3, 3), np.uint8)) & ~(clear & ~dots)
        rgb = cv2.inpaint((rgb * 255).round().astype(np.uint8), wide, 3, cv2.INPAINT_TELEA).astype(np.float32) / 255
        lab = cv2.cvtColor(rgb, cv2.COLOR_RGB2LAB)
        away = np.linalg.norm((lab - ground[..., :3]) * hue, axis=2)
        clear &= ~dots
    solid = (away > SOLID) & ~clear
    # What lies between is an edge: it takes the colour of the nearest solid paint, and is as solid as its own colour says.
    _, near = cv2.distanceTransformWithLabels((~solid).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    paint = np.zeros((near.max() + 1, 3), np.float32)
    paint[near[solid]] = rgb[solid]
    paint = np.where(solid[..., None], rgb, paint[near])
    back = ground[..., 3:]
    step = paint - back
    alpha = np.clip(((rgb - back) * step).sum(2) / np.maximum((step * step).sum(2), 1e-4), 0, 1)
    # Pale bark is neither ground nor a mix of ground and ink, and an edge is never wide, so the rest is paint of its own.
    mixed = cv2.cvtColor((back + step * alpha[..., None]).astype(np.float32), cv2.COLOR_RGB2LAB)
    own = (cv2.GaussianBlur(np.linalg.norm(lab - mixed, axis=2), (0, 0), 0.8) > OWN) & ~clear
    own &= (lab[..., 1:] * tint).sum(2) / (tint * tint).sum(2) < 0.6  # still tinted by the ground: an edge after all
    own |= cv2.distanceTransform((~clear).astype(np.uint8), cv2.DIST_L2, 5) > 3.5
    paint = np.where(own[..., None], rgb, paint)
    alpha = np.where(solid | own, 1, np.where(clear, 0, alpha)).astype(np.float32)
    # Slivers of shaded ground that stay behind lose the ground's hue, and look like more shade.
    ink = cv2.cvtColor(paint.astype(np.float32), cv2.COLOR_RGB2LAB)
    cast = (ink[..., 1:] * tint).sum(2) / (tint * tint).sum(2)
    off = np.linalg.norm(ink[..., 1:] - cast[..., None] * tint, axis=2)
    spill = np.where((cast < 1.3) & (off < 9), np.clip(cast - 0.35, 0, None), 0) * np.clip((ink[..., 0] - 45) / 15, 0, 1)
    if skin:
        spill = spill * (cv2.distanceTransform((~clear).astype(np.uint8), cv2.DIST_L2, 5) < 5)
    ink[..., 1:] -= spill[..., None] * tint
    ink[..., 0] -= spill * 25
    paint = np.clip(cv2.cvtColor(ink, cv2.COLOR_LAB2RGB), 0, 1)
    # Specks go, and so does whatever lies apart: a loose leaf in the crown is near other leaves, a blot on the ground is not.
    count, parts, stats, _ = cv2.connectedComponentsWithStats((alpha > 0.3).astype(np.uint8), connectivity=8)
    area = stats[:, cv2.CC_STAT_AREA]
    big = np.isin(parts, 1 + np.flatnonzero(area[1:] > max(area[1:].max() * (0.002 if loose else 0.04), w * h * (0.0004 if loose else 0.001))))
    close = cv2.dilate(big.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (31, 31))) > 0
    keep = np.zeros(count, bool)
    keep[np.unique(parts[close])] = True
    keep &= area >= w * h * 0.00003
    keep[0] = False
    alpha *= cv2.dilate(keep[parts].astype(np.uint8), np.ones((5, 5), np.uint8))
    return Image.fromarray((np.dstack([paint, alpha]) * 255).round().astype(np.uint8), "RGBA")


def frame(lifted, middle="foot"):
    """The box round one or more lifted pictures of the same thing. middle: the foot of the trunk, or the top of the roots, comes to half the width."""
    alpha = np.max([np.asarray(x)[..., 3] for x in lifted], 0) > 76
    ys, xs = np.nonzero(alpha)
    left, top, right, foot = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
    if middle:
        part = round((foot - top) * 0.03)
        low = (np.asarray(lifted[0])[(foot - part if middle == "foot" else top):(foot if middle == "foot" else top + part), :, 3] > 76).sum(0)
        at = round((low * np.arange(len(low))).sum() / max(low.sum(), 1))
        half = max(at - left, right - at)
        left, right = at - half, at + half
    return left, top, right, foot


def fit(lifted, box, wide=None, tall=None):
    out = lifted.crop(tuple(int(v) for v in box))  # beyond the picture it is clear
    scale = tall / out.height if tall else wide / out.width
    return out.convert("RGBa").resize((round(out.width * scale), round(out.height * scale)), Image.LANCZOS).convert("RGBA")


def cut_tree(im, tall):
    lifted = lift(im)
    return fit(lifted, frame([lifted]), tall=tall)


def darker_needles(lifted):
    """Young pines are painted a light blue. Their needles come nearer to the deep green of the grown tree, so that it is one tree that grows."""
    px = np.asarray(lifted).astype(np.float32) / 255
    lab = cv2.cvtColor(px[..., :3], cv2.COLOR_RGB2LAB)
    needle = np.clip((6 - lab[..., 2]) / 6, 0, 1) * np.clip((4 - lab[..., 1]) / 6, 0, 1) * np.clip((lab[..., 0] - 12) / 12, 0, 1)
    lab[..., 0] *= 1 - 0.22 * needle
    lab[..., 1] -= 5 * needle
    lab[..., 2] += 7 * needle
    rgb = np.clip(cv2.cvtColor(lab, cv2.COLOR_LAB2RGB), 0, 1)
    return Image.fromarray((np.dstack([rgb, px[..., 3]]) * 255).round().astype(np.uint8), "RGBA")


def greener_needles(lifted):
    """The juniper's needles are painted a greyish green that turns to grey in 256 colours. They become a clear blue green; bark and berries stay."""
    px = np.asarray(lifted).astype(np.float32) / 255
    lab = cv2.cvtColor(px[..., :3], cv2.COLOR_RGB2LAB)
    needle = np.clip((5 - lab[..., 1]) / 5, 0, 1) * np.clip((lab[..., 2] + 7) / 6, 0, 1) * np.clip((lab[..., 0] - 14) / 14, 0, 1)
    lab[..., 0] *= 1 - 0.08 * needle
    lab[..., 1] -= 13 * needle
    lab[..., 2] += 3 * needle
    rgb = np.clip(cv2.cvtColor(lab, cv2.COLOR_LAB2RGB), 0, 1)
    return Image.fromarray((np.dstack([rgb, px[..., 3]]) * 255).round().astype(np.uint8), "RGBA")


def no_pink_foot(lifted):
    """The seedling of a pine was painted with a pink foot, which would stand in the grass like a toe: the stem ends above it."""
    px = np.array(lifted)
    lab = cv2.cvtColor(px[..., :3].astype(np.float32) / 255, cv2.COLOR_RGB2LAB)
    pink = ((lab[..., 1] > 14) & (lab[..., 0] > 45) & (px[..., 3] > 128)).sum(1)
    rows = np.flatnonzero(pink > 6)
    if len(rows):
        px[rows[0] - 4:, :, 3] = 0
    return Image.fromarray(px, "RGBA")


def cut_rim(im, line, rows=None):
    """The earth picture without its sky, for the sand and the mountain. rows: where the ink line over the snow runs, which is followed from side to side;
    all above it goes. Without rows (summer), only loose flecks that hang in the sky are taken away."""
    if rows:
        rgb = np.asarray(im.convert("RGB")).astype(np.float32) / 255
        light = cv2.cvtColor(rgb, cv2.COLOR_RGB2LAB)[rows[0]:rows[1], :, 0]
        cost, back = light[:, 0].copy(), []
        for x in range(1, light.shape[1]):  # the darkest way from left to right that climbs or falls one row at a time
            near = np.stack([np.r_[np.inf, cost[:-1]] + 1, cost, np.r_[cost[1:], np.inf] + 1])
            best = near.argmin(0)
            back.append(best - 1)
            cost = near.min(0) + light[:, x]
        way = [int(cost.argmin())]
        for step in reversed(back):
            way.append(way[-1] + int(step[way[-1]]))
        rim = cv2.GaussianBlur(np.float32(way[::-1])[None], (0, 0), 1.5)[0] + rows[0]
        alpha = np.clip(np.arange(rgb.shape[0])[:, None] - rim[None] + 1.5, 0, 1)
        out = Image.fromarray((np.dstack([rgb, alpha]) * 255).round().astype(np.uint8), "RGBA")
        return out.crop((0, line - EARTH_LINE, im.width, line - EARTH_LINE + EARTH_TALL))
    px = np.array(cut_sky(im, line=line))
    _, parts, stats, _ = cv2.connectedComponentsWithStats((px[..., 3] > 0).astype(np.uint8), connectivity=8)
    px[parts != 1 + stats[1:, cv2.CC_STAT_AREA].argmax()] = 0
    return Image.fromarray(px, "RGBA")


def cut_sky(im, snow=False, deep=False, line=None, edge=None):
    """The earth picture without the sky above it, so that its grass or snow stands before whatever is behind. The soil begins EARTH_LINE rows down.
    deep: the sky comes down further, so all that is sky must join the top, and nothing may hang in it.
    line: the row where the soil begins, for soils too pale or too black to be found. edge: how yellow the sky may be."""
    rgb = np.asarray(im.convert("RGB")).astype(np.float32) / 255
    h, w = rgb.shape[:2]
    lab = cv2.cvtColor(rgb, cv2.COLOR_RGB2LAB)
    blue = cv2.GaussianBlur(lab[..., 2], (0, 0), 0.7)
    edge = -3 if snow else edge or 8  # snow is as pale as the sky, but not as blue
    sky = (blue < edge) & (lab[..., 0] > 58)
    sky[h // (3 if deep else 5 if snow else 4):] = False
    sky[:4] = True
    if snow and not deep:  # all that lies above the snow, clouds and dots as well
        white = cv2.erode(((lab[..., 0] > 88) & ~sky).astype(np.uint8), np.ones((5, 25), np.uint8)) > 0
        for x in range(w):
            rows = np.flatnonzero(white[:, max(0, x - 12):x + 13].any(1))
            if len(rows):
                sky[:max(rows[0] - 9, 0), x] = True
    if deep:
        _, parts = cv2.connectedComponents(sky.astype(np.uint8), connectivity=4)
        _, parts, stats, _ = cv2.connectedComponentsWithStats((parts != parts[0, 0]).astype(np.uint8), connectivity=4)
        sky = parts != 1 + stats[1:, cv2.CC_STAT_AREA].argmax()
        if snow:  # a dot that touches the snow is no part of it
            sky |= cv2.morphologyEx((~sky).astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 19), np.uint8)) == 0
    core = cv2.erode(sky.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    away = cv2.dilate(sky.astype(np.uint8), np.ones((3, 3), np.uint8)) == 0
    # Between sky and paint lies an edge: it takes the colour of the nearest paint.
    _, near = cv2.distanceTransformWithLabels((~away).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    paint = np.zeros((near.max() + 1, 3), np.float32)
    paint[near[away]] = rgb[away]
    paint = np.where(away[..., None], rgb, paint[near])
    alpha = np.where(away, 1, np.where(core, 0, np.clip((blue - edge + 6) / 6, 0, 1))).astype(np.float32)
    out = Image.fromarray((np.dstack([paint, alpha]) * 255).round().astype(np.uint8), "RGBA")
    if line:
        return out.crop((0, line - EARTH_LINE, w, line - EARTH_LINE + EARTH_TALL))
    soil = (rgb[..., 0] < 0.47) & (rgb[..., 0] > rgb[..., 1] + 0.06) & away
    soil[:40] = False
    line = int(np.median(soil.argmax(0)))  # summer and winter have their soil in the same row
    if deep:  # pale brown earth: the first row that is brown for the most part
        line = int((np.median(rgb[..., 0] - rgb[..., 1], 1) > 0.08).argmax())
    return out.crop((0, line - EARTH_LINE, w, line - EARTH_LINE + EARTH_TALL))


def find(home, file):
    """Most pictures are in candidates/; a pick from another folder says so."""
    path = os.path.join(home, "candidates", file)
    return path if os.path.exists(path) else os.path.join(home, file)


def save(path, im, quality=None):
    raw = io.BytesIO()
    if quality:
        im.convert("RGB").save(raw, "JPEG", quality=quality, optimize=True, progressive=False)
    else:
        im.save(raw, "PNG", optimize=True)
    full = os.path.join(REPO, path)
    with open(full, "wb") as f:
        f.write(raw.getvalue())
    if not os.path.exists(full + ".meta"):
        with open(full + ".meta", "w") as f:
            f.write(f"fileFormatVersion: 2\nguid: {hashlib.md5(path.encode()).hexdigest()}\n")
    return len(raw.getvalue())


def export(name, im):
    """Returns the bytes written, or None for a picture the game does not use."""
    kind, _, rest = name.partition("_")
    if name == "land_forest_night":
        return save(ART + "land_forest.bytes", picture(im, (612, 668), 0, FOREST_ZOOM), 82)
    if kind == "land":
        return save(ART + name + ".bytes", picture(im, (612, 588), LAND_FOOT), 80)
    if kind == "lesson" or name == "sowing":
        return save(ART + name + ".bytes", picture(im, (612, 668), edge=0.028), 82)
    if name == "ending":
        return save(ART + "ending.bytes", picture(im, (446, 488), edge=0.028), 82)
    if name == "cover":
        return save("Assets/WebGLTemplates/Manuscript/cover.jpg", picture(im, (1240, 700), edge=0.045, width=1200), 84)
    if kind in ("gift", "seed", "sky"):
        return save(ART + ("weather_" + rest if kind == "sky" else name) + ".bytes", cutout(im, 128, False))
    if kind == "margin" and rest in CREATURES:
        return save(ART + name + ".bytes", cutout(im, 256, True))


def small(im):
    """A picture with clear parts, in 256 colours. Clear pixels take the colour beside them, so that no dark rim shows when it is scaled."""
    a = np.asarray(im).copy()
    _, near = cv2.distanceTransformWithLabels((a[..., 3] < 128).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    fill = np.zeros((near.max() + 1, 3), np.uint8)
    fill[near[a[..., 3] >= 128]] = a[a[..., 3] >= 128][:, :3]
    a[..., :3] = np.where(a[..., 3:] < 128, fill[near], a[..., :3])
    a[a[..., 3] < 6] = 0
    raw = io.BytesIO()
    Image.fromarray(a, "RGBA").quantize(256, Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(raw, "PNG", optimize=True)
    return raw.getvalue()


def flat(im, quality):
    raw = io.BytesIO()
    im.convert("RGB").save(raw, "JPEG", quality=quality, optimize=True, progressive=False)
    return raw.getvalue()


def game_files(home, name, file, bare):
    """The finished pictures of one pick, as (name, width, height, bytes)."""
    def load(f):
        return Image.open(find(home, f)).convert("RGB")

    def done(im, data, end=""):
        return name + end, im.width, im.height, data

    kind, _, rest = name.partition("_")
    if kind == "tree":
        both = [lift(load(f)) for f in (file, bare) if f]
        if rest in ("pine_sapling", "pine_young"):
            both = [darker_needles(both[0])]
        if rest.startswith("juniper"):
            both = [greener_needles(both[0])]
        if rest.startswith("larch"):  # the soft needles of summer are painted too olive for a fresh green; the bare tree stays as it is
            both[0] = greener_needles(both[0])
        if rest == "sprout_needle":
            both = [no_pink_foot(both[0])]
        box = frame(both)
        out = [fit(lifted, box, tall=GAME_TALL.get(rest.split("_")[-1], 200)) for lifted in both]
        return [done(im, small(im), end) for im, end in zip(out, ("", "_bare"))]
    if kind == "thing":
        lifted = lift(load(file), loose=rest in ("bees", "cover"), skin=rest.startswith("hand_"))
        if rest.startswith("roots"):
            im = fit(lifted, frame([lifted], "top"), wide=640 if rest.endswith(("mature", "ancient")) else 420)
        else:
            box = frame([lifted], None)
            im = fit(lifted, box, **{"wide" if box[2] - box[0] >= box[3] - box[1] else "tall": {"cover": 1200, "needles": 1200, "taproot": 900}.get(rest, 360)})
        return [done(im, small(im))]
    if kind == "icon":
        lifted = lift(load(file), loose=True)
        box = frame([lifted], None)
        im = fit(lifted, box, **{"wide" if box[2] - box[0] >= box[3] - box[1] else "tall": 124})
        square = Image.new("RGBA", (128, 128))
        square.paste(im, ((128 - im.width) // 2, (128 - im.height) // 2))
        return [done(square, small(square))]
    if kind == "earth":
        # The dry hill's soil is pale and the dark valley's black; both begin a quarter down. The valley's sky is cream at its foot.
        line, edge = (128, 16 if rest.startswith("valley") else None) if rest.startswith(("hill", "valley")) else (None, None)
        if rest.startswith(("sand", "frost", "garden")):
            im = cut_rim(load(file).resize((1536, 512), Image.LANCZOS), 128, (60, 100) if rest.endswith("winter") else None)
            return [done(im, small(im))]
        im = cut_sky(load(file).resize((1536, 512), Image.LANCZOS), rest.endswith("winter"), rest.startswith("stony"), line, edge)
        return [done(im, small(im))]
    edge = 0.042 if name.removesuffix("_after") in FRAMED else 0.028
    if kind == "glade":
        im = load(file).resize((1536, 640), Image.LANCZOS)
    elif kind == "card":
        im = picture(load(file), (480, 590), edge=edge, width=480)
    elif kind == "lesson" or kind == "riddle":
        im = picture(load(file), (612, 668), edge=edge)
    elif kind == "scene":
        im = picture(load(file), (800, 876), edge=edge, width=800)
    elif kind == "wood":
        im = picture(load(file), (640, 400), edge=edge, width=640)
    elif kind == "map":  # the bare drawing must lie exactly on the coloured one, so neither is trimmed
        im = load(file)
    else:
        im = picture(load(file), (1344, 768), edge=edge)
    return [done(im, flat(im, 82))]


def game(home, files):
    """Everything the shared glade loads: name, width, height and bytes of each go to game/list.txt."""
    out = os.path.join(home, "game")
    os.makedirs(out, exist_ok=True)
    lines, total = [], 0
    jobs = [(home, name, file, files.get("winter_" + name[5:])) for name, file in files.items() if not name.startswith("winter_")]
    with ProcessPoolExecutor(6) as pool:
        for made in pool.map(game_files, *zip(*jobs)):
            for name, wide, tall, data in made:
                with open(os.path.join(out, name + ".bytes"), "wb") as f:
                    f.write(data)
                lines.append(f"{name} {wide} {tall} {len(data)}")
                total += len(data)
    with open(os.path.join(out, "list.txt"), "w") as f:
        f.write("name width height bytes\n" + "\n".join(sorted(lines)) + "\n")
    print(f"{len(lines)} files, {total / 1e6:.2f} MB")


def main():
    trees = "--trees" in sys.argv
    folders = [a for a in sys.argv[1:] if not a.startswith("--")]
    home = os.path.expanduser(folders[0] if folders else "~/AI/workflows/liber_silvae")
    total = count = 0
    if "--game" in sys.argv:
        new = re.compile("(tree|winter(?!_v)|thing|card|glade|earth)_|lesson_(storeys2?|gap|nitrogen|threads|deadwood|cover|deep|siege|wax|nurse|sunshade|lean|raise|race|food|aspen|mull|purse|store|spruce|signs|buds|workshops|lime|shield|maple|thrift)_|storm|black_earth|riddle|stands|wood_|scene_|map_|leafhouse|icon_(air|shelter|food|frost)_")
        rows = [r for r in csv.DictReader(open(os.path.join(home, "picks.csv"), encoding="utf-8")) if r["status"].strip() == "picked" and new.match(r["name"])]
        only = [a[7:] for a in sys.argv if a.startswith("--only=")]
        return game(home, {re.sub(r"_v\d+$", "", r["name"]): r["file"] for r in rows if not only or re.match(only[0], r["name"])})
    for row in csv.DictReader(open(os.path.join(home, "picks.csv"), encoding="utf-8")):
        if row["status"].strip() != "picked":
            continue
        name = re.sub(r"_v\d+$", "", row["name"])
        if trees != name.startswith("tree_"):
            continue
        im = Image.open(find(home, row["file"])).convert("RGB")
        if trees:
            path = os.path.join(home, "trees", name[5:] + "_summer.png")
            os.makedirs(os.path.dirname(path), exist_ok=True)
            cut_tree(im, TREE_TALL.get(name.split("_")[-1], 600)).save(path, optimize=True)
            size = os.path.getsize(path)
        else:
            size = export(name, im)
        if size:
            total += size
            count += 1
    print(f"{count} files, {total / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
