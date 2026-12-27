# Install

Animalfox Random Seeds is on Steam Workshop. Steam players subscribe there. The GitHub repository is also a mod folder. The game reads `About/About.xml` and the files in `Assemblies/`. The current 0.1.0 build runs on Windows, Linux, and macOS. The development build is described in [development.md](development.md).

## Subscribe on Steam Workshop

1. Open [Animalfox Random Seeds on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864452864).
2. Click **Subscribe**.
3. Start RimWorld.
4. Enable the mod in the mods list.

Steam downloads the Workshop copy into the Steam Workshop folder for RimWorld. Later Workshop updates arrive through Steam.

## Put a GitHub copy in the game

1. Download the repository from GitHub.
2. Put the folder that contains `About/About.xml` into the game `Mods` directory.
3. Start RimWorld.
4. Enable the mod in the mods list.

A GitHub archive folder is usually named `RandomSeeds-main`. The game only needs `About/About.xml` inside that folder.

Keep one copy enabled. A Workshop copy and a local `Mods` copy of the same `packageId` can both appear in the mods list.

## Find the Mods directory

The official game note puts mods in `Mods/` relative to the install directory. Look for the `Mods` folder next to `Data`.

| System | Path |
| --- | --- |
| Windows, Steam | `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods` |
| Linux, Steam | `~/.steam/steam/steamapps/common/RimWorld/Mods` |
| macOS, RimWorld 1.7 | `~/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app/Mods` |

On this macOS RimWorld `1.7.5041` install, `Data`, `Version.txt`, and `Mods` live inside `RimWorld.app`. There is no sibling `RimWorld/Mods` folder.

Config and saves on macOS live here:

`~/Library/Application Support/RimWorld/`

## Check that the mod loads

1. Open the mods list.
2. Confirm that Animalfox Random Seeds is listed and enabled.
3. Select Animalfox Random Seeds. The details show mod version 0.1.0.
4. If the game version is newer than the version in `About.xml`, RimWorld shows a compatibility warning.
5. After load, `Player.log` should contain `Animalfox Random Seeds: Verse.Mod loaded.`
