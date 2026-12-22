#!/usr/bin/env python3
"""Every FLUX prompt for the game, in one place. Writes assets_<group>.csv and assets_next.csv beside itself or in --out.

    python3 silvae_prompts.py --out ~/AI/workflows/liber_silvae

batch.py (in ~/AI/workflows on the PC with the graphics card) renders them through ComfyUI and skips files that exist, so a changed prompt
needs a new version number: hero_v1 becomes hero_v2. This script refuses to write one changed under its old name.
Standard library only.
"""
import argparse, csv, hashlib, json, os, sys

STYLE = ("A new, original miniature painting in the manner of a fifteenth century illuminated manuscript: flat opaque "
         "gouache in ultramarine, vermilion, leaf green and ochre, crisp dark brown ink outlines, fine hatching, "
         "touches of burnished gold leaf, clear simple shapes. No text, no lettering, no border, no frame.")
ICON = ("A new, original small painted emblem in the manner of a fifteenth century illuminated manuscript: flat opaque "
        "gouache, bold dark brown ink outline, a little burnished gold, very clear simple shape. "
        "No text, no lettering, no border, no frame. SUBJECT:")
ON_PAPER = "It is centered on a plain flat cream background and fills about 70% of the picture."
EMPTY = "The scene is empty of people and animals."
SIZE = (1008, 1104)  # the shape of the picture on the left page
ASSETS = []


def add(group, name, subject, size=SIZE, seeds=8, style=STYLE):
    prompt = f"{style} {subject}"
    assert len(prompt) <= 1500, (name, len(prompt))
    assert size[0] % 16 == 0 and size[1] % 16 == 0, name
    assert name not in {a["name"] for a in ASSETS}, name
    ASSETS.append(dict(group=group, name=name, prompt=prompt, width=size[0], height=size[1], count=seeds))


# ---------- the land behind each tree, in four seasons ----------
# The game paints its own tree, sun, moon and weather in front, so the middle and the sky stay open. The four seasons
# of one land share their words and their seeds, so that they look like one place through the year.
LANDS = {
    "pine": ("deep ultramarine, covered with a neat repeating pattern of tiny gold lozenges",
             "steep blue mountains, a dark little fir wood and a small lake"),
    "birch": ("rich vermilion red, covered with a neat repeating pattern of fine gold rings",
              "low rounded heath hills, a scatter of slim white birches and a small stone chapel"),
    "oak": ("burnished gold leaf, tooled with a neat repeating pattern of tiny dots",
            "a green deer park, round hedges and a small white castle on a hill"),
    "willow": ("deep teal blue, covered with a neat repeating pattern of fine gold waves",
               "a winding river with reeds, an arched stone bridge and a small watermill"),
    "yew": ("dark mulberry purple, covered with a neat repeating pattern of tiny gold crosses",
            "chalk downs, a low stone wall and a small old abbey"),
}
SEASONS = {
    "spring": "It is spring: the land is fresh pale green, with white blossom on the bushes and newly ploughed brown strips.",
    "summer": "It is high summer: the land is deep rich green, with strips of ripe golden wheat.",
    "autumn": "It is autumn: the land is russet, amber and brown, with orange bushes and pale stubble fields.",
    "winter": "It is winter: the land lies under smooth white snow, with bare dark bushes and pale blue shadows.",
}
for kind, (sky, far) in LANDS.items():
    for season, words in SEASONS.items():
        add("lands", f"land_{kind}_{season}_v1",
            f"SUBJECT: a wide quiet landscape seen from a hill. The upper two thirds are open flat decorative sky, {sky}. "
            f"Low along the horizon, small and far away, lie {far}. The lowest quarter is a plain empty meadow slope in the "
            f"foreground. The middle of the picture is open sky. {words} {EMPTY}", seeds=12)
add("lands", "land_forest_night_v1",
    "SUBJECT: a wide quiet night landscape. The upper two thirds are a deep blue night sky scattered with many small gold "
    f"stars. Below lie three soft rows of rolling dark green hills, one behind another, smooth and bare. {EMPTY}")

# ---------- one picture for each lesson ----------
for name, subject in {
    "recipe": "one great green leaf stands upright and fills the middle of the picture. Broad golden rays fall on it from "
              "above, a blue stream climbs its stem, and pale silver ribbons of air curl in at its edges.",
    "scarcest": "a large wooden barrel stands on grass. Its upright staves are all of different heights. Blue water fills it "
                "only up to the shortest stave and pours out there in a stream. A cooper in a red tunic kneels beside it.",
    "green": "a broad green leaf lies across the lower half of the picture. A wide band of red light and a wide band of blue "
             "light come down from above and sink into it, and a band of green light springs back up from it to the corner.",
    "night": "a quiet wood at night under a thin gold crescent. The sky is dark blue with gold stars. Inside the trunk of "
             f"every tree a small warm orange ember glows. {EMPTY}",
    "pores": "a tall green castle wall covered with leaf veins. In it are nine small almond shaped gates, each held open by "
             "two plump green curved doors. Pale blue air streams in through some gates and silver mist drifts out of others.",
    "shade": "one wide leafy tree seen from the side. The leaves at the top of the crown shine bright yellow green in golden "
             "light, the leaves in the middle are dull green, and those at the bottom are dark blue green in deep shadow.",
    "water": "one tall tree shown as if cut open down the middle. Bright blue streams gather in its spreading roots in the "
             "brown earth, climb the inside of the trunk side by side, branch into every limb and leave the leaves as mist.",
    "wood": "a grown scholar with a grey beard, a long black gown and a white collar pours water from a jug over a young "
            "willow tree that grows in a large wooden tub. A brass balance stands on the grass beside the tub. Calm face.",
    "workshops": "a tall stone house cut open to show two rooms, one above the other. In the bright upper room three grown "
                 "workers in yellow gather sunbeams in glass jars. In the green lower room three grown workers in green shape "
                 "golden loaves on a long table. A ladder joins the rooms.",
    "oxygen": "a clear blue pond with tall green water plants. Streams of round silver bubbles rise from every leaf, through "
              "the water and up into a golden sky, where five white birds fly.",
    "seeds": "a great pair of golden scales hangs from the top of the picture. In the left pan is a heap of brown pine cones "
             "and acorns. In the right pan stands a small leafy green tree. Green hills lie behind.",
    "frost": "a green pine and a bare oak stand side by side on white frozen ground. Below them the earth is cut away to show "
             f"their roots held in pale blue ice. The sky is a cold pale gold. {EMPTY}",
    "weather": "two huge pine cones on one branch. The left cone is shut tight under grey rain. The right cone is open wide in "
               "golden light, and many small brown seeds with thin wings sail away from it on curling ribbons of wind.",
    "autumn": "three trees beside a blue stream, one with bright yellow leaves, one with russet leaves and one with crimson "
              f"leaves. Leaves drift down and float on the water. {EMPTY}",
    "calling": "one autumn tree with pale yellow leaves. Fine bright gold streams run from the leaves back along every branch, "
               "join in the trunk and sink into glowing gold roots below the ground. A few brown leaves lie on the grass.",
}.items():
    add("lessons", f"lesson_{name}_v1", "SUBJECT: " + subject, seeds=10)

# ---------- emblems ----------
for name, subject in {
    # gifts to every tree
    "gift_start": "one large plump golden pine seed with a shining highlight.",
    "gift_light": "one broad bright green leaf with small gold rays around it.",
    "gift_air": "one round green leaf seen close, dotted with a few large almond shaped openings.",
    "gift_fungus": "one brown tree root wrapped in fine white threads, with two small red toadstools growing from it.",
    "gift_heartwood": "one short log seen from its cut end, with pale outer rings and a deep red centre.",
    "gift_harvest": "one round wicker basket heaped high with pine cones and acorns.",
    "gift_wise": "one calm round owl sitting on a green leafy twig.",
    # gifts of one kind
    "gift_waxed": "one sprig of dark green pine needles with round shining blue water drops rolling off it.",
    "gift_wintergreen": "one bright green sprig of pine with a cap of white snow on it.",
    "gift_shoots": "one young upright shoot with five fresh pale green birch leaves.",
    "gift_winged": "three small brown birch seeds with wide papery golden wings.",
    "gift_taproot": "one very long thick brown root that points straight down and tapers to a tip.",
    "gift_mast": "one cluster of five fat golden brown acorns with green oak leaves.",
    "gift_river": "one bundle of slim brown roots trailing into three curling blue waves.",
    "gift_crown": "one wide willow tree with a broad round crown of hanging green strands.",
    "gift_shade": "three flat dark green yew fronds laid one over another like roof tiles.",
    "gift_slow": "one smooth red heart carved from wood, with fine tree rings on it.",
    # what each kind bears
    "seed_pine": "one brown pine cone with neat overlapping scales.",
    "seed_birch": "two long hanging golden brown birch catkins on a thin twig.",
    "seed_oak": "one golden acorn in its brown cup with one green oak leaf.",
    "seed_willow": "one twig with three soft silver yellow willow catkins.",
    "seed_yew": "one dark green yew twig with two bright red berries.",
    # the weather to come
    "sky_clear": "one round golden sun with a calm human face and short wavy rays.",
    "sky_cloud": "one plump white and pale blue cloud made of tight curls.",
    "sky_rain": "one dark blue cloud made of tight curls with straight blue rain falling below it.",
    "sky_heat": "one fierce red orange sun with long flaming rays.",
    "sky_frost": "one green leaf covered in white frost with small pale blue ice crystals around it.",
    "sky_wind": "one round white cloud with a puffing human face that blows a long curling stream of pale blue wind.",
    "moon_face": "one full silver moon with a calm human face.",
}.items():
    add("icons", f"{name}_v1", f"{subject} {ON_PAPER}", (1024, 1024), 8, ICON)

# ---------- creatures of the margins ----------
for name, subject in {
    "snail": "one brown snail with a tall striped spiral shell, walking to the right.",
    "knight": "one knight in full silver armour riding on the back of a giant snail, holding a long red lance.",
    "hare": "one brown hare standing upright in a red tunic, blowing a long golden trumpet.",
    "squirrel": "one red squirrel sitting upright, holding an acorn in both paws.",
    "fox": "one red fox walking upright in a grey friar's robe with a wooden staff.",
    "thrush": "one speckled brown thrush on a dark green yew twig, with a red berry in its beak.",
    "jay": "one pinkish brown jay with bright blue wing feathers, carrying an acorn in its beak.",
    "hedgehog": "one round brown hedgehog with yellow and red autumn leaves stuck on its spines.",
    "mouse": "one small brown mouse climbing a tall stem with a blue flower at the top.",
    "bee": "one striped golden bee flying beside a pink wild rose.",
    "owl": "one brown owl standing and holding an open book in its wings.",
    "deer": "one red deer stag lying down with folded legs under a small oak branch.",
}.items():
    add("creatures", f"margin_{name}_v1", f"{subject} {ON_PAPER}", (1024, 1024), 8, ICON)

# ---------- the book itself ----------
add("book", "border_tall_v1", "one tall narrow upright strip of ornament: a curling green vine with blue and red flowers, "
    "small strawberries and scattered gold dots, running from bottom to top on plain cream vellum.", (400, 1536), 12, ICON)
add("book", "border_wide_v1", "one long narrow level strip of ornament: a curling green vine with blue and red flowers, "
    "small strawberries and scattered gold dots, running from left to right on plain cream vellum.", (1536, 400), 12, ICON)
add("book", "vellum_v1", "A photograph of one blank sheet of old cream vellum, evenly lit from the front, with faint veins, soft "
    "mottling and slightly darker edges. The sheet is empty and fills the whole picture.", (1344, 1008), 8, "")
add("book", "cover_v1", "SUBJECT: the front cover of a closed old book in dark red leather with brass corners. In its middle is one "
    "great golden tree with spreading branches and spreading roots inside a golden ring.", (1344, 768), 12)
add("book", "sowing_v1", "SUBJECT: a grown gardener in a blue tunic and straw hat kneels on a green hill and lays one glowing golden "
    "seed in a small hole in the brown earth. Wide open golden sky. Calm face.", seeds=12)
add("book", "ending_v1", "SUBJECT: a grand ancient forest in full leaf. A tall pine, a white birch, a broad oak, a weeping willow and a "
    "dark old yew stand together on flowery grass. A stag, two hares and many birds rest among them. Golden light.", seeds=16)
add("book", "winter_v1", "SUBJECT: a quiet wood under deep white snow at dusk with a deep blue sky and small gold stars. One little "
    f"green seedling stands in the middle of the snow in a ring of golden light. {EMPTY}", (1344, 768), 12)


def digest(a):
    return hashlib.sha1(f"{a['prompt']}|{a['width']}x{a['height']}".encode()).hexdigest()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=os.path.dirname(os.path.abspath(__file__)))
    ap.add_argument("--only", default="", help="comma separated names for assets_next.csv; empty means all")
    a = ap.parse_args()
    out = os.path.expanduser(a.out)
    os.makedirs(out, exist_ok=True)
    lock_file = os.path.join(out, "prompts_lock.json")
    lock = json.load(open(lock_file)) if os.path.exists(lock_file) else {}
    changed = [x["name"] for x in ASSETS if lock.get(x["name"], digest(x)) != digest(x)]
    if changed:
        sys.exit("Changed under an old name; give a new version number: " + ", ".join(changed))
    seeds_file = os.path.join(out, "seeds.txt")
    if not os.path.exists(seeds_file):
        open(seeds_file, "w").write("\n".join(map(str, [11, 222, 3333, 44444, 55555, 666666, 7777777, 40251557, 90210, 1450,
                                                        1503, 271828, 314159, 161803, 8675309, 20261222])) + "\n")
    seeds = open(seeds_file).read().split()
    only = set(filter(None, a.only.split(",")))
    for x in ASSETS:
        x["seeds"] = ";".join(seeds[:x["count"]])

    def write(name, rows):
        with open(os.path.join(out, name), "w", newline="", encoding="utf-8") as f:
            w = csv.DictWriter(f, ["name", "prompt", "width", "height", "seeds"], extrasaction="ignore")
            w.writeheader()
            w.writerows(rows)

    for g in sorted({x["group"] for x in ASSETS}):
        write(f"assets_{g}.csv", [x for x in ASSETS if x["group"] == g])
    chosen = [x for x in ASSETS if not only or x["name"] in only]
    write("assets_next.csv", chosen)
    lock.update({x["name"]: digest(x) for x in ASSETS})
    json.dump(lock, open(lock_file, "w"), indent=1, sort_keys=True)
    n = sum(x["count"] for x in chosen)
    mp = sum(x["count"] * x["width"] * x["height"] for x in chosen) / 1e6
    print(f"{len(chosen)} assets, {n} images, {mp:.0f} megapixels, longest prompt {max(len(x['prompt']) for x in ASSETS)}")


if __name__ == "__main__":
    main()
