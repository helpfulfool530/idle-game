# Liber Silvae (working title)

An idle game in the shape of an illuminated manuscript. You begin as one pine seed, buy trunk, branches and leaves to gather light, and sow new kinds of tree until the wood is old growth. Built in Unity 6 (6.7 LTS, `6000.7.1f1`).

## Playtest

Every push to `main` builds WebGL with [GameCI](https://game.ci) and deploys it to https://helpfulfool530.github.io/idle-game/. Pull requests are built too, but not deployed.

Add `?speed=20` to the address (up to 1000) to see later trees sooner. That uses its own save, so your real forest is safe.

## How it plays

- **Light** is the only currency. Press or hold the picture, or let leaves gather it.
- **Leaves** make light, **branches** and **trunk** multiply it, and trunk strengthens gathering by hand.
- Meeting a stage's needs lets a tree come of age (Seed, Sprout, Sapling, Young, Mature, Ancient). From Sapling on, each stage doubles its light.
- Each species has three **gifts** of its own, opened at Sapling, Young Tree and Mature Tree.
- Every new kind of tree, and every Ancient, gives the whole forest 25% more light.
- A snail sometimes crosses the lower margin. Catch it.
- Light still gathers while you are away: half rate, for up to 8 hours.

## Changing it

| To change | Look in |
|---|---|
| Costs, light, gifts, species, pacing | `Assets/Scripts/Core/Species.cs` and `Forest.cs` |
| How trees look | `Assets/Scripts/Core/TreePainter.cs` |
| Pages, wording, buttons | `Assets/Scripts/Game/Book.cs` |
| Parchment, borders, skies, icons | `Tools/art/draw.js`, then `node Tools/art/render.js` (needs Playwright) |

`dotnet run --project Tools/check` tests the rules and simulates two players to report how long each tree takes. `dotnet run --project Tools/check paint out.ppm` paints every tree at several ages. Neither needs Unity.

## Open locally (Bazzite / Unity Hub Flatpak)

1. Clone with Desktop Plus.
2. Unity Hub > **Projects** > **Add** > **Add project from disk** > pick this folder.
3. If Hub asks for a different editor version, pick your installed Unity 6 and accept the upgrade.
4. Open `Assets/Scenes/Main.unity` and press Play.

## Build on your own PC (Linux, Unity Hub Flatpak)

`Tools/local/build.sh` makes the same WebGL build as GitHub, in a separate copy under `build/`, so the project can stay open in Unity. Add `serve` to play it at http://127.0.0.1:8765/. It expects the editor in `~/UnityEditors`, with Web Build Support and a license activated in Unity Hub.

`Tools/local/play.mjs` plays that build in headless Chrome and saves screenshots. How to run it is at the top of the file.

## CI secrets

The build needs `UNITY_EMAIL`, `UNITY_PASSWORD` and `UNITY_LICENSE` as repository secrets, and **Settings > Pages > Source** set to **GitHub Actions**. Both are already set up. Use a Unity account with a plain email and password, because the build cannot sign in through Google or two-factor.

## Fonts

Uncial Antiqua and IM Fell English, both under the SIL Open Font License (texts beside the fonts).
