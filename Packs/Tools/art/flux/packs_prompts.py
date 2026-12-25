#!/usr/bin/env python3
"""Every FLUX prompt for the packet game. Writes assets_<group>.csv, the lists that batch.py renders through ComfyUI.

    python3 packs_prompts.py ~/AI/workflows/liber_packs

batch.py skips pictures that exist, so give a changed prompt a new version number. The trees come from Liber Silvae's
set (Tools/art/flux/silvae_prompts.py in the main game). Standard library only.
"""
import csv, os, sys

FIGURE = ("A new, original small painted figure in the manner of a fifteenth century illuminated manuscript: flat opaque gouache, bold dark "
          "brown ink outline, fine hatching, a little burnished gold, very clear simple shape. No text, no lettering, no border, no frame. SUBJECT:")
GROUND = ("It is centered on a plain flat pale rose pink background that is the same colour everywhere, and fills about 75% of the picture.")
SIDE = "Seen exactly from the side, facing right. "
WIDE = ("A full bleed background painting for a storybook, late medieval Flemish in style: flat opaque gouache, crisp dark brown ink outlines, "
        "fine hatching, clear simple shapes. Land and sky fill the whole canvas and continue beyond it on all sides. No text, no lettering.")
ROWS = []


def add(group, name, prompt, size=(1008, 1008)):
    assert len(prompt) <= 1500 and size[0] % 16 == 0 and size[1] % 16 == 0, name
    ROWS.append((group, name, prompt, *size))


# ---------- the creatures of the margins ----------
for name, words in {
    "beast_caterpillar_v2": "one fat green caterpillar with yellow stripes, walking, with a plain green head, two small black eyes, angry eyebrows and a frowning mouth.",
    "beast_snail_v1": "one grey brown snail with a striped spiral shell, creeping.",
    "beast_hare_v1": "one brown hare in full leap, ears back, holding a small sword.",
    "beast_beetle_v1": "one shiny black beetle with large jaws, walking.",
    "beast_stag_v1": "one red deer stag with great antlers, head lowered, walking.",
    "beast_wolf_v1": "one lean pale blue grey wolf, running, teeth bared.",
    "boss_greatsnail_v1": "one enormous old snail whose spiral shell carries a small stone castle with two towers and red flags.",
    "boss_drake_v1": "one red dragon with bat wings and a curling tail, breathing a long orange flame.",
    "boss_hareking_v2": "one large brown hare standing upright on its hind legs, with a gold crown and a red cloak, blowing a curved brass hunting horn that it holds to its mouth with both front paws.",
    "boss_wyrm_v2": "one long pale blue serpent dragon without legs, covered in icicles, with a white beard, roaring with its mouth wide open.",
    # ---------- the birds and beasts that help ----------
    "card_tit_v1": "one small blue and yellow titmouse in flight, wings spread.",
    "card_hedgehog_v1": "one round brown hedgehog walking.",
    "card_owl_v1": "one tawny owl in flight, wings spread wide, claws forward.",
    "card_woodpecker_v1": "one black, white and red woodpecker clinging to a short piece of tree trunk.",
    "card_squirrel_v1": "one red squirrel running with an acorn in its mouth.",
    "thrush_v1": "one speckled brown thrush in flight, wings spread, with a red berry in its beak.",
}.items():
    add("figures", name, f"{FIGURE} {words} {SIDE}{GROUND}")

# ---------- the cards that the woods of the valley give ----------
for name, words in {
    "card_bees_v1": "three large striped golden honey bees flying close together above one pink wild rose. Seen from the side.",
    "card_heron_v1": "one tall grey heron standing still on one leg, neck folded, with a long yellow bill and a black plume. " + SIDE.strip(),
    "card_fox_v1": "one red fox leaping high with its front paws down to pounce, thick tail with a white tip. " + SIDE.strip(),
    "card_hart_v1": "one pure white deer stag walking proudly, head up, with great golden antlers and a gold crown around its neck like a collar. " + SIDE.strip(),
    "card_wind_v1": "one plump pale blue cloud with a sleeping human face, eyes closed and cheeks puffed, resting on its folded hands, with three small curls of breath. Seen from the front.",
    "card_greenman_v1": "one calm old man's face made wholly of green oak leaves, with a leaf beard, two acorns on his brow and leafy twigs growing from his mouth. Seen straight from the front.",
}.items():
    add("valley", name, f"{FIGURE} {words} {GROUND}")

# ---------- the great beasts that each wood of the valley has of its own ----------
for name, words in {
    "boss_pike_v2": "one enormous old green and gold striped pike, a slender freshwater fish with smooth scales, a flat rounded snout like a duck's bill, a wide open mouth with rows of sharp teeth, and red fins, wearing a small gold crown.",
    "boss_beaver_v1": "one enormous fat brown beaver standing upright on its hind legs, dressed as a medieval abbot in a white robe and a tall gold and white mitre, with long orange front teeth and a broad flat scaly tail, holding a golden crozier in its front paws.",
    "boss_cockatrice_v2": "one fierce cockatrice: the feathered head and neck of a rooster with a short sharp yellow beak, a tall red comb and red wattles, on a green scaly body with two green bat wings, two yellow bird legs and a long curling green serpent tail. Its round yellow eye stares wide.",
    "boss_giant_v2": "one huge heavy giant made wholly of round grey boulders, with a mossy green beard, two small glowing yellow eyes and a small green birch growing from his shoulder, walking with both arms hanging down, one great stone fist in front of him.",
    "boss_salamander_v1": "one enormous black salamander with bright yellow spots, a long low body and a thick tail, walking on four short legs, with orange and red flames burning all along its back.",
    "boss_phoenix_v2": "one great phoenix, a large eagle covered from head to foot in burning red, orange and gold feathers, a crest of red feathers and a small gold crown on its scarlet head, both wings raised high, and a long trailing tail of flames, striding forward.",
    "boss_toadking_v1": "one enormous fat warty olive green toad sitting ready to leap, wearing a gold crown and a short purple cloak, with a shining blue jewel in the middle of its forehead and golden eyes.",
    "boss_nightmare_v1": "one tall gaunt black horse, galloping, with glowing pale yellow eyes, a long ragged mane and tail that turn into dark blue smoke, and tiny gold stars scattered over its black coat.",
    "boss_siren_v1": "one siren of the sea, a bird the size of a person with the calm face and long golden hair of a woman, a body of blue green feathers, two folded wings and a curling fish tail, her mouth open in song, playing a small golden harp.",
    "boss_griffin_v2": "one powerful griffin with the white head, hooked yellow beak and grey wings of a sea eagle and the tawny body and tail of a lion, both wings raised high and beating, striding forward.",
    "boss_boar_v1": "one enormous dark brown wild boar with long curved white tusks and a high bristling mane, head lowered, charging, wearing a broad red collar with gold studs and a torn golden chain.",
    "boss_unicorn_v1": "one great white unicorn, rearing on its hind legs, with a long spiral golden horn, a curled white mane, a small beard, cloven golden hooves and a blue collar with gold studs. A thin dark brown ink outline runs around the whole animal.",
    "boss_ibex_v1": "one enormous grey mountain ibex with two very long ridged horns curving back over its shoulders, a long shaggy beard and snow on its back, in full leap with its front legs folded.",
    "boss_winterking_v1": "one tall old king of ice, walking, with a long beard of white icicles, a high silver crown of sharp icicles, pale blue skin and a wide dark blue cloak edged with white fur, holding up a long silver sceptre tipped with a snowflake.",
    "boss_sevenheads_v3": "one enormous red dragon from an old manuscript of the Apocalypse, with a heavy scaly red body, four thick clawed legs and one tail. In front it has one large horned head with a gold crown. Behind that head, six more long scaly necks rise from its back like an open fan, each with a small horned dragon head, a gold crown and an open mouth.",
}.items():
    add("bosses", name, f"{FIGURE} {words} {SIDE}{GROUND}")

TREE = ("A new, original painted tree for a storybook, in the manner of a fifteenth century illuminated manuscript: flat opaque gouache in "
        "natural colours, crisp dark brown ink outlines, leaves painted in clear separate clusters, simple shapes. No text, no lettering.")
for kind, ages in {
    "juniper": ("a very young juniper, one thin brown stem with short upright shoots of prickly blue green needles",
                "a young juniper, a slender upright column of prickly blue green needles on a short brown trunk",
                "a tall juniper, a dense flame shaped column of prickly blue green needles with many small round dark blue berries, on a short twisted reddish brown trunk",
                "an ancient juniper with a thick, twisted, leaning, stringy red brown trunk, partly bare silver wood, and a ragged windswept crown of blue green needles with small dark blue berries"),
    "holly": ("a very young holly, one thin green stem with about ten glossy dark green spiny leaves",
              "a young holly, a neat narrow cone of glossy dark green spiny leaves on a smooth grey trunk",
              "a tall holly with a smooth pale grey trunk and a dense pointed crown of glossy dark green spiny leaves with many small clusters of bright red berries",
              "an ancient holly with a very thick smooth grey trunk of several fused stems, bulging at the foot, and a broad heavy crown of glossy dark green leaves with many clusters of bright red berries"),
}.items():
    for age, words in enumerate(ages):
        add("valley", f"tree_{kind}_{age}_v1", f"{TREE} SUBJECT: {words}. It is one whole living tree seen straight from the front, upright and "
            "alone, centered on a plain flat pale rose pink background that is the same colour everywhere. The foot of its trunk stands at the bottom centre "
            "of the picture with a few short root tops. Its whole crown is inside the picture with open space around it.", (1152, 1152) if age > 1 else (896, 1152))

# ---------- each wood of the valley has a glade of its own, in four seasons ----------
SKY = {"spring": "a pale clear blue sky with small curled white clouds", "summer": "a deep warm blue sky", "autumn": "a pale golden evening sky with long thin clouds", "winter": "a pale pearl grey sky"}
LANDS = {  # what lies far off, what the ground is made of, and how it looks in each season
    "stream": ("a low far line of willows and reeds", "one broad open flat water meadow, and along the whole bottom edge of the picture runs a broad shallow clear blue stream from side to side, filling the lowest fifth",
               ("fresh bright green grass with small yellow marsh flowers", "deep lush green grass with a few white flowers", "olive green and ochre grass with fallen yellow leaves", "the whole meadow lies under deep smooth white snow, the willows are bare and white with frost, and the stream is dark blue between edges of ice")),
    "hill": ("a low far line of bare grey rocky hills", "one broad open gently sloping hillside of thin turf between large flat slabs of pale grey stone level with the ground",
             ("thin fresh green turf with tiny pink flowers", "dry yellow green turf", "brown and russet turf", "thin white snow with grey stone showing through")),
    "heath": ("a low far line of dark pines and distant thin smoke", "one broad open flat heath, evenly lit, with low heather close to the ground and a few patches of black ash",
              ("brown heather with fresh green tips", "purple heather in full bloom and dry golden grass", "rust red heather and dry pale grass", "the whole heath lies under deep smooth white snow, with only a few dark brown heather tips showing, and the pines are heavy with snow")),
    "dell": ("a line of tall dark tree trunks and steep dark wooded slopes, with one shaft of pale light falling from the sky", "one hollow of dim shaded ground covered in soft moss, dark blue green and quiet, a little lighter in the upper part and darker towards the bottom",
             ("deep green moss with small white flowers", "dark green moss and low ferns", "dark brown fallen leaves over moss", "the whole hollow lies under deep smooth pale blue snow in shade, and the trees are bare")),
    "cliff": ("the wide blue sea with rows of small curled white waves, ending at the edge of a white chalk cliff", "one broad open flat cliff top of short wind combed turf",
              ("fresh green turf with small pink thrift flowers", "sunny yellow green turf", "ochre turf", "thin white snow over short grass, with the grey sea behind")),
    "park": ("a long old grey stone wall with one arched gate, and rounded green trees behind it", "one broad open smooth level lawn",
             ("bright green mown grass with daisies", "deep even green grass", "green gold grass with scattered orange leaves", "smooth white snow, with snow on top of the wall")),
    "pass": ("a high jagged line of blue mountains with snowy peaks", "one broad open alpine meadow between the mountains",
             ("short pale green grass with patches of melting snow and small blue flowers", "green alpine grass with small yellow flowers", "red and ochre alpine grass", "deep smooth white snow with blue shadows")),
    "heart": ("a far line of enormous ancient trees with thick mossy trunks and golden light between them", "one broad open ancient forest floor, soft and even",
              ("bright green moss with a haze of bluebells", "rich green moss with small spots of golden sunlight", "a deep carpet of golden and copper leaves", "soft white snow in golden light")),
}
for wood, (far, ground, turf) in LANDS.items():
    for i, season in enumerate(SKY):
        add("lands", f"glade_{wood}_{season}_v{2 if season == 'winter' and wood in ('stream', 'heath', 'dell') else 1}",
            f"{WIDE} SUBJECT: a wide empty place in the open country seen from a little above. The top quarter of the picture is {SKY[season]} over {far}. "
            f"The lower three quarters are {ground}: {turf[i]}. It is evenly lit, flat and quiet, with nothing tall standing on it: no trees, no bushes and no path in "
            "the lower three quarters. The scene is empty of people and animals.", (1520, 816))

MAP = ("a painted bird's eye map of one green valley, seen from high above, as in an old atlas. A blue river winds from high snowy mountains at the top down to the "
       "lower left corner. The sea with small curled waves and a white cliff fills the upper right corner. There are pale green meadows, brown heath on the right, a bare "
       "stony hill, a dark narrow hollow on the left, a long old stone wall around a green park, and a few tiny round woods. Soft pale colours, open and quiet, with much "
       "empty meadow. The scene is empty of people, houses and animals.")
add("map", "valleytall_v1", f"{WIDE} SUBJECT: {MAP}", (1008, 1008))
add("map", "valley_v1", f"{WIDE} SUBJECT: {MAP}", (1520, 816))


def main():
    home = os.path.expanduser(sys.argv[1] if len(sys.argv) > 1 else ".")
    for group in dict.fromkeys(r[0] for r in ROWS):
        with open(os.path.join(home, f"assets_{group}.csv"), "w", newline="", encoding="utf-8") as f:
            w = csv.writer(f)
            w.writerow(["name", "prompt", "width", "height", "seeds"])
            w.writerows([*r[1:], ""] for r in ROWS if r[0] == group)
    print(len(ROWS), "pictures")


if __name__ == "__main__":
    main()
