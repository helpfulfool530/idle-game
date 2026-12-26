#!/usr/bin/env python3
"""
What FLUX is asked to paint for the shop and the tackle box: one picture for each item, all on the same grey board in the same light.
Writes the list that batch.py of Dave's PC renders.

    goods_prompts.py <folder> [names]      writes <folder>/assets_next.csv, with all or only the named pictures

A changed text needs a new number at the end of its name, because a picture that exists is not painted again. goods.py makes the game's files.
Standard library only.
"""
import csv, os, sys

# Say what should be there. Words for what should not be there bring it.
PHOTO = ('A realistic close-up photograph for a tackle shop catalogue, seen from above at a slight angle. {} It lies on one weathered grey cedar board with fine grain that fills '
         'the whole background. Soft daylight falls from a window on the left, with a gentle shadow to the right. Sharp focus on the whole object, true colours, fine surface detail, '
         'unmarked plain surfaces, no text, no lettering, no logo, no border.')
FLAT = ('A realistic studio photograph, seen exactly from above. {} It lies on a flat, evenly lit, pure white background with a wide empty margin on all sides. Sharp focus, true '
        'colours, fine surface detail, no text, no lettering, no logo, no border.')
ROD = ('The handle section of one fishing rod lies diagonally across the picture, from the lower left corner to the upper right corner. {} The slim blank runs on through the upper '
       'right corner, with one round steel line guide bound to it by thread. The reel seat is empty and bare.')
REEL = ('One modern spinning fishing reel, complete, in side view: the foot on top, below it the body with one folding crank handle and a round knob, in front the rotor with its '
        'single wire bail arm around the open spool, which is filled with clear fishing line. {} The reel fills two thirds of the picture.')

GOODS = {
    # Three houses make the tackle, each with looks of its own, as in a real shop: Wrenfield is cork, green and brown lacquer and brass. Mizunara is light and exact,
    # with one colour as an accent, split handles and drilled metal. Coldiron is black and steel. The dearer the piece, the finer its materials.
    'rod_alder_v2': ROD.format('An old, well used float rod: a translucent honey-brown fibreglass blank with fine scratches, a full cork handle darkened by years of hands, a short straight reel seat of dark wood with two narrow, closely fitting bands of tarnished brass and nothing mounted on it, faded red thread.'),
    'rod_heron_v2': ROD.format('A slim, light float rod: a glossy moss green blank, a long slender full handle of clean pale cork, a short straight reel seat of pale wood with two narrow, closely fitting bands of satin brass and nothing mounted on it, thin gold thread.'),
    'rod_tamarack_v1': ROD.format('A fine match rod: a very slim, deep forest green lacquered carbon blank, a long full handle of the finest pale cork, a dark walnut reel seat with polished brass rings, golden orange thread under clear lacquer.'),
    'rod_dipper_v1': ROD.format('A feeder rod: a glossy dark brown blank, a long straight full cork handle with a black foam butt end, a black reel seat with a brass ring, gold thread.'),
    'rod_kestrel_v2': ROD.format('A short, light modern spinning rod: a slim satin graphite grey blank with one narrow russet red accent band, a split handle of pale cork in two short pieces with the bare blank between them, a slim black carbon reel seat with a thin red anodised ring, black thread.'),
    'rod_cutbank_v1': ROD.format('A sturdy modern spinning rod: a satin black carbon blank with narrow clay red accent bands, a split handle of black foam in two pieces with the bare blank between them, a black carbon reel seat with a thin red anodised ring, black thread.'),
    'rod_talon_v2': ROD.format('A costly modern spinning rod: a glossy black carbon blank with a visible diagonal weave, a split handle of dense black foam in two pieces with the bare blank between them, a black carbon reel seat with a thin amber gold anodised ring, thin amber thread, titanium grey guide.'),
    'rod_kodiak_v1': ROD.format('A strong, thick power float rod: a matt black carbon blank, a long slim handle of matt black foam with a cork grip in its upper part, a gunmetal reel seat, black thread with one thin copper band.'),
    'rod_basalt_v1': ROD.format('A heavy modern carp rod: a thick matt black carbon blank, a long, very slim handle covered in textured black shrink rubber, a matt black reel seat, a gunmetal grey butt cap, black thread, one large black line guide.'),
    'rod_obsidian_v1': ROD.format('A costly heavy carp rod: a thick mirror-gloss black carbon blank with a fine square weave, a long, very slim handle covered in textured black shrink rubber, a polished black steel reel seat, a polished stainless steel butt cap, black thread with one thin silver band, one large line guide.'),
    # reels
    'reel_pebble_v2': REEL.format('A small, cheap, old reel, all of dull mid-grey plastic with scuffs, its knob of plain black plastic. Nothing else lies on the board.'),
    'reel_millrace_v2': REEL.format('A small, simple, solid, traditional reel, its body and rotor satin dark green, its spool plain silver aluminium with a thin brass-coloured rim, its knob of brown wood. Nothing else lies on the board.'),
    'reel_kinglet_v1': REEL.format('A slim, light, modern reel with a satin pearl white body, a dark navy blue rotor, a silver spool with drilled holes and a thin orange anodised ring, and a flat dark knob.'),
    'reel_granite_v1': REEL.format('A large, strong carp reel, all matt black and gunmetal grey aluminium, with a wide, deep machined spool, a thick black bail arm and a big round black knob.'),
    'reel_glacier_v1': REEL.format('A very large, costly reel, machined from satin silver and pale ice-blue anodised aluminium, with a deep polished spool, rows of fine drilled holes in the spool rim and a big round black foam knob.'),
    # the three spools carry a printed size, which goods.py adds
    'spool_fine_v1': PHOTO.format('One small round flat plastic spool of very thin, crystal clear nylon fishing line, seen exactly from above so that it is a perfect circle in the middle of the picture. In its centre is a large, round, blank matt white paper label.').replace(' at a slight angle', ''),
    'spool_middle_v1': PHOTO.format('One round flat plastic spool of thin, pale green clear nylon fishing line, seen exactly from above so that it is a perfect circle in the middle of the picture. In its centre is a large, round, blank matt white paper label.').replace(' at a slight angle', ''),
    'spool_strong_v1': PHOTO.format('One large round flat plastic spool of thick, smoky brown clear nylon fishing line, seen exactly from above so that it is a perfect circle in the middle of the picture. In its centre is a large, round, blank matt white paper label.').replace(' at a slight angle', ''),
    # two hooks in nine sizes, laid on the empty board by goods.py
    'hook_fine_v2': FLAT.format('One single slender fishing hook of very thin black nickel wire, in the shape of a plain letter J: a long straight shank with a flattened spade end, a smooth, evenly round bend, and a short straight needle-sharp point with one tiny barb on its inner side. The shank stands upright on the left, the point is on the right.'),
    'hook_wide_v1': FLAT.format('One single strong fishing hook of thick matt black forged wire, with a short straight shank, a very wide round bend, a needle-sharp point that turns slightly inward, one small barb, and a round closed eye on the shank. The shank stands upright on the left, the point is on the right.'),
    'board_v1': 'A realistic photograph of one weathered grey cedar board with fine grain, seen exactly from above, filling the whole picture. Soft daylight falls from a window on the left. The board is bare and empty from edge to edge, sharp focus, true colours, no text, no lettering, no border.',
    # floats
    'float_reed_v1': PHOTO.format('One very slender fishing float, as thin as a straw: a straight dark olive green reed stem with a thin bright orange tip at the upper right and a fine wire eye at its lower end, lying diagonally across the picture.'),
    'float_quill_v2': PHOTO.format('One slim, straight fishing float: a thin smooth stem with a slender, spindle-shaped wooden body in its middle, varnished dark olive green, with a narrow black band and a bright orange tip at the upper right and a fine wire eye at its lower end, lying diagonally across the picture.'),
    'float_waggler_v1': PHOTO.format('One long waggler fishing float: a straight dark olive green stem with a slim, teardrop-shaped body in its lower part, a brass weight at its lower end, a narrow black band and a bright orange tip at the upper right, lying diagonally across the picture.'),
    'float_cork_v1': PHOTO.format('One stout old-fashioned fishing float with a round, egg-shaped body of natural brown cork on a thin wooden stem, a narrow black band and a bright orange tip at the upper right, lying diagonally across the picture.'),
    # baits
    'bait_RedWorm_v1': PHOTO.format('A small round open tin with dark crumbly garden soil and a dozen slim, glossy red compost worms curling on top.'),
    'bait_Nightcrawler_v2': PHOTO.format('An open round tin with dark crumbly soil and four very long, slender, glossy brown-pink earthworms, each with a paler smooth band near the head, softly looped over one another on top of the soil.'),
    'bait_Maggot_v1': PHOTO.format('A small round open plastic tub full of plump, clean, cream-white maggots, fishing bait, with a little pale sawdust between them.'),
    'bait_Corn_v1': PHOTO.format('A small open tin can full of shiny golden yellow sweet corn kernels, with a few kernels beside it.'),
    'bait_Bread_v1': PHOTO.format('A thick slice of fresh white bread with a golden brown crust, one corner torn off, and beside it three small balls of white crumb pressed between fingers.'),
    'bait_Cricket_v1': PHOTO.format('A small open wooden box with dry grass and seven live brown field crickets with long hind legs and long feelers.'),
    'bait_SalmonEgg_v1': PHOTO.format('A small open glass jar full of round, translucent, glossy orange-red salmon eggs, with a few eggs beside it, each with a light spot inside.'),
    'bait_Boilie_v1': PHOTO.format('A small open cloth bag spilling a dozen round, firm, matt reddish brown carp bait balls, all the size of a hazelnut.'),
    'feed_v1': PHOTO.format('Four large round balls of coarse brown groundbait, pressed by hand from bread crumb, crushed corn and seeds, in a shallow wooden bowl.'),
    # lures: the colours are those of Rigs.Lure
    'lure_spinner_v1': PHOTO.format('One small spinner fishing lure, lying lengthwise: a straight steel wire with an eye at one end, one oval silver metal blade, a small red glass bead, a slim brass body, and at the other end one treble hook dressed with a tuft of dark brown hair.'),
    'lure_spoon_v1': PHOTO.format('One fishing spoon lure, lying lengthwise: a curved, elongated oval plate of hammered polished copper with a cream-white stripe along its middle, a small steel ring at the narrow end and one treble hook on a steel ring at the broad end.'),
    'lure_plug_v1': PHOTO.format('One slim minnow-shaped hard plug fishing lure in side view: dark blue-green metallic back, silver flank and belly, a painted eye with a black pupil, a clear plastic diving lip under its chin, one treble hook under the belly and one treble hook at the tail.'),
    'lure_jig_v1': PHOTO.format('One jig fishing lure in side view: a round painted lead head in yellow-green with a painted eye, a single large upturned hook, and a soft, olive green rubber body with a curved paddle tail.'),
    'lure_midge_v2': PHOTO.format('One tiny jig fishing lure in side view: a small round lead head painted pinkish red with a painted eye, moulded straight onto the shank of a single small hook that turns up behind it, and a short fluffy tail of cream-white marabou feather tied to the shank right behind the head.'),
    'lure_popper_v1': PHOTO.format('One popper fishing lure in side view: a short, thick, cream-white wooden body that narrows to the tail, a cupped, hollow, dark red front face, a painted eye with a black pupil, one treble hook under the belly and one treble hook at the tail.'),
    # weights
    'sink_30_v1': PHOTO.format('One small open cage feeder for fishing: a slim cylinder of dark green wire mesh, filled with brown bread crumb, with a flat strip of dull grey lead along one side and a short steel wire with a swivel at the upper end.'),
    'sink_60_v2': PHOTO.format('One large, wide open cage feeder for fishing: a thick cylinder of dark green wire mesh, filled with brown bread crumb, with a broad, heavy band of dull grey lead around its middle and a short steel wire with a swivel at the upper end.'),
    'sink_90_v1': PHOTO.format('One heavy, smooth, pear-shaped fishing lead of dull dark grey metal, thick at its lower end, with a steel swivel at the narrow upper end.'),
    'pass_v1': PHOTO.format('One round token of worn brass, as large as a palm, with a mountain peak and one fir tree embossed on it, on a loop of dark brown leather cord.'),
    # the special case: what came to the shops later
    'rod_wisp_v1': ROD.format('A very fine, ultralight modern spinning rod: a hair-thin satin pearl grey blank with one narrow sky blue accent band, a very short, slim split handle of pale cork in two small pieces with the bare blank between them, a tiny skeleton carbon reel seat with a thin sky blue anodised ring, white thread, a very small guide.'),
    'reel_firefly_v1': REEL.format('A tiny, very light, costly modern reel: a satin champagne grey body, a slim black carbon rotor, a very shallow silver spool with many fine drilled holes and a thin sky blue anodised ring, and a small round cork knob.'),
    'kit_flies_v1': PHOTO.format('A small open wooden fly tying box with a little steel tying vise standing in it, a spool of olive thread, a brown speckled feather and a tuft of elk hair, and in front of it six small hand-tied fishing flies in a neat row on a strip of cork.'),
    'lure_nymph_v1': PHOTO.format('One small hand-tied nymph fishing fly in side view, very large in the picture: a slender olive brown body of dubbed fur ribbed with fine gold wire, a small copper bead at the head, a short tail of three brown fibres, tied on a single small dark hook.'),
    'lure_sedge_v1': PHOTO.format('One small hand-tied dry fishing fly in side view, very large in the picture: a tent-shaped wing of pale tan elk hair over a slim cinnamon body, a collar of fine brown hackle fibres, tied on a single small dark hook.'),
    'camp_v1': 'A realistic photograph for an outfitter\'s catalogue. A small off-white canvas wall tent with a short stovepipe stands on level grass beside a clear mountain tarn at first light. A thin line of smoke rises from the pipe, the flap is tied back and shows a camp bed with a grey wool blanket and the warm glow of a small iron stove. Granite boulders, a few low firs, a calm lake and a rock wall behind. Sharp focus, true colours, no people, no text, no lettering, no logo, no border.',
    'mule_v1': 'A realistic photograph for an outfitter\'s catalogue. One calm brown pack mule in side view, whole from ears to hooves, stands on a mountain trail. It carries a wooden pack saddle with two square canvas panniers and a rolled grey blanket on top, and wears a plain leather halter with a loose rope. Low firs and pale granite behind, soft morning light. Sharp focus, true colours, no people, no text, no lettering, no logo, no border.',
    'waders_v1': PHOTO.format('One pair of olive brown chest waders for fishing, folded once and laid out neatly with the shoulder straps and the belt showing, and beside them one pair of sturdy brown wading boots with laces and grey felt soles.'),
    'alarms_v1': PHOTO.format('Two electronic bite alarms for carp fishing, side by side: each a small matt black box with a shallow U-shaped rod rest on top, one round knob and one small round light in front, one light red and one light green, each on a short threaded steel post, and beside them two slim black bank sticks.'),
    'tube_v1': 'A realistic photograph for an outfitter\'s catalogue. One empty float tube for fishing, a small one-person inflatable boat of sage green and grey fabric with two fat round pontoons that meet in a point behind and are open in front, a padded seat with a high backrest between them and zip pockets on top of the pontoons, lies on short grass at the shore of a clear mountain tarn. A pair of black swim fins leans against it. Soft daylight, sharp focus, true colours, no people, no text, no lettering, no logo, no border.',
    # the river's goods. The pin is a drum without a bail, which FLUX does not know by name, so it is described as what it looks like.
    'rod_riffle_v1': ROD.format('A long river float rod: a slim satin olive brown blank, a very long, slender full handle of clean pale cork, a reel seat of two sliding rings of dull nickel silver on the bare cork, russet thread.'),
    'rod_meander_v1': ROD.format('A costly long river float rod: a slim blank in deep translucent burgundy lacquer, a very long, slender full handle of the finest pale cork with thin burl cork rings at both ends, two sliding rings of polished nickel silver on the cork, fine gold and burgundy thread under clear lacquer.'),
    'rod_tidewater_v1': ROD.format('A strong, costly modern salmon spinning rod: a thick glossy midnight blue carbon blank with a visible weave, a long split handle of dense black foam in two pieces with the bare blank between them, a black carbon reel seat with a copper coloured anodised ring, copper thread, one large titanium grey guide.'),
    'rod_anvil_v1': ROD.format('A short, very thick, heavy sturgeon rod: a matt charcoal grey blank as thick as a thumb, a long handle of rough black rubber, a massive machined gunmetal reel seat with two locking nuts, a wide aluminium butt cap with a cross-shaped slot, black thread with one broad dark red band, one large heavy double-footed line guide.'),
    'rod_anvil_v2': ROD.format('A short, very thick, heavy sturgeon rod: a matt charcoal grey blank as thick as a thumb, a long handle of smooth black rubber foam, a plain round dark grey metal reel seat with one wide knurled locking ring, a smooth wide aluminium butt cap, black thread with one broad dark red band, one large heavy double-footed line guide.'),
    'reel_millwheel_v1': PHOTO.format('One round centre-pin fishing reel, lying flat and seen from its front: a wide, shallow, open drum of polished aluminium, as large as a saucer, turning on a small brass hub, with six slim straight spokes like a cart wheel, two small dark wooden knobs near its rim, and pale green fishing line wound around its narrow edge. The drum fills two thirds of the picture.'),
    'reel_breaker_v1': REEL.format('A large, strong, costly modern salmon reel: a satin midnight blue aluminium body, a black rotor, a wide deep silver spool with a copper coloured anodised ring, a thick bail arm and a big round black knob.'),
    'reel_windlass_v1': REEL.format('A huge, massive, costly big game reel, all matt charcoal grey machined aluminium with visible steel screws, a very deep wide spool filled to the rim with thick dark green line, a very thick steel bail arm, a long crank and a large T-shaped black grip.'),
    'reel_windlass_v2': REEL.format('One single huge, heavy, costly big game spinning reel, all of matt charcoal grey metal, a very wide deep spool filled to the rim with thick dark green line, a thick steel bail arm, a long steel crank with one big black barrel-shaped grip.'),
    'reel_windlass_v3': REEL.format('A huge, massive, costly big game reel, all of matt charcoal grey machined aluminium with visible steel screws, one very wide deep spool, a thick steel bail arm, a long strong crank with one big black barrel-shaped grip.'),
    'spool_rope_v1': PHOTO.format('One large, thick, round flat plastic spool of very thick, dark green fishing line, seen exactly from above so that it is a perfect circle in the middle of the picture. In its centre is a large, round, blank matt white paper label.').replace(' at a slight angle', ''),
    'float_drift_v1': PHOTO.format('One river fishing float, lying diagonally across the picture: a smooth carrot-shaped balsa body, fat and round at the upper right and tapering evenly to a long thin point at the lower left, the thick end painted bright orange, the rest dark brown varnish, with a thin dark wire stem at its lower end.'),
    'float_steel_v1': PHOTO.format('One big, buoyant river fishing float, lying diagonally across the picture: a stout, long teardrop-shaped body, thick at the upper right and tapering to the lower left, the thick end fluorescent red with one narrow white band, the rest matt black, with a thick black stem and a small brass collar at its lower end.'),
    'bait_Roe_v1': PHOTO.format('A small open glass jar packed with cured salmon roe: a whole skein cut into thumb-sized clusters of glossy, deep red-orange eggs that hold together in their thin skin, dusted with a little fine white powder. Two such clusters lie on the board beside the jar.'),
    'bait_Shrimp_v1': PHOTO.format('A small shallow open wooden tray with damp sawdust and seven whole ghost shrimp for bait: soft, slender, pale pinkish orange burrowing shrimp as long as a finger, each with one claw larger than the other.'),
    'bait_Smelt_v1': PHOTO.format('Four whole small fresh smelt, bait fish as long as a hand, lying side by side on crushed ice in a shallow open tin tray: slender silver fish with a pale olive back, large eyes and a small forked tail.'),
    'lure_swing_v1': PHOTO.format('One large spinner fishing lure, lying lengthwise: a straight steel wire with an eye at one end, one broad oval blade of bright polished copper, three small red beads, a thick brass body, and at the other end one strong plain treble hook.'),
    'lure_flutter_v1': PHOTO.format('One heavy fishing spoon lure for salmon, lying lengthwise: a long, broad, S-curved oval plate of hammered brass, the half at its broad end painted glowing orange-red, a steel ring at the narrow end and one strong single hook on a steel ring at the broad end.'),
    'lure_kingplug_v1': PHOTO.format('One large salmon plug fishing lure in side view: a fat, banana-shaped hard body, mirror-bright chrome with a chartreuse green head and a painted eye with a black pupil, its front face cut off flat and slanted so that it digs into the water, a screw eye on top of the head, and two strong treble hooks hanging from short swivels under the belly.'),
    'sink_12_v1': PHOTO.format('Six small round split shot of dull grey lead, each as large as a pea and with a fine slit, pinched in an even row on one short straight piece of clear fishing line, and a small open round tin with more such shot beside it.'),
    'sink_180_v1': PHOTO.format('One heavy pyramid fishing sinker of dull dark grey lead: a four-sided pyramid with sharp edges and flat faces, lying on its side, with a thick brass wire loop in the middle of its square base.'),
    'staff_v1': PHOTO.format('One wading staff for river fishing, lying diagonally across the picture from the lower left to the upper right corner: a straight, knotty, oiled hazel stick with its bark on, a worn dark leather grip, a braided olive cord tied below the grip with a brass clip at its end, and a pointed iron tip at the lower end.'),
    'licence_v1': PHOTO.format('One stiff folded card of cream coloured paper with a dark green cloth spine, slightly worn at the corners, with an embossed picture of a leaping salmon over river waves on its front and one round red wax seal below it, on a loop of thin hemp cord.'),
}


def main():
    if len(sys.argv) < 2: sys.exit(__doc__)
    names = sys.argv[2:] or list(GOODS); rows = []
    for n in names:
        text = GOODS[n]; text = PHOTO.format(text) if n.startswith(('rod_', 'reel_')) else text
        if len(text) > 1500: sys.exit(f'{n}: {len(text)} letters, at most 1500')
        rows.append(dict(name=n, prompt=text, width=1152, height=768, seeds=''))
    os.makedirs(sys.argv[1], exist_ok=True); path = os.path.join(sys.argv[1], 'assets_next.csv')
    with open(path, 'w', newline='', encoding='utf-8') as f: w = csv.DictWriter(f, ['name', 'prompt', 'width', 'height', 'seeds']); w.writeheader(); w.writerows(rows)
    print(f'{path}: {len(rows)} pictures, the longest text has {max(len(r["prompt"]) for r in rows)} letters')


if __name__ == '__main__': main()
