#!/usr/bin/env python3
"""Plays the ten pieces of tunes.py and writes them to Assets/StreamingAssets/Music as MP3. About a minute on four cores.

    python3 Packs/Tools/sound/music.py <folder of the npm package game-sound-effects> [names]
"""
import os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from scipy.signal import butter, sosfilt
from band import *
from tunes import Pieces

Out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "StreamingAssets", "Music")


# What carries the tune stands in front, what fills the chords behind it.
Front = dict(mel=1, second=0.55, counter=0.5, drone=0.42, bass=0.62, long=0.6, pad=0.36, off=0.4, arp=0.6, run=0.55, first=0.3, last=0.4, end=0.45)


def near(chord, center):
    """The step of a chord that lies closest to another step."""
    return min((c + 7 * o for c in (chord, chord + 2, chord + 4) for o in range(-4, 5)), key=lambda s: (abs(s - center), s))


def play(name, sounds):
    p = Pieces[name]
    mode, bar, lilt = Mode(p["root"], p["mode"]), p["bar"], p.get("lilt", (1,))
    score, dice = Score(len(name)), np.random.default_rng(3)
    start = 0.4 if not p.get("around") else 2.5  # the place is heard before the band
    steps = np.concatenate([[0], np.cumsum([lilt[i % len(lilt)] for i in range(4000)])])
    when = lambda eighth: start + p["eighth"] * float(np.interp(eighth, np.arange(4001), steps))
    beats, sides, at = [], {}, 0

    def put(who, eighth, long, step, octave, loud): score.add(who, when(eighth), when(eighth + long) - when(eighth), mode.pitch(step) + 12 * octave, loud)

    def part(who, what, octave, loud, strain, chords, off, bars, turn):
        tune = read(strain, bar)[0] if strain else []
        if what in ("mel", "second"):
            for n, (t, long, step, trill) in enumerate(tune):
                if step is None: continue
                strong = 1.08 if t % bar == 0 else 1.0 if t % (3 if bar == 6 and p.get("lilt") else 2) == 0 else 0.9
                if what == "second":
                    chord = chords[int(t // bar)]
                    step = max(s for c in (chord, chord + 2, chord + 4) for o in range(-4, 5) if (s := c + 7 * o) <= step - 2)
                # Players of these tunes put a quick neighbour before long strong notes, more of them the second time.
                elif long >= 2 and t % bar == 0 and dice.random() < (0.2 if turn == 0 else 0.55) and Voices[who.split("_")[0]][3]:
                    small = 0.07 / p["eighth"]
                    put(who, off + t, small, step, octave, loud * 0.85)
                    put(who, off + t + small, small, step + 1, octave, loud * 0.75)
                    t, long = t + 2 * small, long - 2 * small
                put(who, off + t, long, step, octave, loud * strong)
            return
        last = {"counter": 2, "pad": 0}.get(what, 0)
        for b in range(bars):
            c, o = chords[b % len(chords)], off + b * bar
            if what == "drone":
                if b % 2 == 0:
                    for s in (0, 4): put(who, o, min(2, bars - b) * bar, s, octave, loud)
            elif what == "long": put(who, o, bar, near_root(c), octave, loud)
            elif what == "pad":
                for s in (near(c, 0), near(c, 2.6), near(c, 4.9)): put(who, o, bar, s, octave, loud)
            elif what == "counter":
                a = near(c, last + dice.choice([-1, 1])); z = near(c, a + (2 if a < 3 else -2))
                put(who, o, bar / 2, a, octave, loud); put(who, o + bar / 2, bar / 2, z, octave, loud * 0.92)
                last = z
            elif what == "bass":
                r = near_root(c)
                for t, s in ((0, r), (3, r + 4 if r < 0 else r), ) if bar == 6 else ((0, r), (4, r + 4 if r < 0 else r), (6, r)): put(who, o + t, bar / 2 - 0.4 if bar == 6 else 1.8, s, octave, loud * (1 if t == 0 else 0.82))
            elif what == "off":  # between the beats
                for t in ((2, 5) if bar == 6 else (2, 3, 6)):
                    for s in (near(c, 2), near(c, 4.5)): put(who, o + t, 1, s, octave, loud * 0.85)
            elif what == "arp":
                line = [near_root(c), near_root(c) + 4, near_root(c) + 7, near_root(c) + 9, near_root(c) + 7, near_root(c) + 4]
                for t in range(bar): put(who, o + t, 1.5, line[t % 6], octave, loud * (1 if t == 0 else 0.78))
            elif what == "run":
                r = near_root(c)
                line = [0, 4, 7, 9, 11, 9, 7, 9, 11, 14, 11, 9] if b % 2 == 0 else [0, 4, 7, 11, 9, 7, 9, 7, 4, 7, 9, 4]
                for t, s in enumerate(line): put(who, o + t / 2, 1, r + s, octave, loud * (0.95 if t == 0 else 0.66 + 0.1 * np.sin(t / 12 * np.pi)))
            elif what == "first": put(who, o, bar, near(c, 0), octave, loud) if b % 2 == 0 else None
            elif what == "last" and b % 4 == 3:
                for t, s in ((3, 7), (4, 9), (5, 11)): put(who, o + t, 1, near(c, s), octave, loud)

    near_root = lambda c: c if c < 4 else c - 7
    for strain, times, drums, parts in p["form"]:
        tune, chords = p["strains"][strain] if strain in p["strains"] else (None, "1")
        chords = [int(c) - 1 for c in chords.split()]
        for turn in range(times if tune else 1):
            bars = len(chords) if tune else times
            for who, what, octave, side, loud in parts:
                who = who + ("_" if "_" not in who else "") + what
                sides[who] = (side, 1)
                part(who, what, octave, loud, tune, chords, at, bars, turn)
            for b in range(bars):
                for line in drums.split():
                    for i, hit in enumerate(p["drums"][line]):
                        if hit != ".": beats.append((when(at + b * bar + i), hit, b % 4 == 0 and i == 0))
            at += bars * bar
    # The end: everyone who holds a drone comes to rest on the first step.
    for who, octave, loud in (("cello_end", -2, 0.8), ("viol_end", -1, 0.7)):
        sides[who] = (0.1, 1)
        for s in (0, 4): put(who, at, bar * 1.5, s, octave, loud)
    beats.append((when(at), "D", True))
    close = when(at + bar * 1.5) + p["room"][0] + 1.5

    mix = np.zeros((int(close * Rate), 2), np.float32)
    for who in score.notes: place(mix, score.play(who), 0, Front[who.split("_")[-1]], sides[who][0])
    low = 98 if p["mode"] != "hijaz" else 84
    skins = {"D": [skin(low, 0.34, 0.25, dice) for _ in range(4)], "T": [skin(low * 2.3, 0.12, 0.8, dice) for _ in range(4)]}
    skins["d"], skins["t"] = skins["D"], skins["T"]
    for k, files in (("J", ("tambourine-2", "tambourine-4")), ("C", ("clap-1", "clap-2"))):
        skins[k] = [w[np.argmax(np.abs(w) > 0.1 * np.abs(w).max()):] / np.abs(w).max() for w in (load(find(sounds, f)) for f in files)]
    skins["j"] = skins["J"]
    loud = {"D": 0.2, "d": 0.13, "T": 0.11, "t": 0.065, "J": 0.035, "j": 0.022, "C": 0.04}
    for t, hit, first in beats:
        w = skins[hit][dice.integers(len(skins[hit]))]
        if hit in "JjC": w = w[: int(0.35 * Rate)] * np.linspace(1, 0, min(len(w), int(0.35 * Rate))) ** 1.5
        place(mix, w, t + dice.normal(0, 0.005), loud[hit] * dice.uniform(0.85, 1.1) * (1.15 if first else 1), {"J": 0.5, "j": 0.5, "C": -0.5}.get(hit, -0.08))
    mix = room(mix, *p["room"])[: len(mix)]
    mix = sosfilt(butter(1, 9000, "low", fs=Rate, output="sos"), mix, axis=0)  # a little less glare from the recorded instruments
    mix *= 10 ** ((-20 - loudness(mix)) / 20)

    # The place itself: wind, water, birds, under everything from first to last.
    n = len(mix)
    for what, much in p.get("around", []):
        if what == "waves": bed = waves(sounds, n, dice)
        else: bed = without_end(load(find(sounds, what.split("/")[-1]), 1), n)
        mix += bed[:n] / (np.sqrt((bed ** 2).mean()) + 1e-9) * much * 0.35
    for what, much, times in p.get("calls", []):
        w = load(find(sounds, what.split("/")[-1]))
        for i, t in enumerate(times): place(mix, w / np.abs(w).max(), t, much, (-0.6, 0.6, 0.2)[i % 3])
    edge = int(1.6 * Rate)
    mix[:edge] *= np.linspace(0, 1, edge)[:, None] if p.get("around") else 1
    mix[-edge:] *= np.linspace(1, 0, edge)[:, None]
    peak = np.abs(mix).max()
    if peak > 0.85: mix = np.tanh(mix / 0.85 * 1.05) * 0.85
    os.makedirs(Out, exist_ok=True)
    save(f"{Out}/{name}.mp3", mix, "-c:a", "libmp3lame", "-b:a", "112k", "-joint_stereo", "1")
    return f"{name}: {n / Rate:.0f} s, {loudness(mix):.1f} LUFS, peak {peak:.2f}, {os.path.getsize(f'{Out}/{name}.mp3') // 1024} KB"


def find(folder, name):
    for d, _, files in os.walk(folder):
        if name + ".mp3" in files: return os.path.join(d, name + ".mp3")
    raise FileNotFoundError(name)


def without_end(w, n, lap=1.2):
    """A recording laid end over end until it is long enough, each end fading into the next beginning. The other ear hears it later."""
    lap = int(lap * Rate)
    ramp = np.sqrt(np.linspace(0, 1, lap))
    w = w.copy(); w[:lap] *= ramp; w[-lap:] *= ramp[::-1]
    step = len(w) - lap
    out = np.zeros((n + len(w) * 2, 2), np.float32)
    for ear in range(2):
        for i in range(-ear * step // 2, n + 1, step):
            a = max(0, i)
            out[a: i + len(w), ear] += w[a - i:]
    return out


def waves(sounds, n, dice):
    """Waves come in one after another, never evenly."""
    each = [load(find(sounds, f"ocean_wave-{k}")) for k in (1, 3, 4)]
    out, t = np.zeros((n, 2), np.float32), 0.0
    while t * Rate < n:
        w = each[dice.integers(3)]
        w = w * np.minimum(1, np.minimum(np.arange(len(w)), np.arange(len(w))[::-1]) / (0.9 * Rate))
        place(out, w, t, dice.uniform(0.6, 1), dice.uniform(-0.6, 0.6))
        t += dice.uniform(1.3, 2.4)
    return out


if __name__ == "__main__":
    names = sys.argv[2:] or list(Pieces)
    with ProcessPoolExecutor(4) as pool:
        for said in pool.map(play, names, [sys.argv[1]] * len(names)): print(said, flush=True)
