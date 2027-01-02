# Liber Seminum (working title)

The second forest game: an old wood grown from sealed seed packets, in the manner of Booster Pack Heroes and an illuminated manuscript. Its own Unity project (`6000.7.1f1`), beside Liber Silvae and separate from it. Once merged to main it is played at https://helpfulfool530.github.io/idle-game/packs/.

## The shape of the whole book

About 10 to 14 hours, by simulation, at the common pace (`>`). `>>` shortens it.

| Loop | How long | What it gives |
|---|---|---|
| A breath | 4 seconds | Sugar from every leaf |
| A season | about 2¾ minutes, and a great beast | Prices fall back by half, so there is something to buy again |
| A year | about 11 minutes, four great beasts | Growth rings, one or two old trees, perhaps the abbot's wish |
| A wood | 40 minutes for the first, 1 to 1½ hours for the others, five to seven years | One boon kept for ever, a new card for the packets, the next woods on the map |
| The book | nine woods | The whole valley grown |

- **Nine woods lie in a valley.** Each is grown from its own First Pine, with its own trunk of boons and its own old trees, and each has one rule that changes what is worth planting where: a wet front row, thin soil, a summer fire, shade, storms, stags, a long winter. The Clearing comes first and has no rule. After it there are two woods to choose from until seven are done. The Old Heart comes last and takes two rules a year.
- **The last year.** When enough old trees stand (five in the Clearing, nine in the last woods), one last year with stronger beasts finishes the wood.
- **What is taken along:** one boon from every finished wood, all cards found, and all notes.
- **The abbot's wishes.** Before each year three small tasks are offered. The one chosen pays extra rings.
- **Notes.** Every card has two more notes in the Herbal, 52 in all. They are written by using the card, and each one makes it a little better for ever.
- **Eight cards** are found only by finishing woods, one after each of the first eight.
- **A save from before the valley** goes on as the Clearing, with nothing lost.

## How it plays

- **A year is one run**, about eleven minutes, in four seasons. It starts with the First Pine on open ground. If the pine falls, the year ends early.
- **Leaves make sugar** every breath (4 seconds). In summer each leaf makes twice as much. In winter only pines, yews, junipers and hollies have leaves. The other trees call theirs home when autumn ends, 50 sugar for each, and live on that store a little with every breath until the great beast of winter is beaten (`Field.FromStore`).
- **Sugar buys packets.** Sweep across a packet to break its seal, or press it to open all that wait, one after another as the hand has room, until a new card turns up. After three packets of a kind with nothing new in them, the next holds a card never found before, while there is one. Every packet bought makes the next one much dearer, and half of that is forgotten when a season ends. So sugar does not heap up, and which packet to buy is a choice all year long (`Field.Price`, `Field.Dearer`; prices climb more slowly until the first year of the book is won). A card on the compost gives a part of a breath of sugar, never a part of its price. One card in 25 is gilded and counts double.
- **Cards are planted by hand** on a page of three rows and seven columns. A second card of a kind grows a tree by one stage: seedling, sapling, tree, ancient. After that each card adds a bough, which is worth half of what the Ancient tree has. A second press on a card sends it to the best tree of its own kind (`FieldPage.Own`), and a novice can do only that, so that the player is left with the choices: where a new kind goes, and what makes way.
- **Neighbours matter.** A grown tree has one more leaf for each different kind beside it. Alders feed the trees beside them. Birch, beech and alder lend sugar by the root, so fighting trees beside them strike harder. Tall trees shade short ones, which halves most and helps hazel, beech and yew. Squirrels and grown beeches sow seeds: these fill empty places and bring trees on, but only up to three boughs, so that one squirrel cannot grow a wood alone. A tree with two others beside it is sheltered from the weather, which strikes once each season.
- **Creatures come out of both margins** and eat their way to the First Pine. Trees and the animals living in them drive them off. A boss closes each season and, the first time, opens the next kind of packet. The great beasts that close summer and winter belong to the wood: two for each of the seven woods after the Clearing, each with a trick that turns that wood's own nature against the player (`Trick`, `Field.Special`). The Old Heart borrows two from the woods it takes after and ends with a beast of its own (`BeastKind.Closing`). A boss is announced when its season begins, with two cards the player knows that are good against it (`BeastKind.Answers`). After a lost year the closing page says what broke through and where (`Field.WhyLost`), and the creatures of the next come weaker, again for each year lost in a row, until one is won (`Field.Mercy`). So no wood can be a wall.
- **After the year** one Ancient tree (two, if the year was seen through) stays for ever and starts every later year full grown. The trunk's new rings buy lasting boons. A wood is grown when enough old trees stand, no more than two of a kind, and its last year is seen through.
- **Four roles**, each with a badge on the card, on the tree and in the Herbal: Attack (red, sword), Defense (blue, shield), Sugar (green, drop), Support (purple, cross). `Card.Role` works the role out from what the card does.
- **The Herbal** holds every card found, with one true thing about each, most of them about how leaves make sugar.
- No percentages anywhere: every boon is a whole number of leaves, cards, life or harm.
- **On a phone** the page stands upright: the glade on top, then what was pressed last, the hand, the packets and the buttons. A packet is opened with a press, and a carried card goes where a point just above the finger is.
- **The novice** can lay only the cards that have a tree of their own kind, plant for you, or do everything.

## The program for Windows and Linux

It opens on a title page and keeps three books. Each is a file with the save before it beside it: `%USERPROFILE%\AppData\LocalLow\Knobcone Studios\Liber Seminum\Books` on Windows, `~/.config/unity3d/Knobcone Studios/Liber Seminum/Books` on Linux. Steam can copy `book?.json` from there between computers. `settings.json` beside that folder belongs to one computer and should stay there. The files hold the same words as a save in a browser.

## Changing it

| To change | Look in |
|---|---|
| Cards, packets, their words and numbers | `Assets/Scripts/Core/Card.cs` |
| Creatures | `Assets/Scripts/Core/Beast.cs` |
| Lasting boons | `Assets/Scripts/Core/Boons.cs` |
| The nine woods, their rules and what they give | `Assets/Scripts/Core/Wood.cs` |
| The abbot's wishes | `Assets/Scripts/Core/Wish.cs` |
| The rules of a year: light, shade, prices, waves, how hard each season is | `Assets/Scripts/Core/Field.cs` |
| What carries over between years | `Assets/Scripts/Core/Chronicle.cs` |
| The pages | `Assets/Scripts/Game/FieldPage.cs`, `RingsPage.cs`, `ValleyPage.cs`, `HerbalPage.cs` |
| The program's title page, shelf of books, settings and Esc menu (not in a browser) | `Assets/Scripts/Game/Menu.cs`, `Settings.cs`, and `Folio.ToTitle`, `Begin`, `Escape` |
| How books are saved as files | `Assets/Scripts/Core/Bookshelf.cs`, tested by `check shelf` |
| The upright pages for phones | `FieldPageTall.cs`, `BindTall` in the other pages, and `Sheet` in `Quill.cs`, which chooses between wide and upright |
| Which sound is heard when | `Assets/Scripts/Game/Sounds.cs` and the calls of `Folio.Sounds.Play` |
| The short sounds themselves | `Tools/sound/effects.py`, which writes `Assets/Resources/Sound` |
| The music: when it plays | `Assets/Scripts/Game/Minstrels.cs`, `Folio.Piece` |
| The music: the tunes and who plays them | `Tools/sound/tunes.py`, then `music.py`, which writes `Assets/StreamingAssets/Music` |
| Page, packets, card frames | `Tools/art/draw.js`, then `node Tools/art/render.js` (needs Playwright) |
| Paintings | `Tools/art/flux` |

`dotnet run --project Packs/Tools/check` plays whole games with a simple automatic player and reports how long each year takes and where it ends. Add `40 -v` for forty games and a diary of the first. `long [books]` plays whole books with a quick, a common and an easy-going player and reports the hours, the years and how often each wood is won: run it after any change to the woods, wishes, notes or prices. `bosses` measures every boss fight of the first wood, `beasts [books] [rounds] write` those of the beasts that belong to one wood, and finds the life that makes them alike in strength, `tune [games] [rounds] write` searches for fair boss numbers and puts them into `Field.cs`, and `cards [games] [ids]` tells what each card is worth. `study [books] [what]` looks for slack in whole books: `time` (how long there is nothing to do, what the cards laid did, how much sugar lies idle), `first` (the first five years), `skill` (the same hand deciding differently, so how much a decision counts), `cards`, `boons` and `wishes`. A few seconds each, except `cards` and `boons`.

After changing a card or a price, run `Packs/Tools/local/balance.sh`: it does all three and the checks, and prints a short report. The three tables in `Field.cs` (`LifeTimes`, `BossLife`, `BossBite`) have one row for the very first year and one for each chapter of a wood. `FirstOfAll` makes the four beasts of the very first year of a book weaker still.

## Build and test

`Packs/Tools/local/build.sh linux` builds the program for this PC (`windows` the other one, if the editor has Windows Build Support). On GitHub, `packs-pc.yml` builds both for every push and keeps them as downloads, `packs-windows` and `packs-linux`. `Packs/Tools/pc/play.py` plays either of them from a list of steps on a screen no one sees; `-- -try "speed=16"` makes a year last 40 seconds and uses books of its own.

`Packs/Tools/local/build.sh serve` builds on a Linux PC with Unity Hub's Flatpak and serves the game at http://127.0.0.1:8766/. `Tools/local/play.mjs` in the main game can play it from a list of steps, and by touch with `PHONE=390x664`. Add `?speed=8` to run faster, `&rings=60` to start at the trunk with rings to spend, and `?wood=3` to start at the fourth wood (0 to 8) with the ones before it grown; all use a separate save. After adding files under `Assets`, run `python3 Packs/Tools/metas.py`.
