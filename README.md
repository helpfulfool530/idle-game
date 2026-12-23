# Liber Silvae (working title)

A game of growing a forest, in the shape of an illuminated manuscript. One pine seed stands in a wide painted glade. Over eight years you clear more places, sow more kinds of tree and grow each one's leaves, branches, roots and trunk, while they all share the same light, water and soil. Then the great storm fells the wood, and the black earth it leaves makes the next one stronger. Built in Unity 6 (6.7 LTS, `6000.7.1f1`).

## Playtest

Every push to `main` builds WebGL with [GameCI](https://game.ci) and deploys it to https://helpfulfool530.github.io/idle-game/. Pull requests are built too, but not deployed.

Add `?speed=20` to the address (up to 200) to run the days faster. That uses its own save, so your real forest is safe. `?speed=3&gift=900` also starts every wood with 900 more sugar.

## How it plays

- **Everything is counted in whole numbers.** Each day the sun sends the same rays down on every place. A leaf with a ray and a drink of water makes one sugar.
- **Seven places stand side by side.** Each holds a tree, something beneath it, and its own soil and water. Only the middle one is clear at first, and the wood spreads from its edge.
- **The wood shares its light.** Tall trees take rays from above their lower neighbours. What slips through a crown falls on whatever grows below.
- **Four parts grow with sugar.** Leaves catch rays, branches reach them, roots draw water, and the trunk stores water and lifts the crown. The scarcest one holds the tree back, and a sign beneath the tree shows which.
- **Four ages.** At each new age a tree is repainted and offers three cards, and one of them is kept.
- **Mixed woods grow better.** Every different kind beside, above or beneath a plant gives it 2 sugar more a day. Each of the nine kinds also has its own nature.
- **Birch and hazel come by themselves** in the first wood, on the wind and with a jay. The other kinds are bought with black earth.
- **Each spring a friend moves in**, chosen from three: bluebells, worms, a jay, an owl and others.
- **After eight years the storm comes.** The black earth it leaves writes new kinds and lasting help into the book. A wood takes 10 to 15 minutes.
- **Old growth** is the goal: 8 kinds, 5 ancient trees, 4 trees beneath the trees, fallen wood in 2 places and 7 friends, all in one wood. A careful simulated player gets there in the fifth wood.
- **On a phone** the book has an upright page of its own, with larger words and buttons. It is laid out anew whenever the window changes between wide and upright.
- **Eighteen lessons** about photosynthesis and forests open as the wood meets each thing. Time waits while you read, and each one read is worth 2 black earth.

## Changing it

| To change | Look in |
|---|---|
| How a wood lives: light, water, weather, prices, length of a year | `Assets/Scripts/Core/Wood.cs` |
| Kinds of tree, the cards and the friends | `Assets/Scripts/Core/Kinds.cs` |
| What carries over between woods, and its prices | `Assets/Scripts/Core/Codex.cs` |
| The lessons | `Assets/Scripts/Core/Lessons.cs` |
| The wide picture | `Assets/Scripts/Game/Glade.cs`, `TreeView.cs`, and `Assets/Resources/Shaders/Leaves.shader` for the turning leaves |
| The pages and their wording | `Assets/Scripts/Game/GladePage.cs`, `PagesPage.cs`, `LessonsPage.cs`, `Cards.cs`, `Book.cs` |
| The upright pages for phones | `GladePageTall.cs`, `PagesPageTall.cs`, and `Sheet` in `Quill.cs`, which chooses between wide and upright |
| Paintings: trees, glade, animals, cards, lessons | `Tools/art/flux` (see below) |
| Parchment, frames, buttons, the leaf diagram | `Tools/art/draw.js`, then `node Tools/art/render.js` (needs Playwright) |

`dotnet run --project Tools/check` tests the rules and plays a whole game with a simulated player who tries each step in a copy of the wood first. Then an everyday player, who never looks ahead, shows how long each wood takes and how much of it is waiting. Add `wood` to compare a careful player with a random one at several points of the game. Neither needs Unity.

## Open locally (Bazzite / Unity Hub Flatpak)

1. Clone with Desktop Plus.
2. Unity Hub > **Projects** > **Add** > **Add project from disk** > pick this folder.
3. If Hub asks for a different editor version, pick your installed Unity 6 and accept the upgrade.
4. Open `Assets/Scenes/Main.unity` and press Play.

## Build on your own PC (Linux, Unity Hub Flatpak)

`Tools/local/build.sh` makes the same WebGL build as GitHub, in a separate copy under `build/`, so the project can stay open in Unity. Add `serve` to play it at http://127.0.0.1:8765/. It expects the editor in `~/UnityEditors`, with Web Build Support and a license activated in Unity Hub.

`Tools/local/play.mjs` plays that build in headless Chrome from a list of steps (click, drag, wait, screenshot). With `PHONE=390x664` it plays by touch at that screen size. How to run it is at the top of the file.

## Paintings

The paintings are generated with FLUX.3 klein in ComfyUI on a PC with a graphics card, then picked by eye. `Tools/art/flux/silvae_prompts.py` holds every prompt and writes the lists that `batch.py` renders. `picks.csv` says which render was chosen, and `export.py --game` trims them, cuts trees and animals off their plain ground and saves them as `<name>.bytes` for `Assets/Resources/Art`. The bare winter trees (`winter_` rows in `picks.csv`) were made by letting FLUX edit the picked summer tree, so both stand exactly in the same place. The model's license lets anyone earning under 5 million dollars a year use the pictures, once somebody has looked them over.

## CI secrets

The build needs `UNITY_EMAIL`, `UNITY_PASSWORD` and `UNITY_LICENSE` as repository secrets, and **Settings > Pages > Source** set to **GitHub Actions**. Both are already set up. Use a Unity account with a plain email and password, because the build cannot sign in through Google or two-factor.

## Fonts

Uncial Antiqua, and IM Fell English with the digits of EB Garamond (made by `Tools/art/fonts.py`, named Silvae). All are under the SIL Open Font License, with the texts beside the fonts.
