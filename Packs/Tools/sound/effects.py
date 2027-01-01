#!/usr/bin/env python3
"""Makes the short sounds of the game in Assets/Resources/Sound from CC0 recordings and, where there is none, from sums.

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


def rustle(seconds, dice, rise=0.35, crisp=1.0, grains=1500):
    """Leaves: many small dry touches over a hush, in gusts, thickest where the branch moves fastest."""
    n = int(seconds * Rate)
    k = np.arange(0, n + 4000, 64) / n
    shape = np.where(k < rise, k / rise, np.clip((1 - k) / (1 - rise), 0, 1) ** 1.4) * np.interp(k, np.arange(0, 1.2, 0.06), dice.uniform(0.35, 1, 20))
    o = np.zeros(len(k) * 64, np.float32)
    for _ in range(int(grains * seconds)):
        x = dice.random()
        if dice.random() > shape[int(x * n / 64)]: continue
        m = int(dice.uniform(0.004, 0.02) * Rate)
        i = int(x * n)
        o[i: i + m] += dice.normal(0, 1, m) * np.sin(np.linspace(0, np.pi, m)) ** 2 * dice.lognormal(-1, 0.7 * crisp)
    o += dice.normal(0, 1, len(o)) * shape.repeat(64) * 0.5
    return fade(band(o, 2500, 12000), 0.1, 0.01) * 0.8


def tone(f, loud, harmonics=(1,)):
    """A tone whose pitch and loudness are given for every moment."""
    turn = np.cumsum(f) / Rate
    return (sum(a * np.sin(2 * np.pi * turn * (k + 1)) for k, a in enumerate(harmonics)) * loud).astype(np.float32)


def throat(f, loud, formants, rough, dice, breath=0.1):
    """A voice: a buzz with rough edges, sent through the shape of a throat."""
    rub = np.arange(0, len(f), 180)
    f = f * (1 + rough * np.interp(np.arange(len(f)), rub, dice.normal(0, 1, len(rub))))
    turn = np.cumsum(f) / Rate
    buzz = 2 * (turn % 1) - 1 + dice.normal(0, 1, len(f)) * breath * 3
    o = sum(a * band(buzz, c - w / 2, c + w / 2) for c, w, a in formants)
    return (o * loud).astype(np.float32)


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
    made(f"heap_{k + 1}", -19)(lambda k=k: lay((rec(f"footstep_grass_00{k}"), 0, 0.8), (rec(f"dropLeather"), 0.05, 0.3), (rustle(0.4, np.random.default_rng(k + 40)), 0.05, 0.3)))

# ---------- trees ----------

for k in range(3):
    dice = lambda k, n: np.random.default_rng(100 * n + k)
    @made(f"plant_{k + 1}", -18)
    def _(k=k):  # a seed goes into the ground: a little earth, a few leaves
        return outside(lay((rec(f"footstep_grass_00{k + 1}"), 0, 0.5), (rustle(0.55, dice(k, 1)), 0.1, 0.55)), 0.1, 0.5)
    made(f"leaves_{k + 1}", -17)(lambda k=k: outside(rustle(0.95, dice(k, 2), 0.3), 0.12, 0.7))
    @made(f"crown_{k + 1}", -15)
    def _(k=k):  # a full tree sways: wood below, many leaves above
        d = dice(k, 3)
        return outside(lay((band(rec(f"creak{k + 1}", pitch=0.7), 90, 2500), 0, 0.28), (rustle(1.5, d, 0.35, 0.8, 1500), 0.05, 0.8), (rustle(0.8, d, 0.3), 0.75, 0.45)), 0.14, 0.9)
@made("fell_1", -14)
def _():
    return outside(lay((rec("twig_snap-1"), 0, 0.7), (rec("creak2", pitch=0.6), 0.05, 0.4), (rustle(1.1, np.random.default_rng(7), 0.5, 1, 1600), 0.25, 0.8), (rec("impactSoft_heavy_001", pitch=0.7), 0.85, 0.7)))
for k in range(2):
    made(f"eaten_{k + 1}", -20)(lambda k=k: lay((rec(f"twig_snap-{k + 1}", long=0.3), 0, 0.5), (rustle(0.5, np.random.default_rng(k + 60), 0.15), 0.03, 0.6)))

# ---------- animals: _1 when one comes to live in a tree, _2 when another joins it ----------

def titmouse(times, dice):
    o = np.zeros(int(0.42 * times * Rate + 0.2 * Rate), np.float32)
    for k in range(times):  # "teacher, teacher", the high note first
        for at, f0, f1, long in ((0, 6100, 5750, 0.1), (0.145, 4150, 3950, 0.15)):
            long *= dice.uniform(0.95, 1.05)
            loud = curve(long, (0, 0), (0.012, 1), (long * 0.7, 0.8), (long, 0))
            w = tone(curve(long, (0, f0 * 1.05), (0.02, f0), (long, f1)) * dice.normal(1, 0.004), loud, (1, 0.12, 0.05))
            i = int((k * 0.38 + at) * Rate); o[i: i + len(w)] += w
    return outside(o, 0.2, 1.1)
made("tit_1", -21)(lambda: titmouse(2, np.random.default_rng(1)))
made("tit_2", -20)(lambda: titmouse(4, np.random.default_rng(2)))

def snuffle(times, dice):
    """A hedgehog at work: short wet breaths through the nose, and the leaves it noses through."""
    parts, t = [(rustle(0.35 * times + 0.3, dice, 0.4), 0, 0.3)], 0.05
    for k in range(times):
        g = rec(f"pig-{dice.integers(2, 5)}", long=0.33, pitch=dice.uniform(1.75, 2.1))
        long = dice.uniform(0.09, 0.15)
        sniff = band(dice.normal(0, 1, int(long * Rate)), 900, 5200) * curve(long, (0, 0), (long * 0.3, 1), (long, 0)) * 0.4
        parts += [(fade(g, 0.05), t, 0.6), (sniff, t + 0.15, 0.8)]
        t += dice.uniform(0.27, 0.36)
    return lay(*parts)
made("hedgehog_1", -19)(lambda: snuffle(3, np.random.default_rng(3)))
made("hedgehog_2", -18)(lambda: snuffle(6, np.random.default_rng(5)))

made("owl_1", -18)(lambda: fade(rec("owl-2", long=1.5), 0.35, 0.02))
made("owl_2", -17)(lambda: fade(rec("owl-2"), 0.3, 0.02))

def drumming(knocks, dice, call):
    parts = []
    t = 0.0
    for k in range(knocks):
        w = band(rec(f"impactWood_light_00{dice.integers(0, 5)}", long=0.13, pitch=1.25), 300, 6500)
        parts.append((fade(w, 0.05), t, (0.75 + 0.25 * np.sin(k / knocks * np.pi)) * (1 - 0.45 * k / knocks)))
        t += 0.062 - 0.016 * k / knocks
    for k in range(call):  # kik!
        long = 0.055
        w = tone(curve(long, (0, 2300), (0.015, 3100), (long, 2100)), curve(long, (0, 0), (0.006, 1), (long, 0)), (1, 0.6, 0.35, 0.2))
        parts.append((w, t + 0.25 + k * 0.22, 0.35))
    return outside(lay(*parts), 0.22, 1.0)
made("woodpecker_1", -17)(lambda: drumming(11, np.random.default_rng(4), 0))
made("woodpecker_2", -16)(lambda: drumming(17, np.random.default_rng(6), 2))

def chatter(calls, dice, tail):
    """A squirrel scolds: kuk, kuk, kuk, and then a long complaint."""
    parts, t = [(rustle(0.4, dice), 0, 0.2)], 0.1
    for k in range(calls):
        long = dice.uniform(0.045, 0.065)
        f = curve(long, (0, 1500), (0.012, 2300), (long, 1200)) * dice.normal(1, 0.03)
        parts.append((throat(f, curve(long, (0, 0), (0.005, 1), (long * 0.5, 0.6), (long, 0)), ((2600, 1600, 1), (5200, 2600, 0.7)), 0.02, dice, 0.25), t, 1))
        t += dice.uniform(0.11, 0.15)
    if tail:
        long = 0.5
        parts.append((throat(curve(long, (0, 1500), (0.1, 2100), (long, 1500)), curve(long, (0, 0), (0.05, 0.9), (0.3, 0.7), (long, 0)) * (0.75 + 0.25 * np.sign(np.sin(2 * np.pi * 34 * np.arange(int(long * Rate)) / Rate))), ((2900, 1800, 1), (5400, 2400, 0.6)), 0.02, dice, 0.2), t + 0.05, 0.8))
    return outside(lay(*parts), 0.14, 0.8)
made("squirrel_1", -20)(lambda: chatter(5, np.random.default_rng(8), False))
made("squirrel_2", -19)(lambda: chatter(7, np.random.default_rng(9), True))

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

def croak(seconds, dice):
    f = curve(seconds, (0, 300), (0.06, 390), (seconds * 0.6, 340), (seconds, 220))
    loud = curve(seconds, (0, 0), (0.03, 1), (seconds * 0.65, 0.85), (seconds, 0)) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * np.cumsum(curve(seconds, (0, 62), (seconds, 44))) / Rate)))
    return throat(f, loud, ((900, 500, 0.8), (1700, 800, 1), (3000, 1200, 0.5)), 0.05, dice, 0.3)
def heron(times, dice):
    flap = lambda: band(rec("cloth1", pitch=0.7), 60, 2400)
    return outside(lay((flap(), 0, 0.5), (flap(), 0.3, 0.45), *[(croak(dice.uniform(0.38, 0.5), dice), 0.5 + k * 0.72, 1) for k in range(times)]), 0.2, 1.1)
made("heron_1", -19)(lambda: heron(1, np.random.default_rng(10)))
made("heron_2", -18)(lambda: heron(2, np.random.default_rng(11)))

def barks(times, dice):
    parts = []
    for k in range(times):
        long = dice.uniform(0.14, 0.18) if k < times - 1 else 0.26
        f = curve(long, (0, 480), (0.035, 920), (long * 0.5, 820), (long, 430)) * dice.normal(1, 0.03)
        parts.append((throat(f, curve(long, (0, 0), (0.015, 1), (long * 0.55, 0.8), (long, 0)), ((1000, 600, 1), (1900, 900, 0.9), (3400, 1400, 0.4)), 0.03, dice, 0.16), k * 0.27, 0.8 + 0.2 * (k == times - 1)))
    return outside(lay(*parts), 0.22, 1.2)
made("fox_1", -19)(lambda: barks(3, np.random.default_rng(12)))
made("fox_2", -18)(lambda: barks(5, np.random.default_rng(13)))

def bell_of_a_stag(seconds, dice):
    f = curve(seconds, (0, 95), (0.25, 148), (seconds * 0.6, 162), (seconds, 98))
    loud = curve(seconds, (0, 0), (0.12, 0.8), (seconds * 0.5, 1), (seconds * 0.8, 0.7), (seconds, 0))
    return throat(f, loud, ((330, 180, 1), (720, 260, 0.9), (1500, 500, 0.5), (2500, 700, 0.25)), 0.04, dice, 0.1)
made("hart_1", -18)(lambda: outside(bell_of_a_stag(1.2, np.random.default_rng(14)), 0.28, 1.6))
made("hart_2", -17)(lambda: outside(lay((bell_of_a_stag(1.5, np.random.default_rng(15)), 0, 1), (bell_of_a_stag(0.5, np.random.default_rng(16)), 1.7, 0.6), (bell_of_a_stag(0.45, np.random.default_rng(17)), 2.3, 0.5)), 0.28, 1.6))

# ---------- earth and sky ----------

made("threads_1", -19)(lambda: lay((rec("dig-1"), 0, 0.5), (rec("squish-5", pitch=0.8), 0.12, 0.3), (rustle(0.5, np.random.default_rng(18)), 0.1, 0.35), (band_of(("celesta", 0, 0.3, 74, 0.7), ("celesta", 0.1, 0.3, 81, 0.7), ("celesta", 0.2, 0.6, 86, 0.7)) * 0.6, 0.25, 1)))
made("longday_1", -18)(lambda: fade(lay((rec("forest-1", at=0.4, long=3.4), 0, 0.5), (band_of(("strings", 0, 2.2, 62, 0.9), ("strings", 0, 2.2, 69, 0.9), ("flute", 0.2, 0.5, 74, 0.8), ("flute", 0.7, 0.5, 76, 0.8), ("flute", 1.2, 1.2, 81, 0.8)), 0, 0.8)), 0.8, 0.1))
made("rain_1", -19)(lambda: fade(rec("rain-3"), 1.4, 0.3))
made("wind_1", -19)(lambda: fade(lay((rec("wind-4", at=2, long=3.6), 0, 0.9), (rustle(2.6, np.random.default_rng(19), 0.45, 0.7), 0.5, 0.4)), 1.4, 0.5))
made("greenman_1", -17)(lambda: outside(lay((rec("creak1", pitch=0.5), 0, 0.4), (rustle(2.2, np.random.default_rng(20), 0.4, 0.8, 1800), 0.1, 0.7), (band_of(("ooh", 0, 2.0, 50, 1), ("ooh", 0, 2.0, 57, 1), ("horn", 0.5, 1.5, 62, 0.7)), 0.2, 0.9)), 0.15, 1.5))

# ---------- what the musicians say: all on D, without thirds, so that they fit every piece once they are moved to its key ----------

made("gild_1", -19)(lambda: lay((band_of(*[("glock", 0.075 * i, 0.6, p, 1) for i, p in enumerate((81, 86, 88, 93))], *[("celesta", 0.075 * i, 0.8, p, 1) for i, p in enumerate((69, 74, 76, 81, 86))]), 0, 1), (rec("shimmer-short-soft"), 0, 0.12)))
made("begin_1", -17)(lambda: lay((band_of(("recorder", 0, 0.16, 81, 1), ("recorder", 0.18, 0.16, 79, 1), ("recorder", 0.36, 0.3, 86, 1), ("recorder", 0.7, 0.9, 81, 1), ("fiddle", 0, 0.34, 62, 0.9), ("fiddle", 0.36, 0.3, 69, 0.9), ("fiddle", 0.7, 1, 62, 0.9), ("cello", 0, 0.66, 50, 0.9), ("cello", 0.7, 1.1, 50, 0.9)), 0, 1), (drum(), 0, 0.3), (drum(210, 0.12, 2), 0.36, 0.2), (drum(), 0.7, 0.35)))
made("beaten_1", -16)(lambda: lay((band_of(("horn", 0, 0.16, 57, 1), ("horn", 0.18, 0.16, 62, 1), ("horn", 0.36, 0.34, 64, 1), ("horn", 0.74, 1.2, 69, 1.05), ("recorder", 0.74, 0.18, 81, 1), ("recorder", 0.93, 0.18, 79, 1), ("recorder", 1.12, 0.9, 86, 1), ("trombone", 0, 0.7, 50, 0.9), ("trombone", 0.74, 1.3, 50, 1), ("fiddle", 0.74, 1.3, 69, 0.9)), 0, 1), (drum(), 0, 0.35), (drum(210, 0.12, 2), 0.18, 0.2), (drum(210, 0.12, 3), 0.55, 0.2), (drum(80, 0.5, 4), 0.74, 0.45)))
made("grown_1", -16)(lambda: lay((band_of(*[("horn", t, l, p, 1) for t, l, p in ((0, 0.3, 62), (0.34, 0.3, 64), (0.68, 0.3, 69), (1.04, 0.8, 67), (1.9, 0.3, 64), (2.24, 0.3, 67), (2.6, 1.9, 69))], *[("recorder", t, l, p, 1) for t, l, p in ((1.04, 0.16, 79), (1.22, 0.16, 81), (1.4, 0.4, 86), (2.6, 0.2, 86), (2.82, 0.2, 88), (3.04, 1.4, 86))], *[(w, t, l, p, 0.95) for w, p in (("strings", 62), ("strings", 69), ("choir", 62), ("choir", 69), ("cello", 50)) for t, l in ((0, 1.0), (1.04, 0.8), (1.9, 0.66), (2.6, 2.0))], seconds=2.2, wet=0.35), 0, 1), *[(drum(80, 0.5, int(t * 9)), t, 0.4) for t in (0, 1.04, 1.9, 2.6)]))
made("sad_1", -18)(lambda: band_of(*[("viol", t, l, p, 1) for t, l, p in ((0, 0.5, 69), (0.52, 0.5, 67), (1.04, 0.5, 64), (1.6, 1.6, 62))], *[("cello", t, l, p, 0.95) for t, l, p in ((0, 1, 50), (1.04, 0.5, 48), (1.6, 1.8, 50))], seconds=1.8, wet=0.32))
Seasons = (
    lambda: lay((band_of(("recorder", 0, 0.2, 81, 1), ("recorder", 0.22, 0.2, 79, 1), ("recorder", 0.44, 0.2, 86, 1), ("recorder", 0.66, 0.9, 88, 1), ("harp", 0, 1, 62, 1), ("harp", 0.22, 1, 69, 1), ("harp", 0.66, 1.4, 74, 1)), 0, 1), (fade(rec("forest-1", at=3, long=2.2), 0.8, 0.2), 0, 0.3)),
    lambda: lay((band_of(("flute", 0, 0.4, 81, 1), ("flute", 0.42, 0.2, 79, 1), ("flute", 0.64, 0.2, 76, 1), ("flute", 0.86, 1, 81, 1), ("accordion", 0, 1.8, 62, 1), ("accordion", 0, 1.8, 69, 1), ("harp", 0, 1, 50, 1), ("harp", 0.86, 1.4, 62, 1)), 0, 1), (fade(rec("bee-3", long=1.8), 0.8, 0.3), 0.1, 0.1)),
    lambda: lay((band_of(("clarinet", 0, 0.4, 69, 1), ("clarinet", 0.42, 0.4, 67, 1), ("clarinet", 0.84, 1.1, 64, 1), ("cello", 0, 0.8, 50, 1), ("cello", 0.84, 1.2, 45, 1), ("harp", 0, 1, 62, 1), ("harp", 0.84, 1.3, 57, 1)), 0, 1), (rustle(1.9, np.random.default_rng(21), 0.4, 0.8, 1000), 0.1, 0.3)),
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
made("gale_1", -17)(lambda: fade(lay((rec("whoosh-1"), 0, 0.5), (rec("wind-4", at=4, long=2.6), 0, 0.8), (rustle(1.8, np.random.default_rng(23), 0.3, 0.8, 1500), 0.1, 0.5)), 0.9, 0.1))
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
