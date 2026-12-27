# Animalfox Random Seeds

![RimWorld 1.7](https://img.shields.io/badge/RimWorld-1.7-blue)
![version 0.1.0](https://img.shields.io/badge/version-0.1.0-blue)
![License MIT](https://img.shields.io/badge/license-MIT-blue)

![A field of mixed crops under the words RANDOM SEEDS. Each cell grows a different crop.](About/Preview.png)

Animalfox Random Seeds is a RimWorld 1.7 mod. The first release is 0.1.0. A new growing zone starts on sow anything, so the colony start does not ask you to pick a crop. Vanilla RimWorld starts that zone on potato.

## Install

You need RimWorld 1.7. The current 0.1.0 build runs on macOS with Apple silicon. The mod does not need Harmony.

1. Download the ZIP from [this GitHub archive](https://github.com/Animalfox/RandomSeeds/archive/refs/heads/main.zip).
2. Extract the ZIP. GitHub usually names the folder `RandomSeeds-main`.
3. Put the folder that contains `About/About.xml` into the RimWorld `Mods` directory.
4. Start RimWorld and enable **Animalfox Random Seeds**.
5. Select **Animalfox Random Seeds**. The details show mod version 0.1.0.
6. Create a growing zone. The new zone starts on **sow anything**.

On GitHub you can also open **Code** and choose **Download ZIP**.

| System | Mods directory |
| --- | --- |
| Windows | `...\Steam\steamapps\common\RimWorld\Mods` |
| macOS | `~/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app/Mods` |
| Linux | `~/.steam/steam/steamapps/common/RimWorld/Mods` |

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

The mod adds no new plants, zones, or jobs. The design choice lives in [docs/design.md](docs/design.md).

## FAQ

### Why not potato?

Vanilla RimWorld starts a new growing zone on potato. Animalfox Random Seeds starts that zone on **sow anything**. The colony start then skips the crop pick.

### Does it add plants?

The mod adds no new plants, zones, or jobs. Each cell gets a plant from the seeds that cell can currently sow.

### Can I still pick one crop?

Yes. Open the sow menu and pick one crop when you want that crop.

### Does it need Harmony?

No. Enable **Animalfox Random Seeds** by itself.

### Which RimWorld version?

This mod supports RimWorld 1.7.

### Which systems does 0.1.0 run on?

The current build loads `libRandomSeedsHook.dylib` and requires ARM64. Use macOS with Apple silicon.

### What is the GitHub folder name?

A GitHub archive folder is usually named `RandomSeeds-main`. Put the folder that contains `About/About.xml` into `Mods`.

## Build from source

```sh
make build
make test
```

`make build` writes `Assemblies/RandomSeeds.dll` and `Assemblies/libRandomSeedsHook.dylib`. `make test` rebuilds the mod and checks `About.xml` plus the built files. Build notes live in [docs/development.md](docs/development.md).

## Documentation

- [Install](docs/install.md) covers Mods paths and the load check.
- [Design](docs/design.md) covers why the mod exists, sowing behavior, and the vanilla boundary.
- [Development](docs/development.md) covers `make build` and `make test`.
- [Steam Workshop](docs/workshop.md) covers the upload folder and RimWorld upload steps.
- [Legal](docs/legal.md) covers the Ludeon disclaimer and RimWorld community-mod rules.

## License

Animalfox Random Seeds is licensed under the MIT License. You may use, copy, modify, and distribute it. Keep the copyright notice and the license text.

The full terms are in [LICENSE](LICENSE).

## Legal

Animalfox Random Seeds is a community mod for RimWorld.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

RimWorld legality rules live in [docs/legal.md](docs/legal.md).
