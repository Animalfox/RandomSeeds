using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;

namespace AnimalfoxRandomSeeds;

public class RandomSeedsSowLoopProbe : GameComponent
{
    public const string CommandLineFlag = "animalfox-verify-random-seeds-loop";
    public const string DoneLine = "Animalfox Random Seeds random-seeds loop probe: done";
    public const string FailPrefix = "Animalfox Random Seeds random-seeds loop FAIL:";

    public static bool IsActive => GenCommandLine.CommandLineArgPassed(CommandLineFlag);

    private bool isFinished;
    private int waitTicks;
    private Zone_Growing? probeZone;
    private readonly Dictionary<IntVec3, int> sownPlantIds = [];
    private readonly Dictionary<IntVec3, int> sowCounts = [];
    private readonly Dictionary<IntVec3, int> cutCounts = [];
    private bool sawLoop;

    public RandomSeedsSowLoopProbe(Game game)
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
                if (waitTicks > 600)
                {
                    FinishFail("could not create 7x7 random-seeds growing zone");
                }
            }

            return;
        }

        ObserveZone(map);
        if (sawLoop)
        {
            FinishFail("pawn cut and resowed the same random-seeds cell");
            return;
        }

        if (ZoneFullySown(map) && waitTicks >= 2500)
        {
            FinishOk(map);
            return;
        }

        if (waitTicks > 20000)
        {
            FinishFail("timed out waiting for 7x7 random-seeds sowing");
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

        List<IntVec3>? cells = FindSquare(map, 7);
        if (cells == null)
        {
            return false;
        }

        Zone_Growing zone = new(map.zoneManager);
        map.zoneManager.RegisterZone(zone);
        foreach (IntVec3 cell in cells)
        {
            zone.AddCell(cell);
        }

        zone.SetPlantDefToGrow(sentinel);
        probeZone = zone;
        Log.Message($"Animalfox Random Seeds random-seeds loop zone cells={zone.Cells.Count} first={zone.Cells[0]}");
        LogAvailable(zone);
        LogHookState();
        LogCellJobs(map, zone);

        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.workSettings == null || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing))
            {
                continue;
            }

            pawn.workSettings.SetPriority(WorkTypeDefOf.Growing, 1);
        }

        Find.TickManager.CurTimeSpeed = TimeSpeed.Superfast;
        Log.Message("Animalfox Random Seeds random-seeds loop probe: started");
        return true;
    }

    private void ObserveZone(Map map)
    {
        if (probeZone == null)
        {
            return;
        }

        foreach (IntVec3 cell in probeZone.Cells)
        {
            Plant? plant = cell.GetPlant(map);
            if (plant == null || !plant.sown || RandomSeeds.IsSentinel(plant.def))
            {
                continue;
            }

            if (!sownPlantIds.TryGetValue(cell, out int knownId))
            {
                sownPlantIds[cell] = plant.thingIDNumber;
                sowCounts[cell] = sowCounts.GetValueOrDefault(cell) + 1;
                Log.Message($"Animalfox Random Seeds random-seeds loop sown cell={cell} plant={plant.def.defName} id={plant.thingIDNumber} sowCount={sowCounts[cell]}");
                continue;
            }

            if (plant.thingIDNumber != knownId)
            {
                sowCounts[cell] = sowCounts.GetValueOrDefault(cell) + 1;
                Log.Message($"Animalfox Random Seeds random-seeds loop resown cell={cell} plant={plant.def.defName} oldId={knownId} newId={plant.thingIDNumber} sowCount={sowCounts[cell]}");
                sownPlantIds[cell] = plant.thingIDNumber;
                sawLoop = true;
            }
        }

        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            Job? job = pawn.CurJob;
            if (job == null)
            {
                continue;
            }

            if (job.def == JobDefOf.CutPlant && job.targetA.Thing is Plant cutPlant && probeZone.Cells.Contains(cutPlant.Position) && sownPlantIds.ContainsKey(cutPlant.Position))
            {
                cutCounts[cutPlant.Position] = cutCounts.GetValueOrDefault(cutPlant.Position) + 1;
                ThingDef? wanted = WorkGiver_Grower.CalculateWantedPlantDef(cutPlant.Position, map);
                ThingDef? resolved = RandomSeeds.WantedPlantDefForCell(cutPlant.Position, map);
                FieldInfo? wantedField = typeof(WorkGiver_Grower).GetField("wantedPlantDef", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                ThingDef? cached = wantedField?.GetValue(null) as ThingDef;
                IPlantToGrowSettable? grower = cutPlant.Position.GetPlantToGrowSettable(map);
                Plant? cellPlant = cutPlant.Position.GetPlant(map);
                bool keep = grower != null && RandomSeeds.ShouldKeepPlant(cutPlant, grower);
                bool available = grower != null && RandomSeeds.AvailableSeedsFor(grower).Contains(cutPlant.def);
                Log.Message(
                    $"Animalfox Random Seeds random-seeds loop cut cell={cutPlant.Position} plant={cutPlant.def.defName} id={cutPlant.thingIDNumber} sown={cutPlant.sown} cellPlant={cellPlant?.def.defName ?? "none"} keep={keep} available={available} resolved={resolved?.defName ?? "none"} wanted={wanted?.defName ?? "none"} cached={cached?.defName ?? "none"} grower={grower?.GetPlantDefToGrow()?.defName ?? "none"} workGiver={job.workGiverDef?.defName ?? "none"} pawn={pawn.LabelShort} cutCount={cutCounts[cutPlant.Position]}");
                if (RandomSeeds.ShouldKeepPlant(cutPlant, probeZone))
                {
                    sawLoop = true;
                }
            }
        }
    }

    private bool ZoneFullySown(Map map)
    {
        if (probeZone == null)
        {
            return false;
        }

        foreach (IntVec3 cell in probeZone.Cells)
        {
            Plant? plant = cell.GetPlant(map);
            if (plant == null || !plant.sown || RandomSeeds.IsSentinel(plant.def))
            {
                return false;
            }
        }

        return probeZone.Cells.Count == 49;
    }

    private void FinishOk(Map map)
    {
        if (probeZone == null)
        {
            FinishFail("probe zone missing");
            return;
        }

        foreach (IntVec3 cell in probeZone.Cells)
        {
            Plant plant = cell.GetPlant(map)!;
            Log.Message($"Animalfox Random Seeds random-seeds loop keep cell={cell} plant={plant.def.defName} id={plant.thingIDNumber} sowCount={sowCounts.GetValueOrDefault(cell)} cutCount={cutCounts.GetValueOrDefault(cell)}");
        }

        Log.Message(DoneLine);
        isFinished = true;
    }

    private void FinishFail(string reason)
    {
        if (probeZone != null && Find.CurrentMap != null)
        {
            foreach (IntVec3 cell in probeZone.Cells)
            {
                Plant? plant = cell.GetPlant(Find.CurrentMap);
                Log.Message($"Animalfox Random Seeds random-seeds loop end cell={cell} plant={plant?.def.defName ?? "none"} sown={plant?.sown} sowCount={sowCounts.GetValueOrDefault(cell)} cutCount={cutCounts.GetValueOrDefault(cell)}");
            }
        }

        Log.Message($"{FailPrefix} {reason}");
        isFinished = true;
    }

    private static void LogAvailable(Zone_Growing zone)
    {
        List<ThingDef> available = RandomSeeds.AvailableSeedsFor(zone);
        Log.Message($"Animalfox Random Seeds random-seeds loop available: {string.Join(",", available.Select(def => def.defName))}");
        foreach (ThingDef def in available)
        {
            Log.Message($"Animalfox Random Seeds random-seeds loop seed={def.defName} blockAdjacentSow={def.plant.blockAdjacentSow}");
        }
    }

    private static void LogHookState()
    {
        MethodInfo? wanted = typeof(WorkGiver_Grower).GetMethod(nameof(WorkGiver_Grower.CalculateWantedPlantDef), BindingFlags.Static | BindingFlags.Public);
        MethodInfo? jobOnCell = typeof(WorkGiver_GrowerSow).GetMethod(nameof(WorkGiver_GrowerSow.JobOnCell), BindingFlags.Instance | BindingFlags.Public);
        MethodInfo? hasJob = typeof(WorkGiver_Scanner).GetMethod(nameof(WorkGiver_Scanner.HasJobOnCell), BindingFlags.Instance | BindingFlags.Public);
        MethodInfo? cells = typeof(WorkGiver_Grower).GetMethod(nameof(WorkGiver_Grower.PotentialWorkCellsGlobal), BindingFlags.Instance | BindingFlags.Public);
        Log.Message(
            $"Animalfox Random Seeds random-seeds loop hooks wantedPatched={wanted != null && NativeHook.IsPatched(wanted)} jobOnCellPatched={jobOnCell != null && NativeHook.IsPatched(jobOnCell)} hasJobPatched={hasJob != null && NativeHook.IsPatched(hasJob)} cellsPatched={cells != null && NativeHook.IsPatched(cells)}");
    }

    private static void LogCellJobs(Map map, Zone_Growing zone)
    {
        Pawn? grower = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(pawn =>
            pawn.workSettings != null && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing));
        WorkGiverDef? giverDef = DefDatabase<WorkGiverDef>.GetNamedSilentFail("GrowerSow");
        if (grower == null || giverDef?.Worker is not WorkGiver_GrowerSow sow)
        {
            return;
        }

        FieldInfo? wantedField = typeof(WorkGiver_Grower).GetField("wantedPlantDef", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        foreach (IntVec3 cell in zone.Cells)
        {
            wantedField?.SetValue(null, null);
            bool hasJob = sow.HasJobOnCell(grower, cell);
            Job? job = sow.JobOnCell(grower, cell);
            Plant? plant = cell.GetPlant(map);
            ThingDef? wanted = WorkGiver_Grower.CalculateWantedPlantDef(cell, map);
            ThingDef? cached = wantedField?.GetValue(null) as ThingDef;
            Log.Message(
                $"Animalfox Random Seeds random-seeds loop job cell={cell} plant={plant?.def.defName ?? "none"} wanted={wanted?.defName ?? "none"} cached={cached?.defName ?? "none"} hasJob={hasJob} job={job?.def.defName ?? "none"} sowDef={job?.plantDefToSow?.defName ?? "none"}");
        }
    }

    private static List<IntVec3>? FindSquare(Map map, int size)
    {
        foreach (IntVec3 origin in map.AllCells)
        {
            List<IntVec3> cells = [];
            bool ok = true;
            for (int z = 0; z < size && ok; z++)
            {
                for (int x = 0; x < size; x++)
                {
                    IntVec3 cell = new(origin.x + x, 0, origin.z + z);
                    if (!IsOpenFarmCell(cell, map))
                    {
                        ok = false;
                        break;
                    }

                    cells.Add(cell);
                }
            }

            if (ok && cells.Count == size * size)
            {
                return cells;
            }
        }

        return null;
    }

    private static bool IsOpenFarmCell(IntVec3 cell, Map map)
    {
        if (!cell.InBounds(map) || !cell.Standable(map) || cell.Fogged(map) || cell.GetZone(map) != null)
        {
            return false;
        }

        if (map.fertilityGrid.FertilityAt(cell) < 0.7f)
        {
            return false;
        }

        return cell.GetEdifice(map) == null;
    }
}
