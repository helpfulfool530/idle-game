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

# ---------- the glade, in four seasons ----------
# Trees and creatures stand in front of it, on three rows from the horizon down, so it has to be quiet and open.
SEASONS = {
    "spring": ("a pale clear blue sky with small curled white clouds", "fresh bright green grass with scattered tiny white and yellow flowers", "hazy pale green woods"),
    "summer": ("a deep warm blue sky", "deep rich green grass with a few tiny red poppies", "dark green woods and one strip of golden wheat"),
    "autumn": ("a pale golden evening sky with long thin clouds", "ochre and olive green grass with scattered fallen orange leaves", "woods of russet, amber and brown"),
    "winter": ("a pale pearl grey sky", "smooth white snow with pale blue shadows and a few dry grass tips", "bare grey woods under snow"),
}
for season, (sky, grass, woods) in SEASONS.items():
    add("glades", f"glade_{season}_v1",
        f"{WIDE} SUBJECT: a wide empty forest clearing seen from a little above. The top quarter of the picture is {sky} over a low far line of {woods}. "
        f"The lower three quarters are one broad open gently sloping meadow of {grass}, evenly lit, flat and quiet, with nothing standing on it: no trees, no bushes, no "
        "rocks, no path, no stream in the meadow. The scene is empty of people and animals.", (1520, 816))

add("book", "cover_v1", f"{WIDE} SUBJECT: one closed folded parchment letter tied with a thin green cord and closed with one great round red wax seal, stamped with a "
    "tree, lying on dark forest moss among pine cones, acorns, a snail and small green seedlings. Seen from above.", (1520, 816))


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
