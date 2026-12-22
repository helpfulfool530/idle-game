# Liber Silvae (working title)

A game of growing trees, in the shape of an illuminated manuscript. You tend one tree through a year of about 11 minutes, keeping light, air and water in step so its leaves can make sugar, and choosing what the sugar grows. Winter turns the year's seeds into lasting gifts, new kinds of tree, and an old growth forest. Built in Unity 6 (6.7 LTS, `6000.7.1f1`).

## Playtest

Every push to `main` builds WebGL with [GameCI](https://game.ci) and deploys it to https://helpfulfool530.github.io/idle-game/. Pull requests are built too, but not deployed.

Add `?speed=20` to the address (up to 200) to run years faster. That uses its own save, so your real forest is safe.

## How it plays

- **Sugar** is made only as fast as the scarcer of light and air allows, and only while there is water. The picture shows water rising and sugar coming down.
- **Pores** let air in and water out. Open them on cool or rainy days, narrow them in heat.
- **Five parts ask for sugar**, each with its own job: roots find water, the trunk carries and stores it, branches spread the leaves so they do not shade each other, leaves catch light and take in air, and seeds are what you keep. Every living part burns some sugar, day and night.
- **Weather and seasons** change what is scarce. Growing in spring and summer and then turning to seeds at about two thirds of the year does best.
- **Autumn** brings frost, which locks up the water and kills broad leaves, and one day of great wind. The player chooses the day to close the year: broadleaved trees call their leaves home before they are lost, pines open their cones and yews feed the birds in dry weather, best of all in the wind. Choosing well is worth a fifth more seeds.
- **Nights** pass at double speed, because nothing can be made in the dark.
- **Winter** ends the year. Seeds buy gifts for every tree, gifts for one kind, and new kinds: birch, oak, willow and yew, each with its own nature.
- The best tree of each kind stays in the forest and shelters the next. When all five kinds have reached Ancient, the forest is old growth. Simulated players get there in 9 to 12 years, about 2 hours.
- **Fifteen lessons** about photosynthesis open as the tree meets each thing. Time waits while you read.
- A year goes on in a hidden browser tab. It waits while the page is closed.

## Changing it

| To change | Look in |
|---|---|
| How a tree lives: light, air, water, weather, length of a year | `Assets/Scripts/Core/TreeYear.cs` |
| Kinds of tree, gifts and their prices | `Assets/Scripts/Core/Species.cs` |
| What carries over between years | `Assets/Scripts/Core/Grove.cs` |
| The lessons | `Assets/Scripts/Core/Lessons.cs` |
| How trees look | `Assets/Scripts/Core/TreePainter.cs` |
| The pages and their wording | `Assets/Scripts/Game/TreePage.cs`, `WinterPage.cs`, `ForestPage.cs`, `LessonsPage.cs` |
| The moving picture: sun, weather, water and sugar | `Assets/Scripts/Game/Miniature.cs` |
| Paintings: the land in each season, lesson pictures, emblems, creatures | `Tools/art/flux` (see below) |
| Parchment, borders, buttons, the leaf diagram | `Tools/art/draw.js`, then `node Tools/art/render.js` (needs Playwright) |

`dotnet run --project Tools/check` tests the rules, compares ways of playing one year and one autumn, and simulates whole games to report how long they take. `dotnet run --project Tools/check paint out.ppm` paints every tree at several ages. Neither needs Unity.

## Open locally (Bazzite / Unity Hub Flatpak)

1. Clone with Desktop Plus.
2. Unity Hub > **Projects** > **Add** > **Add project from disk** > pick this folder.
3. If Hub asks for a different editor version, pick your installed Unity 6 and accept the upgrade.
4. Open `Assets/Scenes/Main.unity` and press Play.

## Build on your own PC (Linux, Unity Hub Flatpak)

`Tools/local/build.sh` makes the same WebGL build as GitHub, in a separate copy under `build/`, so the project can stay open in Unity. Add `serve` to play it at http://127.0.0.1:8765/. It expects the editor in `~/UnityEditors`, with Web Build Support and a license activated in Unity Hub.

`Tools/local/play.mjs` plays that build in headless Chrome from a list of steps (click, drag, wait, screenshot). How to run it is at the top of the file.

## Paintings

The paintings are generated with FLUX.3 klein in ComfyUI on a PC with a graphics card, then picked by eye. `Tools/art/flux/silvae_prompts.py` holds every prompt and writes the lists that `batch.py` renders. `picks.csv` says which render was chosen, and `export.py` trims, cuts out and saves the chosen ones as `Assets/Resources/Art/<name>.bytes`. The model's license lets anyone earning under 5 million dollars a year use the pictures, once somebody has looked them over.

## CI secrets

The build needs `UNITY_EMAIL`, `UNITY_PASSWORD` and `UNITY_LICENSE` as repository secrets, and **Settings > Pages > Source** set to **GitHub Actions**. Both are already set up. Use a Unity account with a plain email and password, because the build cannot sign in through Google or two-factor.

## Fonts

Uncial Antiqua, and IM Fell English with the digits of EB Garamond (made by `Tools/art/fonts.py`, named Silvae). All are under the SIL Open Font License, with the texts beside the fonts.
