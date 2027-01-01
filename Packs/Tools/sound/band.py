"""A small band: turns tunes written as steps of a mode into sound, with FluidSynth and the MuseScore General soundfont (MIT licence).

A tune is a line of notes, each a step of the mode with an optional length in eighths: "1:2 3 5 1':2 7, r". A comma is an octave
down, an apostrophe an octave up, r a rest, and ~ before a note gives it a mordent. Bars are parted by |, which also checks their length.
"""
import os, re, struct, subprocess, tempfile
import numpy as np
from scipy.signal import fftconvolve, butter, sosfilt

Rate = 44100
Font = os.environ.get("SOUNDFONT", "/usr/share/sounds/sf2/MuseScore_General_Full.sf2")
Modes = {
    "ionian": [0, 2, 4, 5, 7, 9, 11], "dorian": [0, 2, 3, 5, 7, 9, 10], "mixolydian": [0, 2, 4, 5, 7, 9, 10],
    "aeolian": [0, 2, 3, 5, 7, 8, 10], "hijaz": [0, 1, 4, 5, 7, 8, 10], "lydian": [0, 2, 4, 6, 7, 9, 11],
}
Voices = {  # program, how long a note is held (1 is to the next), loudness, whether it swells and trembles
    "recorder": (74, 0.93, 84, True), "flute": (73, 0.97, 84, True), "whistle": (72, 0.9, 62, True), "fiddle": (40, 0.94, 82, True), "viol": (41, 0.98, 76, True),
    "cello": (42, 0.98, 80, True), "bass": (43, 0.9, 80, False), "strings": (48, 1.0, 62, False), "pizz": (45, 0.6, 76, False), "harp": (46, 1.6, 74, False),
    "dulcimer": (15, 1.5, 66, False), "glock": (9, 1.5, 52, False), "celesta": (8, 1.5, 60, False), "bells": (14, 2.5, 56, False), "shawm": (68, 0.93, 74, True),
    "horn": (60, 0.95, 80, True), "altoshawm": (69, 0.95, 78, True), "bassoon": (70, 0.72, 88, True), "clarinet": (71, 0.95, 72, True), "pipes": (109, 1.0, 70, False), "choir": (52, 1.0, 66, False),
    "ooh": (53, 1.0, 62, False), "reed": (20, 1.0, 52, False), "accordion": (21, 0.95, 60, False), "trumpet": (56, 0.85, 66, True), "trombone": (57, 0.95, 70, True), "timpani": (47, 1.5, 84, False),
}


# How loud each recorded instrument is at the same touch, in LUFS, so that they can be made alike.
Level = dict(recorder=-30.2, flute=-32.4, whistle=-37, fiddle=-36.3, viol=-37.1, cello=-35.1, bass=-36.5, strings=-38.7, pizz=-43.2, harp=-37.5, dulcimer=-43.7, glock=-46.1, celesta=-41.3,
             bells=-38.5, shawm=-34.2, horn=-35.1, altoshawm=-42.4, bassoon=-34.1, clarinet=-37.1, pipes=-28.6, choir=-40.8, ooh=-37.2, reed=-40.8, accordion=-41.4, trumpet=-36, trombone=-32.4, timpani=-37.1)


class Mode:
    def __init__(self, root, mode): self.root, self.steps = root, Modes[mode]
    def pitch(self, step): return self.root + 12 * (step // 7) + self.steps[step % 7]


def read(tune, bar):
    """Steps and lengths of a tune: (start, length, step or None, trilled), starts in eighths."""
    notes, at = [], 0
    for n, part in enumerate(tune.split("|")):
        length = 0
        for word in part.split():
            m = re.fullmatch(r"(~?)(r|\d)([',]*)(?::([\d.]+))?", word)
            if not m: raise ValueError(word)
            long = float(m[4] or 1)
            step = None if m[2] == "r" else int(m[2]) - 1 + 7 * (m[3].count("'") - m[3].count(","))
            notes.append((at + length, long, step, bool(m[1])))
            length += long
        if abs(length - bar) > 1e-6: raise ValueError(f"bar {n + 1} of '{tune}' has {length} eighths, not {bar}")
        at += bar
    return notes, at


class Score:
    """Notes in seconds for any number of players, then one wave for each of them."""
    def __init__(self, seed=1):
        self.notes, self.dice = {}, np.random.default_rng(seed)

    def add(self, who, at, long, pitch, loud=1.0):
        v = Voices[who.split("_")[0]]
        at = max(0, at + self.dice.normal(0, 0.006))
        self.notes.setdefault(who, []).append((at, max(0.05, long * v[1]), int(pitch), int(np.clip(v[2] * loud + self.dice.normal(0, 3), 1, 126))))

    def play(self, who, tail=3.0):
        program, _, _, lives = Voices[who.split("_")[0]]
        events = []
        for at, long, pitch, loud in self.notes[who]:
            events += [(at, 1, bytes([0x90, pitch, loud])), (at + long, 0, bytes([0x80, pitch, 0]))]
            if lives:  # a breath or a bow: in quickly, a little swell, and a tremble once a long note stands
                events += [(at, 0, bytes([0xB0, 11, 96])), (at, 0, bytes([0xB0, 1, 0]))]
                if long > 0.35:
                    for k in range(1, 9):
                        x = k / 8
                        events.append((at + long * x * 0.95, 0, bytes([0xB0, 11, int(96 + 24 * np.sin(np.pi * x) - 14 * x)])))
                    events.append((at + 0.28, 0, bytes([0xB0, 1, 34])))
        events.sort(key=lambda e: (e[0], e[1]))
        end = max(a + l for a, l, _, _ in self.notes[who]) + tail
        track, last = bytearray(b"\x00" + bytes([0xC0, program]) + b"\x00\xB0\x5B\x00" + b"\x00\xB0\x5D\x00"), 0
        for at, _, data in events + [(end, 0, b"\xB0\x07\x64")]:
            tick = int(at * 1000)
            track += var(tick - last) + data
            last = tick
        track += b"\x00\xFF\x2F\x00"
        head = b"MThd" + struct.pack(">IHHH", 6, 0, 1, 500) + b"MTrk"
        with tempfile.TemporaryDirectory() as d:
            open(d + "/a.mid", "wb").write(head + struct.pack(">I", len(track)) + bytes(track))  # 500 ticks a beat of half a second: a tick is a millisecond
            subprocess.run(["fluidsynth", "-ni", "-q", "-g", "0.5", "-R", "0", "-C", "0", "-r", str(Rate), "-T", "raw", "-O", "s16", "-F", d + "/a.raw", Font, d + "/a.mid"], check=True, capture_output=True)
            wave = np.fromfile(d + "/a.raw", "<i2").astype(np.float32).reshape(-1, 2).mean(1) / 32768
        return wave[: int(end * Rate)] * 10 ** ((-36 - Level[who.split("_")[0]]) / 20)


def var(n):
    out = [n & 0x7F]
    while n > 0x7F:
        n >>= 7
        out.append(n & 0x7F | 0x80)
    return bytes(reversed(out))


def skin(pitch, long, slap, dice):
    """One beat on a frame drum: the modes of a round skin, falling a little in pitch, and the noise of the hand."""
    n = int(Rate * long * 2.2)
    t = np.arange(n) / Rate
    wave = np.zeros(n)
    for ratio, much, dies in ((1, 1, 1), (1.59, 0.5, 0.6), (2.14, 0.32, 0.45), (2.3, 0.22, 0.4), (2.65, 0.2, 0.32), (2.92, 0.14, 0.28)):
        f = pitch * ratio * (1 + 0.16 * np.exp(-t * 38)) * (1 + dice.normal(0, 0.004))
        wave += much * np.exp(-t * 5 / (long * dies)) * np.sin(2 * np.pi * np.cumsum(f) / Rate)
    hand = dice.normal(0, 1, n) * np.exp(-t * 130) * slap
    hand = sosfilt(butter(2, [700, 5000], "band", fs=Rate, output="sos"), hand)
    return (wave * np.minimum(1, t * 900) * 0.5 + hand).astype(np.float32)


def room(wave, seconds, wet, seed=9):
    """The same wave in a hall: two long tails of noise, the high notes dying first."""
    dice, n = np.random.default_rng(seed), int(Rate * seconds * 1.15)
    t = np.arange(n) / Rate
    out = []
    for ear in range(2):
        tail = np.zeros(n)
        for low, high, dies in ((120, 700, 1.0), (700, 2500, 0.8), (2500, 7000, 0.5)):
            tail += sosfilt(butter(2, [low, high], "band", fs=Rate, output="sos"), dice.normal(0, 1, n)) * np.exp(-6.9 * t / (seconds * dies))
        tail[: int(0.012 * Rate)] = 0
        tail *= np.minimum(1, t / 0.03)
        for _ in range(7): tail[int(dice.uniform(0.008, 0.05) * Rate)] += dice.uniform(-1, 1) * np.abs(tail).max() * 2.5
        out.append(fftconvolve(wave[:, ear], tail / np.sqrt((tail ** 2).sum())))
    far = np.stack(out, 1)
    near = np.pad(wave, ((0, len(far) - len(wave)), (0, 0)))
    return near * (1 - wet * 0.4) + far * wet


def place(mix, wave, at, loud=1.0, side=0.0):
    """Lays a wave of one or two channels into the mix; side is -1 for the left and 1 for the right."""
    i = int(at * Rate)
    if wave.ndim == 1:
        turn = (side + 1) * np.pi / 4
        wave = wave[:, None] * np.array([np.cos(turn), np.sin(turn)]) * 1.2
    if i < 0: wave, i = wave[-i:], 0
    wave = wave[: max(0, len(mix) - i)]
    mix[i: i + len(wave)] += wave * loud


def load(path, channels=1):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", str(channels), "-ar", str(Rate), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    w = np.frombuffer(raw, "<f4").copy()
    return w if channels == 1 else w.reshape(-1, channels)


def save(path, wave, *how):
    """Writes a wave through ffmpeg; the ending of the name tells how."""
    wave = np.asarray(wave, np.float32)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(Rate), "-ac", str(1 if wave.ndim == 1 else 2), "-i", "-", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", *how, path], input=wave.tobytes(), check=True)


def loudness(wave):
    """How loud a wave is to the ear, in LUFS."""
    wave = np.asarray(wave, np.float32)
    said = subprocess.run(["ffmpeg", "-hide_banner", "-f", "f32le", "-ar", str(Rate), "-ac", str(1 if wave.ndim == 1 else 2), "-i", "-", "-af", "ebur128", "-f", "null", "-"], input=wave.tobytes(), capture_output=True).stderr.decode()
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", said)[-1])
