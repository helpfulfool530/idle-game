# Where the new scenery comes from

Models and textures downloaded ready-made are in `assets.json` (all CC0). This page is about what the scripts here make.

## The mountains

`mountains.py` reads true heights of the land around Baker Lake in the North Cascades of Washington, with Mount Baker as the snowy peak. In this place the tiles hold data of the United States 3DEP (formerly NED), courtesy of the U.S. Geological Survey, which is in the public domain. They were downloaded from the open data set [Terrain Tiles](https://registry.opendata.aws/terrain-tiles/) on Amazon Web Services; its [list of sources](https://github.com/tilezen/joerd/blob/master/docs/attribution.md) names them all.

The land is turned by 82 degrees, so that the peak stands beyond the dock. `Lake.Valley` lowers the hills near the lake on that side, or they would hide it. Forest, meadow, rock and snow are painted by height, slope and noise. No map or satellite picture is used.

## Pictures that FLUX made

Made on our own computer with FLUX from words only, without a reference picture, and then cut out by the scripts.

| Files in `Assets/Resources/Art` | What | Script |
|---|---|---|
| `trees`, `trees_places` | Conifers for the far shore: Douglas fir, western red cedar, western hemlock | `trees.py` |
| `shrubs`, `shrubs_places` | Sword fern, salal and other low plants of the shore | `trees.py` |
| `boards`, `boards_normal` | 16 weathered boards for the dock, the hut and the rails | `boards.py` |

## Made by a script alone

| Files | What | Script |
|---|---|---|
| `clouds` | Heights and thickness of the clouds, out of noise | `clouds.py` |
| Sleeves of the player, driftwood, fallen trunks, shore stones' places | Built when the game starts, by `Person.cs` and `Grow.cs` | none |

The clothes and hair of the anglers come from MakeHuman (CC0); `person.json` names each file, and which of them are recoloured.
