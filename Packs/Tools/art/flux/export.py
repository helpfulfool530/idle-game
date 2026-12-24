#!/usr/bin/env python3
"""Turns picked FLUX pictures into the packet game's art files.

    python3 export.py <folder with picks.csv and candidates/> [folder with the shared trees] [--out folder]

picks.csv has the columns name,file,flip: the art file to make, the render it comes from, and "yes" to turn it round so that it
faces right. Figures and trees lose their rose ground and become PNG; glades, maps and the cover become JPEG. The shared trees are the finished
files of Liber Silvae: tree_<kind>_<age>.bytes, and tree_<kind>_<age>_bare.bytes for winter. Autumn is made from the summer
picture by its colour. Needs Pillow, numpy and OpenCV, which ComfyUI's own Python has.
Run Packs/Tools/metas.py afterwards.
"""
import csv, io, os, sys
import cv2
import numpy as np
from PIL import Image

ASSETS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets")
ART = os.path.join(ASSETS, "Resources", "Art")
# The cover shows while the game loads, so it lies beside the page and not inside the game.
COVER = os.path.join(ASSETS, "WebGLTemplates", "Manuscript")
AGES = ("sapling", "young", "mature", "ancient")
SIZES = {"beast": 192, "boss": 384, "card": 224, "thrush": 128}
TREE_SIZES = (160, 240, 340, 420)
# The colour each kind turns in autumn, on OpenCV's hue circle of 180, and how much lighter it gets.
# Alders drop their leaves nearly green, as real ones do.
AUTUMN = {"birch": (24, 1.6), "hazel": (21, 1.5), "alder": (33, 1.2), "willow": (25, 1.3), "oak": (14, 1.15), "rowan": (5, 1.15), "beech": (14, 1.2)}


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
    off = cv2.GaussianBlur(lab - ground[..., :3], (0, 0), 0.8)
    away = cv2.GaussianBlur(np.linalg.norm(lab - ground[..., :3], axis=2), (0, 0), 0.8)
    clear = away < 9
    # Beside an outline the ground is often painted a little darker and redder: still ground, where it touches the open ground.
    shade = clear | ((off[..., 0] > -20) & (off[..., 0] < 9) & (off[..., 1] > -3) & (off[..., 1] < 11) & (off[..., 2] > -5) & (off[..., 2] < 14))
    count, parts = cv2.connectedComponents(shade.astype(np.uint8), connectivity=4)
    open_ = np.unique(np.concatenate([parts[0], parts[-1], parts[:, 0], parts[:, -1]]))
    clear |= shade & np.isin(parts, open_[open_ > 0])
    count, parts, stats, _ = cv2.connectedComponentsWithStats(clear.astype(np.uint8), connectivity=4)
    rim = set(np.unique(np.concatenate([parts[0], parts[-1], parts[:, 0], parts[:, -1]])))
    for i in range(1, count):  # a small pale spot inside a figure is part of it, unless it is just the colour of the ground
        if i not in rim and stats[i, cv2.CC_STAT_AREA] < w * h * 0.0003:
            spot = parts == i
            if stats[i, cv2.CC_STAT_AREA] < 12 or np.median(away[spot]) > 6.5: clear[spot] = False
    count, parts, stats, _ = cv2.connectedComponentsWithStats((~clear).astype(np.uint8), connectivity=8)
    for i in range(1, count):  # specks of the ground
        if stats[i, cv2.CC_STAT_AREA] < w * h * 0.0004:
            clear[parts == i] = True
    near = cv2.dilate(clear.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
    alpha = np.where(clear, 0, np.where(near, np.clip((away - 7) / 38, 0, 1), 1)).astype(np.float32)
    clean = np.clip((rgb - ground[..., 3:] * (1 - alpha[..., None])) / np.maximum(alpha[..., None], 0.05), 0, 1)
    return Image.fromarray((np.dstack([clean, alpha]) * 255).round().astype(np.uint8), "RGBA")


def autumn(im, hue, lighter):
    """Turns the green of a summer tree, so that it keeps exactly its own shape from season to season."""
    rgba = np.asarray(im.convert("RGBA"))
    hsv = cv2.cvtColor(rgba[..., :3], cv2.COLOR_RGB2HSV).astype(np.float32)
    h, sat, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    green = np.clip((h - 28) / 7, 0, 1) * np.clip((100 - h) / 8, 0, 1) * np.clip((sat - 25) / 40, 0, 1)
    turned = np.stack([np.clip(hue + (h - 48) * 0.18, 0, 179), np.clip(sat * 1.25 + 75, 0, 235), np.clip(v * lighter + 20, 0, 245)], -1)
    # The two hues are mixed as colours, not as angles, or the edges would pass through every hue between them.
    before = rgba[..., :3].astype(np.float32)
    after = cv2.cvtColor(turned.round().astype(np.uint8), cv2.COLOR_HSV2RGB).astype(np.float32)
    mixed = before + (after - before) * green[..., None]
    return Image.fromarray(np.dstack([mixed.round().astype(np.uint8), rgba[..., 3]]), "RGBA")


def edges(im):
    ys, xs = np.nonzero(np.asarray(im)[..., 3] > 25)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def stand(im, size, box=None):
    """Trims, and stands the figure on the foot of a square. box trims it like another picture of the same tree."""
    im = im.crop(box or edges(im))
    side = max(im.size)
    square = Image.new("RGBA", (side, side))
    square.paste(im, ((side - im.width) // 2, side - im.height))
    return square.convert("RGBa").resize((size, size), Image.LANCZOS).convert("RGBA")


def few(im):
    """256 colours are plenty for a painted tree or a great beast, and take a third of the room."""
    return im.quantize(256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)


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
        if name == "valley_tall":  # the map for an upright page is square
            w, h = im.size
            total += save(name + ".bytes", im.crop((round(w * .02), round(h * .02), round(w * .98), round(h * .98))).resize((1000, 1000), Image.LANCZOS), out, 84)
            continue
        if name.startswith("glade") or name in ("cover", "valley"):
            w, h = im.size
            im = im.crop((round(w * .02), round(h * .02), round(w * .98), round(h * .98)))
            wide = im.height * 1160 / 612
            if wide < im.width: im = im.crop((round((im.width - wide) / 2), 0, round((im.width + wide) / 2), im.height))
            else: im = im.crop((0, im.height - round(im.width * 612 / 1160), im.width, im.height))
            if name == "cover": save("cover.jpg", im.resize((1160, 612), Image.LANCZOS), COVER if out == ART else out, 84)
            # The first wood is seen by everyone, and is kept a little sharper than the eight after it.
            elif name.count("_") > 1: total += save(name + ".bytes", im.resize((1160, 612), Image.LANCZOS), out, 82)
            else: total += save(name + ".bytes", im.resize((1450, 765), Image.LANCZOS), out, 84)
            continue
        im = cutout(im)
        if row.get("flip", "").strip() == "yes": im = im.transpose(Image.FLIP_LEFT_RIGHT)
        if name.startswith("tree_"): total += save(name + ".bytes", few(stand(im, TREE_SIZES[int(name[-1])])), out)
        else:
            im = stand(im, SIZES[name.split("_")[0]])
            total += save(name + ".bytes", few(im) if name.startswith("boss_") else im, out)
    if len(args) > 1:
        folder = os.path.expanduser(args[1])
        tree = lambda name: Image.open(os.path.join(folder, f"tree_{name}.bytes")).convert("RGBA")
        for kind in sorted({f.split("_")[1] for f in os.listdir(folder) if f.startswith("tree_") and f.endswith("_ancient.bytes")}):
            for i, age in enumerate(AGES):
                summer = tree(f"{kind}_{age}")
                total += save(f"tree_{kind}_{i}.bytes", few(stand(summer, TREE_SIZES[i])), out)
                if kind not in AUTUMN: continue  # an evergreen
                total += save(f"tree_{kind}_{i}_autumn.bytes", few(autumn(stand(summer, TREE_SIZES[i]), *AUTUMN[kind])), out)
                # There is no bare sapling: the bare young tree, drawn small, is one.
                old = AGES[max(i, 1)]
                total += save(f"tree_{kind}_{i}_winter.bytes", few(stand(tree(f"{kind}_{old}_bare"), TREE_SIZES[i], edges(tree(f"{kind}_{old}")))), out)
    print(f"{total / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
