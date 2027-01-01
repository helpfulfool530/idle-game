"""The ten pieces of Liber Seminum: one for the tavern (the map, the trunk and the Herbal) and one for each wood.

All tunes are new, written for this game in the manner of the old dances: short strains, each played twice, over a drone.
Every strain is (tune, chords), one chord a bar. Every part is (player, what it plays, octave, side, loudness).
"""
S = "/opengameart/"  # where the recordings of the package game-sound-effects lie, all CC0
F = "/freesound/"

Pieces = {
    # A jig for a room with a fire in it.
    "tavern": dict(root=67, mode="mixolydian", eighth=0.176, bar=6, lilt=(1.1, 0.86, 1.04), room=(0.9, 0.2), strains=dict(
        A=("5, 1 2 3 2 1 | 2:2 3 4 3 2 | 3 4 5 5 4 3 | 2:2 5, 5,:2 r | 5, 1 2 3 2 1 | 2 3 4 5 4 3 | 4 3 2 3 2 7, | 1:3 1:2 r", "1 7 1 5 1 4 7 1"),
        B=("5 5 6 5 4 3 | 5 6 7 1':2 7 | 6 6 5 4 5 6 | 5:3 3:2 r | 5 5 6 5 4 3 | 4 5 4 3 2 1 | 2 3 4 3 2 7, | 1:3 1:2 r", "1 5 4 1 1 4 7 1"),
        C=("6 6 6 5 6 7 | 6 5 4 3:3 | 4 4 4 3 4 5 | 4 3 2 1:3 | 6 6 6 5 6 7 | 1' 7 6 5:3 | 4 5 4 3 2 3 | 1:3 1:2 r", "6 1 4 1 6 4 7 1")),
        drums=dict(low="D..T..", full="D.tT.t", jig="J.jJ.j", clap="...C.."), form=[
        ("intro", 2, "low", [("viol", "drone", -2, 0.1, 0.8)]),
        ("A", 2, "low", [("fiddle", "mel", 0, -0.25, 1), ("viol", "drone", -2, 0.3, 0.75), ("bass", "bass", -3, 0, 0.9)]),
        ("B", 2, "full jig", [("fiddle", "mel", 0, -0.25, 1), ("recorder", "mel", 1, 0.35, 0.62), ("viol", "drone", -2, 0.3, 0.7), ("bass", "bass", -3, 0, 1), ("dulcimer", "off", 0, 0.5, 0.75)]),
        ("A", 1, "low clap", [("recorder", "mel", 1, 0.3, 0.9), ("bassoon", "bass", -2, -0.3, 0.9), ("dulcimer", "off", 0, 0.5, 0.8)]),
        ("A", 1, "full clap", [("recorder", "mel", 1, 0.3, 0.9), ("clarinet", "second", 0, -0.4, 0.75), ("bassoon", "bass", -2, -0.3, 0.9), ("dulcimer", "off", 0, 0.5, 0.8)]),
        ("C", 2, "full clap jig", [("fiddle", "mel", 0, -0.25, 1), ("recorder", "second", 1, 0.35, 0.7), ("bass", "bass", -3, 0, 1), ("accordion", "pad", -1, 0.2, 0.5)]),
        ("B", 2, "full jig clap", [("fiddle", "mel", 0, -0.25, 1), ("recorder", "mel", 1, 0.35, 0.75), ("clarinet", "second", 0, -0.45, 0.7), ("accordion", "pad", -1, 0.2, 0.5), ("bass", "bass", -3, 0, 1), ("dulcimer", "off", 0, 0.5, 0.75)]),
        ("A", 2, "full jig clap", [("fiddle", "mel", 0, -0.25, 1), ("recorder", "mel", 1, 0.35, 0.75), ("bassoon", "bass", -2, -0.3, 0.9), ("accordion", "pad", -1, 0.2, 0.5), ("bass", "bass", -3, 0, 1), ("dulcimer", "off", 0, 0.5, 0.75)])],
        around=[]),

    # The Clearing: open ground, morning, a recorder.
    "clearing": dict(root=65, mode="ionian", eighth=0.27, bar=6, room=(1.7, 0.26), strains=dict(
        A=("1:2 2 3 4:2 | 5:3 4 3:2 | 4:2 3 2 1:2 | 2:4 5,:2 | 1:2 2 3 4:2 | 5:3 6 5:2 | 4 3 2 1 2:2 | 1:6", "1 1 4 5 1 1 5 1"),
        B=("5:2 5 6 7:2 | 1':3 7 6:2 | 5:2 6 5 4:2 | 5:4 3:2 | 4:2 4 5 6:2 | 5:3 4 3:2 | 2 3 4 3 2:2 | 1:6", "5 6 4 1 4 1 5 1"),
        C=("6:2 5 6 3:2 | 4:3 3 2:2 | 3:2 2 3 6,:2 | 7,:4 5,:2 | 6:2 5 6 3:2 | 4:3 5 6:2 | 5 4 3 2 3:2 | 1:6", "6 2 6 5 6 4 5 1")),
        drums=dict(soft="d...t.", step="D.t.t.", ring="..j..."), form=[
        ("intro", 4, "", [("harp", "arp", 0, 0.3, 0.9)]),
        ("A", 2, "soft", [("recorder", "mel", 1, -0.2, 0.9), ("harp", "arp", 0, 0.3, 0.85), ("cello", "long", -2, 0.1, 0.6)]),
        ("B", 1, "step", [("recorder", "mel", 1, -0.2, 0.9), ("harp", "arp", 0, 0.3, 0.85), ("cello", "long", -2, 0.1, 0.65), ("viol", "counter", -1, -0.4, 0.6)]),
        ("C", 1, "soft", [("clarinet", "mel", 0, 0.2, 0.95), ("harp", "arp", 0, 0.3, 0.85), ("strings", "pad", -1, 0, 0.6), ("cello", "long", -2, 0.1, 0.6)]),
        ("A", 1, "step ring", [("recorder", "mel", 1, -0.2, 0.9), ("clarinet", "second", 0, 0.3, 0.75), ("harp", "arp", 0, 0.3, 0.8), ("cello", "long", -2, 0.1, 0.65)]),
        ("B", 1, "step ring", [("recorder", "mel", 1, -0.2, 0.9), ("viol", "second", 0, 0.35, 0.75), ("harp", "arp", 0, 0.3, 0.8), ("cello", "long", -2, 0.1, 0.65), ("strings", "pad", -1, 0, 0.55)]),
        ("A", 1, "soft", [("recorder", "mel", 1, -0.2, 0.85), ("harp", "arp", 0, 0.3, 0.85), ("strings", "pad", -1, 0, 0.5)])],
        around=[(S + "forest-1", 0.055)]),

    # The Stream Bank: the harp never stands still.
    "stream": dict(root=62, mode="mixolydian", eighth=0.29, bar=6, room=(2.0, 0.3), strains=dict(
        A=("5:3 3:2 4 | 5:3 1':3 | 7:2 6 5:2 4 | 5:6 | 4:3 2:2 3 | 4:3 6:3 | 5:2 4 3:2 2 | 3:6", "1 1 7 1 2 4 5 1"),
        B=("1':3 2':2 1' | 7:3 5:3 | 6:2 7 6:2 5 | 4:6 | 5:3 6:2 5 | 4:3 2:3 | 3:2 4 3:2 2 | 1:6", "1 5 4 4 1 7 5 1")),
        drums=dict(soft="d..t..", step="d.tt.t"), form=[
        ("intro", 4, "", [("harp", "run", 0, 0.25, 0.85)]),
        ("A", 2, "", [("flute", "mel", 1, -0.25, 0.85), ("harp", "run", 0, 0.25, 0.8), ("cello", "long", -1, 0.1, 0.55)]),
        ("B", 1, "soft", [("flute", "mel", 0, -0.25, 1), ("harp", "run", 0, 0.25, 0.8), ("cello", "long", -1, 0.1, 0.6), ("strings", "pad", 0, 0, 0.45)]),
        ("B", 1, "soft", [("flute", "mel", 1, -0.25, 0.8), ("viol", "second", 0, 0.35, 0.7), ("harp", "run", 0, 0.25, 0.8), ("cello", "long", -1, 0.1, 0.6), ("strings", "pad", 0, 0, 0.45)]),
        ("A", 1, "step", [("viol", "mel", 0, 0.2, 0.95), ("flute", "counter", 1, -0.3, 0.6), ("harp", "run", 0, 0.25, 0.8), ("cello", "long", -1, 0.1, 0.6)]),
        ("B", 1, "step", [("flute", "mel", 1, -0.25, 0.85), ("viol", "second", 0, 0.35, 0.75), ("harp", "run", 0, 0.25, 0.8), ("cello", "long", -1, 0.1, 0.6), ("glock", "first", 2, 0.5, 0.5)])],
        around=[(S + "water_flow-2", 0.08), (S + "forest-1", 0.035)]),

    # The Stony Hill: pipes, and feet on rock.
    "hill": dict(root=57, mode="mixolydian", eighth=0.235, bar=8, room=(1.5, 0.24), strains=dict(
        A=("1:2 1 2 3:2 2 1 | 2:2 5,:2 2:2 3 4 | 5:2 5 4 3:2 2 3 | 1:4 5,:2 6, 7, | 1:2 1 2 3:2 2 1 | 2:2 5,:2 2:2 3 4 | 5 4 3 2 3:2 2:2 | 1:6 r:2", "1 5 1 1 1 5 7 1"),
        B=("5:2 5 6 5:2 4 3 | 4:2 4 5 4:2 3 2 | 3:2 3 4 5:2 4 3 | 2:4 5,:4 | 5:2 5 6 7:2 6 5 | 6:2 5 4 5:2 4 3 | 4 3 2 1 2:2 7,:2 | 1:6 r:2", "1 7 1 5 1 4 7 1")),
        drums=dict(walk="D..tD.T.", full="D.ttD.T.", clap="....C...", ring="J.j.J.jj"), form=[
        ("intro", 2, "walk", [("accordion", "drone", -1, 0, 0.9), ("viol", "drone", -1, 0.3, 0.6)]),
        ("A", 2, "walk", [("pipes", "mel", 1, -0.15, 0.9), ("accordion", "drone", -1, 0, 0.8), ("viol", "drone", -1, 0.3, 0.6)]),
        ("B", 1, "full", [("recorder", "mel", 1, 0.3, 1), ("bassoon", "bass", -1, -0.2, 0.85), ("accordion", "drone", -1, 0, 0.7)]),
        ("B", 1, "full ring", [("pipes", "mel", 1, -0.15, 0.85), ("recorder", "mel", 2, 0.3, 0.6), ("bassoon", "bass", -1, -0.2, 0.85), ("accordion", "drone", -1, 0, 0.7)]),
        ("A", 1, "walk clap", [("fiddle", "mel", 1, 0.2, 1), ("viol", "drone", -1, 0.3, 0.75), ("cello", "bass", -1, -0.1, 0.8)]),
        ("B", 1, "full ring clap", [("fiddle", "mel", 1, 0.2, 0.95), ("shawm", "second", 1, -0.3, 0.65), ("bassoon", "bass", -1, -0.2, 0.9), ("accordion", "drone", -1, 0, 0.7)])],
        around=[(S + "wind-4", 0.035)]),

    # The Burnt Heath: dry ground, far from home.
    "heath": dict(root=62, mode="hijaz", eighth=0.28, bar=8, room=(1.6, 0.26), strains=dict(
        A=("1:3 2 3:2 2 1 | 2:3 3 4:2 3 2 | 3:2 4 5 6 5 4 3 | 4:2 3 2 1:4 | 5:3 6 5:2 4 3 | 4:3 5 4:2 3 2 | 3 2 1 2 3 4 3 2 | 1:6 r:2", "1 2 1 2 1 2 1 1"),
        B=("1':2 7 1' 5:4 | 6:2 5 6 4:4 | 5:2 4 5 3:2 4 5 | 6 5 4 3 2:4 | 1':2 7 1' 2':2 1' 7 | 1' 7 6 5 6:2 5 4 | 3 4 5 4 3 2 3 2 | 1:6 r:2", "1 4 1 2 1 4 2 1")),
        drums=dict(slow="D..T..T.", full="DT.TD.T.", more="DTtTDtTt", ring="..j...j."), form=[
        ("intro", 2, "slow", [("cello", "drone", -2, 0, 0.8)]),
        ("A", 1, "slow", [("altoshawm", "mel", 0, -0.2, 1), ("cello", "drone", -2, 0, 0.75)]),
        ("A", 1, "full", [("altoshawm", "mel", 0, -0.2, 1), ("cello", "drone", -2, 0, 0.75), ("dulcimer", "off", 0, 0.45, 0.7)]),
        ("B", 1, "full ring", [("flute", "mel", 0, 0.25, 1), ("cello", "drone", -2, 0, 0.75), ("dulcimer", "off", 0, 0.45, 0.7), ("viol", "counter", -1, -0.35, 0.65)]),
        ("B", 1, "more ring", [("altoshawm", "mel", 0, -0.2, 0.95), ("flute", "mel", 1, 0.25, 0.65), ("cello", "drone", -2, 0, 0.75), ("dulcimer", "off", 0, 0.45, 0.75), ("bass", "bass", -3, 0, 0.9)]),
        ("A", 1, "more ring", [("altoshawm", "mel", 0, -0.2, 0.95), ("viol", "mel", -1, 0.3, 0.75), ("cello", "drone", -2, 0, 0.75), ("dulcimer", "off", 0, 0.45, 0.75), ("bass", "bass", -3, 0, 0.9)])],
        around=[(S + "wind-4", 0.03)]),

    # The Dark Dell: someone goes on tiptoe.
    "dell": dict(root=62, mode="aeolian", eighth=0.33, bar=6, room=(2.3, 0.3), strains=dict(
        A=("1:2 r 1 3:2 | 2:2 r 1 7,:2 | 1:2 3:2 5:2 | 4:4 r:2 | 5:2 r 4 3:2 | 4:2 r 3 2:2 | 3 2 1 7, 1:2 | 1:4 r:2", "1 7 1 4 3 7 5 1"),
        B=("5:3 6 5:2 | 3:4 r:2 | 4:3 5 4:2 | 2:4 r:2 | 3:2 4:2 5:2 | 6:2 5:2 3:2 | 2:2 3 2 7,:2 | 1:4 r:2", "1 3 7 7 3 6 5 1")),
        drums=dict(tip="d...t.", step="d.t.t."), form=[
        ("intro", 2, "tip", [("pizz", "bass", -2, 0.1, 0.95)]),
        ("A", 2, "tip", [("bassoon", "mel", -1, -0.2, 0.95), ("pizz", "bass", -2, 0.1, 0.95), ("celesta", "last", 1, 0.5, 0.6)]),
        ("B", 1, "tip", [("recorder", "mel", 1, 0.25, 0.8), ("pizz", "arp", -1, 0.1, 0.8), ("ooh", "pad", 0, 0, 0.75), ("cello", "long", -2, -0.1, 0.6)]),
        ("B", 1, "step", [("clarinet", "mel", 0, 0.25, 0.95), ("bassoon", "second", -1, -0.3, 0.7), ("pizz", "arp", -1, 0.1, 0.8), ("ooh", "pad", 0, 0, 0.75), ("cello", "long", -2, -0.1, 0.6)]),
        ("A", 1, "step", [("bassoon", "mel", -1, -0.2, 0.95), ("recorder", "mel", 1, 0.25, 0.6), ("pizz", "bass", -2, 0.1, 0.95), ("celesta", "last", 1, 0.5, 0.6), ("ooh", "pad", 0, 0, 0.6)])],
        around=[(S + "wind-4", 0.02)], calls=[(F + "owl-2", 0.13, (6, 41, 78))]),

    # The Sea Cliff: a dance for people with wet boots.
    "cliff": dict(root=64, mode="dorian", eighth=0.215, bar=6, lilt=(1.08, 0.88, 1.04), room=(1.4, 0.24), strains=dict(
        A=("1:2 1 3 4 5 | 5 4 3 4:2 3 | 2:2 2 2 3 4 | 4 3 2 3 2 7, | 1:2 1 3 4 5 | 6 5 4 5:2 4 | 3 4 3 2 1 7, | 1:3 1:2 r", "1 1 7 7 1 4 7 1"),
        B=("5:2 1' 1' 7 6 | 5:2 6 5 4 3 | 4:2 7 7 6 5 | 4 5 4 3 2:2 | 5:2 1' 1' 7 6 | 5 6 7 1':2 5 | 4 3 4 5 4 2 | 1:3 1:2 r", "1 1 7 7 1 5 7 1")),
        drums=dict(low="D..t..", full="D.tT.t", ring="J..J.j"), form=[
        ("intro", 2, "low", [("accordion", "drone", -1, 0.1, 0.9)]),
        ("A", 2, "low", [("accordion", "mel", 0, -0.2, 1.15), ("accordion", "drone", -1, 0.1, 0.75), ("cello", "bass", -2, 0, 0.8)]),
        ("B", 2, "full", [("fiddle", "mel", 0, 0.25, 1), ("accordion", "pad", 0, -0.3, 0.6), ("accordion", "drone", -1, 0.1, 0.6), ("bass", "bass", -2, 0, 0.9)]),
        ("A", 2, "full ring", [("recorder", "mel", 1, -0.3, 0.8), ("fiddle", "second", 0, 0.3, 0.85), ("accordion", "pad", 0, -0.3, 0.6), ("bass", "bass", -2, 0, 0.9)]),
        ("B", 2, "full ring", [("fiddle", "mel", 0, 0.25, 1), ("recorder", "mel", 1, -0.3, 0.65), ("accordion", "second", 0, -0.3, 0.9), ("cello", "bass", -2, 0, 0.85), ("accordion", "drone", -1, 0.1, 0.55)])],
        around=[("waves", 0.08)], calls=[(S + "seagull-1", 0.05, (9, 55, 92))]),

    # The King's Park: the court walks out, and horns answer from the trees.
    "park": dict(root=65, mode="ionian", eighth=0.3, bar=8, room=(2.0, 0.28), strains=dict(
        A=("1:4 1:2 2:2 | 3:4 3:2 4:2 | 5:3 4 3:2 2:2 | 3:6 r:2 | 4:4 3:2 2:2 | 3:3 2 1:2 5,:2 | 6, 7, 1 2 2:2 1 7, | 1:6 r:2", "1 1 5 1 4 6 5 1"),
        B=("5:2 5 5 5:2 3:2 | 5:2 5 5 5:4 | 1':2 1' 1' 1':2 5:2 | 6:2 5:2 4:4 | 6:3 5 4:2 3:2 | 5:3 4 3:2 2:2 | 1 2 3 4 3:2 2:2 | 1:6 r:2", "1 1 1 4 4 1 5 1")),
        drums=dict(court="D...D.t.", walk="D..tD.t.", ring="....j.j."), form=[
        ("intro", 2, "court", [("bassoon", "bass", -2, 0, 0.9)]),
        ("A", 1, "court", [("recorder", "mel", 0, -0.25, 1), ("clarinet", "second", 0, 0.3, 0.75), ("bassoon", "bass", -2, 0, 0.85), ("viol", "counter", -1, 0.1, 0.55)]),
        ("A", 1, "court", [("recorder", "mel", 1, -0.25, 0.85), ("shawm", "second", 0, 0.3, 0.6), ("bassoon", "bass", -2, 0, 0.85), ("strings", "pad", -1, 0, 0.5)]),
        ("B", 1, "walk", [("horn", "mel", -1, 0.3, 0.9), ("trombone", "bass", -2, -0.1, 0.55), ("strings", "pad", -1, 0, 0.5)]),
        ("B", 1, "walk ring", [("horn", "mel", -1, 0.3, 0.9), ("recorder", "mel", 1, -0.3, 0.7), ("horn", "second", -1, 0.45, 0.7), ("bassoon", "bass", -2, 0, 0.9), ("strings", "pad", -1, 0, 0.5)]),
        ("A", 1, "walk ring", [("recorder", "mel", 1, -0.25, 0.85), ("viol", "second", 0, 0.3, 0.8), ("horn", "counter", -1, 0.4, 0.55), ("bassoon", "bass", -2, 0, 0.9), ("strings", "pad", -1, 0, 0.5)])],
        around=[(S + "forest-1", 0.04)]),

    # The High Pass: snow, and a bell from the valley.
    "pass": dict(root=64, mode="aeolian", eighth=0.37, bar=6, room=(3.0, 0.36), strains=dict(
        A=("5:4 3:2 | 4:3 3 2:2 | 3:4 1:2 | 2:6 | 3:4 5:2 | 6:3 5 4:2 | 5:2 4 3 2:2 | 1:6", "1 7 6 7 3 4 7 1"),
        B=("1':4 7:2 | 6:3 7 5:2 | 6:4 4:2 | 5:6 | 1':4 2':2 | 3':3 2' 1':2 | 7:2 6 5 7:2 | 1':6", "1 6 4 1 6 6 7 1")),
        drums=dict(snow="j.....", step="d..j.."), form=[
        ("intro", 4, "snow", [("celesta", "arp", 1, 0.3, 0.7)]),
        ("A", 1, "snow", [("recorder", "mel", 0, -0.15, 0.9), ("celesta", "arp", 1, 0.3, 0.7), ("strings", "pad", -1, 0, 0.6)]),
        ("A", 1, "step", [("recorder", "mel", 1, -0.15, 0.75), ("viol", "second", 0, 0.3, 0.65), ("celesta", "arp", 1, 0.3, 0.7), ("strings", "pad", -1, 0, 0.6), ("cello", "long", -2, 0.1, 0.6)]),
        ("B", 1, "step", [("choir", "mel", 0, 0, 1), ("strings", "pad", -1, 0, 0.65), ("cello", "long", -2, 0.1, 0.65), ("bells", "first", 0, 0.4, 0.5), ("glock", "arp", 1, 0.3, 0.55)]),
        ("B", 1, "step", [("fiddle", "mel", 0, -0.2, 0.8), ("choir", "pad", 0, 0, 0.7), ("cello", "long", -2, 0.1, 0.65), ("bells", "first", 0, 0.4, 0.5), ("celesta", "arp", 1, 0.3, 0.65)])],
        around=[(S + "wind-4", 0.07)]),

    # The Old Heart: the tune of the Clearing, grown old. The same steps in a darker mode, with everyone there.
    "heart": dict(root=62, mode="dorian", eighth=0.3, bar=6, room=(2.7, 0.34), strains=dict(
        A=("1:2 2 3 4:2 | 5:3 4 3:2 | 4:2 3 2 1:2 | 2:4 5,:2 | 1:2 2 3 4:2 | 5:3 6 5:2 | 4 3 2 1 2:2 | 1:6", "1 1 4 5 1 1 7 1"),
        B=("5:2 5 6 7:2 | 1':3 7 6:2 | 5:2 6 5 4:2 | 5:4 3:2 | 4:2 4 5 6:2 | 5:3 4 3:2 | 2 3 4 3 2:2 | 1:6", "5 4 7 1 4 1 7 1")),
        drums=dict(heart="D.....", step="D..t.t", full="D.tT.t", ring="J..j.j"), form=[
        ("intro", 4, "heart", [("cello", "drone", -2, 0, 0.8), ("choir", "pad", -1, 0, 0.6)]),
        ("A", 1, "heart", [("viol", "mel", -1, -0.1, 1), ("cello", "drone", -2, 0, 0.75), ("choir", "pad", -1, 0, 0.55)]),
        ("A", 1, "step", [("recorder", "mel", 1, -0.25, 0.85), ("viol", "second", 0, 0.3, 0.75), ("harp", "arp", 0, 0.35, 0.75), ("cello", "long", -2, 0, 0.7)]),
        ("B", 1, "step", [("choir", "mel", 0, 0, 1), ("horn", "counter", -1, 0.3, 0.6), ("harp", "arp", 0, 0.35, 0.75), ("cello", "long", -2, 0, 0.75), ("strings", "pad", -1, 0, 0.55)]),
        ("B", 1, "full ring", [("fiddle", "mel", 0, -0.25, 0.95), ("recorder", "mel", 1, 0.3, 0.7), ("horn", "second", -1, 0.35, 0.65), ("choir", "pad", 0, 0, 0.6), ("bass", "bass", -2, 0, 0.9), ("strings", "pad", -1, 0, 0.55), ("bells", "first", 0, 0.4, 0.45)]),
        ("A", 1, "full ring", [("fiddle", "mel", 0, -0.25, 0.95), ("recorder", "mel", 1, 0.3, 0.7), ("shawm", "second", 0, 0.35, 0.6), ("choir", "pad", 0, 0, 0.6), ("bass", "bass", -2, 0, 0.9), ("strings", "pad", -1, 0, 0.55)]),
        ("A", 1, "heart", [("recorder", "mel", 0, -0.1, 0.85), ("cello", "drone", -2, 0, 0.7), ("harp", "arp", 0, 0.35, 0.7)])],
        around=[(S + "forest-1", 0.03)], calls=[(F + "owl-2", 0.05, (4,))]),
}
