using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;

namespace AnimalfoxRandomSeeds;

public class RandomSeedsLeftoverProbe : GameComponent
{
    public const string CommandLineFlag = "animalfox-verify-random-seeds-leftover";
    public const string DoneLine = "Animalfox Random Seeds random-seeds leftover probe: done";
    public const string FailPrefix = "Animalfox Random Seeds random-seeds leftover FAIL:";

    public static bool IsActive => GenCommandLine.CommandLineArgPassed(CommandLineFlag);

    private bool isFinished;
    private int waitTicks;
    private Zone_Growing? probeZone;
    private readonly Dictionary<int, string> keptPlantIds = [];
    private readonly Dictionary<int, string> wildPlantIds = [];
    private readonly List<IntVec3> wildCells = [];
    private bool sawCutJob;
    private bool sawResowOnKeptCell;

    public RandomSeedsLeftoverProbe(Game game)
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
                FinishFail("could not create leftover-plant growing zone");
            }

            return;
        }

        ObserveJobs(map);
        if (KeptPlantsRemoved(map))
        {
            FinishProbe(map);
            return;
        }

        if (WildCellsResown(map) && waitTicks >= 2500)
        {
            FinishProbe(map);
            return;
        }

        if (waitTicks > 20000)
        {
            FinishProbe(map);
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

        List<IntVec3> cells = FindProbeCells(map, 8);
        if (cells.Count < 8)
        {
            return false;
        }

        string[] sownDefs = ["Plant_Potato", "Plant_Haygrass", "Plant_Corn", "Plant_Rice", "Plant_Strawberry"];
        for (int i = 0; i < sownDefs.Length; i++)
        {
            Plant? plant = SpawnPlant(map, cells[i], sownDefs[i], sown: true);
            if (plant == null)
            {
                FinishFail($"could not spawn sown {sownDefs[i]}");
                return true;
            }

            keptPlantIds[plant.thingIDNumber] = plant.def.defName;
        }

        (string defName, int cellIndex)[] wildSpawns =
        [
            ("Plant_Grass", 5),
            ("Plant_Bush", 6),
            ("Plant_TreePoplar", 7),
        ];
        foreach ((string defName, int cellIndex) in wildSpawns)
        {
            Plant? wild = SpawnPlant(map, cells[cellIndex], defName, sown: false);
            if (wild == null)
            {
                FinishFail($"could not spawn wild {defName}");
                return true;
            }

            wildPlantIds[wild.thingIDNumber] = defName;
            wildCells.Add(cells[cellIndex]);
        }

        Zone_Growing zone = new(map.zoneManager);
        map.zoneManager.RegisterZone(zone);
        foreach (IntVec3 cell in cells)
        {
            zone.AddCell(cell);
        }

        zone.SetPlantDefToGrow(sentinel);
        probeZone = zone;

        Pawn? grower = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(pawn =>
            pawn.workSettings != null && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing));
        if (grower == null)
        {
            FinishFail("no growing pawn");
            return true;
        }

        LogHookState();
        WorkGiver_GrowerSow sowGiver = new()
        {
            def = DefDatabase<WorkGiverDef>.GetNamed("GrowerSow")
        };
        FieldInfo? wantedField = typeof(WorkGiver_Grower).GetField("wantedPlantDef", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        foreach (IntVec3 cell in cells.AsEnumerable().Reverse())
        {
            wantedField?.SetValue(null, null);
            bool hasJob = sowGiver.HasJobOnCell(grower, cell);
            Job? job = sowGiver.JobOnCell(grower, cell);
            Plant? plant = cell.GetPlant(map);
            ThingDef? wanted = WorkGiver_Grower.CalculateWantedPlantDef(cell, map);
            ThingDef? cached = wantedField?.GetValue(null) as ThingDef;
            Log.Message(
                $"Animalfox Random Seeds random-seeds leftover job cell={cell} plant={plant?.def.defName ?? "none"} sown={plant?.sown} wanted={wanted?.defName ?? "none"} cached={cached?.defName ?? "none"} hasJob={hasJob} job={job?.def.defName ?? "none"} target={job?.targetA.Thing?.def.defName ?? job?.targetA.Cell.ToString() ?? "none"}");
            if (hasJob != (job != null))
            {
                FinishFail($"HasJobOnCell and JobOnCell desynced at {cell}: hasJob={hasJob} job={job?.def.defName ?? "none"}");
                return true;
            }

            if (plant is { sown: true } && hasJob && job?.def == JobDefOf.CutPlant && job.targetA.Thing == plant)
            {
                FinishFail($"sow giver still wants to cut kept plant {plant.def.defName} at {cell}");
                return true;
            }

            if (plant is { sown: false } && job?.def != JobDefOf.CutPlant)
            {
                FinishFail($"sow giver did not cut wild {plant.def.defName} at {cell}: hasJob={hasJob} job={job?.def.defName ?? "none"}");
                return true;
            }
        }

        if (!LogJobGiverScan(map, grower, sowGiver, wantedField))
        {
            return true;
        }

        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.workSettings == null || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Growing))
            {
                continue;
            }

            pawn.workSettings.SetPriority(WorkTypeDefOf.Growing, 1);
        }

        Find.TickManager.CurTimeSpeed = TimeSpeed.Superfast;
        Log.Message("Animalfox Random Seeds random-seeds leftover probe: started");
        return true;
    }

    private void ObserveJobs(Map map)
    {
        if (probeZone == null)
        {
            return;
        }

        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            Job? job = pawn.CurJob;
            if (job == null)
            {
                continue;
            }

            if (job.def == JobDefOf.CutPlant && job.targetA.Thing is Plant plant && keptPlantIds.ContainsKey(plant.thingIDNumber))
            {
                sawCutJob = true;
                Log.Message($"Animalfox Random Seeds random-seeds leftover cut kept plant={plant.def.defName} id={plant.thingIDNumber} pawn={pawn.LabelShort}");
            }

            if (job.def == JobDefOf.Sow && probeZone.Cells.Contains(job.targetA.Cell) && !wildCells.Contains(job.targetA.Cell))
            {
                sawResowOnKeptCell = true;
                Log.Message($"Animalfox Random Seeds random-seeds leftover sow on kept cell={job.targetA.Cell} plant={job.plantDefToSow?.defName ?? "none"} pawn={pawn.LabelShort}");
            }
        }
    }

    private bool KeptPlantsRemoved(Map map)
    {
        foreach (int id in keptPlantIds.Keys)
        {
            if (FindPlant(map, id) == null)
            {
                return true;
            }
        }

        return false;
    }

    private void FinishProbe(Map map)
    {
        if (probeZone == null)
        {
            FinishFail("probe zone missing");
            return;
        }

        bool failed = false;
        foreach (IntVec3 cell in probeZone.Cells)
        {
            Plant? plant = cell.GetPlant(map);
            Log.Message(
                $"Animalfox Random Seeds random-seeds leftover cell={cell} plant={plant?.def.defName ?? "none"} id={plant?.thingIDNumber.ToString() ?? "none"} sown={plant?.sown}");
        }

        foreach ((int id, string defName) in keptPlantIds)
        {
            Plant? plant = FindPlant(map, id);
            if (plant == null)
            {
                Log.Message($"{FailPrefix} kept sown plant {defName} id={id} was removed");
                failed = true;
            }
        }

        foreach ((int id, string defName) in wildPlantIds)
        {
            if (FindPlant(map, id) != null)
            {
                Log.Message($"{FailPrefix} wild {defName} id={id} was kept");
                failed = true;
            }
        }

        foreach (IntVec3 wildCell in wildCells)
        {
            if (!probeZone.Cells.Contains(wildCell))
            {
                continue;
            }

            Plant? wildCellPlant = wildCell.GetPlant(map);
            if (wildCellPlant == null || RandomSeeds.IsSentinel(wildCellPlant.def) || !wildCellPlant.sown)
            {
                Log.Message($"{FailPrefix} wild cell {wildCell} was not resown with a real plant");
                failed = true;
            }
            else
            {
                Log.Message($"Animalfox Random Seeds random-seeds leftover wild cell {wildCell} resown plant={wildCellPlant.def.defName}");
            }
        }

        if (sawCutJob)
        {
            Log.Message($"{FailPrefix} grower issued CutPlant on a kept sown plant");
            failed = true;
        }

        if (sawResowOnKeptCell)
        {
            Log.Message($"{FailPrefix} grower issued Sow on a cell that already had a kept sown plant");
            failed = true;
        }

        if (failed)
        {
            FinishFail("leftover zone plants were not handled like vanilla sowing");
            return;
        }

        Log.Message(DoneLine);
        isFinished = true;
    }

    private bool WildCellsResown(Map map)
    {
        if (probeZone == null)
        {
            return false;
        }

        foreach (IntVec3 wildCell in wildCells)
        {
            if (!probeZone.Cells.Contains(wildCell))
            {
                if (wildPlantIds.Keys.Any(id => FindPlant(map, id)?.Position == wildCell))
                {
                    return false;
                }

                continue;
            }

            Plant? plant = wildCell.GetPlant(map);
            if (plant == null || !plant.sown || RandomSeeds.IsSentinel(plant.def))
            {
                return false;
            }
        }

        return wildCells.Count > 0;
    }

    private bool LogJobGiverScan(Map map, Pawn grower, WorkGiver_GrowerSow sowGiver, FieldInfo? wantedField)
    {
        wantedField?.SetValue(null, null);
        IntVec3 bestCell = IntVec3.Invalid;
        float bestDist = float.MaxValue;
        foreach (IntVec3 cell in sowGiver.PotentialWorkCellsGlobal(grower))
        {
            if (probeZone == null || !probeZone.Cells.Contains(cell))
            {
                continue;
            }

            bool hasJob = sowGiver.HasJobOnCell(grower, cell);
            Plant? plant = cell.GetPlant(map);
            Log.Message(
                $"Animalfox Random Seeds random-seeds leftover scan cell={cell} plant={plant?.def.defName ?? "none"} sown={plant?.sown} hasJob={hasJob} cached={(wantedField?.GetValue(null) as ThingDef)?.defName ?? "none"}");
            if (!hasJob)
            {
                continue;
            }

            float dist = (cell - grower.Position).LengthHorizontalSquared;
            if (dist < bestDist)
            {
                bestDist = dist;
                bestCell = cell;
            }
        }

        if (!bestCell.IsValid)
        {
            FinishFail("JobGiver scan found no sow cell in leftover zone");
            return false;
        }

        Job? job = sowGiver.JobOnCell(grower, bestCell);
        Log.Message(
            $"Animalfox Random Seeds random-seeds leftover giver target={bestCell} job={job?.def.defName ?? "none"} targetPlant={job?.targetA.Thing?.def.defName ?? "none"} cached={(wantedField?.GetValue(null) as ThingDef)?.defName ?? "none"}");
        if (job == null)
        {
            FinishFail($"JobGiver scan picked {bestCell} but JobOnCell returned no job");
            return false;
        }

        return true;
    }

    private static void LogHookState()
    {
        MethodInfo? wanted = typeof(WorkGiver_Grower).GetMethod(nameof(WorkGiver_Grower.CalculateWantedPlantDef), BindingFlags.Static | BindingFlags.Public);
        MethodInfo? jobOnCell = typeof(WorkGiver_GrowerSow).GetMethod(nameof(WorkGiver_GrowerSow.JobOnCell), BindingFlags.Instance | BindingFlags.Public);
        Log.Message($"Animalfox Random Seeds random-seeds leftover hooks wantedPatched={wanted != null && NativeHook.IsPatched(wanted)} jobOnCellPatched={jobOnCell != null && NativeHook.IsPatched(jobOnCell)}");
    }

    private static Plant? SpawnPlant(Map map, IntVec3 cell, string defName, bool sown)
    {
        ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return null;
        }

        foreach (Thing thing in cell.GetThingList(map).ToList())
        {
            if (thing is Plant existing)
            {
                existing.Destroy();
            }
        }

        Plant plant = (Plant)ThingMaker.MakeThing(def);
        plant.sown = sown;
        GenSpawn.Spawn(plant, cell, map);
        plant.Growth = 0.35f;
        return plant;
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

    private static List<IntVec3> FindProbeCells(Map map, int wanted)
    {
        List<IntVec3> cells = [];
        foreach (IntVec3 cell in map.AllCells)
        {
            if (cells.Count >= wanted)
            {
                break;
            }

            if (!cell.Standable(map) || cell.Fogged(map) || cell.GetZone(map) != null)
            {
                continue;
            }

            if (map.fertilityGrid.FertilityAt(cell) < 1f)
            {
                continue;
            }

            if (cell.GetEdifice(map) != null || HasAdjacentSowBlocker(cell, map))
            {
                continue;
            }

            cells.Add(cell);
        }

        return cells;
    }

    private static bool HasAdjacentSowBlocker(IntVec3 cell, Map map)
    {
        for (int i = 0; i < 8; i++)
        {
            IntVec3 adjacent = cell + GenAdj.AdjacentCells[i];
            if (!adjacent.InBounds(map))
            {
                return true;
            }

            Plant? plant = adjacent.GetPlant(map);
            if (plant != null && plant.def.plant.blockAdjacentSow)
            {
                return true;
            }
        }

        return false;
    }
}
