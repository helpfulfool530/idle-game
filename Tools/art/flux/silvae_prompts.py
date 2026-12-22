#!/usr/bin/env python3
"""Every FLUX prompt for the game, in one place. Writes assets_<group>.csv and assets_next.csv beside itself or in --out.

    python3 silvae_prompts.py --out ~/AI/workflows/liber_silvae

batch.py (in ~/AI/workflows on the PC with the graphics card) renders them through ComfyUI and skips files that exist, so a changed prompt
needs a new version number: hero_v1 becomes hero_v2. This script refuses to write one changed under its old name.
Standard library only.
"""
import argparse, csv, hashlib, json, os, sys

# Naming the colours, or gold leaf, paints them on everything: red trunks, blue cones, flakes of gold on faces.
STYLE = ("A full bleed picture for a storybook, in the manner of a fifteenth century illuminated manuscript: flat opaque "
         "gouache in natural colours, crisp dark brown ink outlines, fine hatching, a few thin gold highlights, clear simple "
         "shapes. The scene fills the whole canvas. No text, no lettering.")
# The same hand, for pictures that run to the edge: naming a border or a frame, even to forbid one, paints one.
WIDE = ("A full bleed background painting for a storybook, late medieval Flemish in style: flat opaque gouache, crisp dark "
        "brown ink outlines, fine hatching, clear simple shapes. Sky and land fill the whole canvas and continue beyond it on "
        "all sides. No text, no lettering.")
VINE = ("A new, original piece of loose painted vine in the manner of a fifteenth century illuminated manuscript: flat opaque "
        "gouache, crisp dark brown ink outlines, burnished gold dots. No text, no lettering. SUBJECT:")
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
# The game paints its own tree, sun, moon and weather in front, so the middle and the sky stay open. Its ground hides the lowest fifth. The four seasons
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
        add("lands", f"land_{kind}_{season}_v3",
            f"SUBJECT: a wide quiet landscape seen from a hill. The upper three fifths are open flat decorative sky in one even "
            f"colour, {sky}. The horizon lies two fifths of the way up. Along it, small and far away, lie {far}. Below them "
            f"fields and hedges roll towards the viewer. The lowest fifth is a plain empty meadow slope in the "
            f"foreground. The middle of the picture is open sky. {words} {EMPTY}", seeds=12, style=WIDE)
add("lands", "land_forest_night_v3",
    "SUBJECT: a wide quiet night landscape. The upper two thirds are a deep blue night sky scattered with many small gold "
    f"stars. Below lie three soft rows of rolling dark green hills, one behind another, smooth and bare. {EMPTY}", style=WIDE)

# ---------- one picture for each lesson ----------
LESSON_VERSION = {"scarcest": 3, "pores": 3, "wood": 3}  # the rest are at 2
for name, subject in {
    "recipe": "one great green leaf stands upright and fills the middle of the picture. Broad golden sunbeams fall on it from above. "
              "Blue water climbs the inside of its stem and spreads along every vein, so that all the veins are blue. Pale silver "
              "ribbons of air curl in at both sides and end at the leaf.",
    "scarcest": "a large round open wooden tub stands on grass. Its wall is made of wide flat upright planks side by side, bound by "
                "two iron hoops. Every plank ends at a different height, so the rim is jagged like a row of uneven teeth. The "
                "plank at the very front is much the shortest. Blue water fills the tub only as high as this shortest plank "
                "and spills over its top to the grass. Above the water the taller planks stand dry.",
    "green": "a broad green leaf lies across the bottom of the picture. From the upper left one wide beam of red light and one wide "
             "beam of blue light slant down side by side and stop where they touch the leaf. From that same spot one wide beam of "
             "bright green light bounces up to the upper right corner, so that the beams form a great letter V. Pale cream sky.",
    "night": "a quiet wood at night under a thin gold crescent. The sky is dark blue with gold stars. Inside the trunk of "
             f"every tree a small warm orange ember glows. {EMPTY}",
    "pores": "the smooth green skin of a leaf seen from very near, like a green field with fine pale veins. Seven dark almond "
             "shaped openings lie scattered over it, like calm half open eyes, each with two thick smooth green lids. Pale blue "
             "ribbons of air stream down into the openings on the left, and white mist drifts up out of the openings on the right.",
    "shade": "one wide leafy tree seen from the side. The leaves at the top of the crown shine bright yellow green in golden "
             "light, the leaves in the middle are dull green, and those at the bottom are dark blue green in deep shadow.",
    "water": "one tall tree shown as if cut open down the middle. Bright blue streams gather in its spreading roots in the "
             "brown earth, climb the inside of the trunk side by side, branch into every limb and leave the leaves as mist.",
    "wood": "a grown scholar with a grey beard, a long black gown and a white collar tips a small jug, and a thin trickle of water "
            "falls on dark brown soil. The soil fills a large wooden tub to the brim, heaped and crumbly like a ploughed field, and a "
            "young willow tree with long drooping narrow leaves is planted in it. A brass balance with two hanging pans stands on the "
            "grass beside the tub. Calm face.",
    "workshops": "a tall stone house cut open to show two rooms, one above the other. In the bright upper room three grown "
                 "workers in yellow gather sunbeams in glass jars. In the green lower room three grown workers in green shape "
                 "golden loaves on a long table. A ladder joins the rooms.",
    "oxygen": "a clear pond seen from the side, as if through glass, so that the water fills the lower two thirds. Tall green water "
              "plants grow under the water. Streams of round silver bubbles rise from every leaf to the surface. Above the water is a "
              "golden evening sky with five white birds.",
    "seeds": "a great pair of golden scales hangs from the top of the picture. In the left pan is a heap of brown pine cones "
             "and acorns. In the right pan stands a small leafy green tree. Green hills lie behind.",
    "frost": "a green pine and a winter oak with empty brown branches stand side by side on snow. Below them the earth is cut away to show "
             f"the roots of both trees held in one thick layer of pale blue ice. The sky is a cold pale gold. {EMPTY}",
    "weather": "two huge brown pine cones hang side by side from one branch. The left cone is closed, a smooth narrow egg of flat tight "
               "scales, under grey cloud and rain. The right cone is open, its woody scales spread wide apart like the petals of a "
               "flower, in golden sunlight. Flat brown seeds, each with one long thin papery blade, blow away from the open cone on "
               "curling ribbons of wind.",
    "autumn": "three trees beside a blue stream, one with bright yellow leaves, one with russet leaves and one with crimson "
              f"leaves. Leaves drift down and float on the water. {EMPTY}",
    "calling": "one autumn tree with pale yellow leaves. Fine bright gold streams run from the leaves back along every branch, "
               "join in the trunk and sink into glowing gold roots below the ground. A few brown leaves lie on the grass.",
}.items():
    add("lessons", f"lesson_{name}_v{LESSON_VERSION.get(name, 2)}", "SUBJECT: " + subject, seeds=10)

# ---------- emblems ----------
VERSION = {"gift_start": 3, "gift_taproot": 3, "gift_winged": 2, "hare": 2, "jay": 2}  # the rest are at 1
for name, subject in {
    # gifts to every tree
    "gift_start": "one single smooth egg shaped brown seed with a fresh green sprout of two leaves rising from its tip.",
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
    "gift_winged": "three flat birch seeds, each one a small brown oval bead between two wide round papery golden lobes.",
    "gift_taproot": "one oak seedling with three green leaves above one very long dark brown woody root that runs straight down to a point, with fine side rootlets.",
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
    add("icons", f"{name}_v{VERSION.get(name, 1)}", f"{subject} {ON_PAPER}", (1024, 1024), 8, ICON)

# ---------- creatures of the margins ----------
for name, subject in {
    "snail": "one brown snail with a tall striped spiral shell, walking to the right.",
    "knight": "one knight in full silver armour riding on the back of a giant snail, holding a long red lance.",
    "hare": "one brown hare standing upright in a red tunic, blowing a long straight golden herald's trumpet.",
    "squirrel": "one red squirrel sitting upright, holding an acorn in both paws.",
    "fox": "one red fox walking upright in a grey friar's robe with a wooden staff.",
    "thrush": "one speckled brown thrush on a dark green yew twig, with a red berry in its beak.",
    "jay": "one pinkish brown jay with a black tail and a small patch of bright blue on its wing, carrying an acorn in its beak.",
    "hedgehog": "one round brown hedgehog with yellow and red autumn leaves stuck on its spines.",
    "mouse": "one small brown mouse climbing a tall stem with a blue flower at the top.",
    "bee": "one striped golden bee flying beside a pink wild rose.",
    "owl": "one brown owl standing and holding an open book in its wings.",
    "deer": "one red deer stag lying down with folded legs under a small oak branch.",
}.items():
    add("creatures", f"margin_{name}_v{VERSION.get(name, 1)}", f"{subject} {ON_PAPER}", (1024, 1024), 8, ICON)

# ---------- the trees at every age ----------
# Cut out by colour, so the ground must be one that no tree has: gaps in the crown have to clear as well as the outside.
GROUND = "pale rose pink"
TREES = {
    "pine": ("a knee high Scots pine sapling with one straight thin stem and a few whorls of long blue green needles",
             "a young Scots pine shaped like a neat cone, with regular whorls of branches and blue green needles",
             "a tall Scots pine with a straight orange brown trunk that is bare of branches for its whole lower half, and rounded clouds of dark blue green needles in the upper half",
             "a huge ancient Scots pine with a thick cracked orange red trunk, a few great crooked limbs high up and a broad flat topped crown of dark blue green needle clouds"),
    "birch": ("a slender birch sapling with a thin reddish brown stem and a few bright green toothed leaves",
              "a slim young silver birch with a thin white trunk and light upward branches full of little bright green leaves",
              "a tall graceful silver birch with a white trunk marked with black diamonds and fine hanging branch tips full of little green leaves",
              "an ancient silver birch with a thick black cracked foot, a white upper trunk, bracket fungus on the bark and long weeping branches of green leaves"),
    "oak": ("an oak sapling with a thin brown stem and a dozen lobed green leaves",
            "a young oak with a straight grey brown trunk and a rounded crown of lobed green leaves",
            "a great oak with a stout grey brown trunk, wide level branches and a broad domed crown of lobed green leaves",
            "an ancient oak with an immensely thick gnarled trunk, a dark hollow in it, a low wide crown of green leaves and two bare silver branches like antlers at the top"),
    "willow": ("a willow sapling of a few thin upright yellow green shoots with long narrow silver green leaves",
               "a young willow with a slim grey trunk that forks into several upright branches, their thin tips hanging down, with many small narrow silver green leaves",
               "a large weeping willow with a deeply furrowed grey trunk and long hanging curtains of narrow silver green leaves",
               "an ancient willow with a short, very thick, hollow, leaning trunk and a great tangled crown of long hanging silver green branches"),
    "yew": ("a yew sapling with a thin reddish stem and flat sprays of dark green needles",
            "a young yew, a dense dark green cone of needles on a red brown trunk",
            "a broad yew with a short fluted red brown trunk and a dense rounded crown of very dark green needles with little red berries",
            "an ancient yew with an enormous hollow twisted red brown trunk of many fused stems and a low wide crown of very dark green needles"),
    "beech": ("a very young beech, only a thin smooth grey whip of a stem with four short twigs and about twelve large oval pale green leaves",
              "a young beech with a smooth silver grey trunk and an oval crown of fresh green leaves",
              "a tall beech with a smooth silver grey trunk and a huge dense domed crown of small plain oval green leaves",
              "an ancient beech with a massive smooth grey trunk folded like cloth, spreading surface roots and a very wide crown of small plain oval green leaves"),
    "alder": ("a very young alder, only a straight thin whip of a stem with four short twigs and about twelve large round dark green leaves",
              "a young alder with a greenish brown trunk and a narrow cone shaped crown of round dark green leaves",
              "a tall alder with a dark furrowed trunk and a narrow oval crown of round dark green leaves with little dark cones",
              "an ancient alder with three thick dark trunks rising from one foot with bare arching roots, and a ragged crown of round dark green leaves"),
    "hazel": ("a very young hazel, only two thin bare stems side by side with about ten large round soft green leaves",
              "a young hazel bush without a trunk: five slim brown stems stand side by side, rise straight from the ground and spread like a fan, with round soft green leaves",
              "a large hazel bush without a trunk: about twelve slim brown stems rise side by side straight from the ground and arch outwards like a fountain, with round soft green leaves and clusters of brown nuts",
              "an ancient hazel bush without a trunk: dozens of stems, old thick ones and new thin ones, rise from one very wide low foot of bare brown wood and arch outwards like a fountain under a broad crown of round soft green leaves"),
    "rowan": ("a very young rowan, only one thin grey whip of a stem with six large feathery leaves, each of many paired narrow green leaflets",
              "a young rowan with a slim smooth grey trunk and an upright oval crown of feathery green leaves",
              "a graceful rowan with a smooth grey trunk and a rounded crown of feathery green leaves with many small flat clusters of tiny orange red berries",
              "an ancient rowan with two thick leaning grey trunks from one foot and an open crooked crown of feathery green leaves with small flat clusters of tiny orange red berries"),
}
TREE = ("A new, original painted tree for a storybook, in the manner of a fifteenth century illuminated manuscript: flat opaque gouache in "
        "natural colours, crisp dark brown ink outlines, leaves painted in clear separate clusters, simple shapes. No text, no lettering.")
AGES = ("sapling", "young", "mature", "ancient")
TALL = {"pine", "birch", "alder"}


TREE_VERSION = {n: 2 for n in ("pine_mature pine_ancient willow_young beech_sapling beech_mature beech_ancient alder_sapling alder_ancient hazel_sapling "
                              "hazel_young hazel_mature hazel_ancient rowan_sapling rowan_mature rowan_ancient").split()}  # the rest are at 1
TREE_VERSION["hazel_ancient"] = 3


def tree(name, words, size):
    foot = "The foot of its stems stands" if name.startswith("hazel") else "The foot of its trunk stands"
    add("trees", f"tree_{name}_v{TREE_VERSION.get(name, 1)}", f"SUBJECT: {words}. It is one whole living tree seen straight from the front, upright and "
        f"alone, centered on a plain flat {GROUND} background that is the same colour everywhere. {foot} at the bottom centre "
        "of the picture with a few short root tops. Its whole crown is inside the picture with open space around it.", size, 4, TREE)


for kind, ages in TREES.items():
    for age, words in zip(AGES, ages):
        old = age in ("mature", "ancient")
        tree(f"{kind}_{age}", words, (960, 1344) if old and kind in TALL else (1152, 1152) if old else (896, 1152))
for name, words in {  # a tree that is only days old has no trunk, and must not hear the word
    "needle": "one short slender pale green stem, a little pink near its foot, with no side shoots. From its very top seven long thin soft green needles, fine as hairs, fan out like the ribs of an umbrella",
    "leaf": "one thin bare pale green stem with no side shoots. At its very top it carries exactly two smooth round green seed leaves, spread like open "
            "hands, and between them one tiny folded new leaf",
}.items():
    add("trees", f"tree_sprout_{name}_v{3 if name == 'needle' else 2}", f"SUBJECT: one tiny seedling a few days old, drawn very large: {words}. Nothing else grows on the stem. It stands "
        f"upright and alone, centered on a plain flat {GROUND} background that is the same colour everywhere. The stem ends at the bottom centre of the "
        "picture.", (832, 832), 4, TREE.replace("painted tree", "painted seedling").replace("leaves painted in clear separate clusters, ", ""))

# ---------- the book itself ----------
add("book", "border_tall_v2", "one long curling green vine with blue and red flowers, small strawberries and scattered gold dots "
    "climbs from the bottom to the top of the picture, painted straight on bare cream vellum. Bare vellum lies open on both sides of it.", (400, 1536), 12, VINE)
add("book", "border_wide_v4", "one long curling green vine with blue and red flowers, small strawberries and scattered gold dots "
    "runs level from the left to the right of the picture, on a smooth plain cream background. The cream lies open above and below it.", (1536, 400), 12, VINE)
add("book", "vellum_v1", "A photograph of one blank sheet of old cream vellum, evenly lit from the front, with faint veins, soft "
    "mottling and slightly darker edges. The sheet is empty and fills the whole picture.", (1344, 1008), 8, "")
add("book", "cover_v2", "SUBJECT: the leather front cover of an old book, seen straight from the front and so near that dark red "
    "tooled leather fills the whole picture. Brass fittings sit in the four corners. In the middle is one great golden tree with "
    "spreading branches and spreading roots inside a golden ring.", (1344, 768), 12)
add("book", "sowing_v2", "SUBJECT: a grown gardener in a blue tunic and straw hat kneels on a green hill and lays one tiny brown "
    "seed with a soft golden glow in a small hole in the brown earth. Wide open golden sky. Calm face.", seeds=12)
add("book", "ending_v2", "SUBJECT: a grand ancient forest in full leaf. A tall pine, a white birch, a broad oak, a weeping willow and a "
    "dark old yew stand together on flowery grass. A stag, two hares and many birds rest among them. Golden light.", seeds=16)
add("book", "winter_v2", "SUBJECT: a quiet wood of bare brown trees under deep white snow at dusk with a deep blue sky and small gold stars. One little "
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
