using RimWorld;
using Verse;
using Verse.AI;

namespace AnimalfoxRandomSeeds;

public class RandomSeedsLiveZoneProbe : GameComponent
{
    public const string CommandLineFlag = "animalfox-verify-random-seeds-save";
    public const string SaveName = "RandomSeedsLiveProbe";
    public const string DoneLine = "Animalfox Random Seeds random-seeds live probe: done";
    public const string FailPrefix = "Animalfox Random Seeds random-seeds live FAIL:";

    public static bool IsActive => GenCommandLine.CommandLineArgPassed(CommandLineFlag);

    private bool isFinished;
    private bool didScan;
    private int waitTicks;
    private readonly Dictionary<int, string> wildPlantIds = [];
    private readonly Dictionary<int, string> keptPlantIds = [];

    public RandomSeedsLiveZoneProbe(Game game)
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
        if (!didScan)
        {
            if (!TryScan(map))
            {
                FinishFail("could not scan live random-seeds zone");
            }

            return;
        }

        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            Job? job = pawn.CurJob;
            if (job?.def == JobDefOf.CutPlant && job.targetA.Thing is Plant cutPlant && keptPlantIds.ContainsKey(cutPlant.thingIDNumber))
            {
                FinishFail($"cut kept plant {cutPlant.def.defName} id={cutPlant.thingIDNumber} cell={cutPlant.Position} pawn={pawn.LabelShort} workGiver={job.workGiverDef?.defName ?? "none"}");
                return;
            }
        }

        if (waitTicks % 120 == 0)
        {
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                Job? job = pawn.CurJob;
                Log.Message(
                    $"Animalfox Random Seeds random-seeds live pawn={pawn.LabelShort} job={job?.def.defName ?? "none"} target={job?.targetA.Thing?.def.defName ?? job?.targetA.Cell.ToString() ?? "none"}");
            }
        }

        if (WildPlantsGone() && waitTicks >= 8000)
        {
            Finish(map);
            return;
        }

        if (waitTicks > 20000)
        {
            Finish(map);
        }
    }

    private bool TryScan(Map map)
    {
        Zone_Growing? zone = map.zoneManager.AllZones.OfType<Zone_Growing>()
            .FirstOrDefault(candidate => RandomSeeds.IsSentinel(candidate.GetPlantDefToGrow()));
        if (zone == null)
        {
            FinishFail("random-seeds growing zone missing");
            return true;
        }

        Pawn? grower = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(pawn =>
            pawn.workSettings != null && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing));
        if (grower == null)
        {
            FinishFail("no growing pawn");
            return true;
        }

        foreach (IntVec3 cell in zone.Cells)
        {
            Plant? plant = cell.GetPlant(map);
            if (plant == null)
            {
                continue;
            }

            IPlantToGrowSettable growerSettable = zone;
            if (RandomSeeds.ShouldKeepPlant(plant, growerSettable))
            {
                keptPlantIds[plant.thingIDNumber] = plant.def.defName;
            }
            else
            {
                wildPlantIds[plant.thingIDNumber] = plant.def.defName;
            }
        }

        Log.Message(
            $"Animalfox Random Seeds random-seeds live zone cells={zone.Cells.Count} kept={keptPlantIds.Count} wild={wildPlantIds.Count} pawn={grower.LabelShort}");
        foreach ((int id, string defName) in wildPlantIds)
        {
            Plant? plant = FindPlant(map, id);
            Log.Message($"Animalfox Random Seeds random-seeds live wild id={id} plant={defName} cell={plant?.Position.ToString() ?? "gone"}");
        }

        if (!LogGrowerSowDecisions(map, grower, zone))
        {
            return true;
        }

        didScan = true;
        Log.Message("Animalfox Random Seeds random-seeds live probe: started");
        return true;
    }

    private bool LogGrowerSowDecisions(Map map, Pawn grower, Zone_Growing zone)
    {
        WorkGiverDef? giverDef = DefDatabase<WorkGiverDef>.GetNamedSilentFail("GrowerSow");
        if (giverDef?.Worker is not WorkGiver_GrowerSow sow)
        {
            FinishFail("GrowerSow worker missing");
            return false;
        }

        foreach (IntVec3 cell in zone.Cells)
        {
            bool hasJob = sow.HasJobOnCell(grower, cell);
            Job? job = sow.JobOnCell(grower, cell);
            Plant? plant = cell.GetPlant(map);
            string plantName = plant?.def.defName ?? "none";
            string jobName = job?.def.defName ?? "none";
            Log.Message(
                $"Animalfox Random Seeds random-seeds live cell={cell} plant={plantName} sown={plant?.sown ?? false} hasJob={hasJob} job={jobName}");
            if (hasJob != (job != null))
            {
                FinishFail($"HasJobOnCell and JobOnCell disagree at {cell}");
                return false;
            }

            if (plant != null && RandomSeeds.ShouldKeepPlant(plant, zone) && job?.def == JobDefOf.CutPlant)
            {
                FinishFail($"GrowerSow still offers CutPlant on kept {plant.def.defName} at {cell}");
                return false;
            }

            if (plant != null && !RandomSeeds.ShouldKeepPlant(plant, zone) && job?.def != JobDefOf.CutPlant)
            {
                FinishFail($"GrowerSow did not offer CutPlant on wild {plant.def.defName} at {cell}");
                return false;
            }
        }

        return true;
    }

    private bool TryAddZoneTree(Map map, Zone_Growing zone)
    {
        ThingDef? treeDef = DefDatabase<ThingDef>.GetNamedSilentFail("Plant_TreePoplar");
        if (treeDef == null)
        {
            return false;
        }

        foreach (IntVec3 cell in zone.Cells)
        {
            for (int i = 0; i < 8; i++)
            {
                IntVec3 adjacent = cell + GenAdj.AdjacentCells[i];
                if (!adjacent.InBounds(map) || zone.Cells.Contains(adjacent) || adjacent.Fogged(map))
                {
                    continue;
                }

                if (!adjacent.Standable(map) || adjacent.GetEdifice(map) != null)
                {
                    continue;
                }

                if (map.fertilityGrid.FertilityAt(adjacent) < treeDef.plant.fertilityMin)
                {
                    continue;
                }

                foreach (Thing thing in adjacent.GetThingList(map).ToList())
                {
                    if (thing is Plant existing)
                    {
                        existing.Destroy();
                    }
                }

                Plant tree = (Plant)ThingMaker.MakeThing(treeDef);
                tree.sown = false;
                GenSpawn.Spawn(tree, adjacent, map);
                tree.Growth = 0.45f;
                zone.AddCell(adjacent);
                wildPlantIds[tree.thingIDNumber] = tree.def.defName;
                Log.Message($"Animalfox Random Seeds random-seeds live added wild tree id={tree.thingIDNumber} cell={adjacent}");
                return true;
            }
        }

        return false;
    }

    private bool WildPlantsGone()
    {
        Map? map = Find.CurrentMap;
        if (map == null)
        {
            return false;
        }

        foreach (int id in wildPlantIds.Keys)
        {
            if (FindPlant(map, id) != null)
            {
                return false;
            }
        }

        return wildPlantIds.Count > 0;
    }

    private void Finish(Map map)
    {
        bool failed = false;
        foreach ((int id, string defName) in keptPlantIds)
        {
            Plant? plant = FindPlant(map, id);
            if (plant == null)
            {
                Log.Message($"{FailPrefix} kept sown plant {defName} id={id} was removed");
                failed = true;
            }
            else
            {
                Log.Message($"Animalfox Random Seeds random-seeds live kept {defName} id={id} cell={plant.Position} sown={plant.sown}");
            }
        }

        foreach ((int id, string defName) in wildPlantIds)
        {
            Plant? plant = FindPlant(map, id);
            if (plant != null)
            {
                Log.Message($"{FailPrefix} wild {defName} id={id} was kept at {plant.Position}");
                failed = true;
            }
            else
            {
                Log.Message($"Animalfox Random Seeds random-seeds live wild {defName} id={id} was cut");
            }
        }

        if (failed)
        {
            FinishFail("live random-seeds zone still has wild plants or lost kept crops");
            return;
        }

        Log.Message(DoneLine);
        isFinished = true;
    }

    private static Plant? FindPlant(Map map, int thingId)
    {
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant))
        {
            if (thing.thingIDNumber == thingId)
            {
                return thing as Plant;
            }
        }

        return null;
    }

    private void FinishFail(string reason)
    {
        Log.Message($"{FailPrefix} {reason}");
        isFinished = true;
    }
}
