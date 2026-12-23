# Liber Seminum (working title)

The second forest game: an old wood grown from sealed seed packets, in the manner of Booster Pack Heroes and an illuminated manuscript. Its own Unity project (`6000.7.1f1`), beside Liber Silvae and separate from it. Once merged to main it is played at https://helpfulfool530.github.io/idle-game/packs/.

## How it plays

- **A year is one run**, about ten minutes, in four seasons. It starts with the First Pine on open ground. If the pine falls, the year ends early.
- **Leaves make sugar** every breath (4 seconds). In summer each leaf makes twice as much. In winter only pines and yews have leaves.
- **Sugar buys packets.** Sweep across a packet to break its seal. Every packet bought makes the next one dearer. One card in 25 is gilded and counts double.
- **Cards are planted by hand** on a page of three rows and seven columns. A second card of a kind grows a tree by one stage: seedling, sapling, tree, ancient. After that each card adds a bough.
- **Neighbours matter.** A grown tree has one more leaf for each different kind beside it. Alders feed the trees beside them. Birch, beech and alder lend sugar by the root, so fighting trees beside them strike harder. Tall trees shade short ones, which halves most and helps hazel, beech and yew. A tree with two others beside it is sheltered from the weather, which strikes once each season.
- **Creatures come out of both margins** and eat their way to the First Pine. Trees and the animals living in them drive them off. A boss closes each season and, the first time, opens the next kind of packet.
- **After the year** one Ancient tree (two, if the year was seen through) stays for ever and starts every later year full grown. The trunk's new rings buy lasting boons. Nine old trees, no more than two of a kind, are an old growth forest and the end of the book: about an hour.
- **Four roles**, each with a badge on the card, on the tree and in the Herbal: Attack (red, sword), Defense (blue, shield), Sugar (green, drop), Support (purple, cross). `Card.Role` works the role out from what the card does.
- **The Herbal** holds every card found, with one true thing about each, most of them about how leaves make sugar.
- No percentages anywhere: every boon is a whole number of leaves, cards, life or harm.
- **On a phone** the page stands upright: the glade on top, then what was pressed last, the hand, the packets and the buttons. A packet is opened with a press, and a carried card goes where a point just above the finger is.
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
| The upright pages for phones | `FieldPageTall.cs`, `BindTall` in the other two pages, and `Sheet` in `Quill.cs`, which chooses between wide and upright |
| Sounds (all made in code) | `Assets/Scripts/Game/Lute.cs` |
| Page, packets, card frames | `Tools/art/draw.js`, then `node Tools/art/render.js` (needs Playwright) |
| Paintings | `Tools/art/flux` |

`dotnet run --project Packs/Tools/check` plays whole games with a simple automatic player and reports how long each year takes and where it ends. Add `40 -v` for forty games and a diary of the first. `bosses` measures every boss fight, `tune [games] [rounds] write` searches for fair boss numbers and puts them into `Field.cs`, and `cards [games] [ids]` tells what each card is worth.

After changing a card or a price, run `Packs/Tools/local/balance.sh`: it does all three and the checks, and prints a short report. The three tables in `Field.cs` (`LifeTimes`, `BossLife`, `BossBite`) have one row for the very first year and one for each chapter of the book.

## Build and test

`Packs/Tools/local/build.sh serve` builds on a Linux PC with Unity Hub's Flatpak and serves the game at http://127.0.0.1:8766/. `Tools/local/play.mjs` in the main game can play it from a list of steps, and by touch with `PHONE=390x664`. Add `?speed=8` to run faster, and `&rings=60` to start at the trunk with rings to spend; both use a separate save. After adding files under `Assets`, run `python3 Packs/Tools/metas.py`.
