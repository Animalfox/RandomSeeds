# Public developer entry. The repository folder is the RimWorld mod.
RIMWORLD_DIR ?= $(HOME)/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app
PROJECT := Source/RandomSeeds/RandomSeeds.csproj
GAME_ASM := $(RIMWORLD_DIR)/Contents/MacOS/Assembly-CSharp.dll

.PHONY: build test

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
	@grep -Fq '<li>1.7</li>' About/About.xml || { echo "About.xml does not declare RimWorld 1.7" >&2; exit 1; }
	@test -s Assemblies/RandomSeeds.dll || { echo "Assemblies/RandomSeeds.dll is empty" >&2; exit 1; }
	@test -s Assemblies/libRandomSeedsHook.dylib || { echo "Assemblies/libRandomSeedsHook.dylib is empty" >&2; exit 1; }
	@test -f Defs/ThingDefs_Plants/Animalfox_RandomSeeds.xml || { echo "Missing Defs/ThingDefs_Plants/Animalfox_RandomSeeds.xml" >&2; exit 1; }
	@test -f LICENSE || { echo "Missing LICENSE" >&2; exit 1; }
	@grep -Fq 'MIT License' LICENSE || { echo "LICENSE is not the MIT License" >&2; exit 1; }
	@grep -Fq 'Copyright (c) 2026 Animalfox' LICENSE || { echo "LICENSE copyright is not Animalfox" >&2; exit 1; }
	@echo "Animalfox Random Seeds: build ok"
