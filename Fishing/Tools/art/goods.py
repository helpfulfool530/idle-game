#!/usr/bin/env python3
"""
Makes the pictures of the shop and the tackle box in Assets/Resources/Goods from what FLUX painted (goods_prompts.py).

    goods.py <folder with the paintings> [out]      all that are named in goods.json; [out] is another place for the files
    goods.py <folder> <out> sheet                   and a sheet with all of them, to look at

goods.json says which painting was picked for each item, and may cut closer: "zoom" above 1, "at" is the middle, from 0 to 1.
The eleven hooks are two painted hooks at eleven sizes on the empty board, and the fourteen lines are four painted spools with their thickness printed on the label.
All pictures get the same brightness of board. Needs numpy and Pillow.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__)); ASSETS = os.path.normpath(os.path.join(HERE, '../../Assets/Resources')); W, H = 768, 512
PICKS = json.load(open(os.path.join(HERE, 'goods.json'), encoding='utf-8'))
HOOKS = {'hook_fine': {18: 4.2, 16: 5, 14: 6, 12: 7}, 'hook_wide': {10: 8.5, 8: 10, 6: 12, 4: 14, 2: 17, '2_0': 22, '7_0': 34}}   # number and gape in millimetres, as in Core/Tackle.cs
LINES = {'spool_fine': (10, 12, 14, 16), 'spool_middle': (18, 20, 22, 25), 'spool_strong': (28, 32, 36, 40), 'spool_rope': (50, 60)}   # hundredths of a millimetre
AS = {'reel_millrace': 'reel_creek', 'reel_kinglet': 'reel_osprey'}   # two reels got new names; the game's own marks for them stay, for the sake of older saves
BOARD = 0.46   # how bright the board is in every picture


def read(folder, pick): return Image.open(os.path.join(folder, pick['file'])).convert('RGB')


def cut(im, pick):
    """The part of a painting that is shown, always three to two."""
    w, h = im.size; k = min(w / W, h / H) / pick.get('zoom', 1); a, b = W * k, H * k; x, y = pick.get('at', (0.5, 0.5)); x = min(max(x * w - a / 2, 0), w - a); y = min(max(y * h - b / 2, 0), h - b)
    return im.resize((W, H), Image.LANCZOS, (x, y, x + a, y + b))


def even(im):
    """The board along the edge gets the same brightness everywhere, within reason."""
    c = np.asarray(im, np.float32) / 255; g = c.mean(axis=2); e = np.concatenate([g[:36].ravel(), g[-36:].ravel(), g[:, :36].ravel(), g[:, -36:].ravel()]); k = float(np.clip(BOARD / max(0.02, np.median(e)), 0.72, 1.35))
    return Image.fromarray((np.clip(np.where(c * k > 0.8, 1 - 0.2 * np.exp(-(c * k - 0.8) / 0.2), c * k), 0, 1) * 255 + 0.5).astype(np.uint8))


def hook_cut(folder, name):
    """The hook without its white background, as colours and shape, cut close."""
    c = np.asarray(read(folder, PICKS[name]), np.float32) / 255; back = np.median(np.concatenate([c[:40].reshape(-1, 3), c[-40:].reshape(-1, 3)]), axis=0); c = np.clip(c / back, 0, 1)
    a = np.clip((1 - c.min(axis=2) - 0.16) / 0.34, 0, 1); ys, xs = np.where(a > 0.5); box = xs.min() - 6, ys.min() - 6, xs.max() + 7, ys.max() + 7; rgb = np.clip((c - (1 - a[..., None])) / np.maximum(a[..., None], 0.05), 0, 1) * 0.6   # darker than painted, or it would not stand out from the board
    return Image.fromarray((np.dstack([rgb, a]) * 255).astype(np.uint8), 'RGBA').crop(box)


def hook(board, one, gape):
    # The real sizes are four to one. In the pictures it is much less, or nobody would see the smallest in the lists.
    h = int(H * min(0.86, 0.74 * (gape / 17) ** 0.3)); w = int(one.width * h / one.height); small = one.resize((w, h), Image.LANCZOS); x, y = (W - w) // 2, (H - h) // 2; out = board.copy(); s = max(1.5, h / 60)
    dark = Image.new('L', (W, H)); dark.paste(small.getchannel('A'), (int(x + s * 1.6), int(y + s))); dark = dark.filter(ImageFilter.GaussianBlur(s)).point(lambda v: int(v * 0.75)); out.paste((12, 13, 14), (0, 0), dark); out.paste(small, (x, y), small); return out


def line(spool, pick, size):
    """Prints the thickness on the paper label. "label" is its middle and radius in the painting, from 0 to 1 of the width."""
    im = spool.copy(); w, h = im.size; x, y, r = (v * w for v in pick['label']); ink = Image.new('L', im.size); d = ImageDraw.Draw(ink); f = lambda n, k: ImageFont.truetype(os.path.join(ASSETS, 'Fonts', n), int(r * k))
    d.text((x, y - r * 0.08), f'0.{size}', 225, f('Barlow-SemiBold.ttf', 0.72), 'mm'); d.text((x, y + r * 0.46), 'mm', 200, f('Barlow-Regular.ttf', 0.30), 'mm'); ink = ink.filter(ImageFilter.GaussianBlur(w / 1600)); im.paste((28, 36, 38), (0, 0), ink); return im


def main():
    if len(sys.argv) < 2: sys.exit(__doc__)
    folder = sys.argv[1]; out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(ASSETS, 'Goods'); os.makedirs(out, exist_ok=True); done = {}; missing = []
    for name, pick in PICKS.items():
        if not os.path.exists(os.path.join(folder, pick['file'])): missing.append(name); continue
        if name in HOOKS or name == 'board': continue
        if name in LINES:
            for size in LINES[name]: done[f'line_{size}'] = even(cut(line(read(folder, pick), pick, size), pick))
            continue
        done[AS.get(name, name)] = even(cut(read(folder, pick), pick))
    for name in HOOKS:
        if name in missing or 'board' in missing: continue
        board, one = even(cut(read(folder, PICKS['board']), PICKS['board'])), hook_cut(folder, name)
        for n, gape in HOOKS[name].items(): done[f'hook_{n}'] = hook(board, one, gape)
    for name, im in done.items(): im.save(os.path.join(out, name + '.bytes'), 'JPEG', quality=88, subsampling=0)
    print(f'{len(done)} pictures in {out}' + (f'; not painted yet: {", ".join(missing)}' if missing else ''))
    if len(sys.argv) > 3:
        cols, tw, th = 6, 384, 256; names = list(done); sheet = Image.new('RGB', (cols * tw, -(-len(names) // cols) * (th + 26)), (14, 19, 20)); d = ImageDraw.Draw(sheet); f = ImageFont.truetype(os.path.join(ASSETS, 'Fonts/Barlow-Regular.ttf'), 19)
        for i, n in enumerate(names): x, y = i % cols * tw, i // cols * (th + 26); sheet.paste(done[n].resize((tw - 4, th - 4)), (x + 2, y + 2)); d.text((x + 6, y + th), n, (230, 228, 215), f)
        sheet.save(os.path.join(out, 'sheet.jpg'), quality=88)


if __name__ == '__main__': main()
