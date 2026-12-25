# The player's arms: where they come from, and how they are built

`arms.sh` builds them. It needs the bones and muscles first: `python3 Tools/art/fetch.py bodyparts3d`.

## Sources

| What | From | Licence |
| --- | --- | --- |
| Bones, muscles and skin of a man's right arm | BodyParts3D 4.0, © The Database Center for Life Science licensed under CC Attribution 4.0 International, [page](https://dbarchive.biosciencedbc.jp/en/bodyparts3d/download.html) | CC BY 4.0. Changed here: scaled by 1.07 to a man of middle height, the thumb set into the middle of its flesh. `ids.py` names the files |
| The net of the hand's skin (how its faces hang together) | MakeHuman's body, by way of `Tools/art/person.py` | CC0 |
| Lengths of the bones of the hand, to check against | Buryanov and Kotiuk, Proportions of Hand Segments, Int. J. Morphol. 28(3), 755-758, 2010: X-rays of 66 adults, [table I](https://www.scielo.cl/pdf/ijmorphol/v28n3/art15.pdf) | numbers only |
| Girths and lengths of the whole arm | ANSUR II, 50th percentile of the men | public domain, numbers only |
| Plates to compare with | Gray's Anatomy, 1918, figures 219, 220, 414, 418 and 427 | public domain, only looked at |

Skin, veins, creases, nails and hair are painted by `paint.py`; no photograph is in them.

## The way from bone to skin

1. `joints.py`, `joints2.py`, `rig.py`: where each joint turns, found on the joint faces of the bones, and what it may do: 26 turns, among them the radius around a still ulna and the give of the ring and little finger's metacarpals. The last joint of a finger follows the middle one.
2. `template.py`, `fit5.py` to `fit8.py`, `forearm.py`, `relief.py`: the skin at its depth over bones, muscles and tendons. `cover.py` keeps it off the bones.
3. `tets.py`, `flesh.py`: the flesh as 304,000 tetrahedra that keep their volume. `weights.py`: how much each place of the skin follows each bone.
4. `holds.py`, `things.py`: how the hand lies on the rod, the rod's end, the reel's knob and the oar. Fish are held by the game itself (`Core/ArmsFish`), finger by finger, because each is another one.
5. `shapes.py`, `mendshapes.py`, `tense.py`: what the skin does when a joint bends, when it presses on something, and when the forearm pulls.
6. `unwrap.py`, `paint.py`, `sleeve.py`, `export.py`: the picture of the skin, the rolled sleeve, and the files of the game.

`xray.py` draws skin, muscles and bones side by side. `dotnet run --project Tools/check -c Release hands` fails when a bone is not as long as it should be, a joint leaves its range, a bone comes within 1 mm of the skin's outside, a bend loses more than 5 % of its volume, or a hand goes into what it holds or hovers over it.
