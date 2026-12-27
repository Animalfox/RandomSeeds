# Development

The target game version is RimWorld 1.7. The current local game build is `1.7.5041`.

`Makefile` builds and tests the mod. The repository is the mod folder. The build writes files into that same directory.

## Assemble the minimum mod folder

RimWorld loads a mod only when `About/About.xml` is present. Service folder names are case-sensitive.

```text
RandomSeeds/
├ About/
│ ├ About.xml
│ ├ Preview.png
│ └ PublishedFileId.txt
├ Assemblies/
├ Defs/
├ Languages/
├ Patches/
├ Source/
├ Makefile
├ docs/
├ LICENSE
├ .gitignore
└ README.md
```

This is the source repository tree. Steam players subscribe on the [Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3864452864). Put a downloaded GitHub archive into `Mods` as-is when it contains `About/About.xml`. `docs/` and the root `README.md` are for developers. The game does not read them.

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

`make build` runs `dotnet` on `Source/RandomSeeds/RandomSeeds.csproj`. The command writes `RandomSeeds.dll` and `libRandomSeedsHook.dylib` into `Assemblies/`. The DLL hooks RimWorld on Windows, Linux, and macOS. Apple silicon also loads `libRandomSeedsHook.dylib`. The default game path is the usual Steam install on macOS. Set `RIMWORLD_DIR` for a different path.

Test the build with this command:

```sh
make test
```

`make test` runs `make build` first. Then it checks `About.xml`, the files in `Assemblies/`, the random-seeds def, and `LICENSE`. The `About.xml` checks include the GitHub `url`, and that `description` contains `Windows`, `Linux`, `macOS`, and the Ludeon disclaimer.

Pack a player folder with this command:

```sh
make pack
```

`make pack` runs `make build` first. Then it writes `dist/RandomSeeds` with `About/`, `Assemblies/`, `Defs/`, `Languages/`, `Patches/`, and `LICENSE`. The command fails if a required file is missing.

RimWorld loads the DLL from `Assemblies/`. Player delivery is described in [install.md](install.md).
