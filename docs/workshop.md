# Steam Workshop

This page lists the RimWorld 1.7 upload requirements for Animalfox Random Seeds. Use it when you publish the mod. The current public install path is the GitHub archive in [install.md](install.md).

## Prepare the upload folder

RimWorld uploads a local mod from the `Mods` directory. Upload a player folder. Leave `Source/`, `.git`, `docs/`, and the root `README.md` out of that folder.

The upload folder needs these files:

```text
RandomSeeds/
├ About/
│ ├ About.xml
│ └ Preview.png
├ Assemblies/
│ ├ RandomSeeds.dll
│ └ libRandomSeedsHook.dylib
├ Defs/
├ Languages/
├ Patches/
└ LICENSE
```

`About/About.xml` needs `name`, `packageId`, and `supportedVersions`. The current `packageId` is `Animalfox.RandomSeeds`. A `packageId` cannot contain the word `Ludeon`.

`About/Preview.png` is the in-game mod image and the Steam Workshop preview. Steam rejects a preview of 1 MB or more. The current file is 640x360 and 370610 bytes.

Keep `LICENSE` in the upload folder. The MIT License requires the copyright notice and the license text in copies of the Software.

Put the Ludeon disclaimer from [legal.md](legal.md) on the Workshop page.

The current 0.1.0 build loads `libRandomSeedsHook.dylib` and requires ARM64. Check that limit before a public Workshop release.

## Upload from RimWorld

You need RimWorld on the Steam account that uploads. Family Sharing cannot upload a Workshop item. Start RimWorld through Steam.

1. Enable **Development mode** in Options.
2. Open the mods list.
3. Select **Animalfox Random Seeds**.
4. Open **Advanced...**.
5. Choose **Upload to Steam Workshop**.
6. Confirm the Steam Workshop terms.
7. Confirm that you created the content.

After the first upload, RimWorld writes `About/PublishedFileId.txt`. Keep that file. Later updates need it.

Steam can keep a new Workshop item hidden until you accept the Workshop legal agreement. Set visibility on the Workshop page when the item is ready for players.

A later update uses **Update on Steam Workshop**. The Workshop description can change after the first upload. RimWorld uses `About.xml` `description` as the first Workshop description.

## Keep the upload legal

Follow [legal.md](legal.md). Distribute the mod for free. Present it as community work.
