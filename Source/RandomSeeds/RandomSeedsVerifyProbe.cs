using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace AnimalfoxRandomSeeds;

public class RandomSeedsVerifyProbe : GameComponent
{
    public const string CommandLineFlag = "animalfox-verify-random-seeds";
    public const string AvailablePrefix = "Animalfox Random Seeds random-seeds available:";
    public const string DoneLine = "Animalfox Random Seeds random-seeds probe: done";
    public const string FailPrefix = "Animalfox Random Seeds random-seeds FAIL:";

    public static bool IsActive => GenCommandLine.CommandLineArgPassed(CommandLineFlag);

    private bool isFinished;
    private bool defaultChecked;
    private int waitTicks;
    private Zone_Growing? probeZone;
    private List<ThingDef> available = [];

    public RandomSeedsVerifyProbe(Game game)
    {
    }

    public override void GameComponentTick()
    {
        if (!IsActive || isFinished)
        {
            return;
        }

        Map? map = Find.CurrentMap;
        if (map == null || Current.ProgramState != ProgramState.Playing)
        {
            return;
        }

        waitTicks++;
        if (probeZone == null)
        {
            if (waitTicks < 30)
            {
                return;
            }

            if (!TryStartProbe(map))
            {
                FinishFail("could not create random-seeds growing zone");
            }

            return;
        }

        if (!defaultChecked)
        {
            if (waitTicks < 90)
            {
                return;
            }

            defaultChecked = true;
            ThingDef? sentinel = RandomSeeds.SentinelDef;
            if (sentinel == null || !CheckNewZoneDefault(probeZone, sentinel) || isFinished)
            {
                if (!isFinished)
                {
                    FinishFail("sentinel def missing");
                }

                return;
            }
        }

        if (TryFinish(map) || waitTicks > 20000)
        {
            if (!isFinished)
            {
                FinishFail("timed out waiting for random-seeds sowing");
            }
        }
    }

    private bool TryStartProbe(Map map)
    {
        ThingDef? sentinel = RandomSeeds.SentinelDef;
        if (sentinel == null)
        {
            FinishFail("sentinel def missing");
            return true;
        }

        List<IntVec3> cells = FindProbeCells(map, 12);
        if (cells.Count < 4)
        {
            return false;
        }

        new Designator_ZoneAdd_Growing().DesignateMultiCell(cells);
        if (cells[0].GetZone(map) is not Zone_Growing zone)
        {
            FinishFail("growing designator did not place a zone");
            return true;
        }

        probeZone = zone;
        return true;
    }

    private bool CheckNewZoneDefault(Zone_Growing zone, ThingDef sentinel)
    {
        Find.Selector.ClearSelection();
        Find.Selector.Select(zone);
        Command_SetPlantToGrow gizmo = PlantToGrowSettableUtility.SetPlantToGrowCommand(zone);
        Log.Message($"Animalfox Random Seeds random-seeds gizmo: {gizmo.Label}");
        if (!gizmo.Label.Contains(sentinel.LabelCap))
        {
            FinishFail($"new zone gizmo was {gizmo.Label}, not {sentinel.LabelCap}");
            return false;
        }

        ThingDef defaultPlant = zone.GetPlantDefToGrow();
        if (!RandomSeeds.IsSentinel(defaultPlant))
        {
            FinishFail($"new zone default was {defaultPlant.defName}, not {RandomSeeds.DefName}");
            return true;
        }

        Log.Message($"Animalfox Random Seeds random-seeds default: {defaultPlant.defName}");

        zone.SetPlantDefToGrow(ThingDefOf.Plant_Potato);
        if (zone.GetPlantDefToGrow() != ThingDefOf.Plant_Potato)
        {
            FinishFail("explicit potato choice did not stick");
            return true;
        }

        if (!TryChooseRandomSeedsFromMenu(zone))
        {
            return true;
        }

        probeZone = zone;
        available = RandomSeeds.AvailableSeedsFor(zone);
        Log.Message($"{AvailablePrefix} {string.Join(",", available.Select(def => def.defName))}");
        Map map = zone.Map;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.workSettings == null)
            {
                continue;
            }

            if (!pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing))
            {
                pawn.workSettings.SetPriority(WorkTypeDefOf.Growing, 1);
            }
        }

        Find.TickManager.CurTimeSpeed = TimeSpeed.Superfast;
        return true;
    }

    private bool TryFinish(Map map)
    {
        if (probeZone == null)
        {
            return false;
        }

        List<string> sown = [];
        HashSet<string> sownDefs = [];
        bool failed = false;
        int emptyCells = 0;
        foreach (IntVec3 cell in probeZone.Cells)
        {
            Plant? plant = cell.GetPlant(map);
            if (plant == null)
            {
                emptyCells++;
                continue;
            }

            if (RandomSeeds.IsSentinel(plant.def))
            {
                Log.Message($"{FailPrefix} sentinel spawned at {cell}");
                failed = true;
                continue;
            }

            sown.Add($"{cell}={plant.def.defName}");
            sownDefs.Add(plant.def.defName);
            if (available.All(def => def != plant.def))
            {
                Log.Message($"{FailPrefix} sown plant {plant.def.defName} is outside the available list");
                failed = true;
            }
        }

        bool enoughVariety = available.Count <= 1 || sownDefs.Count >= 2;
        bool enoughSown = sown.Count >= Math.Min(4, probeZone.cells.Count);
        if (!failed && enoughSown && enoughVariety && emptyCells == 0)
        {
            foreach (IntVec3 cell in probeZone.Cells)
            {
                Plant plant = cell.GetPlant(map)!;
                bool isCrop = plant.IsCrop;
                bool deliberatelyCultivated = plant.DeliberatelyCultivated();
                Log.Message($"Animalfox Random Seeds random-seeds identity cell={cell} plant={plant.def.defName} IsCrop={isCrop} DeliberatelyCultivated={deliberatelyCultivated}");
                if (!isCrop || !deliberatelyCultivated)
                {
                    FinishFail($"sown plant {plant.def.defName} at {cell} IsCrop={isCrop} DeliberatelyCultivated={deliberatelyCultivated}");
                    return true;
                }
            }

            Log.Message($"Animalfox Random Seeds random-seeds sown defs: {string.Join(",", sownDefs.OrderBy(name => name))}");
            Log.Message(DoneLine);
            isFinished = true;
            return true;
        }

        if (failed && emptyCells == 0)
        {
            FinishFail("probe found illegal sown plants");
            return true;
        }

        return false;
    }

    private bool TryChooseRandomSeedsFromMenu(Zone_Growing zone)
    {
        ThingDef? sentinel = RandomSeeds.SentinelDef;
        if (sentinel == null)
        {
            FinishFail("sentinel def missing");
            return false;
        }

        Find.Selector.ClearSelection();
        Find.Selector.Select(zone);
        Command_SetPlantToGrow command = PlantToGrowSettableUtility.SetPlantToGrowCommand(zone);
        command.ProcessInput(new Event());
        FloatMenu? menu = Find.WindowStack.WindowOfType<FloatMenu>();
        if (menu == null)
        {
            FinishFail("plant menu did not open");
            return false;
        }

        FieldInfo? optionsField = typeof(FloatMenu).GetField("options", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (optionsField?.GetValue(menu) is not List<FloatMenuOption> options)
        {
            Find.WindowStack.TryRemove(menu);
            FinishFail("plant menu options missing");
            return false;
        }

        string wanted = sentinel.LabelCap;
        FloatMenuOption? randomOption = options.FirstOrDefault(option => option.Label == wanted);
        if (randomOption == null)
        {
            Find.WindowStack.TryRemove(menu);
            FinishFail("random seeds menu option missing");
            return false;
        }

        Log.Message($"Animalfox Random Seeds random-seeds menu option: {randomOption.Label}");

        randomOption.Chosen(false, menu);
        Find.WindowStack.TryRemove(menu);
        if (!RandomSeeds.IsSentinel(zone.GetPlantDefToGrow()))
        {
            FinishFail("menu did not set random seeds");
            return false;
        }

        Log.Message("Animalfox Random Seeds random-seeds menu: ok");
        return true;
    }

    private void FinishFail(string reason)
    {
        Log.Message($"{FailPrefix} {reason}");
        isFinished = true;
    }

    private static List<IntVec3> FindProbeCells(Map map, int wanted)
    {
        foreach (IntVec3 start in map.AllCells)
        {
            if (!CanProbeCell(start, map))
            {
                continue;
            }

            List<IntVec3> cells = [start];
            HashSet<IntVec3> seen = [start];
            for (int i = 0; i < cells.Count && cells.Count < wanted; i++)
            {
                foreach (IntVec3 dir in GenAdj.CardinalDirections)
                {
                    IntVec3 next = cells[i] + dir;
                    if (!next.InBounds(map) || !seen.Add(next) || !CanProbeCell(next, map))
                    {
                        continue;
                    }

                    cells.Add(next);
                    if (cells.Count >= wanted)
                    {
                        break;
                    }
                }
            }

            if (cells.Count >= wanted)
            {
                return cells;
            }
        }

        return [];
    }

    private static bool CanProbeCell(IntVec3 cell, Map map) =>
        cell.Standable(map)
        && !cell.Fogged(map)
        && cell.GetZone(map) == null
        && map.fertilityGrid.FertilityAt(cell) >= 1f
        && cell.GetPlant(map) == null
        && cell.GetEdifice(map) == null;
}
