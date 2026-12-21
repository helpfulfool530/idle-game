# Idle Game (working title)

An incremental/idle game built in Unity 6 (6.7 LTS, `6000.7.1f1`). Right now it holds a placeholder clicker scene so the build pipeline has something to show; the real design comes next.

## Playtest

Every push to `main` builds WebGL with [GameCI](https://game.ci) and deploys it to GitHub Pages. The link shows on the repo's **Actions** run and under **Settings > Pages**.

## Open locally (Bazzite / Unity Hub Flatpak)

1. Clone with Desktop Plus (Git LFS is used for art/audio; install `git-lfs` if prompted).
2. Unity Hub > **Projects** > **Add** > **Add project from disk** > pick this folder.
3. If Hub asks for a different editor version, pick your installed Unity 6 and accept the upgrade.
4. Open `Assets/Scenes/Main.unity` and press Play.

## One-time CI setup

Repo **Settings > Secrets and variables > Actions > New repository secret**, add:

| Name | Value |
|---|---|
| `UNITY_EMAIL` | Your Unity account email |
| `UNITY_PASSWORD` | Your Unity account password |
| `UNITY_LICENSE` | Full contents of your `Unity_lic.ulf` file |

On Linux the license file is at `~/.local/share/unity3d/Unity/Unity_lic.ulf`, or for the Flatpak Hub `~/.var/app/com.unity.UnityHub/data/unity3d/Unity/Unity_lic.ulf`. It appears after you sign in to Unity Hub and activate a Personal license (Hub > Preferences > Licenses > Add > Get a free personal license).

Then **Settings > Pages > Build and deployment > Source: GitHub Actions**.

## Layout

- `Assets/Scenes/Main.unity` – the only scene
- `Assets/Scripts/` – runtime code
- `Assets/Editor/BuildScript.cs` – CI build entry point (WebGL, uncompressed so Pages can serve it)
- `.github/workflows/webgl-pages.yml` – build + deploy
