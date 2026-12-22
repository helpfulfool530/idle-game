#!/usr/bin/env python3
"""Turns the picked FLUX pictures into the game's art files.

    python3 export.py [folder with picks.csv and candidates/, normally ~/AI/workflows/liber_silvae]

Reads the rows of picks.csv (name,status,seed,file,notes) whose status is "picked". Needs Pillow, numpy and OpenCV, which
ComfyUI's own Python has. Pictures are cut to the shapes in Miniature.cs and saved as JPEG; emblems and creatures lose
their cream ground and become PNG. Unity reads both from .bytes files.
"""
import csv, hashlib, io, os, re, sys
import cv2
import numpy as np
from PIL import Image

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ART = "Assets/Resources/Art/"
CREATURES = {"owl", "hare", "squirrel", "fox", "deer", "knight"}
EDGE = 0.022       # the thin gold line FLUX paints round most pictures
LAND_FOOT = 0.02   # how much of a land's empty meadow is cut away below; the game's own earth hides most of the rest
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


def main():
    home = os.path.expanduser(sys.argv[1] if len(sys.argv) > 1 else "~/AI/workflows/liber_silvae")
    total = count = 0
    for row in csv.DictReader(open(os.path.join(home, "picks.csv"), encoding="utf-8")):
        if row["status"].strip() != "picked":
            continue
        size = export(re.sub(r"_v\d+$", "", row["name"]), Image.open(os.path.join(home, "candidates", row["file"])).convert("RGB"))
        if size:
            total += size
            count += 1
    print(f"{count} files, {total / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
