# Liber Silvae (working title)

A game of growing a forest, in the shape of an illuminated manuscript. You start with one pine seed and can grow nothing but leaves. The wood sets riddles, you find the answers by trying them in a garden, and every answer opens a new power over your trees. After a few years the great storm fells the wood, unless its trees have rings enough to stand for good. Built in Unity 6 (6.7 LTS, `6000.7.1f1`).

## Playtest

Every push to `main` builds WebGL with [GameCI](https://game.ci) and deploys it to https://helpfulfool530.github.io/idle-game/. Pull requests are built too, but not deployed. The loading screens of both games show the version, such as "Alpha · revision 88": the revision is the number of commits on `main`, and `Tools/stamp.sh` writes it into every build.

Add `?speed=20` to the address (up to 200) to run the days faster. That uses its own save, so your real forest is safe. `?speed=3&gift=900` also starts every wood with 900 more sugar. `?chapter=6` opens the book at that chapter, as if everything before it were done, again with its own save.

## How it plays

These are the first six of eight chapters. In simulation they take from half an hour to two hours each, or longer for whoever reads along.

- **Everything is counted in whole numbers.** Each day the sun sends the same rays down on every place. A leaf with a ray and a drink of water makes one sugar.
- **Riddles open the game.** When the wood runs into something, such as leaves that bring no more sugar, a riddle appears. In the trial garden two beds are alike. You change one thing in the first, six days pass, and the sugar each bed keeps shows whether it helped. A wrong try costs nothing. Each riddle is told as a scene in which everything stands for a part of the tree, such as bakers (leaves) who wait for water bearers (roots), and all that is needed to work out the answer is counted out beside the bed.
- **Some riddles have two right answers**, such as how to live through a drought, or who fills a gap. You take one of them, and it gives a lasting advantage of its own.
- **Four parts grow with sugar.** Leaves catch rays, branches reach them, roots draw water, and the trunk carries the water up. The scarcest one holds the tree back.
- **The trunk grows by rings**, five at most. Each ring carries more water, and the first four bring a new age or a gift, chosen from three cards. Rings are what lets a wood stand, so once a year the wood tells which one is worth saving for, and how many days it takes.
- **Cutting back** takes two growths off a part, once a season for each tree. What is cut off pays for a part of the next ring, or covers the ground so that the sun takes no water from it.
- **Eighteen grounds**, three in each chapter, one after another. Each has a rule of its own. The first nine ask for a number of rings, the later ones for trees of four rings in a certain company, and those of the sixth chapter also for a day on which much sugar is left over. A wood that has them stands through the storm for good, and from then on sends black earth after every storm.
- **The goal is always in sight.** A page tells it before each wood, and it stays above the trees with a count for each thing that is asked for (`Tasks.cs`). Every tree shows how many of its rings it has, and says "ready" when it counts. When a wood falls, the storm page says what it still lacked.
- **Other woods fall.** The black earth they leave writes lasting help into the book. From the second chapter on, a fallen wood also feeds the next one on the same ground, and that one begins under a sign of the almanac: a blessing with a price, chosen from two (`Portents.cs`).
- **»** beside the pace lets the days hurry by, eight times as fast, until something new can be bought, a riddle or a gift waits, or the storm is ten days off. With two bars pressed as well, the wood can be played one decision at a time.
- **The valley** is a map in bare ink, which takes on colour as chapters are reached. A press on a chapter shows its grounds, and a press on a wood that stands tells its story again.
- **Sound** is made in code from plucked strings and noise (`Lute.cs`, no sound files) and can be turned off on the book page.
- **Discoveries** holds the whole story behind each answered riddle, for whoever wants to read it. Time waits meanwhile.
- **On a phone** the book has an upright page of its own, with larger words and buttons. It is laid out anew whenever the window changes between wide and upright.

| Chapter | What it is about | What its riddles open |
|---|---|---|
| 1. The Seed | What a tree is made of | roots, the sign of what a tree lacks, branches, rings, cutting back, company and birch, rich soil |
| 2. The Thirsty Hill | Water: how it leaves a tree, and how a tree comes by it | narrow pores, covered ground, deep roots, juniper, wax, nurse trees and rowan |
| 3. The Dark Valley | Light: who has it, and who does without | hazel beneath trees, shade leaves, leaning, gaps, raised crowns, beech |
| 4. The Poor Sand | Food in the soil, and who brings it back | leaf mould, alder, fungus threads, aspen, old needles, a bargain with the threads |
| 5. The High Frost | Winter: when leaves come and go | calling the leaves in, winter stores, spruce, the signs of frost, larch, early or late buds |
| 6. Inside the Leaf | What happens in a leaf | two workshops, golden helpers, lime, shields against glare, maple, quick or lasting leaves |

On sand, a leaf stays green only as far as the soil can feed it (`FedAt` in `Wood.cs`). On the high frost, the player chooses each autumn on which day the trees drop their leaves (`Call`): each day more brings sugar, but a frost takes what is in the leaves, which would have filled the store for spring.

In the abbey's walled garden the player looks into the leaves (`Hands.cs`, `LeafHouse.cs`). Ten hands work in each. Green ones in the attic fill jars with light, golden ones help them and shield them from glare, and bakers in the kitchen turn the jars into sugar. The scarcer of the two workshops decides how much a leaf makes. How the hands are shared out is chosen for each kind of tree, on one day in every season, and the page shows at once what a bright day, a grey one and a rainy one would bring. In simulation, players who never share them out need more than twice as long for this chapter.

The rules for three more kinds of tree and for the friends of the wood are still in the code, closed until later chapters open them (`Power` in `Discoveries.cs`).

## Changing it

| To change | Look in |
|---|---|
| How a wood lives: light, water, weather, prices, length of a year | `Assets/Scripts/Core/Wood.cs` |
| The hands in the leaves of the walled garden | `Assets/Scripts/Core/Hands.cs`, and `Assets/Scripts/Game/LeafHouse.cs` for the page |
| Kinds of tree, the cards and the friends | `Assets/Scripts/Core/Kinds.cs` |
| What each ground asks for, the scribe's story, and the chapters on the map | `Assets/Scripts/Core/Grounds.cs` |
| What carries over between woods, and its prices | `Assets/Scripts/Core/Codex.cs` |
| The signs of the almanac | `Assets/Scripts/Core/Portents.cs` |
| The riddles, trials and the pages about them | `Assets/Scripts/Core/Discoveries.cs`, `DiscoveriesHill.cs`, `DiscoveriesValley.cs`, `DiscoveriesSand.cs`, `DiscoveriesFrost.cs`, `DiscoveriesGarden.cs` |
| The wide picture | `Assets/Scripts/Game/Glade.cs`, `TreeView.cs`, and `Assets/Resources/Shaders/Leaves.shader` for the turning leaves |
| The pages and their wording | `Assets/Scripts/Game/GladePage.cs`, `GladeCrafts.cs`, `Map.cs`, `TrialPage.cs`, `TrialClues.cs`, `PagesPage.cs`, `DiscoveriesPage.cs`, `Cards.cs`, `Book.cs` |
| The upright pages for phones | `GladePageTall.cs`, `TrialPageTall.cs`, `PagesPageTall.cs`, and `Sheet` in `Quill.cs`, which chooses between wide and upright |
| Paintings: trees, glade, animals, cards, lessons | `Tools/art/flux` (see below) |
| Parchment, frames, buttons, the leaf diagram | `Tools/art/draw.js`, then `node Tools/art/render.js` (needs Playwright) |

`dotnet run --project Tools/check` tests the rules, tries every remedy in every trial, and plays every chapter with a simulated everyday player who never looks ahead. It shows how long each ground takes, when each new thing comes and how much of the time is waiting. Add `chapter 200` for more games, `from 6` to begin at a chapter and compare players who share out the hands in the leaves with some who never do, `trials` for the riddles alone, `cut 200` to compare players who cut back with one who never does, or `worth 12` to see how much sugar a careful player loses by never growing one of the four parts. None of it needs Unity.

## Open locally (Bazzite / Unity Hub Flatpak)

1. Clone with Desktop Plus.
2. Unity Hub > **Projects** > **Add** > **Add project from disk** > pick this folder.
3. If Hub asks for a different editor version, pick your installed Unity 6 and accept the upgrade.
4. Open `Assets/Scenes/Main.unity` and press Play.

## Build on your own PC (Linux, Unity Hub Flatpak)

`Tools/local/build.sh` makes the same WebGL build as GitHub, in a separate copy under `build/`, so the project can stay open in Unity. Add `serve` to play it at http://127.0.0.1:8765/. It expects the editor in `~/UnityEditors`, with Web Build Support and a license activated in Unity Hub.

`Tools/local/play.mjs` plays that build in headless Chrome from a list of steps (click, drag, wait, screenshot). With `PHONE=390x664` it plays by touch at that screen size. How to run it is at the top of the file.

## Paintings

The paintings are generated with FLUX.3 klein in ComfyUI on a PC with a graphics card, then picked by eye. `Tools/art/flux/silvae_prompts.py` holds every prompt and writes the lists that `batch.py` renders. `picks.csv` says which render was chosen, and `export.py --game` trims them, cuts trees and animals off their plain ground and saves them as `<name>.bytes` for `Assets/Resources/Art`. The bare winter trees (`winter_` rows in `picks.csv`) were made by letting FLUX edit the picked summer tree, so both stand exactly in the same place. The second picture of each riddle's scene (`scene_…_after`) is an edit of the first, listed in `edits_scenes.csv`. A few pictures were painted again with other words after the picking: `repaints.csv` and `edits_more.csv` hold those words. Small faults, such as a hand too many, are repaired in the finished picture: `mend.csv` lists each place, and `mend.py` cuts it out for FLUX and blends the picked repair back in. A fresh `export.py --game` would undo these repairs, so run `mend.py paste` after it. The model's license lets anyone earning under 5 million dollars a year use the pictures, once somebody has looked them over.

## CI secrets

The build needs `UNITY_EMAIL`, `UNITY_PASSWORD` and `UNITY_LICENSE` as repository secrets, and **Settings > Pages > Source** set to **GitHub Actions**. Both are already set up. Use a Unity account with a plain email and password, because the build cannot sign in through Google or two-factor.

## Fonts

Uncial Antiqua, and IM Fell English with the digits of EB Garamond (made by `Tools/art/fonts.py`, named Silvae). All are under the SIL Open Font License, with the texts beside the fonts.
