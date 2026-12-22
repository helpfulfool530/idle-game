#!/usr/bin/env python3
"""Turns picked FLUX pictures into the packet game's art files.

    python3 export.py <folder with picks.csv and candidates/> [folder with the shared trees] [--out folder]

picks.csv has the columns name,file,flip: the art file to make, the render it comes from, and "yes" to turn it round so that it
faces right. Figures lose their rose ground and become PNG; glades and the cover become JPEG. The trees are cut-outs already:
<kind>_<age>[_autumn|_winter].png, and only need sizing. Needs Pillow, numpy and OpenCV, which ComfyUI's own Python has.
Run Packs/Tools/metas.py afterwards.
"""
import csv, io, os, sys
import cv2
import numpy as np
from PIL import Image

ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "Resources", "Art")
AGES = ("sapling", "young", "mature", "ancient")
SIZES = {"beast": 192, "boss": 384, "card": 224, "thrush": 128}
TREE_SIZES = (160, 240, 340, 420)


def cutout(im):
    """Clears the ground, also where it shows through gaps, and takes its colour out of the soft edges."""
    rgb = np.asarray(im.convert("RGB")).astype(np.float32) / 255
    h, w = rgb.shape[:2]
    lab = cv2.cvtColor(rgb, cv2.COLOR_RGB2LAB)
    yy, xx = np.mgrid[-1:1:h * 1j, -1:1:w * 1j].astype(np.float32)
    terms = np.stack([np.ones_like(xx), xx, yy, xx * yy, xx * xx, yy * yy], -1)
    band = np.zeros((h, w), bool); band[:24] = band[-24:] = band[:, :24] = band[:, -24:] = True
    flat = band & (np.linalg.norm(lab - np.median(lab[band], 0), axis=2) < 9)
    fit = np.linalg.lstsq(terms[flat][::7], np.concatenate([lab, rgb], 2)[flat][::7], rcond=None)[0]
    ground = terms @ fit
    away = cv2.GaussianBlur(np.linalg.norm(lab - ground[..., :3], axis=2), (0, 0), 0.8)
    clear = away < 9
    count, parts, stats, _ = cv2.connectedComponentsWithStats(clear.astype(np.uint8), connectivity=4)
    rim = set(np.unique(np.concatenate([parts[0], parts[-1], parts[:, 0], parts[:, -1]])))
    for i in range(1, count):  # a small pale spot inside a figure is part of it; a gap of any size is not
        if i not in rim and stats[i, cv2.CC_STAT_AREA] < w * h * 0.0003:
            clear[parts == i] = False
    count, parts, stats, _ = cv2.connectedComponentsWithStats((~clear).astype(np.uint8), connectivity=8)
    for i in range(1, count):  # specks of the ground
        if stats[i, cv2.CC_STAT_AREA] < w * h * 0.0004:
            clear[parts == i] = True
    near = cv2.dilate(clear.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
    alpha = np.where(clear, 0, np.where(near, np.clip((away - 7) / 38, 0, 1), 1)).astype(np.float32)
    clean = np.clip((rgb - ground[..., 3:] * (1 - alpha[..., None])) / np.maximum(alpha[..., None], 0.05), 0, 1)
    return Image.fromarray((np.dstack([clean, alpha]) * 255).round().astype(np.uint8), "RGBA")


def stand(im, size):
    """Trims, and stands the figure on the foot of a square."""
    a = np.asarray(im)[..., 3] > 25
    ys, xs = np.nonzero(a)
    im = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    side = max(im.size)
    square = Image.new("RGBA", (side, side))
    square.paste(im, ((side - im.width) // 2, side - im.height))
    return square.convert("RGBa").resize((size, size), Image.LANCZOS).convert("RGBA")


def save(name, im, out, quality=None):
    raw = io.BytesIO()
    if quality:
        im.convert("RGB").save(raw, "JPEG", quality=quality)
    else:
        im.save(raw, "PNG", optimize=True)
    with open(os.path.join(out, name), "wb") as f:
        f.write(raw.getvalue())
    return len(raw.getvalue())


def main():
    args = sys.argv[1:]
    out = ART
    if "--out" in args:
        i = args.index("--out"); out = os.path.expanduser(args[i + 1]); del args[i:i + 2]
    os.makedirs(out, exist_ok=True)
    home, total = os.path.expanduser(args[0]), 0
    for row in csv.DictReader(open(os.path.join(home, "picks.csv"), encoding="utf-8")):
        im = Image.open(os.path.join(home, "candidates", row["file"])).convert("RGB")
        name = row["name"]
        if name.startswith("glade") or name == "cover":
            w, h = im.size
            im = im.crop((round(w * .02), round(h * .02), round(w * .98), round(h * .98)))
            wide = im.height * 1160 / 612
            if wide < im.width: im = im.crop((round((im.width - wide) / 2), 0, round((im.width + wide) / 2), im.height))
            else: im = im.crop((0, im.height - round(im.width * 612 / 1160), im.width, im.height))
            total += save("cover.jpg" if name == "cover" else name + ".bytes", im.resize((1160 if name == "cover" else 1450, 612 if name == "cover" else 765), Image.LANCZOS), out, 84)
            continue
        im = cutout(im)
        if row.get("flip", "").strip() == "yes": im = im.transpose(Image.FLIP_LEFT_RIGHT)
        total += save(name + ".bytes", stand(im, SIZES[name.split("_")[0]]), out)
    if len(args) > 1:
        trees = os.path.expanduser(args[1])
        for f in sorted(os.listdir(trees)):
            bits = f[:-4].split("_")
            if not f.endswith(".png") or len(bits) < 2 or bits[1] not in AGES: continue
            age, season = AGES.index(bits[1]), "_".join(bits[2:])
            if season == "summer": season = ""
            total += save(f"tree_{bits[0]}_{age}{'_' + season if season else ''}.bytes", stand(Image.open(os.path.join(trees, f)).convert("RGBA"), TREE_SIZES[age]), out)
    print(f"{total / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
