# Development

The target game version is RimWorld 1.7. The current local game build is `1.7.5041`.

`Makefile` builds and tests the mod. The repository is the mod folder. The build writes files into that same directory.

## Assemble the minimum mod folder

RimWorld loads a mod only when `About/About.xml` is present. Service folder names are case-sensitive.

```text
RandomSeeds/
├ About/
│ ├ About.xml
│ └ Preview.png
├ Assemblies/
├ Defs/
├ Languages/
├ Patches/
├ Sounds/
├ Textures/
├ Source/
├ Makefile
├ docs/
├ LICENSE
├ .gitignore
└ README.md
```

This is the source repository tree. Put a downloaded GitHub archive into `Mods` as-is when it contains `About/About.xml`. `docs/` and the root `README.md` are for developers. The game does not read them.

`About/Preview.png` is the in-game mod image and the Steam Workshop preview. The current file is 640x360. Steam rejects a Workshop preview of 1 MB or more. Workshop upload steps live in [workshop.md](workshop.md).

## Fill About.xml

In `About.xml`, set `name`, `packageId`, `modVersion`, `author`, `description`, and `supportedVersions`. The current `modVersion` is `0.1.0`. For the current target, add `<li>1.7</li>`.

`packageId` must be unique, contain a dot, and use only letters, digits, and dots. It cannot contain the word `Ludeon`. Example form: `Animalfox.RandomSeeds`.

The entry point is a `Verse.Mod` class. That class currently writes `Animalfox Random Seeds: Verse.Mod loaded.` to the log.

## Build and test the mod

Build the mod with this command:

```sh
make build
```

`make build` runs `dotnet` on `Source/RandomSeeds/RandomSeeds.csproj`. The command writes `RandomSeeds.dll` and `libRandomSeedsHook.dylib` into `Assemblies/`. The native hook requires ARM64. The default game path is the usual Steam install on macOS. Set `RIMWORLD_DIR` for a different path.

Test the build with this command:

```sh
make test
```

`make test` runs `make build` first. Then it checks `About.xml`, the files in `Assemblies/`, and the random-seeds def.

RimWorld loads the DLL from `Assemblies/`. Player delivery is described in [install.md](install.md).

## Check the mod in game

The mod already loads. It has `About/About.xml`, a `Verse.Mod` class, and a RimWorld 1.7 load check. Random sowing is described in [design.md](design.md). Install the mod with [install.md](install.md).

## Keep documentation in one place

Write details in `docs/`. Keep the root `README.md` as the entry page. Update [README.md](README.md) in this folder when a new page appears.
