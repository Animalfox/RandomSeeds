# Public developer entry. The repository folder is the RimWorld mod.
RIMWORLD_DIR ?= $(HOME)/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app
PROJECT := Source/RandomSeeds/RandomSeeds.csproj
GAME_ASM := $(RIMWORLD_DIR)/Contents/MacOS/Assembly-CSharp.dll

.PHONY: build test pack

.DEFAULT_GOAL := build

build:
	@test -f "$(GAME_ASM)" || { echo "Missing Assembly-CSharp.dll in $(RIMWORLD_DIR). Set RIMWORLD_DIR." >&2; exit 1; }
	dotnet build $(PROJECT) --nologo -p:RimWorldDir="$(RIMWORLD_DIR)"
	@test -f About/About.xml || { echo "Build finished without About/About.xml" >&2; exit 1; }
	@test -f Assemblies/RandomSeeds.dll || { echo "Build finished without Assemblies/RandomSeeds.dll" >&2; exit 1; }
	@test -f Assemblies/libRandomSeedsHook.dylib || { echo "Build finished without Assemblies/libRandomSeedsHook.dylib" >&2; exit 1; }

test: build
	@grep -Fq '<packageId>Animalfox.RandomSeeds</packageId>' About/About.xml || { echo "About.xml packageId is not Animalfox.RandomSeeds" >&2; exit 1; }
	@grep -Fq '<modVersion>0.1.0</modVersion>' About/About.xml || { echo "About.xml modVersion is not 0.1.0" >&2; exit 1; }
	@grep -Fq '<url>https://github.com/Animalfox/RandomSeeds</url>' About/About.xml || { echo "About.xml url is not the GitHub repo" >&2; exit 1; }
	@grep -Fq '<li>1.7</li>' About/About.xml || { echo "About.xml does not declare RimWorld 1.7" >&2; exit 1; }
	@grep -Fq 'Windows' About/About.xml || { echo "About.xml description does not mention Windows" >&2; exit 1; }
	@grep -Fq 'Linux' About/About.xml || { echo "About.xml description does not mention Linux" >&2; exit 1; }
	@grep -Fq 'macOS' About/About.xml || { echo "About.xml description does not mention macOS" >&2; exit 1; }
	@grep -Fq 'Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.' About/About.xml || { echo "About.xml description is missing the Ludeon disclaimer" >&2; exit 1; }
	@test -s Assemblies/RandomSeeds.dll || { echo "Assemblies/RandomSeeds.dll is empty" >&2; exit 1; }
	@test -s Assemblies/libRandomSeedsHook.dylib || { echo "Assemblies/libRandomSeedsHook.dylib is empty" >&2; exit 1; }
	@test -f Defs/ThingDefs_Plants/Animalfox_RandomSeeds.xml || { echo "Missing Defs/ThingDefs_Plants/Animalfox_RandomSeeds.xml" >&2; exit 1; }
	@test -f LICENSE || { echo "Missing LICENSE" >&2; exit 1; }
	@grep -Fq 'MIT License' LICENSE || { echo "LICENSE is not the MIT License" >&2; exit 1; }
	@grep -Fq 'Copyright (c) 2026 Animalfox' LICENSE || { echo "LICENSE copyright is not Animalfox" >&2; exit 1; }
	@echo "Animalfox Random Seeds: build ok"

pack: build
	rm -rf dist/RandomSeeds
	mkdir -p dist/RandomSeeds
	cp -R About Assemblies Defs Languages Patches dist/RandomSeeds/
	cp LICENSE dist/RandomSeeds/LICENSE
	@test -f dist/RandomSeeds/About/About.xml || { echo "dist/RandomSeeds is missing About/About.xml" >&2; exit 1; }
	@test -f dist/RandomSeeds/About/Preview.png || { echo "dist/RandomSeeds is missing About/Preview.png" >&2; exit 1; }
	@test -f dist/RandomSeeds/Assemblies/RandomSeeds.dll || { echo "dist/RandomSeeds is missing Assemblies/RandomSeeds.dll" >&2; exit 1; }
	@test -f dist/RandomSeeds/Assemblies/libRandomSeedsHook.dylib || { echo "dist/RandomSeeds is missing Assemblies/libRandomSeedsHook.dylib" >&2; exit 1; }
	@test -f dist/RandomSeeds/Defs/ThingDefs_Plants/Animalfox_RandomSeeds.xml || { echo "dist/RandomSeeds is missing Defs/ThingDefs_Plants/Animalfox_RandomSeeds.xml" >&2; exit 1; }
	@test -f "dist/RandomSeeds/Languages/English/Keyed/RandomSeeds.xml" || { echo "dist/RandomSeeds is missing Languages/English/Keyed/RandomSeeds.xml" >&2; exit 1; }
	@test -f "dist/RandomSeeds/Languages/English/DefInjected/ThingDef/Animalfox_RandomSeeds.xml" || { echo "dist/RandomSeeds is missing Languages/English/DefInjected/ThingDef/Animalfox_RandomSeeds.xml" >&2; exit 1; }
	@test -f "dist/RandomSeeds/Languages/Russian (Русский)/Keyed/RandomSeeds.xml" || { echo "dist/RandomSeeds is missing Languages/Russian (Русский)/Keyed/RandomSeeds.xml" >&2; exit 1; }
	@test -f "dist/RandomSeeds/Languages/Russian (Русский)/DefInjected/ThingDef/Animalfox_RandomSeeds.xml" || { echo "dist/RandomSeeds is missing Languages/Russian (Русский)/DefInjected/ThingDef/Animalfox_RandomSeeds.xml" >&2; exit 1; }
	@test -f dist/RandomSeeds/Patches/RandomSeeds_GrowerSow.xml || { echo "dist/RandomSeeds is missing Patches/RandomSeeds_GrowerSow.xml" >&2; exit 1; }
	@test -f dist/RandomSeeds/LICENSE || { echo "dist/RandomSeeds is missing LICENSE" >&2; exit 1; }
	@test ! -d dist/RandomSeeds/Source || { echo "dist/RandomSeeds must not contain Source" >&2; exit 1; }
	@test ! -d dist/RandomSeeds/docs || { echo "dist/RandomSeeds must not contain docs" >&2; exit 1; }
	@echo "Animalfox Random Seeds: pack ok"
