#!/usr/bin/env python3
"""Repaints one small faulty place of a finished picture, such as a hand too many, and leaves the rest as it was.

    python3 mend.py crops OUT           cuts each place in mend.csv out of the game's picture, enlarged, and writes OUT/edits_mend.csv for FLUX
    python3 mend.py sheets OUT RENDERS  one sheet for each place: the old one first, then every render RENDERS/<name>_s<seed>.png
    python3 mend.py paste RENDERS       puts the picked render of each place (column "picked" in mend.csv) back into the game's picture

A place is a square of the picture: x, y and size in its pixels. Only the soft edged ovals in "keep" (centre and half widths, as shares of the
square, several with a semicolon) come from the new painting, or all of it but the rim for "all". Its colours are first shifted to match those of
the old picture around the ovals. An enlarged piece gives FLUX room for fingers and faces that are tiny in the whole.
Where FLUX does not understand what is wrong, mend_start/<name>.bytes (a PNG) is given to it in place of the cut, with the right shape roughly drawn in.
"""
import csv, glob, os, re, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageStat

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "..", "..", "Assets", "Resources", "Art")
BIG = 1024
SAME = "The same picture as the reference image, a painted storybook illustration with crisp dark brown ink outlines. Only one thing changes: "
REST = " Everything else stays exactly the same as in the reference image, in the same place, size and colours. No text, no lettering."


def places():
    with open(os.path.join(HERE, "mend.csv"), newline="", encoding="utf-8") as f:
        return list(csv.DictReader(f))


def box(p):
    x, y, size = int(p["x"]), int(p["y"]), int(p["size"])
    return x, y, x + size, y + size


def picture(p):
    return Image.open(os.path.join(ART, p["picture"] + ".bytes")).convert("RGB")


def crops(out):
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "edits_mend.csv"), "w", newline="", encoding="utf-8") as f:
        rows = csv.writer(f)
        rows.writerow(["name", "from", "prompt"])
        for p in places():
            start = os.path.join(HERE, "mend_start", p["name"] + ".bytes")
            cut = Image.open(start).convert("RGB") if os.path.exists(start) else picture(p).crop(box(p))
            cut.resize((BIG, BIG), Image.LANCZOS).save(os.path.join(out, p["name"] + ".png"))
            rows.writerow([p["name"], p["name"] + ".png", SAME + p["change"] + REST])


def sheets(out, renders):
    side = 420
    for p in places():
        shown = [("old", os.path.join(out, p["name"] + ".png"))]
        for file in sorted(glob.glob(os.path.join(renders, p["name"] + "_s*.png"))):
            shown.append((re.search(r"_s(\d+)\.png$", file).group(1), file))
        wide = 3
        sheet = Image.new("RGB", (wide * side, -(-len(shown) // wide) * (side + 18)), "white")
        for i, (label, file) in enumerate(shown):
            x, y = i % wide * side, i // wide * (side + 18)
            sheet.paste(Image.open(file).convert("RGB").resize((side - 4, side - 4), Image.LANCZOS), (x, y + 18))
            ImageDraw.Draw(sheet).text((x + 4, y + 3), f"{p['name']} {label}", fill="black")
        sheet.save(os.path.join(out, "sheet_" + p["name"] + ".jpg"), quality=86)


def paste(renders):
    done = {}
    for p in places():
        if not p["picked"]:
            continue
        old = done.get(p["picture"]) or picture(p)
        x0, y0, x1, y1 = box(p)
        size = x1 - x0
        file = [f for end in ("png", "jpg") for f in glob.glob(os.path.join(renders, f"{p['name']}_s{p['picked']}.{end}"))][0]
        new = Image.open(file).convert("RGB").resize((size, size), Image.LANCZOS)
        mask = Image.new("L", (size, size), 0)
        rim = size * 0.04
        ovals = [] if p["keep"] == "all" else [[float(v) * size for v in oval.split()] for oval in p["keep"].split(";")]
        if not ovals:
            ImageDraw.Draw(mask).rectangle((rim, rim, size - rim, size - rim), fill=255)
        for cx, cy, w, h in ovals:
            ImageDraw.Draw(mask).ellipse((cx - w, cy - h, cx + w, cy + h), fill=255)
        ring = ImageChops.subtract(mask.filter(ImageFilter.MaxFilter(2 * round(rim / 2) + 1)), mask)
        before, now = (ImageStat.Stat(im, ring).mean for im in (old.crop(box(p)), new))
        new = Image.merge("RGB", [c.point(lambda v, d=a - b: round(v + d)) for c, a, b in zip(new.split(), before, now)])
        old.paste(new, (x0, y0), mask.filter(ImageFilter.GaussianBlur(size * 0.012)))
        done[p["picture"]] = old
    for name, im in done.items():
        im.save(os.path.join(ART, name + ".bytes"), "JPEG", quality=90, optimize=True, progressive=False)
        print(name)


if __name__ == "__main__":
    {"crops": crops, "sheets": sheets, "paste": paste}[sys.argv[1]](*(os.path.expanduser(a) for a in sys.argv[2:]))
