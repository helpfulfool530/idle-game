# Liber Seminum (working title)

The second forest game: an old wood grown from sealed seed packets, in the manner of Booster Pack Heroes and an illuminated manuscript. Its own Unity project (`6000.7.1f1`), beside Liber Silvae and separate from it.

## How it plays

- **A year is one run**, about ten minutes, in four seasons. It starts with the First Pine on open ground. If the pine falls, the year ends early.
- **Leaves make sugar** every breath (4 seconds). In summer each leaf makes twice as much. In winter only pines and yews have leaves.
- **Sugar buys packets.** Sweep across a packet to break its seal. Every packet bought makes the next one dearer. One card in 25 is gilded and counts double.
- **Cards are planted by hand** on a page of three rows and seven columns. A second card of a kind grows a tree by one stage: seedling, sapling, tree, ancient. After that each card adds a bough.
- **Neighbours matter.** A grown tree has one more leaf for each different kind beside it. Alders feed the trees beside them. Tall trees shade short ones, which halves most and helps hazel, beech and yew. A tree with two others beside it is sheltered from the weather, which strikes once each season.
- **Creatures come out of both margins** and eat their way to the First Pine. Trees and the animals living in them drive them off. A boss closes each season and, the first time, opens the next kind of packet.
- **After the year** one Ancient tree (two, if the year was seen through) stays for ever and starts every later year full grown. The trunk's new rings buy lasting boons. Nine old trees, no more than two of a kind, are an old growth forest and the end of the book: about an hour.
- **The Herbal** holds every card found, with one true thing about each, most of them about how leaves make sugar.
- No percentages anywhere: every boon is a whole number of leaves, cards, life or harm.
- **The novice** can plant for you, or do everything.

## Changing it

| To change | Look in |
|---|---|
| Cards, packets, their words and numbers | `Assets/Scripts/Core/Card.cs` |
| Creatures | `Assets/Scripts/Core/Beast.cs` |
| Lasting boons | `Assets/Scripts/Core/Boons.cs` |
| The rules of a year: light, shade, prices, waves, how hard each season is | `Assets/Scripts/Core/Field.cs` |
| What carries over between years | `Assets/Scripts/Core/Chronicle.cs` |
| The pages | `Assets/Scripts/Game/FieldPage.cs`, `RingsPage.cs`, `HerbalPage.cs` |
| Sounds (all made in code) | `Assets/Scripts/Game/Lute.cs` |
| Page, packets, card frames | `Tools/art/draw.js`, then `node Tools/art/render.js` (needs Playwright) |
| Paintings | `Tools/art/flux` |

`dotnet run --project Packs/Tools/check` plays whole games with a simple automatic player and reports how long each year takes and where it ends. Add `40 -v` for forty games and a diary of the first.

## Build and test

`Packs/Tools/local/build.sh serve` builds on a Linux PC with Unity Hub's Flatpak and serves the game at http://127.0.0.1:8766/. `Tools/local/play.mjs` in the main game can play it from a list of steps. Add `?speed=8` to run faster, and `&rings=60` to start at the trunk with rings to spend; both use a separate save. After adding files under `Assets`, run `python3 Packs/Tools/metas.py`.
