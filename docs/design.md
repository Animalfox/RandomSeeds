# Animalfox Random Seeds design

Animalfox Random Seeds exists so a colony start does not force a crop decision.

## Why the mod exists

Vanilla RimWorld makes the first sowing a crop choice. You place a growing zone, then you still have to decide rice, potato, or corn. That choice spends time at the start and pulls attention away from play.

A new vanilla growing zone also starts on potato. In RimWorld 1.7, `Zone_Growing.get_PlantDefToGrow` writes `Plant_Potato` when `plantDefToGrow` is empty. A polluted zone gets `Plant_Toxipotato` instead. The player did not ask for either crop.

The useful default is no crop choice. The player wants a bed of plants. Which plant grows there can wait. If the player later wants one crop, the sow menu still offers it.

## What stays vanilla

The map, factions, needs, jobs, and combat stay vanilla. The player still runs a colony. The mod changes only which plant is chosen at sow time.

The vanilla top-down view stays the only view.

## How sowing works

The `Animalfox_RandomSeeds` marker sits in the sow menu next to ordinary plants.

A new growing zone starts with that marker until the player picks a crop. A plant pot keeps its vanilla default until the player chooses **sow anything**.

When a pawn starts sowing a marked cell, the mod picks a real plant from the current list of available plants. Each cell picks on its own.

An already sown plant stays if the zone can still sow it. The mod does not cut that plant only to sow the cell again.

## Scope boundary

The mod adds no new plants, zones, or jobs. It picks a plant from what RimWorld already allows in that cell.
