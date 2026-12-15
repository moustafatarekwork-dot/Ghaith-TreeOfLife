# Ghaith: The Tree of Life — Unity source project

## Version and setup
- **Unity version:** 6000.6.11f1 (Unity 6.6). Install this exact version in Unity Hub (Installs → Install Editor → Archive / "6000.6.11f1"). Opening it in an older Unity is not supported and can break scenes; a newer 6.x will offer to upgrade the project.
- **Render pipeline:** URP (Universal Render Pipeline 17.6.0), Universal Renderer. 2D sprites use the default sprite material; a global Volume adds bloom and vignette.
- **Input:** new Input System package (Player Settings → Active Input Handling = Input System Package).
- **UI:** UI Toolkit built from code (Arabic RTL), Cairo font in `Assets/_Project/Resources/Fonts`.
- **Platforms used:** macOS and Windows (Windows Build Support (Mono) module needed to build for Windows).

## Package Manager dependencies (Packages/manifest.json)
- com.unity.render-pipelines.universal 17.6.0
- com.unity.inputsystem 1.20.1
- com.unity.ugui 2.6.0
- com.unity.collab-proxy 2.14.0
- com.unity.ide.rider 3.1.0
- com.unity.ide.visualstudio 2.0.28
- plus the built-in com.unity.modules.* (listed in manifest.json). Unity resolves the exact versions from `Packages/packages-lock.json` on first open.

## How to open
1. Unzip this folder.
2. Unity Hub → Projects → Add → Add project from disk → pick the unzipped folder (the one that contains `Assets`, `Packages`, `ProjectSettings`).
3. First open takes a few minutes (Unity rebuilds the `Library` cache, which is not included).
4. Open `Assets/_Project/Scenes/00_MainMenu.unity` and press Play.

## Scenes (in build order)
- 00_MainMenu
- 10_AncientForest (level 1: thirsty vs. overwatered tree, planting order)
- 11_ValleyOfPlants (level 2: ladybugs vs. aphids, bees and pollination)
- 12_RootCave (level 3: dark cave, enemies, hazards, root rot, compacted soil, earthworms)
- 13_LittleFarmer (level 4: compost, sowing, protecting crops from grasshoppers)
- 14_TreeOfLife (level 5: corruption, Rot Beast boss, waking the Tree of Life)
- 01_ForgottenCity is an older 3D prototype and is not in the build.

## Project layout
- `Assets/_Project/Scripts/Side` — 2.5D gameplay (player, input, enemies, quests, levels, HUD)
- `Assets/_Project/Scripts/UI` — GameUI (dialogue, inspection quiz, rewards), MainMenu
- `Assets/_Project/Scripts/Core`, `Missions`, `Plants`, `Dialogue` — shared systems and data types
- `Assets/_Project/Editor` — scene builders and content: menu **Ghaith ▸ Build 2.5D Ancient Forest** regenerates all five level scenes from code and the art in `Assets/_Project/Art2D`; **Ghaith ▸ Build Mac App** / **Ghaith ▸ Build Windows** make builds into `Builds/`
- `Assets/_Project/Art2D` — all 2D art (backgrounds, ground, props, Ghaith animation frames, enemies)
- `Assets/_Project/ScriptableObjects` — dialogue lines and plant diagnosis cases (Arabic)

## Controls
Arrows or A/D move, Shift runs, Space jumps, E interacts, 1–5 tools (watering can, shovel, magnifier, seed bag, helper jar). On-screen buttons work with mouse/touch.

## Automated test
Launch a build with `-ghaithSmokeTest <folder>` (optionally `-ghaithStartLevel 12_RootCave`) to auto-play the levels and save screenshots and a log.
