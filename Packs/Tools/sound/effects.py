#!/usr/bin/env python3
"""Makes the short sounds of the game in Assets/Resources/Sound from CC0 recordings (SOURCES.md says which) and from the same
instruments as the music.

    python3 Packs/Tools/sound/effects.py <folder with the recordings> [beginnings of names]

A name that ends in _1, _2 ... is one of several that take turns in the game.
"""
import os, sys
import numpy as np
from scipy.signal import butter, sosfilt, resample
from band import *

Out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Sound")
Made = {}


def made(name, loud):
    """Notes down how a sound is made and how loud its loudest moment is, in dB."""
    def note(f): Made[name] = (f, loud); return f
    return note


# ---------- tools ----------

def rec(name, at=None, long=None, pitch=1.0):
    """A recording, without the silence before it. pitch 2 is an octave up and twice as fast."""
    for d, _, files in os.walk(sys.argv[1]):
        for end in (".mp3", ".flac", ".wav", ".ogg"):
            if name + end in files: w = load(os.path.join(d, name + end)); break
        else: continue
        break
    else: raise FileNotFoundError(name)
    w /= np.abs(w).max() + 1e-9
    w = w[int((at or 0) * Rate):] if at is not None else w[max(0, int(np.argmax(np.abs(w) > 0.04)) - 90):]
    if long: w = w[: int(long * Rate)]
    return resample(w, int(len(w) / pitch)).astype(np.float32) if pitch != 1 else w.copy()


def fade(w, out=0.06, into=0.002):
    w = w.copy()
    a, b = max(1, int(into * Rate)), min(len(w), int(out * Rate))
    w[:a] *= np.linspace(0, 1, a)[: len(w)]; w[-b:] *= np.linspace(1, 0, b) ** 1.5
    return w


def cut(name, at, long, low=60, high=14000, out=0.08, pitch=1.0):
    """One moment of a longer recording, without the rumble below it, brought to full loudness."""
    w = band(rec(name, at, long, pitch), low, high)
    return fade(w / np.abs(w).max(), out, 0.012)


def lay(*parts):
    """Several (wave, when, loudness) as one."""
    n = max(int(t * Rate) + len(w) for w, t, _ in parts)
    o = np.zeros(n, np.float32)
    for w, t, l in parts: o[int(t * Rate): int(t * Rate) + len(w)] += w * l
    return o


def band(w, low, high): return sosfilt(butter(2, [low, min(high, Rate * 0.49)], "band", fs=Rate, output="sos"), w).astype(np.float32)
def outside(w, wet=0.16, seconds=0.9):
    """A little of the wood around it."""
    return room(np.stack([w, w], 1), seconds, wet).mean(1)


def curve(seconds, *points):
    """A line through (moment, value), for a pitch or a loudness."""
    return np.interp(np.arange(int(seconds * Rate)) / Rate, [p[0] for p in points], [p[1] for p in points])


def band_of(*notes, seconds=0.9, wet=0.25, seed=2):
    """A few notes from the musicians: (player, when, how long, pitch, loudness)."""
    s = Score(seed)
    for who, at, long, pitch, loud in notes: s.add(who, at + 0.01, long, pitch, loud)
    waves = [s.play(w, 1.2) for w in s.notes]
    w = lay(*[(x * 12, 0, 1) for x in waves])
    return room(np.stack([w, w], 1), seconds, wet).mean(1)


def drum(pitch=92, long=0.34, seed=1): return skin(pitch, long, 0.3, np.random.default_rng(seed))


# ---------- paper and cards ----------

for k in range(3):
    @made(f"open_{k + 1}", -13)
    def _(k=k):  # the packet tears open, and the cards come out of it
        return lay((rec(f"cards-pack-open-{k % 2 + 1}", pitch=(1, 0.95, 1.06)[k]), 0, 0.8), (rec(f"paper-{(1, 3, 2)[k]}"), 0.02, 0.55), (rec(f"cards-pack-take-out-{k % 2 + 1}"), 0.3, 0.4), (rec("card-fan-1"), 0.5, 0.32))
for k in range(6):
    made(f"card_{k + 1}", -16)(lambda k=k: lay((rec(f"card-slide-{k + 1}"), 0, 0.5), (rec(f"card-place-{k % 4 + 1}"), 0.11, 0.9)))
for k in range(3):
    made(f"touch_{k + 1}", -25)(lambda k=k: fade(rec(f"card-slide-{k + 6}", long=0.28), 0.1))
    made(f"page_{k + 1}", -19)(lambda k=k: rec(f"page_turn-{(1, 2, 4)[k]}"))
    made(f"buy_{k + 1}", -19)(lambda k=k: lay((rec(f"handleSmallLeather{'2' if k == 1 else ''}"), 0, 0.5), (rec(f"card-shove-{k + 1}"), 0.1, 0.7)))
for k in range(2):
    made(f"no_{k + 1}", -22)(lambda k=k: lay((rec(f"card-shove-{k + 3}", long=0.3), 0, 0.4), (rec(f"impactSoft_medium_00{k}"), 0.03, 0.6)))
    made(f"pen_{k + 1}", -30)(lambda k=k: fade(rec(f"pencil-{k + 1}", long=0.16), 0.05))
    made(f"heap_{k + 1}", -19)(lambda k=k: lay((rec(f"footstep_grass_00{k}"), 0, 0.8), (rec(f"dropLeather"), 0.05, 0.3), (leafy(k, 0.4), 0.05, 0.3)))

# ---------- trees ----------

leafy = lambda k, long: cut("593492", (0.9, 2.0, 2.6)[k], long, 900, 13000, long * 0.5)  # dry leaves
shake = lambda pitch=1.0, long=1.24: cut("540278", 0.02, long, 350, 13000, 0.4, pitch)  # a hand shakes a small tree
def brush(at, long):
    """A hand goes through the leaves of a bush: it swells and dies away, with no hard start."""
    w = band(rec("347557", at, long), 250, 12000)
    w = w / np.abs(w).max()
    return w * np.sin(np.pi * np.linspace(0, 1, len(w)) ** 0.6) ** 0.8
for k in range(3):
    # A seed goes into the ground: a hand in soft earth, then the first few leaves.
    made(f"plant_{k + 1}", -18)(lambda k=k: lay((cut(f"footstep_grass_00{k + 1}", 0, 0.5, 90, 1500, 0.2, 0.8), 0, 0.08), (brush((0.9, 5.8, 16.3)[k], 1.0), 0.06, 0.9)))
    # A bough is added: a hand goes through the leaves.
    made(f"leaves_{k + 1}", -17)(lambda k=k: brush((0.9, 12.1, 1.6)[k], 1.5))
    # A full tree sways: wood below, many leaves above.
    made(f"crown_{k + 1}", -15)(lambda k=k: lay((cut(f"creak{k + 1}", 0, 1.5, 90, 1500, 0.2, 0.7), 0.2, 0.1), (brush((12.1, 10.7, 1.6)[k], 2.4), 0, 0.9)))
made("fell_1", -14)(lambda: lay((rec("twig_snap-1"), 0, 0.7), (rec("creak2", pitch=0.6), 0.05, 0.45), (shake(0.8), 0.3, 0.8), (brush(10.2, 1.2), 0.9, 0.6), (rec("impactSoft_heavy_001", pitch=0.7), 0.9, 0.8)))
for k in range(2):
    made(f"eaten_{k + 1}", -20)(lambda k=k: lay((rec(f"twig_snap-{k + 1}", long=0.3), 0, 0.5), (leafy(k, 0.5), 0.03, 0.6)))

# ---------- animals: _1 when one comes to live in a tree, _2 when another joins it ----------

made("tit_1", -21)(lambda: cut("607242", 0.52, 0.98, 1500))
made("tit_2", -20)(lambda: cut("607242", 0, 1.95, 1500))
sniff = lambda at, long: cut("528183", at, long, 250, 12000, 0.12)
made("hedgehog_1", -20)(lambda: lay((sniff(2.72, 0.8), 0.1, 1), (leafy(0, 0.9), 0, 0.15)))
made("hedgehog_2", -19)(lambda: lay((sniff(2.1, 1.4), 0.1, 0.9), (sniff(4.4, 1.5), 1.45, 0.9), (leafy(1, 1.0), 0, 0.15), (leafy(2, 1.2), 1.5, 0.15)))

made("owl_1", -18)(lambda: fade(rec("owl-2", long=1.5), 0.35, 0.02))
made("owl_2", -17)(lambda: fade(rec("owl-2"), 0.3, 0.02))

made("woodpecker_1", -17)(lambda: outside(cut("867542", 1.45, 0.95, 350, 3400), 0.1))
made("woodpecker_2", -16)(lambda: outside(lay((cut("428146", 8.58, 0.7, 350, 2600), 0, 0.9), (cut("867542", 1.45, 0.95, 350, 3400), 0.95, 1)), 0.1))

# The grey squirrel scolds: kuk, kuk, and a long complaint after it.
made("squirrel_1", -20)(lambda: lay((cut("435372", 44.52, 0.62, 900), 0, 0.8), (cut("435372", 46.25, 0.7, 900, out=0.25), 0.66, 1)))
made("squirrel_2", -19)(lambda: lay((cut("435372", 9.3, 0.65, 900), 0, 0.8), (cut("435372", 4.78, 0.7, 900, out=0.25), 0.62, 1), (cut("435372", 44.52, 0.62, 900), 1.3, 0.8), (cut("435372", 7.05, 0.75, 900, out=0.25), 1.95, 1)))

def knight(more):
    """He rides in on his snail: a wet step, a mail shirt, and a very small trumpet."""
    call = ((0, 0.14, 74), (0.16, 0.14, 74), (0.32, 0.42, 81)) if not more else ((0, 0.12, 74), (0.14, 0.12, 74), (0.28, 0.2, 78), (0.5, 0.6, 81))
    w = lay((rec("squish-2"), 0, 0.5), (rec("chain-4"), 0.1, 0.35), (rec("squish-4"), 0.3, 0.35), (rec("chain-2"), 0.32, 0.3), (rec("drawKnife1"), 0.42, 0.25 if more else 0))
    horn = band_of(*[("trumpet", t, l, p, 0.9) for t, l, p in call], seconds=0.7, wet=0.2)
    return lay((w, 0, 1), (horn / np.abs(horn).max(), 0.5, 0.42))
made("knight_1", -19)(lambda: knight(False))
made("knight_2", -18)(lambda: knight(True))

made("bees_1", -22)(lambda: fade(rec("bee-3", long=1.6), 0.5, 0.15))
made("bees_2", -20)(lambda: fade(lay((rec("bee-3", long=2.3), 0, 0.7), (rec("bee-4", at=0.3, long=2.1, pitch=1.06), 0.1, 0.6)), 0.6, 0.2))

made("heron_1", -19)(lambda: lay((cut("834209", 28.28, 0.55, 800, 11000, 0.15), 0, 1)))
made("heron_2", -18)(lambda: lay((cut("834209", 27.2, 0.55, 800, 11000, 0.15), 0, 0.9), (cut("834209", 28.28, 0.55, 800, 11000, 0.15), 0.6, 1), (cut("834209", 28.84, 1.1, 800, 11000, 0.2), 1.2, 1)))

made("fox_1", -19)(lambda: cut("173208", 0.47, 1.0, 550, 9000, 0.15))
made("fox_2", -18)(lambda: lay((cut("173208", 0.47, 1.0, 550, 9000, 0.15), 0, 0.9), (cut("854733", 15.85, 1.2, 550, 9000, 0.7), 1.15, 1)))

made("hart_1", -18)(lambda: cut("826421", 6.05, 2.4, 110, 9000, 0.3))
made("hart_2", -17)(lambda: cut("826421", 25.7, 4.2, 110, 9000, 0.5))

# ---------- earth and sky ----------

made("threads_1", -19)(lambda: lay((rec("dig-1"), 0, 0.5), (rec("squish-5", pitch=0.8), 0.12, 0.3), (leafy(0, 0.5), 0.1, 0.35), (band_of(("celesta", 0, 0.3, 74, 0.7), ("celesta", 0.1, 0.3, 81, 0.7), ("celesta", 0.2, 0.6, 86, 0.7)) * 0.6, 0.25, 1)))
made("longday_1", -18)(lambda: fade(lay((rec("forest-1", at=0.4, long=3.4), 0, 0.5), (band_of(("strings", 0, 2.2, 62, 0.9), ("strings", 0, 2.2, 69, 0.9), ("flute", 0.2, 0.5, 74, 0.8), ("flute", 0.7, 0.5, 76, 0.8), ("flute", 1.2, 1.2, 81, 0.8)), 0, 0.8)), 0.8, 0.1))
made("rain_1", -19)(lambda: fade(rec("rain-3"), 1.4, 0.3))
made("wind_1", -19)(lambda: fade(lay((rec("wind-4", at=2, long=3.6), 0, 0.9), (leafy(0, 2.8), 0.5, 0.4)), 1.4, 0.5))
made("greenman_1", -17)(lambda: outside(lay((rec("creak1", pitch=0.5), 0, 0.4), (leafy(1, 2.4), 0.1, 0.7), (band_of(("ooh", 0, 2.0, 50, 1), ("ooh", 0, 2.0, 57, 1), ("horn", 0.5, 1.5, 62, 0.7)), 0.2, 0.9)), 0.15, 1.5))

# ---------- what the musicians say: all on D, without thirds, so that they fit every piece once they are moved to its key ----------

made("gild_1", -19)(lambda: lay((band_of(*[("glock", 0.075 * i, 0.6, p, 1) for i, p in enumerate((81, 86, 88, 93))], *[("celesta", 0.075 * i, 0.8, p, 1) for i, p in enumerate((69, 74, 76, 81, 86))]), 0, 1), (rec("shimmer-short-soft"), 0, 0.12)))
made("begin_1", -17)(lambda: lay((band_of(("recorder", 0, 0.16, 81, 1), ("recorder", 0.18, 0.16, 79, 1), ("recorder", 0.36, 0.3, 86, 1), ("recorder", 0.7, 0.9, 81, 1), ("fiddle", 0, 0.34, 62, 0.9), ("fiddle", 0.36, 0.3, 69, 0.9), ("fiddle", 0.7, 1, 62, 0.9), ("cello", 0, 0.66, 50, 0.9), ("cello", 0.7, 1.1, 50, 0.9)), 0, 1), (drum(), 0, 0.3), (drum(210, 0.12, 2), 0.36, 0.2), (drum(), 0.7, 0.35)))
made("beaten_1", -16)(lambda: lay((band_of(("horn", 0, 0.16, 57, 1), ("horn", 0.18, 0.16, 62, 1), ("horn", 0.36, 0.34, 64, 1), ("horn", 0.74, 1.2, 69, 1.05), ("recorder", 0.74, 0.18, 81, 1), ("recorder", 0.93, 0.18, 79, 1), ("recorder", 1.12, 0.9, 86, 1), ("trombone", 0, 0.7, 50, 0.9), ("trombone", 0.74, 1.3, 50, 1), ("fiddle", 0.74, 1.3, 69, 0.9)), 0, 1), (drum(), 0, 0.35), (drum(210, 0.12, 2), 0.18, 0.2), (drum(210, 0.12, 3), 0.55, 0.2), (drum(80, 0.5, 4), 0.74, 0.45)))
made("grown_1", -16)(lambda: lay((band_of(*[("horn", t, l, p, 1) for t, l, p in ((0, 0.3, 62), (0.34, 0.3, 64), (0.68, 0.3, 69), (1.04, 0.8, 67), (1.9, 0.3, 64), (2.24, 0.3, 67), (2.6, 1.9, 69))], *[("recorder", t, l, p, 1) for t, l, p in ((1.04, 0.16, 79), (1.22, 0.16, 81), (1.4, 0.4, 86), (2.6, 0.2, 86), (2.82, 0.2, 88), (3.04, 1.4, 86))], *[(w, t, l, p, 0.95) for w, p in (("strings", 62), ("strings", 69), ("choir", 62), ("choir", 69), ("cello", 50)) for t, l in ((0, 1.0), (1.04, 0.8), (1.9, 0.66), (2.6, 2.0))], seconds=2.2, wet=0.35), 0, 1), *[(drum(80, 0.5, int(t * 9)), t, 0.4) for t in (0, 1.04, 1.9, 2.6)]))
made("sad_1", -18)(lambda: band_of(*[("viol", t, l, p, 1) for t, l, p in ((0, 0.5, 69), (0.52, 0.5, 67), (1.04, 0.5, 64), (1.6, 1.6, 62))], *[("cello", t, l, p, 0.95) for t, l, p in ((0, 1, 50), (1.04, 0.5, 48), (1.6, 1.8, 50))], seconds=1.8, wet=0.32))
Seasons = (
    lambda: lay((band_of(("recorder", 0, 0.2, 81, 1), ("recorder", 0.22, 0.2, 79, 1), ("recorder", 0.44, 0.2, 86, 1), ("recorder", 0.66, 0.9, 88, 1), ("harp", 0, 1, 62, 1), ("harp", 0.22, 1, 69, 1), ("harp", 0.66, 1.4, 74, 1)), 0, 1), (fade(rec("forest-1", at=3, long=2.2), 0.8, 0.2), 0, 0.3)),
    lambda: lay((band_of(("flute", 0, 0.4, 81, 1), ("flute", 0.42, 0.2, 79, 1), ("flute", 0.64, 0.2, 76, 1), ("flute", 0.86, 1, 81, 1), ("accordion", 0, 1.8, 62, 1), ("accordion", 0, 1.8, 69, 1), ("harp", 0, 1, 50, 1), ("harp", 0.86, 1.4, 62, 1)), 0, 1), (fade(rec("bee-3", long=1.8), 0.8, 0.3), 0.1, 0.1)),
    lambda: lay((band_of(("clarinet", 0, 0.4, 69, 1), ("clarinet", 0.42, 0.4, 67, 1), ("clarinet", 0.84, 1.1, 64, 1), ("cello", 0, 0.8, 50, 1), ("cello", 0.84, 1.2, 45, 1), ("harp", 0, 1, 62, 1), ("harp", 0.84, 1.3, 57, 1)), 0, 1), (leafy(2, 1.9), 0.1, 0.3)),
    lambda: lay((band_of(("celesta", 0, 0.4, 81, 1), ("celesta", 0.3, 0.4, 86, 1), ("celesta", 0.6, 1.2, 88, 1), ("viol", 0, 1.9, 62, 0.8), ("viol", 0, 1.9, 57, 0.8), ("bells", 0.6, 1.4, 74, 0.8)), 0, 1), (fade(rec("wind-4", at=5, long=2.4), 1, 0.4), 0, 0.45)))
for k in range(4): made(f"season_{k + 1}", -18)(Seasons[k])

# ---------- beasts ----------

made("horn_1", -17)(lambda: band_of(("horn", 0, 0.22, 57, 1.05), ("horn", 0.24, 1.3, 62, 1.1), ("horn", 0.24, 1.3, 50, 0.8), seconds=2, wet=0.35))
made("boss_1", -15)(lambda: lay((band_of(("horn", 0, 0.5, 50, 1.15), ("horn", 0.55, 1.5, 57, 1.15), ("trombone", 0, 0.5, 38, 1.1), ("trombone", 0.55, 1.6, 45, 1.1), ("bass", 0.55, 1.6, 38, 1), seconds=2.4, wet=0.38), 0, 1), (drum(62, 0.7, 5), 0, 0.5), (drum(62, 0.7, 6), 0.55, 0.6)))
made("howl_1", -18)(lambda: fade(rec("wolf_howl-1", long=3.2), 0.9, 0.05))
made("thump_1", -19)(lambda: fade(band(rec("impactSoft_heavy_000", pitch=0.75), 40, 2500), 0.08))
made("thump_2", -19)(lambda: fade(band(rec("impactSoft_heavy_002", pitch=0.7), 40, 2500), 0.08))
made("acorn_1", -27)(lambda: fade(rec("impactWood_light_001", pitch=1.1), 0.06))
made("acorn_2", -27)(lambda: fade(rec("impactWood_light_003"), 0.06))
made("gnaw_1", -19)(lambda: lay(*[(fade(rec(f"wood_chop-{k % 3 + 3}", pitch=1.3, long=0.12), 0.03), 0.11 * k, 0.8) for k in range(5)]))
made("dive_1", -18)(lambda: lay((rec("splash-3", long=1.6), 0, 0.9), (rec("splash-1"), 0.05, 0.5)))
made("stone_1", -18)(lambda: lay((rec("impactMining_001", pitch=0.6), 0, 0.7), (rec("impactMining_003", pitch=0.5), 0.12, 0.6)))
made("fire_1", -16)(lambda: fade(lay((band(np.random.default_rng(22).normal(0, 1, int(2.2 * Rate)), 90, 1400) * curve(2.2, (0, 0), (0.35, 1), (1, 0.5), (2.2, 0)) * 0.5, 0, 0.8), (rec("campfire-2", long=2.4), 0.1, 0.5)), 0.8, 0.02))
made("gale_1", -17)(lambda: fade(lay((rec("whoosh-1"), 0, 0.5), (rec("wind-4", at=4, long=2.6), 0, 0.8), (leafy(1, 2.0), 0.1, 0.5)), 0.9, 0.1))
made("song_1", -18)(lambda: band_of(("ooh", 0, 0.7, 74, 1), ("ooh", 0.7, 0.5, 77, 1), ("ooh", 1.2, 0.5, 76, 1), ("ooh", 1.7, 1.6, 69, 1), ("harp", 0, 1.5, 62, 0.9), ("harp", 1.7, 1.5, 57, 0.9), seconds=2.6, wet=0.42))


def even(w, loud):
    """Brings the loudest twentieth of a second to a loudness, and keeps the peaks under the edge."""
    w = np.trim_zeros(np.where(np.abs(w) < 2e-4 * np.abs(w).max(), 0, w)).astype(np.float32)
    w = sosfilt(butter(2, 35, "high", fs=Rate, output="sos"), w)
    m = int(0.05 * Rate)
    top = np.sqrt(np.convolve(w ** 2, np.ones(m) / m, "same").max())
    w = w * 10 ** (loud / 20) / top
    peak = np.abs(w).max()
    return fade(np.tanh(w / 0.9) * 0.9 if peak > 0.7 else w, 0.03, 0.001)


if __name__ == "__main__":
    os.makedirs(Out, exist_ok=True)
    wanted = sys.argv[2:]
    total = 0
    for name, (make, loud) in Made.items():
        if wanted and not any(name.startswith(x) for x in wanted): continue
        w = even(make(), loud)
        save(f"{Out}/{name}.ogg", w, "-c:a", "libvorbis", "-q:a", "5")
        total += len(w) / Rate
    print(len(os.listdir(Out)), "files,", sum(os.path.getsize(f"{Out}/{f}") for f in os.listdir(Out)) // 1024, f"KB, {total:.0f} s made")
