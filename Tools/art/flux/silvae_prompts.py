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
# Chapter two brings the juniper, which stays green.
TREES["juniper"] = ("a knee high juniper seedling, only one thin greenish brown whip of a stem with a few short thin twigs that point steeply upwards, all covered in tiny short sharp grey green needles",
                    "a young juniper, one slim dense column as narrow as a candle flame. All its short twigs point steeply upwards and hide the trunk, and tiny short sharp grey green needles cover them",
                    "a tall juniper, one dense narrow column like a great candle flame. All its twigs point steeply upwards, covered in tiny short sharp grey green needles, with many small round dusky blue "
                    "berries and a very short reddish brown trunk of peeling bark",
                    "an ancient juniper with a short thick twisted reddish brown trunk of peeling stringy bark, and a leaning ragged crown of dense clouds of tiny short sharp grey green needles with small "
                    "round dusky blue berries")
# Chapters four and five bring the aspen, the larch and the spruce.
TREES["aspen"] = ("a very young aspen, only a thin smooth pale green whip of a stem with four short twigs and about twelve small round bright green leaves on long thin stalks",
                  "a young aspen with a slim smooth pale green white trunk and a light narrow crown of small round fluttering bright green leaves",
                  "a tall aspen with a straight smooth pale greenish white trunk with a few dark diamond marks, and an airy rounded crown of small round fluttering bright green leaves",
                  "an ancient aspen with a thick trunk, dark and furrowed at its foot and smooth greenish white above, and a high open crown of small round bright green leaves")
TREES["larch"] = ("a very young larch, only one thin straight pale brown stem with a few short level twigs, which carry small soft tufts of short light green needles",
                  "a young larch, a light airy cone with a slim straight brown trunk and level branches, set with small soft tufts of short fresh light green needles, so that one can see through it",
                  "a tall larch with a straight reddish brown trunk and an airy cone of level branches with hanging twigs, set with soft tufts of short fresh light green needles and small round brown cones",
                  "an ancient larch with a mighty thick cracked reddish brown trunk, a few great crooked level branches and a ragged open crown of soft tufts of short fresh light green needles")
TREES["spruce"] = ("a knee high spruce seedling with one straight thin stem and three small whorls of twigs, covered in short dense dark green needles",
                   "a young spruce shaped like a narrow pointed cone, with dense dark green needles down to the ground",
                   "a tall very narrow spruce, shaped like a church spire, with short branches that slope steeply downwards, dense dark green needles and a few long hanging brown cones",
                   "an ancient very tall spruce, narrow like a church spire, with a thick grey brown scaly trunk that shows at its foot, and dark green branches that hang down steeply like curtains, with long brown cones")
# Chapter six brings the lime and the maple.
TREES["lime"] = ("a very young lime tree, only one thin straight reddish brown stem with three short twigs and seven broad heart shaped soft light green leaves",
                 "a young lime tree with a slim smooth grey brown trunk and a neat egg shaped crown of broad heart shaped soft light green leaves, that lie beside each other like tiles",
                 "a tall lime tree with a straight grey brown trunk with shallow furrows, and a high dense dome of broad heart shaped soft light green leaves, that lie beside each other like tiles",
                 "an ancient lime tree with a very thick knotty grey brown trunk full of burrs and small shoots at its foot, and a mighty round dome of broad heart shaped soft light green leaves")
TREES["maple"] = ("a very young maple, only one thin straight brown stem with two pairs of twigs and eight leaves with five pointed lobes, like small open hands, deep green with red stalks",
                  "a young maple with a slim smooth grey trunk and a rounded crown of deep green leaves with five pointed lobes, like small open hands, on red stalks",
                  "a tall maple with a straight grey trunk and a broad rounded crown of clear separate clusters of deep green leaves with five pointed lobes, like open hands, on red stalks",
                  "an ancient maple with a thick grey trunk whose bark flakes off in small plates, great spreading boughs, and a wide rounded crown of deep green leaves with five pointed lobes, like open hands, on red stalks")
AGES = ("sapling", "young", "mature", "ancient")
TALL = {"pine", "birch", "alder", "aspen", "larch", "spruce"}


TREE_VERSION = {n: 2 for n in ("pine_mature pine_ancient willow_young beech_sapling beech_mature beech_ancient alder_sapling alder_ancient hazel_sapling "
                              "hazel_young hazel_mature hazel_ancient rowan_sapling rowan_mature rowan_ancient").split()}  # the rest are at 1
TREE_VERSION["hazel_ancient"] = 3
TREE_VERSION.update({f"juniper_{a}": 2 for a in AGES})  # version 1 looked like a fir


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

# ---------- the glade: one wide picture that every tree stands in ----------
# The four seasons share their words and seeds, as the lands do. The game's own earth hides the lowest third.
for season, words in SEASONS.items():
    add("glade", f"glade_{season}_v1",
        "SUBJECT: a very wide quiet forest clearing. The upper half is open flat decorative sky in one even colour, deep ultramarine, covered with a "
        "neat repeating pattern of tiny gold lozenges. Across the middle, small and far away, run rolling hills with round little woods and one tiny "
        "village. In front of them lies one broad level empty meadow that fills the whole lower half from side to side, smooth and bare of trees. "
        f"{words} {EMPTY}", (1536, 640), 10, WIDE)
for season, turf in {"summer": "a thin strip of short green grass", "winter": "a thin strip of smooth white snow"}.items():
    add("glade", f"earth_{season}_v1",
        f"SUBJECT: the ground of a wood cut straight down and seen from the side, very wide. Along the very top runs {turf}, level from side to side. Below it "
        "lies deep dark brown earth, soft and crumbly, with a few small round stones. Towards the bottom the earth turns paler and holds more grey stones. "
        "The earth is quiet and even and fills everything below the strip.", (1536, 512), 8, WIDE)

# Things that stand in the glade, cut out by colour like the trees.
THING = TREE.replace("painted tree", "painted picture").replace("leaves painted in clear separate clusters, ", "")
ALONE = f"It stands alone, centered on a plain flat {GROUND} background that is the same colour everywhere, with open space around it."
ROOTS = ("seen from the side as if the earth were cut away. They all begin at one point at the top centre of the picture and grow downwards "
         "and outwards, splitting again and again until they are as fine as hairs")
for name, words, size in (
    ("roots_sapling", f"six thin pale brown roots of a very young plant, {ROOTS}", (832, 832)),
    ("roots_young", f"the brown roots of a young tree, {ROOTS}", (1024, 768)),
    ("roots_mature", f"the strong brown roots of a tall tree, {ROOTS}. They spread twice as wide as they are deep", (1216, 768)),
    ("roots_ancient", f"the mighty thick twisted brown roots of an ancient tree, {ROOTS}. They spread twice as wide as they are deep", (1344, 768)),
    ("log", "one fallen tree trunk lying level on its side, grey brown and old, with cushions of green moss on top and three small brown bracket mushrooms", (1152, 640)),
    ("bluebells", "a low wide patch of about nine bluebells in flower with narrow green leaves", (1024, 768)),
    ("ferns", "a low wide clump of five green fern fronds that arch outwards", (1024, 768)),
    ("moss", "one low wide soft cushion of bright green moss that has grown over a single flat grey stone, with a few hair thin red brown stalks standing up out of the moss", (1024, 640)),
    ("fungus", "a cluster of five brown and cream woodland mushrooms of different heights, and below them a wide fan of fine white threads", (832, 832)),
    ("worms", "one long thin earthworm lying in a loose S curve like a dropped piece of cord. It is smooth and dark reddish brown, with many fine rings from end to end and one paler smooth band, and both its ends are plain and pointed", (1024, 640)),
    ("jay", "one jay, a fawn coloured bird with a black tail and a small patch of bright blue on its wing, perched on a twig with an acorn in its beak", (832, 832)),
    ("bees", "one round domed beehive of coiled golden straw with a small dark doorway, and four striped bees flying near it", (832, 832)),
    ("woodpecker", "one small black and white bird with a long straight beak and a red cap, a great spotted woodpecker, seen from the side. Its body is upright, its stiff tail points straight down, and its two grey feet reach out to the left into the empty air", (832, 832)),
    ("beetles", "one large shining dark brown stag beetle with great branched jaws, seen from above", (832, 832)),
    ("owl", "one brown tawny owl with a round face and dark eyes, sitting upright on a short branch", (832, 832)),
):
    # Version 1 of the moss looked like a frog with two stone eyes, the worms had faces, and the woodpecker brought its own post.
    add("things", f"thing_{name}_v{2 if name in ('moss', 'worms', 'woodpecker') else 1}", f"SUBJECT: {words}. {ALONE}", size, 5, THING)

# ---------- cards: one of three is chosen when a tree reaches a new age, and one of three each spring ----------
CARD = (832, 1024)
for name, subject in {
    # what a tree can grow
    "many_leaves": "the crown of a tree seen from very near, filled to every edge with hundreds of bright green leaves, one behind another, in full sunshine.",
    "shade_leaves": "a few very broad thin dark green leaves spread flat in the dim blue green shade under a high dark crown. One narrow sunbeam comes down from above and lights "
                    "the largest of them.",
    "waxed_leaves": "a twig of thick glossy dark green leaves that shine like polished leather. Round clear blue water drops stand on them and roll off. Hot pale yellow sky.",
    "early_leaves": "one branch with its first small bright green leaves just unfolding from brown buds, while the woods behind it are still bare and grey and patches of snow "
                    "lie on the ground.",
    "wide_branches": "one broad tree on a hill whose long level branches reach out to both sides and touch the left and right edges of the picture, low and very wide.",
    "high_branches": "a tall tree with a long bare trunk and a small light crown at the very top of the picture. Slanting golden sunbeams pass under the crown and fall on a small "
                     "green tree and flowers at its foot.",
    "deep_roots": "a small tree at the top of the picture on a line of grass. Below it the brown earth is cut away, and one long strong root runs straight down through earth "
                  "and stones to a blue underground stream at the very bottom.",
    "wide_roots": "a small tree at the top of the picture on a line of grass. Below it the brown earth is cut away, and many long level roots spread just under the grass "
                  "to the left and right edges of the picture.",
    "stout_trunk": "the lower part of one immensely thick tree trunk with furrowed bark, cut open at its front so that a store of clear blue water can be seen inside it.",
    "tall_trunk": "one very tall straight tree whose crown rises high into the sky above a round green wood of much smaller trees.",
    "slow_heart": "the cut end of a great log with many fine even rings, pale outside and deep red at the centre. In the middle a small snail sleeps in its shell. Moss lies below.",
    "far_seeds": "many small winged brown seeds blow on curling ribbons of wind from a tree on the left over green hills, and one seed has just sprouted in the earth on the right.",
    # what comes to live in the wood
    "bluebells": "the floor of a wood in early spring under slim trees whose branches are still bare. A thick carpet of bluebells covers the ground in soft sunshine.",
    "ferns": "a shady wood floor full of tall arching green ferns between two dark trunks, with small spots of sunlight on the fronds.",
    "moss": "old stones, roots and the foot of a tree covered in deep soft bright green moss, with many tiny clear water drops on it.",
    "fungus": "three brown toadstools stand on the grass at the top. Below them the brown earth is cut away, and a net of fine white threads joins the roots of a "
              "tree on the left to the roots of a tree on the right.",
    "worms": "the brown earth of a wood cut away. Three plump earthworms wind through their tunnels, and one of them pulls a fallen yellow leaf down from the grass at the top.",
    "jay": "a jay, a fawn coloured bird with a black tail and a small patch of bright blue on its wing, stands on brown autumn leaves and pushes an acorn into the ground.",
    "bees": "a round domed beehive of coiled golden straw stands on a wooden stool under a branch full of white blossom, and many striped bees fly in and out.",
    "woodpecker": "a black and white woodpecker with a red cap clings to the side of a brown tree trunk beside a neat round hole.",
    "beetles": "a large shining dark brown stag beetle with great branched jaws walks along an old mossy fallen log.",
    "owl": "a brown tawny owl with a round face sits on a branch before a big full moon in a dark blue sky. A small vole hides in the grass far below.",
}.items():
    add("cards", f"card_{name}_v1", f"SUBJECT: {subject}", CARD, 6)

# ---------- lessons about the whole wood ----------
for name, subject in {
    "storeys": "a wood seen from the side with four storeys of green. Tall wide trees fill the top, smaller trees stand under them, round bushes stand under those, and ferns and "
               "flowers cover the ground. Golden sunbeams come down from the sky, bright at the top and fewer and thinner at each storey.",
    "gap": "a dense dark wood with one opening in the middle, where a great tree has fallen and lies on the ground. A broad shaft of golden light falls through the opening on the "
           "fallen trunk, and many bright green young trees grow up around it.",
    "nitrogen": "an alder tree beside a stream, with the earth cut away below it to show its roots. Clusters of small round orange nodules, like tiny berries, sit on the roots. "
                "The grass and flowers around the tree are rich and green.",
    "threads": "two trees of different kinds on green grass with the brown earth cut away below them. A net of fine white threads wraps their roots, reaches far out through the "
               "earth to small blue drops of water, and bears two red toadstools above the ground.",
    "deadwood": "an old fallen mossy trunk in a wood, full of life: mushrooms on its bark, a stag beetle on top, a small bird at a hole, ferns beside it and a row of tiny green tree "
                "seedlings growing along its back.",
}.items():
    add("lessons", f"lesson_{name}_v1", f"SUBJECT: {subject} {EMPTY if name != 'deadwood' else ''}".strip(), seeds=8)
add("book", "storm_v1", "SUBJECT: a great storm over a wood at dusk. Dark blue clouds curl across the whole sky, tall trees bend far over to the right, one great tree falls with its "
    f"roots torn out of the earth, and leaves fly on the wind. {EMPTY}", (1344, 768), 10)
add("book", "black_earth_v1", "SUBJECT: after a storm. Old fallen mossy trunks lie on deep black earth under a clear pale gold morning sky, and all over the black earth stand small "
    f"bright green seedlings. {EMPTY}", (1344, 768), 10)

# ---------- chapter one of the longer game ----------
# Two more grounds beside the old field. As before, the four seasons of one place share their words and seeds, and the meadow stays bare for the trees.
GROUNDS = {
    "stony": ("rich vermilion red, covered with a neat repeating pattern of fine gold rings",
              "steep pale limestone cliffs and grey rocky hills with a few low thorn bushes and one tiny hermit's hut",
              "one broad level stony bank of short thin grass, with many small flat pale stones lying in it"),
    "windy": ("dark mulberry purple, covered with a neat repeating pattern of fine curling gold lines like wind",
              "a long bare heath above a cold green sea with white wave tops, a few small bushes all bent over to the right and one tiny windmill",
              "one broad level heath of short wind combed grass, every blade leaning to the right"),
}
for ground, (sky, far, near) in GROUNDS.items():
    for season, words in SEASONS.items():
        add("glade", f"glade_{ground}_{season}_v1",
            f"SUBJECT: a very wide quiet landscape. The upper half is open flat decorative sky in one even colour, {sky}. Across the middle, small and far away, run "
            f"{far}. In front of them lies {near}. It fills the whole lower half from side to side, smooth and bare of trees. "
            f"{words.replace(', with strips of ripe golden wheat', '').replace(' and newly ploughed brown strips', '').replace(' and pale stubble fields', '')} {EMPTY}", (1536, 640), 6, WIDE)
for season, turf in {"summer": "a thin strip of short thin green grass", "winter": "a thin strip of smooth white snow"}.items():
    add("glade", f"earth_stony_{season}_v1",
        f"SUBJECT: the ground of a stony hill cut straight down and seen from the side, very wide. Along the very top runs {turf}, level from side to side. Below it "
        "lies a shallow layer of brown earth full of pale stones, and under that broken pale limestone rock in many flat blocks with thin dark cracks fills "
        "everything down to the bottom.", (1536, 512), 6, WIDE)
# What can be tried in the trial garden.
for name, subject in {
    "try_water": "a round brown clay watering pot with a long spout tips forward and pours a clear stream of blue water on dark brown garden earth, where one small green "
                 "seedling stands. Bright sky.",
    "try_ring": "a clean cut slice of a young tree trunk seen from the front, a perfect round disc of pale wood with four clear growth rings and brown bark. Many fine upright blue "
                "streams of water run up the bark beside it. Green leaves above.",
    "try_prune": "one very large curved iron pruning blade on a short wooden handle fills the middle of the picture and cuts clean through one single thick branch, seen from very "
                 "close. The pale round cut wood shows. A few green leaves grow on the branch. Plain flat cream background.",
    "try_birch": "one slim young birch with white bark, small black marks and a light airy crown of small bright green leaves stands alone on a green hill.",
    "try_pine": "one broad dark green pine with a thick orange brown trunk and heavy crowded crowns of needles stands alone on a green hill.",
    "try_empty": "one square garden bed of bare freshly raked brown earth between low woven willow fences. Nothing grows in it. Sunshine falls on it.",
}.items():
    add("cards", f"card_{name}_v{2 if name == 'try_prune' else 1}", f"SUBJECT: {subject}", CARD, 6)
add("book", "riddle_v1", "SUBJECT: a grown monk in a plain brown habit kneels in a small walled garden and looks closely at two little green seedlings in two garden beds, one hand on his "
    "chin, puzzled and curious. An open blank book lies beside him on the grass. Bright morning.", seeds=10)
add("book", "stands_v1", "SUBJECT: the morning after a great storm. A few tall strong green pines and white birches stand upright and whole on a hill in golden sunlight, dark blue storm "
    f"clouds roll away to the right, and one rainbow stands over the wood. {EMPTY}", (1344, 768), 10)
# The seven riddles of chapter 1, each told as a scene in which a tree is a house, a mill or a tower. First the trouble. The same picture with the
# trouble mended is made from the picked one by an edit (MENDED), so that place and people stay as they were.
SCENES = {
    "water": ("a giant green pine tree cut open like a doll's house, seen from the front. In its wide green crown is a bright medieval kitchen with a stone hearth, where a row of grown bearded bakers in "
              "white aprons and caps stands behind one long bare table. Two bakers on the left hold up one round golden loaf each. The other bakers on the right hold out empty open hands and look sad. "
              "Inside the trunk one narrow stair leads down to a cellar among the thick roots, which is full of clear blue water. One single grown water bearer in a brown tunic climbs the stair with a small wooden pail.",
              "Now every baker holds up one round golden loaf and smiles, and golden loaves cover the table. Nobody stands in front of the table. On the stair inside the trunk five grown bearded water bearers "
              "in brown tunics climb close behind one another, each with a full wooden pail."),
    "scarcest": ("a tall timber watermill built against the trunk of a giant green pine tree. Its great wooden wheel stands still. The stream bed below the wheel is dry cracked mud with one "
                 "thin trickle of blue water. The miller, a grown man in a brown tunic, sits idle on full grain sacks with his chin in his hand. Hot white sun.",
                 "Now a full rushing blue stream fills the bed and turns the great wheel with white splashes, and the miller stands and carries a sack of flour with a smile."),
    "shade": ("a giant green pine tree cut open like a doll's house, seen from the front. In its narrow crown is one crowded writing room with two bright arched windows. Two grown monks "
              "sit right beside the bright windows in warm golden light and write. All the rest of the room is dark. There many other grown monks in brown habits sit packed close together in deep blue shade, "
              "with idle hands and bowed heads.",
              "Now the crown is twice as wide, with a long hall and a row of many bright arched windows, and every monk sits at a window of his own in warm light and writes."),
    "wood": ("a tall round stone tower that carries the wide green leafy crown of a tree as its roof. The tower is cut open from top to foot and shows one very narrow winding stair inside. "
             "At its foot many grown bearded men in long brown tunics, belts and boots wait in a crowd around a well, each with a full wooden pail of water. Only one of them climbs the stair. "
             "The leaves at the top hang limp, dry and yellow.",
             "The tower is rebuilt: it is now twice as wide, and its open front shows two broad stone stairs side by side from the foot to the top. On both stairs a long row of grown bearded bearers "
             "climbs up to the crown with full pails. Only two men are left at the well. The hanging yellow leaves are gone, and the whole crown is fresh bright green."),
    "night": ("a long dinner table stands under a giant green tree in dark pouring rain beneath black clouds. Very many grown guests in green and brown clothes sit crowded along the table with empty "
              "plates and reach for one small loaf. A worried cook turns an empty sack upside down beside them.",
              "Now most guests are gone. Only four grown guests sit at the table, each with a plate heaped with bread, and they smile. The cook stands upright beside two big full grain sacks and smiles. "
              "The tree trunk behind them is twice as thick."),
    "storeys": ("two market stalls stand side by side in a green meadow. Two grown twin brothers with the same thick grey beards, both in the same dark green coat and hat, stand behind them. "
                "Both stalls are heaped with the very same brown pine cones. Both brothers frown at each other with folded arms. One tall dark green pine grows behind each stall.",
                "Only the right half changes. The right stall is now kept by a grown woman with brown braided hair, a white dress and a light green shawl, without a hat. Her stall is heaped only with small "
                "bright green birch leaves and pale wooden cups, without any cones. Behind her stands a tall white birch with light green leaves in place of the pine. The bearded merchant on the left "
                "rests both hands on his cones, and both look at each other and smile."),
    "deadwood": ("a thin pale tree with few leaves stands on bare grey swept earth. Beside it a grown monk in a brown habit kneels before a big open wooden money chest, which is completely empty. "
                 "A broom leans on the tree, and a neat pile of raked twigs is loaded on a cart that drives away.",
                 "The monk still kneels beside the chest and now smiles. The chest is filled to the brim with dark earth and a few gold coins. The whole ground is dark, black, rich soil with small green "
                 "plants. In front lies an old mossy fallen trunk with brown mushrooms and two shining beetles. The tree is now full of many fresh bright green leaves. The broom and the cart are gone."),
    # chapter two: the Thirsty Hill
    "pores": ("the round green crown of one giant tree is a whole town: many tiny houses shaped like green leaves sit close together on its branches, each with one big open window with wooden shutters. All "
              "shutters stand wide open, and a thick stream of white steam blows out of every window up into a burning white hot sun. In the windows grown bearded people in white aprons lean limp over "
              "the sills and fan themselves. At the foot of the trunk stands one small wooden water butt, almost empty.",
              "Now all wooden shutters are half closed, and no steam comes out of any window. Behind the half open shutters calm grown bearded bakers stand at small glowing ovens and hold round golden loaves. "
              "The wooden water butt at the foot of the trunk is full of blue water. The white sun still burns."),
    "cover": ("a huge round black iron cooking pot, as big as a hut, stands on a bare yellow hillside. It is filled to the rim with dry brown earth, and one young green pine tree grows out of the middle "
              "of it. The pot has no lid. Thick white steam rises from the earth all around the tree into a hot sky with a burning white sun. A grown bearded cook in a white apron and cap stands on a short "
              "ladder beside the pot, looks at the steam and holds his head in dismay.",
              "Now a thick round lid of cut green boughs and brown leaves lies over all the earth in the pot, close around the stem of the young pine. All the white steam is gone and the sky is clear. The cook "
              "stands on the ladder with folded arms and smiles."),
    "deep": ("a green tree on a dry hill with the ground below it cut away like a doll's house. Right under the tree lies a shallow cellar of pale dry cracked rock. There four grown bearded bearers in brown "
             "tunics stand on dry stones and turn their empty wooden pails upside down. A short wooden ladder hangs from the cellar floor and ends in empty air. Below it is thick pale rock, and far down, along "
             "the whole bottom of the picture, lies a second great cellar full of deep blue water.",
             "Now one very long brown ladder, twisted like a root, goes straight down from the tree through a narrow crack in the pale rock into the deep blue water at the bottom of the picture. The three "
             "bearded bearers climb up this long ladder close behind one another, each with a full wooden pail of blue water. The crown of the tree is full and fresh bright green."),
    "siege": ("a small walled town with towers in dry yellow land under a huge blazing sun. The white tents of a siege camp stand all around it. The big front gate is closed. A small side gate on the right "
              "stands wide open. On top of the tower above the front gate two large grown bearded captains quarrel face to face: the one in a dark green cloak points down at the closed gate, the one in a blue "
              "grey cloak points at the open side gate.",
              "Now all the white tents are gone. On the left the front gate is shut, and before it grown bearded townsfolk sit calmly beside a high heap of round golden loaves. On the right two carts with "
              "golden loaves and water barrels roll in through the open side gate. On the tower the captain in dark green and the captain in blue grey shake hands and smile."),
    "wax": ("a cool vaulted stone cellar with two rows of slim upright wooden barrels, every one shut tight with a round wooden lid. The barrels have no taps and no holes. Yet many small round water beads stand "
            "all over the wood of every barrel and run down its staves, a thin white mist drifts from their sides, and a wet ring lies on the stone floor around each barrel. In front a grown bearded "
            "cellarer in a brown tunic lifts one barrel up with ease, as it is almost empty, and frowns at it.",
            "Now every barrel shines with a smooth thick coat of golden yellow wax. No water beads and no mist come from the barrels any more, and the stone floor is dry. The cellarer has put his barrel down, "
            "stands beside it with a broad brush in one hand and a small pot of melted golden wax in the other, and smiles."),
    "nurse": ("one very small green sapling with a thin stem stands all alone in the middle of a wide bare dry yellow hill. Its few leaves hang down limp. A huge white noon sun with long rays fills the sky "
              "above it. There is no other tree, no bush and no shade anywhere. The scene is empty of people and animals.",
              "Now a tall grown woman in a long plain dress and a very wide blue green cloak stands beside the small sapling and holds her cloak out over it with her arm like a roof. The sapling stands upright "
              "with fresh green leaves in the cool blue shade under the cloak."),
    # chapter three: the Dark Valley
    "storeys2": ("a great dim hall inside the trunk of a giant tree, with walls of brown bark. High up, on a wooden gallery, grown lords and ladies in rich clothes sit at one long table and eat, with their "
                 "backs turned to the hall. Small golden crumbs of light fall like glowing rain from the edge of their table down to the floor. The floor of the hall fills the lower half of the picture, dark, "
                 "wide and completely empty.",
                 "The high table with the lords and ladies stays exactly the same. Now a second long low table stands below on the dark floor, right where the golden crumbs of light fall. Grown men and women in "
                 "plain green clothes, with round green hazel leaves on their hats, sit around it, eat the golden crumbs from bowls and smile."),
    "sunshade": ("a small dim cellar kitchen under a stone stair, crowded from wall to wall with many huge heavy stone ovens, each with a big roaring wood fire. One single thin trickle of white flour runs down "
                 "a wooden chute. In the middle stands one tired grown bearded baker in a white apron and holds out an empty wood basket. On a small board beside him lie only six tiny loaves.",
                 "Now all the huge stone ovens are gone. In their place one row of small neat thin flat ovens with little fires stands along the back wall. In front a long table is covered with many round golden "
                 "loaves. The basket beside the baker is full of firewood, and the baker smiles. The single thin trickle of flour stays the same."),
    "lean": ("a large bare stone hall. On the left, in the darkest corner, close against the cold wall, one grown bearded scribe in a brown habit sits at a writing desk, bends low over his page and squints. "
             "On the right one broad golden sunbeam falls through a tall arched window on the bare empty stone floor.",
             "Now the scribe has moved: he sits at his desk on the right, in the middle of the broad golden sunbeam under the window, and writes with a smile. The dark corner on the left is empty."),
    "gap": ("a dark high hall like a deep wood, with pillars like tall tree trunks and a closed roof of dark leaves. In the middle stands a huge high throne carved from one mighty old tree trunk, and on it "
            "sits a very old king with a long grey beard and a crown, fast asleep. In the deep shade on the floor beside the foot of the throne sits a thin grown man with a short brown beard in a pale green "
            "tunic, with folded hands, and waits.",
            "Now the huge trunk throne has fallen over and lies on its side on the floor, and the old king is gone. The roof of leaves is open above, and a broad shaft of golden light pours down into the hall. "
            "In the middle of the light the thin man with the short beard in the pale green tunic stands tall and upright with fresh green leaves in his hair."),
    "raise": ("a high hall cut open like a doll's house. High at the top one grown bearded lord in golden clothes sits on a balcony in bright sunlight. Under the balcony two huge heavy dark green curtains, made of "
              "hanging fir boughs, reach all the way down to the floor and shut out the light. Between them it is almost dark, and there four grown bearded servants in brown tunics feel their way along the wall "
              "with outstretched hands.",
              "The lord on the balcony stays exactly the same. Now both green curtains are drawn up to half their height, and bright daylight falls in under them from the left and the right across the whole "
              "floor. The three servants stand in this light, work at a table and smile."),
    "race": ("an empty wooden throne, grown over with green moss, stands in the middle of a sunny forest clearing. From the left a slim grown woman in a long white and light green dress gallops up on a white "
             "horse, her cloak flying behind her. On the right a calm broad grown man with a grey beard, in a long grey brown habit, steps out from behind a dark curtain of hanging leaves.",
             "Now the mossy wooden throne is two seats wide, and the woman in white and light green and the bearded man in grey brown sit on it side by side and smile. The white horse is gone. Above them a "
             "closed green roof of small light birch leaves and dense dark beech leaves covers the whole sky, and the clearing lies in soft green shade."),
    # chapter four: the Poor Sand
    "food": ("a bright medieval writing room inside the crown of a giant tree with pale yellow leaves. Six grown bearded monks in brown habits sit at desks in full sunlight beside tall arched windows. Before "
             "each of them lies a large blank parchment page with only the thin brown outline of one big leaf on it, not painted. In the middle one big round copper paint pot stands on a low table. It is "
             "empty, only a small green smear is left at its bottom. One monk holds up a clean dry brush and shrugs.",
             "Now the big copper pot is full to the brim with bright green paint, and every parchment page shows one big leaf painted bright green. The monks paint with green brushes and smile. The leaves of the "
             "giant tree around the room are fresh bright green."),
    "nitrogen": ("a poor bare stone hall under a leafy crown. In the middle stands one huge iron bound wooden chest, as big as a cart, tightly shut with three great iron locks. Thin loaves of light can be seen "
                 "glowing through its keyholes. Around it stand five thin grown men and women in pale yellow green clothes with empty bowls in their hands, and look at the chest with sad faces. One of them pulls "
                 "at the lid in vain. There is no key anywhere.",
                 "Now the huge chest stands wide open and is heaped with round golden loaves. Beside it stand two short sturdy grown bearded locksmiths in rust red tunics and leather aprons, who hold up big iron "
                 "keys and laugh. The thin people now wear fresh bright green clothes and carry bowls full of loaves, and smile."),
    "threads": ("the ground cut away under a green tree, like a doll's house. Its thick brown roots end in big clumsy brown hands, that reach into a wall of grey stones and sand and cannot get their fingers into the "
                "narrow cracks. Deep in the cracks lie many small shining gold coins. On the left, at a small wooden door in the ground, stand three slim grown women in long white dresses with big balls of fine "
                "white yarn in their arms, and ask to come in.",
                "Now fine white threads of yarn run from the brown root hands through every narrow crack between the stones, like a spider's web, and little baskets full of gold coins hang on the threads. The three "
                "women in white sit inside beside the root, pull the threads, and share one round golden loaf."),
    "aspen": ("wide pale bare sand dunes under a grey windy sky. A grown bearded monk in a brown habit walks on the sand with a sowing cloth full of seeds around his neck and throws seeds. The strong wind blows all the "
              "seeds and long streaks of sand away to the right on curling lines. Nothing grows on the sand. Behind him nine small wooden name sticks stand crooked, half buried in sand.",
              "Now the wind is still. A row of seven slim young aspen trees with smooth pale green white trunks and small round fluttering bright green leaves stands on the sand, close side by side. The front of the dune "
              "is cut away and shows that all seven trunks rise from one single long level brown root. The monk leans on the first trunk and smiles."),
    "mull": ("a huge wooden barn, open at the front, filled up to its roof with bundles of long brown pine needles, tied like sheaves of grain. In front of the barn three grown bearded threshers in brown tunics sit on "
             "the bare ground with folded arms, their wooden flails beside them, and refuse to work. A thin grown farmer in dark green holds up one tiny empty grain sack and pleads with them. Cold grey light.",
             "Now a cheerful grown woman in a light green dress with a wreath of birch leaves stands among the threshers and pours golden birch leaves out of a big basket over the bundles. The three threshers stand and swing their "
             "wooden flails with a will. In front stands a row of full sacks of rich black earth, and the farmer smiles. Warm golden light."),
    "purse": ("a stone hall with a long table. Behind it sits a grown bearded lord in dark green robes and turns one empty leather purse inside out. In front of him stand two grown stewards who quarrel. The left steward "
              "in blue points at a crowd of thin nimble servants with small baskets behind him. The right steward in rust red points at one tall messenger in white with a horse and big empty saddlebags.",
              "Now two leather purses full of gold coins stand on the table and the lord smiles. On the left the crowd of nimble servants pours gold coins out of their small baskets. On the right the tall messenger in white "
              "empties big full saddlebags of gold coins, and the steward in rust red hands her a loaf. Both stewards shake hands."),
    # chapter five: the High Frost
    "autumn": ("a high open gallery of a great stone house on a mountain in late autumn. Five long rich green tapestries, woven with fine gold threads, hang in a row between its pillars. White frost flowers creep over the stone "
               "railing and dark snow clouds come over the snowy peaks. One grown housekeeper in a dark dress with a white head cloth stands before the tapestries, looks at the clouds and holds up a warning hand.",
               "Now the tapestries are taken down and lie on the floor as plain dull yellow and brown cloth without any gold. The bare pillars stand in falling snow. The housekeeper and two grown bearded servants wind the pulled "
               "out gold threads into big shining balls and lay them in an open wooden chest, which is almost full of gold."),
    "store": ("a medieval bakery cut open like a doll's house, in early spring with small patches of snow outside. Upstairs a row of eight cold dark brick ovens. Only two of them are lit. A grown bearded baker in a white apron "
              "stands on the cellar stair with a lantern and looks down in dismay. The big stone cellar below fills the lower half of the picture and is almost empty: only two small flour sacks lie on its bare floor.",
              "Now the stone cellar is stacked to the ceiling with full white flour sacks and big jars of honey. Upstairs a warm fire burns in every one of the eight ovens, and golden loaves lie on the table. The baker stands "
              "on the stair with a sack on his shoulder and smiles."),
    "spruce": ("a snowy mountain pass. In the middle stands one very wide low wooden house with a broad flat roof. A huge thick heap of white snow lies on the flat roof, which sags and has broken through in the middle, with "
               "splintered beams. In front of it a grown bearded carpenter in a brown coat with an axe in his belt stands knee deep in the snow and holds his head.",
               "Now the house is rebuilt tall and narrow, with one very steep high pointed roof of dark green shingles, like the shape of a spruce tree. Heaps of white snow slide down off both steep sides to the ground. The roof "
               "is whole. The carpenter stands in front of it with folded arms and smiles."),
    "signs": ("a warm small gatehouse room in a castle. On the left a big open fire burns in the hearth. Beside it a grown bearded porter in a brown green coat sits deep in a chair with a blanket, half asleep, with a ring of keys "
              "on his belt. In his hand he holds a long wooden tally stick, which is smooth and has only two notches at its top. The heavy wooden door beside him is shut. Through the small window one sees green spring "
              "meadows with flowers.",
              "Now the fire is out. The heavy wooden door stands wide open and bright spring sunlight falls in. The porter stands upright in the doorway in the sun, wide awake, and holds up his long wooden tally stick, which is "
              "now covered with many notches from end to end. White snow drops and one last patch of snow lie before the door."),
    "frost": ("a wayside inn in deep winter with its front open like a doll's house. Eight grown guests in green cloaks that turn brown at the edges sit crowded at a long table with empty cups turned upside down, and look thirsty "
              "and unhappy. The grown innkeeper in an apron stands outside in the snow beside the well and pulls at the rope: the well is one solid block of blue ice, and the bucket is frozen into it.",
              "Now all the guests are gone. The table is empty and clean, eight golden yellow cloaks lie folded in a neat pile on the bench, and the shutters are closed. The innkeeper sleeps calmly in a bed beside a small fire. "
              "Outside, the frozen well stands covered with snow, and nobody needs it."),
    "buds": ("a wide mountain pass at the end of winter. On the left a grown bearded merchant in a bright green cloak already rides up the snowy road, with two heavily loaded mules on a rope behind him, and looks up at dark "
             "clouds. On the right a grown woman merchant in a dark red cloak sits calmly on a bench before a stone inn beside her loaded cart, and waits with folded hands.",
             "Now it is a green sunny spring market place below the same mountains. The merchant in the bright green cloak stands on the left behind his market stall, and the woman merchant in the dark red cloak stands on the "
             "right behind hers. Both stalls are heaped with goods and gold coins, and both merchants raise a cup to each other and smile."),
    # chapter six: Inside the Leaf. In all of them the hands in the attic wear green, the bakers white, and the helpers gold.
    "workshops": ("a tall narrow house cut open like a doll's house, with walls of green leaf and pale leaf veins for beams. The upper half is a bright attic under one wide glass roof. There five grown bearded workers in green tunics "
                  "catch golden sunbeams in clear glass jars, and dozens of glowing golden jars stand everywhere, piled up to the roof. The lower half is a dim kitchen with one long table and six dark empty places at it. Only two grown "
                  "bearded bakers in white aprons stand there, tired, before one single loaf.",
                  "Now only three workers in green stand in the bright attic, and only a few glowing golden jars are left there. In the kitchen below six grown bearded bakers in white aprons stand side by side at the long table, warm light falls from "
                  "open glowing jars, and the table is covered with golden loaves. All of them smile."),
    "green": ("a bright attic under one wide glass roof, with walls of green leaf. A broad beam of sunlight falls in through the glass and breaks into many round coloured glass balls, red, blue and sea green. Four grown bearded workers in green "
              "tunics reach up and snatch only the red balls and the blue balls, and quarrel over them. All the sea green balls roll away over the floor between their feet, and out at an open door on the right.",
              "Now two grown women in shining golden yellow dresses stand among the workers in green. They have picked up all the sea green glass balls in wide baskets and hand them to the workers in green, who smile. The floor is clean, and the "
              "door on the right is shut. No ball lies on the floor."),
    "lime": ("a small thick walled stone cottage in pale grey mist, with its front open like a doll's house. Inside ten grown workers in green tunics and white aprons sit crowded shoulder to shoulder on ten stools around one small round table, "
             "with hardly room to move. Two more grown workers stand outside at the door in the mist with their caps in their hands and look in: there is no room for them.",
             "Now the cottage has become one very broad low airy hall with thin light green walls and a roof of large heart shaped green leaves laid side by side like tiles, through which soft light falls. Twelve grown workers in green tunics and "
             "white aprons sit at one long table with plenty of room, and smile. Nobody stands outside."),
    "shield": ("a bright attic under one wide glass roof beside a high dazzling white wall. Fierce broad beams of white and golden sunlight strike in from the left and the right at once. All the glass jars on the shelves are full and glow. "
               "Four grown bearded workers in green tunics hold their arms before their eyes and shrink back, and where the beams strike the wooden floor, it smokes and small flames rise.",
               "Now three grown women in long shining golden yellow dresses stand side by side in the middle, seen from the front. Each woman holds one big round polished golden shield high above her own head with both hands, like a roof. The fierce sunbeams strike the three shields and fly back up to the glass roof as a few soft red curls. The flames and the smoke on the floor are gone. The bearded workers in green stand behind the women at the shelves with their arms down. They hold no shields, and they smile."),
    "maple": ("a tall house cut open like a doll's house, with walls of green leaf. In the attic under a glass roof one bright sunbeam has just broken through grey clouds, and two grown workers in green tunics fill glass jars in great haste. In the "
              "dim kitchen below the oven is cold and dark, and four grown bearded bakers in white aprons sit asleep at the long table with their heads on their arms. A grown man in a brown tunic shakes one of them by the shoulder.",
              "Now everybody is wide awake and wears a red cap. In the kitchen the four bearded bakers sit upright at the table with open eyes and raised heads and smile, and golden loaves lie on the table before them. The oven behind them glows with a bright fire. One wooden ladder leads from the kitchen floor up to the attic floor, and one grown worker climbs down on it with one bright golden jar. In the attic the two workers in green still fill jars in the sunbeam."),
    "thrift": ("a narrow lane in a medieval town with two open shoemaker's workshops side by side. On the left a quick slim grown woman in a light green dress sews thin light green shoes, and dozens of them hang on strings around her. On the "
               "right a broad slow grown man with a grey beard in a dark green apron works on one single heavy thick leather boot, and only two pairs of boots stand on his shelf. Each looks at the other and shakes the head.",
               "Now there are exactly four people in the picture. In the middle of the lane the woman in the light green dress and the broad man with the grey beard in the dark green apron stand and shake hands and smile. On the far left one grown dancer with black hair, in a bright red dress and thin light green shoes, dances away with raised arms. On the far right one grown old shepherd with a white beard, a grey hat, a long grey cloak and a wooden staff walks away in heavy dark boots. Gold coins lie on both benches."),
}
VERSION = {"water": 2, "shade": 2, "wood": 2, "storeys": 2, "wax": 2}  # the first pictures had young faces, bare chests, no idle hands or running taps
AGAIN = {"water": 2, "wood": 2, "night": 2, "storeys": 2, "deadwood": 2, "wax": 2, "shield": 2, "maple": 2, "thrift": 2}  # the same for the second pictures
MENDED = {f"scene_{name}_after_v{AGAIN.get(name, 1)}": (f"scene_{name}_v{VERSION.get(name, 1)}", "The same painted scene as in the reference image, some time later. " + after + " The place, the view, the painting style and the colours stay the same as in the reference image. No text, no lettering.") for name, (_, after) in SCENES.items()}
# One more step, painted from the picked second picture, because only one bearer climbed the stair in it.
MENDED["scene_water_after_v3"] = ("scene_water_after_v2", "The same picture as the reference image. Only the stair inside the trunk changes: five grown bearded water bearers in brown tunics and white caps now climb the stair close behind one another in a row, from the blue water at the bottom up to the kitchen, "
    "each with a full wooden pail. The kitchen, the bakers, the golden loaves, the green crown, the trunk and the roots stay exactly the same as in the reference image. No text, no lettering.")
# The same for three more: one last thing is changed in the picked second picture.
for name, what, words in (
    ("siege", "the land behind the town changes", "All the small white tents far away on the yellow hills are gone, and the hills behind the town are bare and empty"),
    ("sunshade", "the baker changes", "He stands upright behind his table with both hands on his hips, holds no basket any more, and smiles with pride at his golden loaves"),
    ("lean", "the light changes", "The broad golden sunbeam from the window now falls right on the scribe, his white page and his desk, so that they stand in warm bright golden light, and the scribe smiles. The far left "
             "corner lies in deep shade"),
    ("workshops", "the upper room changes", "Three grown bearded workers in green tunics now stand there side by side, well apart, under the sunbeam. Nearly all the golden jars are gone. Only six glowing jars are left on the attic floor, and the shelf on the back wall is empty"),
):
    MENDED[f"scene_{name}_after_v2"] = (f"scene_{name}_after_v1", f"The same picture as the reference image. Only {what}: {words}. Everything else stays exactly the same as in the reference image. No text, no lettering.")
# The ladder led from the attic to the roof, and it must join the two rooms.
MENDED["scene_maple_after_v3"] = ("scene_maple_after_v2", "The same picture as the reference image. Only the ladder changes: the ladder and the man on it under the roof are gone, and the green wall is empty there. Instead one wooden ladder now stands in the kitchen at the far left, "
    "with its foot on the kitchen floor and its top leaning on the edge of the attic floor above. One grown worker in a green tunic and a red cap climbs on this ladder between the two rooms and carries one bright golden jar. The two workers in the attic, the four bakers, the "
    "loaves, the table, the glowing oven and the house stay exactly the same as in the reference image. No text, no lettering.")
for name, (before, _) in SCENES.items():
    add("scenes", f"scene_{name}_v{VERSION.get(name, 1)}", f"SUBJECT: {before}")

for name, subject in {
    "field": "one ancient tall pine stands alone in the middle of a wide green summer meadow under a blue sky.",
    "bank": "one ancient pine and one ancient white birch stand side by side on a pale stony hillside among grey rocks under a red evening sky.",
    "corner": "four ancient trees, pines and birches, stand close together on a windy heath above the sea. Their crowns lean to the right and leaves fly on the wind under a purple sky.",
}.items():
    add("book", f"wood_{name}_v1", f"SUBJECT: {subject} {EMPTY}", (1344, 768), 8)

# ---------- chapters two and three: the Thirsty Hill and the Dark Valley ----------
HILL = ("SUBJECT: a very wide quiet dry hill country. The upper half is open flat decorative sky in one even colour, warm ochre yellow, covered with a neat repeating pattern of small darker gold "
        "suns. Across the middle, small and far away, run steep bare sunny hillsides of pale stony soil with narrow old terrace walls, a few low grey thorn bushes and one tiny dry well. In front of "
        "them lies one broad level stony terrace of pale dusty soil, loose stones and thin tufts of grass. It fills the whole lower half from side to side, smooth and bare of trees.")
VALLEY = ("SUBJECT: a very wide quiet deep narrow valley in shade. The upper half is one flat pale milky grey green mist from side to side. In it stand, far away, only the faint flat shapes of many "
          "tall straight old trunks, hardly darker than the mist and without outlines. No tree stands near. In front lies one broad level valley floor of dark wet earth and moss. It fills the whole "
          "lower half from side to side, smooth, open and bare of trees.")
LATER_VERSION = {("hill", "winter"): 2, **{("valley", s): 3 for s in SEASONS}}
LATER = {
    "hill": (HILL, {
        "spring": "It is spring: thin fresh pale green grass and a few small white flowers stand between the stones.",
        "summer": "It is high summer: the grass is dry and straw yellow, the soil is cracked and everything is bright with sun.",
        "autumn": "It is autumn: the grass is russet and brown, and the thorn bushes are orange.",
        "winter": "It is winter: smooth white snow covers the whole terrace and the hills, only the larger stones and dark thorn bushes look out of it, with pale blue shadows."}),
    "valley": (VALLEY, {
        "spring": "It is spring: a few young pale green ferns and small white flowers stand along the far side of the floor.",
        "summer": "It is high summer: a few low deep green ferns stand along the far side of the floor.",
        "autumn": "It is autumn: a few low russet ferns stand along the far side of the floor, and many yellow fallen leaves lie on it.",
        "winter": "It is winter: smooth white snow covers the whole floor, with a few bent brown ferns along its far side and pale blue shadows."}),
}
for ground, (place, seasons) in LATER.items():
    for season, words in seasons.items():
        # Version 1 of the valley was full of near trunks and version 2 had a green sky: the planted trees were lost in both.
        add("later", f"glade_{ground}_{season}_v{LATER_VERSION.get((ground, season), 1)}", f"{place} {words} {EMPTY}", (1536, 640), 6, WIDE)
LAYERS = {
    "hill": "Below it lies a shallow layer of pale dusty yellow brown earth, full of small sharp stones and split by thin dry cracks. Under it broken yellow stone and gravel go down deep, and only at "
            "the very bottom runs one thin level band of dark damp earth with small blue water drops.",
    "valley": "Below it lies a deep layer of soft black leaf mould with rotting leaves and small white threads in it, and under it dark wet brown earth with a few round mossy stones goes down to the "
              "bottom.",
}
TURF = {"hill": "a thin strip of short thin yellow green grass", "valley": "a thin strip of dark green moss"}
for ground, layers in LAYERS.items():
    for season in ("summer", "winter"):
        turf = TURF[ground] if season == "summer" else "a thin strip of smooth white snow"
        add("later", f"earth_{ground}_{season}_v1",
            f"SUBJECT: the ground cut straight down and seen from the side, very wide. Along the very top runs {turf}, level from side to side. {layers} The layers are quiet and even.",
            (1536, 512), 6, WIDE)
for name, subject in {
    "hill": "two tall narrow dark green junipers and one rowan with feathery green leaves of many narrow leaflets and flat bunches of small red berries stand together on a steep dry stony hillside in bright sun under a golden yellow sky.",
    "valley": "in a deep shady valley one great old beech spreads its crown over two round hazel bushes, with ferns at their feet. The air is dim and blue green, and soft pale light falls from high above on the two hazels.",
}.items():
    add("later", f"wood_{name}_v2", f"SUBJECT: {subject} {EMPTY}", (1344, 768), 8)
# What the riddles of both chapters teach, one page each.
for name, subject in {
    "cover": f"the floor of a wood seen from the side with the earth cut away. A thick loose blanket of brown fallen leaves, small twigs and three brown mushrooms lies on top. Under it the soil is dark, black and damp, with small clear blue water drops and two plump earthworms in their tunnels. {EMPTY}",
    "deep": f"one green pine stands on a dry yellow hillside with the ground cut away below it. One single long strong root runs straight down from its trunk, through cracked pale rock, layer after layer, to a pool of deep blue water at the very bottom of the picture. {EMPTY}",
    "siege": f"two evergreen trees stand side by side on a dry red stony hill under a hard white sun. On the left a tall pine with dull grey green needles pressed flat and closed on its twigs. On the right a low wide juniper with open bright green branches and many small blue berries. {EMPTY}",
    "wax": f"one single big thick dark green holly leaf with spines along its edge fills the picture. Its skin shines like polished wax. Many round clear blue water drops stand on it like glass beads, and some roll off its edge and fall. Pale hot yellow sky. {EMPTY}",
    "nurse": "a dry stony mountain slope under a hot sun. One round low grey green sage bush grows on it, and out of the shade in the middle of the bush rises one small fresh green pine tree. A speckled brown thrush with one red berry in its beak sits on the bush. The scene is empty of people.",
    "storeys2": f"a deep wood seen from the side in four storeys. At the top the wide crowns of very tall trees, below them smaller trees, below them round hazel bushes, and on the ground ferns and bluebells. Many broad golden sunbeams strike the highest crowns, only few pass to the smaller trees, and one thin ray reaches the ferns. {EMPTY}",
    "sunshade": f"one single long beech twig runs from the top to the bottom of the picture. At the top, in bright golden sunlight, its leaves are small, thick and yellow green. At the bottom, in deep blue shade, its leaves are very broad, thin and dark green, spread flat side by side. {EMPTY}",
    "lean": f"five tall trees stand in a row at the edge of a dark steep forest slope. All their trunks curve and lean far out to the right, over an open bright golden valley, and all their leaves are on the sunny right side. {EMPTY}",
    "raise": "two tall old oaks with high round crowns and long bare trunks stand in a light wood. Sunlight falls in under their crowns on several low stumps of cut hazel with bundles of thin straight new shoots. A grown bearded man in a brown tunic kneels there and ties long hazel rods into a bundle.",
    "race": "on the left one slim airy young birch with white bark and light green leaves, through which the sun shines. On the right one broad dark dense beech with smooth grey bark. Between them lies bare brown sunny ground, and many small winged seeds blow over it on curling ribbons of wind. The scene is empty of people and animals.",
}.items():
    add("lessons", f"lesson_{name}_v1", "SUBJECT: " + subject, seeds=6)
for name, subject in {
    # what can be tried in the trial garden
    "try_narrow": "one round green leaf seen from very near fills the picture. In the middle of it are two small brown wooden window shutters side by side, half closed, with a narrow dark gap between them.",
    "try_cover": "a thick blanket of cut green boughs and brown fallen leaves lies spread over a bed of dark brown garden earth and hides most of it. The bare earth shows only at the front. Soft daylight.",
    "try_juniper": "one low wide old juniper with a thick twisted red brown trunk and dense blue green needles stands alone on a dry yellow stony hill.",
    "try_hazel": "one round hazel bush with many thin brown stems rising from one root and broad round green leaves stands in soft green shade at the foot of one huge old tree trunk.",
    "try_lean": "one young green pine stands in a dark wood. Its thin trunk bends in a long curve to the right, so that its crown stands in one bright golden sunbeam.",
    "try_fell": "the foot of one huge standing brown tree trunk with a deep wedge shaped notch of fresh pale wood chopped into its left side, like an open mouth. A long handled iron axe leans upright against the trunk beside the notch. Many pale wood chips lie on the grass, and golden light breaks in from above.",
    "try_raise": "one tall tree with a long clean bare trunk and a high green crown. Along the trunk are three round pale fresh cuts, and the sawn off green boughs lie on the grass at its foot. Golden light comes in under the crown.",
    "try_beech": "one broad beech with a smooth silver grey trunk and dense dark green leaves in many flat level layers, one above another, stands alone on a green hill.",
    # cards of the two chapters
    "purse": "a worn brown leather purse lies open on a grey stone, and small golden seeds spill out of it. Behind it stands the low arched wooden door of a small stone cell among trees.",
    "bell": "one bronze bell hangs in a small open stone bell cote on a gable, seen from near, against a deep blue and orange evening sky with one star.",
    "clearing": "two old mossy tree stumps stand in the tall grass and flowers of a round sunny forest clearing. Tall green trees stand all around it.",
    "bright": "a great round golden sun with long straight rays fills the whole cloudless sky above a wide dry yellow field with cracked earth.",
    "wet": "heavy grey clouds fill the sky, and long slanting lines of blue rain fall on a wide fresh green field with puddles.",
    "stock": "one thick old tree stump with moss and bark, and out of its side grows one strong straight new shoot with many large bright green leaves.",
    "soil": "two large wrinkled hands of an old gardener with brown sleeves, seen from near, scoop up a loose heap of black crumbly soil from the dark ground. Crumbs of soil fall between the fingers, and one pink earthworm hangs out of the heap.",
    "gifts": "one spring branch full of white and pink blossom. Two small parcels wrapped in plain linen and tied with red ribbon hang from it on threads.",
    "bark": "the middle part of one thick straight tree trunk, seen from very near. Its bark is as thin as paper and hangs off in many large torn curling sheets that flutter to the right, and pale bare wood shows under them. Small green leaves fly past on curling ribbons of wind. Grey sky.",
    "fellowship": "a green pine on the left and a white birch on the right stand side by side on the grass at the top. Below them the brown earth is cut away, and their many roots reach out to each other and twist together in the middle like clasped hands.",
    "hares": "five brown hares with long ears sit in a green meadow and nibble at small green leaves and shoots. A dark wood stands behind.",
}.items():
    add("cards", f"card_{name}_v{2 if name in ('try_fell', 'soil', 'bark') else 1}", f"SUBJECT: {subject}", CARD, 6)
for name, subject in {
    "slope": "three tall leafy trees stand side by side on a sunny yellow green hillside, with cool blue shade at their feet, under a golden sky. Three small white sheep graze very far away. The scene is empty of people.",
    "rock": f"three great old trees stand on bare cracked pale rock, and their thick roots run down over the rock and into its deep cracks. Warm red evening sky. {EMPTY}",
    "summer": f"four trees of four different kinds, one of them a low dark blue green juniper and one a rowan with red berries, stand together on a dry yellow hill in low golden evening light. On the hill behind them stands a small pale stone abbey with one large round window that shines bright blue. {EMPTY}",
    "roof": "inside a very old deep green wood. Two immense old trunks stand left and right, with one round hazel bush beneath each of them. A single brown deer stands far back between them. The scene is empty of people.",
    "cleft": f"a narrow deep gorge between two high dark rock walls. Four tall slim trees grow in it: the two on the left stand in deep blue shade, the two on the right stand in bright golden sunlight. {EMPTY}",
    "hollow": f"one gigantic old beech with a huge smooth grey trunk stands in the middle of a dark green forest hollow. Around it three slim young green trees grow in one round gap of bright golden light. {EMPTY}",
}.items():
    add("book", f"wood_{name}_v{2 if name == 'summer' else 1}", f"SUBJECT: {subject}", (1344, 768), 6)
# What the game lays into the picture of the wood, and two small signs. Cut out by colour, like the trees.
for name, words, size in (
    ("cover", "one long low level layer of fallen brown leaves, brown needles and short cut green fir twigs, seen straight from the side. It is a thin flat even strip, equally high everywhere, that runs "
              "from the far left to the far right", (1536, 384)),
    ("taproot", "one single long straight brown tree root that goes straight down from the top to the bottom. It is thick at the top, grows thinner and thinner and ends in a fine point, with only "
                "a few short thin side roots", (512, 1344)),
):
    add("things", f"thing_{name}_v1", f"SUBJECT: {words}. {ALONE}", size, 5, THING)
for name, words in {
    "air": "one small round white cloud with the calm face of an old bearded man, seen from the side, who blows three curling lines of wind out of his mouth to the right, like the wind on an old map",
    "shelter": "one small round parasol made of broad green leaves on a thin brown stick, that stands over one tiny green sprout with two leaves",
}.items():
    add("icons", f"icon_{name}_v1", f"{words}. {ALONE}", (1024, 1024), 6, ICON)
# The whole book on one page. The game draws the names, and shows each place in bare ink until it is reached.
MAP = ("A picture map for a storybook, in the manner of an old hand drawn estate map: crisp dark brown ink outlines filled with flat opaque gouache in natural colours, on plain cream vellum, clear "
       "simple shapes. No text, no lettering, no numbers, no compass, no frame.")
PLACES = ("one whole valley seen from high above like a bird. One blue river winds through the middle from the top to the bottom. Exactly eight separate places lie beside it, four on its left side "
          "and four on its right side, no two alike, each like a small island of land with wide plain empty cream vellum around it, joined only by thin dotted footpaths. On the left side, from the top "
          "down: a high snowy mountain ridge, a dry stony yellow hill with terraces, a patch of bare white sand dunes, a round sunny green glade with one tall pine in it. On the right side, from the "
          "top down: a great old forest of huge golden green trees, a meadow full of flowers, one walled garden whose single great flower bed has the clear shape of a pointed green leaf with a stalk "
          "and pale veins, a deep narrow ravine full of dark blue green trees.")
for shape, size in {"wide": (1344, 768), "tall": (896, 1344)}.items():
    add("later", f"map_{shape}_v3", f"SUBJECT: {PLACES} {EMPTY}", size, 10, MAP)

# ---------- chapters four and five: the Poor Sand and the High Frost ----------
SAND = ("SUBJECT: a very wide quiet sandy heath. The upper half is open flat decorative sky in one even colour, soft pale lilac grey, covered with a neat repeating pattern of small thin white curls of wind. "
        "Across the middle, small and far away, run low pale bare sand dunes with a few thin bent grasses, and one tiny village with a church. In front of them lies one broad level floor of pale "
        "cream coloured sand with thin tufts of dry grass. It fills the whole lower half from side to side, smooth and bare of trees.")
FROST = ("SUBJECT: a very wide quiet high mountain meadow. The upper half is open flat decorative sky in one even colour, clear cold turquoise blue, covered with a neat repeating pattern of small thin silver stars. "
         "Across the middle, small and far away, runs a long chain of steep grey mountains with white snowy peaks. In front of them lies one broad level alpine meadow with a few flat grey stones. It fills "
         "the whole lower half from side to side, smooth and bare of trees.")
HIGH = {
    "sand": (SAND, {
        "spring": "It is spring: thin fresh green grass and a few small yellow flowers stand on the sand.",
        "summer": "It is high summer: low purple heather flowers in small patches on the sand.",
        "autumn": "It is autumn: the tufts of grass are straw yellow and the heather is rust brown.",
        "winter": "It is winter: smooth white snow covers the whole floor and the dunes, with a few dry grasses that look out of it and pale blue shadows."}),
    "frost": (FROST, {
        "spring": "It is early spring: the meadow is pale green with many small white and violet crocuses, and a few last thin patches of snow lie on it.",
        "summer": "It is high summer: the meadow is fresh green with small blue and yellow alpine flowers.",
        "autumn": "It is late autumn: the meadow is russet and gold, and white hoar frost lies on the grass and the stones.",
        "winter": "It is deep winter: thick smooth white snow covers the whole meadow, only the tops of the largest stones look out, with pale blue shadows."}),
}
for ground, (place, seasons) in HIGH.items():
    for season, words in seasons.items():
        add("high", f"glade_{ground}_{season}_v1", f"{place} {words} {EMPTY}", (1536, 640), 6, WIDE)
HIGH_LAYERS = {
    "sand": ("a thin strip of short thin dry grass", "Below it lies one hand of pale grey soil, and right under it deep loose pale yellow sand in long gentle wavy lines, with a few small round white pebbles. Far down runs one thin "
             "rust brown line."),
    "frost": ("a thin strip of short green alpine grass", "Below it lies a layer of dark brown earth with many flat grey stones in it, and under it great blocks of grey mountain rock with narrow dark cracks go down to the bottom."),
}
for ground, (turf, layers) in HIGH_LAYERS.items():
    for season in ("summer", "winter"):
        words = layers if season == "summer" or ground == "sand" else layers.replace("dark brown earth", "hard frozen earth with thin white veins of ice")
        add("high", f"earth_{ground}_{season}_v1",
            f"SUBJECT: the ground cut straight down and seen from the side, very wide. Along the very top runs {turf if season == 'summer' else 'a thin strip of smooth white snow'}, level from side to side. {words} The layers are quiet and even.",
            (1536, 512), 6, WIDE)
for name, subject in {
    "sand": f"a wide bare heath of pale sand dunes under a pale lilac sky. In front stands one small group of young white birches and dark alders on a patch of green grass, and far behind lies a small village with a church tower. {EMPTY}",
    "frost": f"a high mountain ridge under a clear cold blue evening sky. Dark narrow spruces and golden yellow larches stand together on the first white snow, before steep white peaks. {EMPTY}",
    "raked": "three tall leafy trees stand on a sandy heath, and under them lies dark black rich earth with fallen leaves. In front of them stands a grown bearded man in a red hat with a wooden rake on his shoulder and looks down at the black earth in his open hand.",
    "drift": f"a long dense row of slim white aspens with small fluttering bright green leaves stands side by side on a pale sand dune. On the left the wind blows sand in curling lines against them, on the right behind them lies a quiet green meadow. {EMPTY}",
    "needles": f"four trees of different kinds, a dark pine, a white birch, a dark alder and a pale aspen, stand together. The ground below them is cut away, and fine white threads join all their roots. A ring of brown mushrooms stands on the grass. {EMPTY}",
    "meadow": f"four great trees with bright golden and red autumn leaves stand on a mountain meadow white with hoar frost, below snowy peaks, and many leaves lie on the ground. {EMPTY}",
    "saddle": f"five tall trees stand on a snowy mountain pass under a grey blue sky, two of them very narrow dark spruces like church spires. Snow slides from their steep branches. A small wooden bell tower stands far behind. {EMPTY}",
    "ridge": f"on a bare rocky mountain ridge high above the clouds stand one great dark spruce, one great golden larch and two other strong old trees, bent by the wind, in the first light of the morning sun. {EMPTY}",
}.items():
    add("high", f"wood_{name}_v1", f"SUBJECT: {subject}", (1344, 768), 6)
for name, subject in {
    "food": f"two large oak leaves side by side fill the picture. The left leaf is thin and pale yellow with weak veins. The right leaf is thick and deep bright green, and inside it many small round green grains lie close together. Below them a strip of black earth. {EMPTY}",
    "aspen": f"a whole hillside wood of many slim aspens with pale white green trunks and golden round leaves. The ground in front is cut away and shows that all the trunks rise from one single wide net of brown roots. {EMPTY}",
    "mull": f"two woods side by side with the earth cut away. On the left only dark spruces, and under them a very thick layer of dry brown needles on pale earth. On the right a dark spruce and a light green beech together, and under them only a thin layer of leaves on deep black earth with two earthworms. {EMPTY}",
    "purse": f"the earth cut away under two trees. On the left a tree with very many fine thin brown roots like hair. On the right a tree with few thick smooth roots, and from each of them a wide fan of fine white threads runs far out into the soil. {EMPTY}",
    "store": f"a leafless tree in early spring with its trunk and thick roots cut open. Inside the wood of trunk and roots lie many small round golden grains, packed close like corn in a barn, and thin golden streams rise from them to the first small green leaves at the tips. {EMPTY}",
    "spruce": f"one very tall narrow dark green spruce like a church spire stands in deep snow. A heap of white snow slides down from its steep hanging branches. Beside it a wide leafy round tree with a broken branch under heavy snow. {EMPTY}",
    "signs": f"one single brown twig with three buds runs through the picture from left to right. Over the first bud, on the left, falls snow at night under a moon. Over the second bud the sky is pale. The third bud, on the right, opens into small fresh green leaves under a golden sun. {EMPTY}",
    "buds": f"two trees stand side by side on a spring meadow with a few white frost spots. The left tree is already full of small fresh light green leaves, and a few of them hang brown and limp. The right tree is still bare, with fat closed brown buds. {EMPTY}",
}.items():
    add("lessons", f"lesson_{name}_v1", "SUBJECT: " + subject, seeds=6)
for name, subject in {
    # what can be tried in the trial garden
    "try_mould": "one wooden wheelbarrow heaped with black crumbly leaf mould and a few brown leaves stands on pale sand. A wooden spade leans on it, and black earth is already spread around the foot of a small tree.",
    "try_alder": "one young alder with round dark green leaves stands on a strip of grass. Below it the pale earth is cut away, and on its brown roots sit many small round orange red knobs in clusters like berries.",
    "try_threads": "the end of one brown root in dark earth, seen from very near. A dense net of very fine white threads grows out of it to all sides between small stones, and two small brown mushrooms stand on the grass above.",
    "try_scrub": "one bundle of clean bare washed brown roots hangs over a wooden tub of water. A stiff wooden brush and a heap of torn off fine white threads lie on the ground beside the tub.",
    "try_aspen": "three slim young aspens with smooth pale green white trunks and small round bright green leaves stand in a row on pale sand. The sand is cut away in front, and all three rise from one single long level brown root.",
    "try_seeds": "one open linen sack stands on a bare sand dune, and many small brown winged seeds blow out of it and away to the right on curling lines of wind.",
    "try_mix": "a thick layer of brown pine needles on the ground, seen from near. Many golden yellow birch leaves lie scattered over it, and black crumbly earth and one pink earthworm look out between them.",
    "try_rake": "one long wooden rake stands upright on bare pale swept earth beside a tall neat heap of brown pine needles. The ground around is completely bare.",
    "try_fine_roots": "a dense bundle of very many fine thin brown roots, as fine as hair, spreads downwards through dark earth and small stones and fills the whole picture.",
    "try_wages": "one round golden loaf lies on a brown root in dark earth. Many fine white threads reach for it from the right, and small golden grains lie in the threads.",
    "try_call": "one tree branch in autumn seen from near. Its leaves are golden yellow and let go one after another and float down. The brown twigs end in small closed fat buds. Pale cold sky.",
    "try_store": "a stone cellar vault between thick brown tree roots, stacked with full linen sacks of golden grain and clay jars of honey, lit by one small lantern.",
    "try_spruce": "one tall very narrow dark green spruce like a church spire stands alone in deep snow. Its short branches slope steeply down, and snow slides off them. Clear cold blue sky.",
    "try_cold": "one small bare young tree in a brown clay pot stands outside in the snow at night under a deep blue sky with a thin moon and many stars.",
    "try_fire": "one small bare young tree in a brown clay pot stands indoors on a stone floor close beside a big hearth with a roaring orange fire.",
    "try_larch": "one tall airy larch with bright golden yellow needles stands alone on a mountain meadow, and many golden needles drift down around it. Snowy peaks behind.",
    "try_early": "one twig with small fresh light green leaves fully open in bright low sun. Thin white snow still lies on the ground behind, and a pale moon stands in the sky.",
    "try_late": "one brown twig with fat tightly closed buds covered in shining scales, before a green spring meadow where all the other bushes are already in leaf.",
    # cards of the two chapters
    "thrifty_leaves": "one single small bright green leaf lies on the left pan of a golden balance scale, and one tiny pinch of black earth lies on the right pan. The scale is level.",
    "sweet_sap": "one twig with fresh green leaves, covered in glittering white hoar frost crystals. The leaves are whole and green, and one drop of golden syrup hangs from the cut end of the twig.",
    "reeve": "a wooden cart loaded high with fallen brown leaves stands on a sandy road. Its horse is unhitched and grazes, and three wooden rakes lie crossed on the ground in front of it.",
    "autumn": "a row of trees with golden yellow leaves on a calm hill in warm late sun. Fine white threads of spider silk drift through the still air.",
    "mushrooms": "the floor of a wood crowded with very many mushrooms of all shapes and sizes, brown, cream, orange and red, after rain.",
    "snow": "a small wooden hut buried in deep smooth white snow up to its roof under a starry blue night sky. One small window glows warm orange.",
}.items():
    add("cards", f"card_{name}_v1", f"SUBJECT: {subject}", CARD, 6)
for name, words in {
    "food": "one small round heap of black crumbly earth with one bright green leaf standing upright in the middle of it",
    "frost": "one single large six pointed snow crystal, pale blue and white, with a dark brown ink outline, simple and symmetrical",
}.items():
    add("icons", f"icon_{name}_v1", f"{words}. {ALONE}", (1024, 1024), 6, ICON)
add("things", "thing_needles_v1", f"SUBJECT: one long low level layer of dry brown pine needles, thick and matted, seen straight from the side. It is a flat even strip, equally high everywhere, that runs from the far left to the far right. {ALONE}", (1536, 384), 5, THING)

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


# ---------- chapter six: Inside the Leaf, in the abbey's garden ----------
GARDEN = ("SUBJECT: a very wide quiet abbey garden. The upper half is open flat decorative sky in one even colour, soft pale peach gold, covered with a neat repeating pattern of small thin green leaves. Across the middle, far away, "
          "runs one long low garden wall of pale stone from side to side with small round clipped bushes before it, and one small stone chapel stands behind it. In front lies one broad level garden lawn with a few narrow stone kerbs. "
          "It fills the whole lower half from side to side, smooth and bare of trees.")
for season, words in {
    "spring": "It is spring: the lawn is fresh light green with many small white daisies and blue violets.",
    "summer": "It is high summer: the lawn is deep green with low red roses, white lilies and purple sage in small neat patches along its far side.",
    "autumn": "It is autumn: the lawn is yellow green with fallen golden leaves on it, and the round bushes are russet.",
    "winter": "It is winter: smooth white snow covers the whole lawn, the wall and the round bushes, with pale blue shadows.",
}.items():
    add("leaf", f"glade_garden_{season}_v1", f"{GARDEN} {words} {EMPTY}", (1536, 640), 6, WIDE)
for season, turf in {"summer": "a thin strip of short fine green lawn", "winter": "a thin strip of smooth white snow"}.items():
    add("leaf", f"earth_garden_{season}_v1",
        f"SUBJECT: the ground cut straight down and seen from the side, very wide. Along the very top runs {turf}, level from side to side. Below it lies a deep even layer of fine dark crumbly garden soil with a few small red shards of "
        "old clay pots and pale snail shells in it, and under it warm reddish brown loam goes down to the bottom. The layers are quiet and even.", (1536, 512), 6, WIDE)
for name, subject in {
    "garden": f"a walled abbey garden seen from a little above on a clear morning. In its middle lies one great flower bed in the clear shape of a pointed green leaf with pale paths for its veins. Two trees stand beside it, and one low open wooden door leads in through the wall. {EMPTY}",
    # in the first picture whole trees stood in thin mist
    "mist": f"a walled abbey garden seen from a little above on an early morning, filled to the brim with thick white river mist, which lies in it like a level white lake from side to side. Out of the white look only the round leafy green tops of five trees, like small round islands, and behind them the top edge of one long old stone wall with a small roofed gate tower. Everything lower is hidden in plain soft white. A pale round sun hangs in a pale gold sky. {EMPTY}",
    "wall": f"five great leafy trees with deep green and red tinted crowns stand in a row before one high long dazzling white washed garden wall in fierce noon sunlight, with sharp dark blue shadows. {EMPTY}",
    "court": f"six great trees of different kinds stand around a square abbey courtyard with a stone well. The left half of the courtyard lies in soft white mist, the right half in bright golden sunlight. {EMPTY}",
}.items():
    add("leaf", f"wood_{name}_v{2 if name == 'mist' else 1}", f"SUBJECT: {subject}", (1344, 768), 6)
for name, subject in {
    # the old picture had yellow workers in the attic, and the golden helpers are another trade
    "workshops": "a tall narrow stone house cut open like a doll's house, with two rooms, one above the other. In the bright attic, under a glass roof, three grown bearded workers in green tunics hold up clear glass jars and fill them with "
                 "golden sunbeams. A ladder leads down to the dim kitchen, where three grown bearded bakers in white aprons stand at a table with golden loaves. Open glowing glass jars stand among the loaves.",
    # the first two pictures had long narrow leaves, and leaves with two tips
    "lime": f"two flat leaves side by side on a pale golden ground, well apart. Each leaf has the plain shape of a heart that stands on its head: two round lobes at the bottom, where one single thin stalk begins between them, and one pointed tip at the top. The edge is finely toothed, and pale veins spread like a fan. The left leaf is very large, thin and soft dark green, and light shines through it. The right leaf is small, thick and yellow green. {EMPTY}",
    "shield": f"one large green leaf stands upright in the middle, struck from above by many broad fierce golden sunbeams. Half of the beams go into the leaf. The other half bounce off golden veins in the leaf and fly away as soft curling red ribbons of warmth. {EMPTY}",
    "maple": f"the floor of a deep dark green wood. One small young maple with seven leaves like open hands stands there in the shade, and one single round fleck of bright golden sunlight has just fallen on its leaves. Everything else is dim blue green. {EMPTY}",
    "thrift": f"two leaves side by side on a pale blue ground. On the left one thin light green birch leaf, through which the light shines, with a few holes and a torn edge. On the right one thick dark green shiny holly leaf with spines. Below them lies a row of small round snail shells. {EMPTY}",
}.items():
    add("lessons", f"lesson_{name}_v{ {'workshops': 3, 'lime': 3}.get(name, 1)}", "SUBJECT: " + subject, seeds=6)
for name, subject in {
    "try_bakers": "a warm dim medieval kitchen seen from near. Four grown bearded bakers in white aprons stand side by side at one long table and shape round loaves, and two glass jars full of golden light stand open between them.",
    "try_green": "a bright attic under a glass roof seen from near. Five grown bearded workers in green tunics stand crowded shoulder to shoulder and all hold up clear glass jars to catch the golden sunlight.",
    "try_gold": "one grown woman in a shining golden yellow dress kneels on a wooden floor and gathers round sea green glass balls into a wide flat basket. A soft sunbeam falls on her.",
    "try_shield": "one grown woman in a shining golden yellow dress stands firm and holds up one big round polished golden shield with both hands. Fierce sunbeams from above strike it and bounce off.",
    "try_lime": "one tall lime tree with a high dense dome of broad heart shaped soft light green leaves stands alone on a meadow in soft white mist.",
    "try_maple": "one broad rounded maple with deep green leaves like open hands on red stalks stands alone on a green hill, half in bright sunlight and half in the blue shadow of a cloud.",
    "try_quick": "one long shelf in a small sunny shoemaker's workshop, seen from near. On the shelf stand five pairs of thin soft light green cloth shoes with open tops, flat soles and small ribbons, and three more pairs of the same shoes hang by their ribbons from a wooden rail above it. An open window beside them lets the sun in.",  # the first shoes became seed pods
    "try_tough": "one pair of plain medieval ankle shoes stands alone on a wooden bench, sewn by hand from thick soft dark brown leather like two pouches, with rounded toes, visible big stitches, one leather strap with a small horn button across each ankle, and thin flat leather soles that lie level on the wood.",  # the first boots had heels and deep modern soles
    # what the almanac may say in the garden
    "veil": "a quiet green garden with a few leafy trees early in the morning. Pale fog hangs low between the branches and over the grass in a few long blurred level streaks, soft as breath, which grow thinner at their ends and vanish into the air. A mild pale round sun shines through the haze.",  # the first veil was a cloth
    "helpers": "the front of a narrow house of green leaves with an open door. Two cheerful grown men with full brown beards and lined faces and with big cloth bundles on their backs, one in a green tunic and a green cap and one in a white apron and a white cap, are just stepping out of the garden in over the threshold.",  # the first ones looked too young
}.items():
    add("cards", f"card_{name}_v{2 if name in ('try_quick', 'helpers', 'try_tough', 'veil') else 1}", f"SUBJECT: {subject}", CARD, 6)
# The page on which the hands of a leaf are shared out: the house stands empty, and the game puts the hands in.
add("leaf", "leafhouse_v1", "SUBJECT: one very wide house cut open like a doll's house, seen straight from the front, with walls and roof made of one great green leaf. Its beams are pale green leaf veins. It has exactly two rooms, one above the "
    "other, each as wide as the whole picture, with one level wooden floor each. The upper room is a bright empty attic under a long glass roof, and broad soft golden sunbeams fall into it. The lower room is a dim warm empty kitchen of dark green with "
    f"one glowing brick oven at its far right end. Both rooms are completely empty: no furniture, no people. {EMPTY}", (1344, 768), 8, WIDE)
for name, words in {
    "hand_green": "one grown bearded worker in a green tunic, green hose and a green cap, standing upright, seen from the front, who holds up one clear glass jar full of golden light with both hands",
    "hand_white": "one grown bearded baker in a white apron, brown tunic and a white cap, standing upright, seen from the front, who holds one round golden loaf before him with both hands",
    "hand_gold": "one grown woman in a long shining golden yellow dress and a golden cap, standing upright, seen from the front, who holds one round polished golden shield before her with both hands",
    "jar": "one clear round glass jar with a cork, full of bright golden glowing light",
}.items():
    add("things", f"thing_{name}_v1", f"SUBJECT: {words}. {ALONE}", (832, 1152) if name != "jar" else (832, 832), 6, THING)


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
    with open(os.path.join(out, "edits_scenes.csv"), "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["name", "from", "prompt"])
        w.writerows((name, source, words) for name, (source, words) in MENDED.items())
    chosen = [x for x in ASSETS if not only or x["name"] in only]
    write("assets_next.csv", chosen)
    lock.update({x["name"]: digest(x) for x in ASSETS})
    json.dump(lock, open(lock_file, "w"), indent=1, sort_keys=True)
    n = sum(x["count"] for x in chosen)
    mp = sum(x["count"] * x["width"] * x["height"] for x in chosen) / 1e6
    print(f"{len(chosen)} assets, {n} images, {mp:.0f} megapixels, longest prompt {max(len(x['prompt']) for x in ASSETS)}")


if __name__ == "__main__":
    main()
