# Animalfox Random Seeds

![RimWorld 1.7](https://img.shields.io/badge/RimWorld-1.7-blue)
![version 0.1.0](https://img.shields.io/badge/version-0.1.0-blue)
![License MIT](https://img.shields.io/badge/license-MIT-blue)
[![Steam Workshop](https://img.shields.io/badge/Steam-Subscribe-1B2838?logo=steam&logoColor=white)](https://steamcommunity.com/sharedfiles/filedetails/?id=3864452864)
[![Nexus Mods](https://img.shields.io/badge/Nexus%20Mods-Download-da8e35)](https://www.nexusmods.com/rimworld/mods/905)

![A mixed crop field under RANDOM SEEDS, with a circular portrait on the right.](media/Animalfox-Random-Seeds-Nexus-Mods-Header.png)

Animalfox Random Seeds is a RimWorld 1.7 mod. The first release is 0.1.0. A new growing zone starts on sow anything, so the colony start does not ask you to pick a crop. Vanilla RimWorld starts that zone on potato.

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864452864) | [Nexus Mods](https://www.nexusmods.com/rimworld/mods/905) | [GitHub](https://github.com/Animalfox/RandomSeeds)

## Install

You need RimWorld 1.7. The current 0.1.0 build runs on Windows, Linux, and macOS.

Steam players can subscribe on the Workshop page. Steam downloads the mod and keeps it updated.

1. Open [Animalfox Random Seeds on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864452864).
2. Click **Subscribe**.
3. Start RimWorld and enable **Animalfox Random Seeds**.
4. Select **Animalfox Random Seeds**. The details show mod version 0.1.0.
5. Create a growing zone. The new zone starts on **sow anything**.

Nexus players can download the same player ZIP from the Files tab.

1. Open [Animalfox Random Seeds on Nexus Mods](https://www.nexusmods.com/rimworld/mods/905).
2. Open **Files** and download the 0.1.0 archive.
3. Extract the ZIP.
4. Put the `RandomSeeds` folder into the RimWorld `Mods` directory.
5. Confirm that `Mods/RandomSeeds/About/About.xml` exists.
6. Start RimWorld and enable **Animalfox Random Seeds**.

You can also install the player ZIP from the GitHub release.

1. Download `AnimalfoxRandomSeeds-0.1.0.zip` from the [0.1.0 release](https://github.com/Animalfox/RandomSeeds/releases/tag/v0.1.0).
2. Extract the ZIP.
3. Put the `RandomSeeds` folder into the RimWorld `Mods` directory.
4. Confirm that `Mods/RandomSeeds/About/About.xml` exists.
5. Start RimWorld and enable **Animalfox Random Seeds**.

You can also install the mod from a GitHub source archive.

1. Download the ZIP from [this GitHub archive](https://github.com/Animalfox/RandomSeeds/archive/refs/heads/main.zip).
2. Extract the ZIP. GitHub usually names the folder `RandomSeeds-main`.
3. Put the folder that contains `About/About.xml` into the RimWorld `Mods` directory.
4. Start RimWorld and enable **Animalfox Random Seeds**.

On GitHub you can also open **Code** and choose **Download ZIP**.

| System | Mods directory |
| --- | --- |
| Windows | `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods` |
| Linux | `~/.steam/steam/steamapps/common/RimWorld/Mods` |
| macOS | `~/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app/Mods` |

Path notes live in [docs/install.md](docs/install.md).

## Use

1. Load a colony with the mod enabled.
2. Create a growing zone. It starts on **sow anything**.
3. Select a plant pot and choose **sow anything** if you want the same default there.
4. Open the sow menu and pick one crop only when you want that crop.
5. Wait for a grower to sow. Each cell on **sow anything** receives one available plant.

## Features

- A new growing zone starts on **sow anything**.
- Growing zones and plant pots can choose **sow anything** from the sow menu.
- A pawn that sows a marked cell plants one crop from the seeds available for that cell.
- Each cell picks on its own. Neighboring cells can grow different plants.
- A plant that is already sown stays in place when the zone can still sow it.
- You can still pick one crop when you want that crop.

Each marked cell gets a plant from the seeds that cell can currently sow. The design choice lives in [docs/design.md](docs/design.md).

## FAQ

### Why not potato?

Vanilla RimWorld starts a new growing zone on potato. Animalfox Random Seeds starts that zone on **sow anything**. The colony start then skips the crop pick.

### Can I still pick one crop?

Yes. Open the sow menu and pick one crop when you want that crop.

### Which RimWorld version?

This mod supports RimWorld 1.7.

### Which systems does 0.1.0 run on?

The 0.1.0 build runs on Windows, Linux, and macOS. Apple silicon loads `libRandomSeedsHook.dylib`. Windows and Linux use the same `RandomSeeds.dll`.

### Where do I subscribe on Steam?

Open [Animalfox Random Seeds on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864452864) and click **Subscribe**.

### Where do I download on Nexus Mods?

Open [Animalfox Random Seeds on Nexus Mods](https://www.nexusmods.com/rimworld/mods/905), then open **Files**.

### What is the GitHub folder name?

The 0.1.0 release ZIP contains a `RandomSeeds` folder. Put that folder into `Mods`.

A GitHub source archive folder is usually named `RandomSeeds-main`. Put the folder that contains `About/About.xml` into `Mods`.

## Build from source

```sh
make build
make test
```

`make build` writes `Assemblies/RandomSeeds.dll` and `Assemblies/libRandomSeedsHook.dylib`. `make test` rebuilds the mod and checks `About.xml` plus the built files. Build notes live in [docs/development.md](docs/development.md).

## Documentation

- [Install](docs/install.md) covers Steam Workshop subscribe, the Nexus Mods download, the player ZIP, Mods paths, and the load check.
- [Design](docs/design.md) covers why a new growing zone starts on sow anything, and how sowing picks a plant.
- [Development](docs/development.md) covers `make build` and `make test`.
- [Steam Workshop](docs/workshop.md) covers the public Workshop page, the upload folder, and RimWorld upload steps.
- [Legal](docs/legal.md) covers the Ludeon disclaimer and RimWorld community-mod rules.

## License

Animalfox Random Seeds is licensed under the MIT License. You may use, copy, modify, and distribute it. Keep the copyright notice and the license text.

The full terms are in [LICENSE](LICENSE).

## Legal

Animalfox Random Seeds is a community mod for RimWorld.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

RimWorld legality rules live in [docs/legal.md](docs/legal.md).
