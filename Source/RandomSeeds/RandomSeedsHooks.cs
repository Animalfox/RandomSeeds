using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RimWorld;
using Verse;
using Verse.AI;

namespace AnimalfoxRandomSeeds;

internal static class RandomSeedsHooks
{
    private const BindingFlags InstanceAny = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly FieldInfo? WantedPlantDefField = typeof(WorkGiver_Grower).GetField("wantedPlantDef", StaticAny);
    private static readonly List<HookRecord> Hooks = [];

    public static void Install()
    {
        NativeHook.Install();
        Hooks.Clear();
        Hook(typeof(WorkGiver_Grower), nameof(WorkGiver_Grower.CalculateWantedPlantDef), StaticAny, nameof(CalculateWantedPlantDefWrap), tramp => CalculateWantedPlantDefTramp = NativeHook.GetTrampoline<CalculateWantedPlantDefFn>(tramp));
        Hook(typeof(Plant), nameof(Plant.DeliberatelyCultivated), InstanceAny, nameof(DeliberatelyCultivatedWrap), tramp => DeliberatelyCultivatedTramp = NativeHook.GetTrampoline<DeliberatelyCultivatedFn>(tramp));
        Hook(typeof(Plant), "get_IsCrop", InstanceAny, nameof(IsCropWrap), tramp => IsCropTramp = NativeHook.GetTrampoline<IsCropFn>(tramp));
        Hook(typeof(WorkGiver_Grower), nameof(WorkGiver_Grower.PotentialWorkCellsGlobal), InstanceAny, nameof(PotentialWorkCellsWrap), tramp => PotentialWorkCellsTramp = NativeHook.GetTrampoline<PotentialWorkCellsFn>(tramp));
        Hook(typeof(WorkGiver_GrowerSow), nameof(WorkGiver_GrowerSow.JobOnCell), InstanceAny, nameof(JobOnCellWrap), tramp => JobOnCellTramp = NativeHook.GetTrampoline<JobOnCellFn>(tramp));
        Hook(typeof(WorkGiver_Scanner), nameof(WorkGiver_Scanner.HasJobOnCell), InstanceAny, nameof(ScannerHasJobOnCellWrap), tramp => ScannerHasJobOnCellTramp = NativeHook.GetTrampoline<HasJobOnCellFn>(tramp));
        Hook(typeof(WorkGiver_GrowerHarvest), nameof(WorkGiver_GrowerHarvest.HasJobOnCell), InstanceAny, nameof(HasJobOnCellWrap), tramp => HasJobOnCellTramp = NativeHook.GetTrampoline<HasJobOnCellFn>(tramp));
        Hook(typeof(JobDriver_PlantSow), "MakeNewToils", InstanceAny, nameof(MakeNewToilsWrap), tramp => MakeNewToilsTramp = NativeHook.GetTrampoline<MakeNewToilsFn>(tramp));
        Hook(typeof(Zone_Growing), nameof(Zone_Growing.ContentsStatistics), InstanceAny, nameof(ContentsStatisticsWrap), tramp => ContentsStatisticsTramp = NativeHook.GetTrampoline<ContentsStatisticsFn>(tramp));
        HookPlantDefToGrowGetter();
        Hook(typeof(Zone_Growing), nameof(Zone_Growing.GetPlantDefToGrow), InstanceAny, nameof(GetPlantDefToGrowWrap), tramp => GetPlantDefToGrowTramp = NativeHook.GetTrampoline<GetPlantDefToGrowFn>(tramp));
        Hook(typeof(ZoneManager), nameof(ZoneManager.RegisterZone), InstanceAny, nameof(RegisterZoneWrap), tramp => RegisterZoneTramp = NativeHook.GetTrampoline<RegisterZoneFn>(tramp));
    }

    private static void HookPlantDefToGrowGetter()
    {
        try
        {
            Hook(typeof(Zone_Growing), "get_PlantDefToGrow", InstanceAny, nameof(PlantDefToGrowWrap), tramp => PlantDefToGrowTramp = NativeHook.GetTrampoline<PlantDefToGrowFn>(tramp));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("PC-relative instruction", StringComparison.Ordinal))
        {
            Log.Error(ex.Message);
        }
    }

    public static void Refresh()
    {
        foreach (HookRecord hook in Hooks)
        {
            if (NativeHook.IsPatched(hook.Original))
            {
                continue;
            }

            hook.SetTrampoline(NativeHook.Detour(hook.Original, hook.Replacement));
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr CalculateWantedPlantDefFn(IntVec3 c, IntPtr map);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte DeliberatelyCultivatedFn(IntPtr self);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte IsCropFn(IntPtr self);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr PotentialWorkCellsFn(IntPtr self, IntPtr pawn);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr JobOnCellFn(IntPtr self, IntPtr pawn, IntVec3 c, byte forced);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte HasJobOnCellFn(IntPtr self, IntPtr pawn, IntVec3 c, byte forced);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr MakeNewToilsFn(IntPtr self);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ContentsStatisticsFn(IntPtr self, out int totalPlants, out float averagePlantAgeTicks, out int oldestPlantAgeTicks, out float averagePlantGrowth, out float maxPlantGrowth);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr PlantDefToGrowFn(IntPtr self);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr GetPlantDefToGrowFn(IntPtr self);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void RegisterZoneFn(IntPtr self, IntPtr zone);

    private static CalculateWantedPlantDefFn? CalculateWantedPlantDefTramp;
    private static DeliberatelyCultivatedFn? DeliberatelyCultivatedTramp;
    private static IsCropFn? IsCropTramp;
    private static PotentialWorkCellsFn? PotentialWorkCellsTramp;
    private static JobOnCellFn? JobOnCellTramp;
    private static HasJobOnCellFn? HasJobOnCellTramp;
    private static HasJobOnCellFn? ScannerHasJobOnCellTramp;
    private static MakeNewToilsFn? MakeNewToilsTramp;
    private static ContentsStatisticsFn? ContentsStatisticsTramp;
    private static PlantDefToGrowFn? PlantDefToGrowTramp;
    private static GetPlantDefToGrowFn? GetPlantDefToGrowTramp;
    private static RegisterZoneFn? RegisterZoneTramp;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ThingDef? CalculateWantedPlantDefWrap(IntVec3 c, Map map)
    {
        CalculateWantedPlantDefTramp!(c, NativeHook.Addr(map));
        return RandomSeeds.WantedPlantDefForCell(c, map);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsCropWrap(Plant self)
    {
        if (IsCropTramp!(NativeHook.Addr(self)) != 0)
        {
            return true;
        }

        if (!self.Spawned)
        {
            return false;
        }

        IPlantToGrowSettable? grower = self.Position.GetPlantToGrowSettable(self.Map);
        return grower != null
            && RandomSeeds.IsSentinel(grower.GetPlantDefToGrow())
            && RandomSeeds.ShouldKeepPlant(self, grower);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool DeliberatelyCultivatedWrap(Plant self)
    {
        if (DeliberatelyCultivatedTramp!(NativeHook.Addr(self)) != 0)
        {
            return true;
        }

        if (!self.Spawned)
        {
            return false;
        }

        IPlantToGrowSettable? grower = self.Position.GetPlantToGrowSettable(self.Map);
        return grower != null
            && RandomSeeds.IsSentinel(grower.GetPlantDefToGrow())
            && RandomSeeds.ShouldKeepPlant(self, grower);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IEnumerable<IntVec3> PotentialWorkCellsWrap(WorkGiver_Grower self, Pawn pawn)
    {
        IEnumerable<IntVec3> cells = NativeHook.FromAddr<IEnumerable<IntVec3>>(
            PotentialWorkCellsTramp!(NativeHook.Addr(self), NativeHook.Addr(pawn)))
            ?? [];
        foreach (IntVec3 cell in cells)
        {
            SetWantedPlantDefForCell(cell, pawn.Map);
            yield return cell;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Job? JobOnCellWrap(WorkGiver_GrowerSow self, Pawn pawn, IntVec3 c, bool forced)
    {
        SetWantedPlantDefForCell(c, pawn.Map);
        return NativeHook.FromAddr<Job>(JobOnCellTramp!(NativeHook.Addr(self), NativeHook.Addr(pawn), c, forced ? (byte)1 : (byte)0));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ScannerHasJobOnCellWrap(WorkGiver_Scanner self, Pawn pawn, IntVec3 c, bool forced)
    {
        if (self is WorkGiver_GrowerSow)
        {
            SetWantedPlantDefForCell(c, pawn.Map);
        }

        return ScannerHasJobOnCellTramp!(NativeHook.Addr(self), NativeHook.Addr(pawn), c, forced ? (byte)1 : (byte)0) != 0;
    }

    private static void SetWantedPlantDefForCell(IntVec3 cell, Map map)
    {
        if (RandomSeeds.IsRandomSeedsGrower(cell, map))
        {
            WantedPlantDefField?.SetValue(null, RandomSeeds.WantedPlantDefForCell(cell, map));
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool HasJobOnCellWrap(WorkGiver_GrowerHarvest self, Pawn pawn, IntVec3 c, bool forced)
    {
        SetWantedPlantDefForCell(c, pawn.Map);
        return HasJobOnCellTramp!(NativeHook.Addr(self), NativeHook.Addr(pawn), c, forced ? (byte)1 : (byte)0) != 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IEnumerable<Toil> MakeNewToilsWrap(JobDriver_PlantSow self)
    {
        IEnumerable<Toil> toils = NativeHook.FromAddr<IEnumerable<Toil>>(MakeNewToilsTramp!(NativeHook.Addr(self)))
            ?? throw new InvalidOperationException("Animalfox Random Seeds sow toils missing.");
        foreach (Toil toil in toils)
        {
            if (toil.debugName == "MakeNewToils" && toil.initAction != null)
            {
                Action original = toil.initAction;
                toil.initAction = () =>
                {
                    if (!TryRollSowPlant(self))
                    {
                        self.EndJobWith(JobCondition.Incompletable);
                        return;
                    }

                    original();
                };
            }

            yield return toil;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ContentsStatisticsWrap(
        Zone_Growing self,
        out int totalPlants,
        out float averagePlantAgeTicks,
        out int oldestPlantAgeTicks,
        out float averagePlantGrowth,
        out float maxPlantGrowth)
    {
        ContentsStatisticsTramp!(
            NativeHook.Addr(self),
            out totalPlants,
            out averagePlantAgeTicks,
            out oldestPlantAgeTicks,
            out averagePlantGrowth,
            out maxPlantGrowth);

        if (!RandomSeeds.IsSentinel(self.GetPlantDefToGrow()))
        {
            return;
        }

        totalPlants = 0;
        averagePlantAgeTicks = 0f;
        oldestPlantAgeTicks = 0;
        averagePlantGrowth = 0f;
        maxPlantGrowth = 0f;
        foreach (IntVec3 cell in self.Cells)
        {
            foreach (Thing thing in cell.GetThingList(self.Map))
            {
                if (thing is Plant plant && plant.sown)
                {
                    totalPlants++;
                    averagePlantAgeTicks += plant.Age;
                    oldestPlantAgeTicks = Math.Max(oldestPlantAgeTicks, plant.Age);
                    averagePlantGrowth += plant.Growth;
                    maxPlantGrowth = Math.Max(maxPlantGrowth, plant.Growth);
                }
            }
        }

        if (totalPlants > 0)
        {
            averagePlantGrowth /= totalPlants;
            averagePlantAgeTicks /= totalPlants;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ThingDef PlantDefToGrowWrap(Zone_Growing self)
    {
        RandomSeeds.AssignDefaultIfUnset(self);
        return NativeHook.FromAddr<ThingDef>(PlantDefToGrowTramp!(NativeHook.Addr(self)))
            ?? throw new InvalidOperationException("Animalfox Random Seeds Zone_Growing.PlantDefToGrow returned null.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ThingDef GetPlantDefToGrowWrap(Zone_Growing self)
    {
        RandomSeeds.AssignDefaultIfUnset(self);
        return NativeHook.FromAddr<ThingDef>(GetPlantDefToGrowTramp!(NativeHook.Addr(self)))
            ?? throw new InvalidOperationException("Animalfox Random Seeds Zone_Growing.GetPlantDefToGrow returned null.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RegisterZoneWrap(ZoneManager self, Zone zone)
    {
        RegisterZoneTramp!(NativeHook.Addr(self), NativeHook.Addr(zone));
        if (zone is Zone_Growing growing)
        {
            RandomSeeds.AssignDefaultIfUnset(growing);
        }
    }

    internal static bool TryRollSowPlant(JobDriver_PlantSow driver)
    {
        Job job = driver.job;
        if (!RandomSeeds.IsSentinel(job.plantDefToSow))
        {
            return true;
        }

        Map map = driver.pawn.MapHeld;
        IntVec3 cell = job.targetA.Cell;
        if (!RandomSeeds.TryPickSowPlant(driver.pawn, cell, map, out ThingDef? chosen) || chosen == null)
        {
            if (RandomSeedsVerifyProbe.IsActive)
            {
                Log.Message($"Animalfox Random Seeds random-seeds FAIL: no legal plant for cell {cell}");
            }

            return false;
        }

        job.plantDefToSow = chosen;
        if (RandomSeedsVerifyProbe.IsActive)
        {
            Log.Message($"Animalfox Random Seeds random-seeds sown cell={cell} plant={chosen.defName}");
        }

        return true;
    }

    private static void Hook(Type type, string methodName, BindingFlags flags, string wrapperName, Action<IntPtr> setTrampoline)
    {
        MethodInfo original = type.GetMethod(methodName, flags)
            ?? throw new MissingMethodException(type.FullName, methodName);
        MethodInfo wrapper = typeof(RandomSeedsHooks).GetMethod(wrapperName, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new MissingMethodException(typeof(RandomSeedsHooks).FullName, wrapperName);
        setTrampoline(NativeHook.Detour(original, wrapper));
        Hooks.Add(new HookRecord(original, wrapper, setTrampoline));
    }

    private sealed class HookRecord(MethodInfo original, MethodInfo replacement, Action<IntPtr> setTrampoline)
    {
        public MethodInfo Original { get; } = original;
        public MethodInfo Replacement { get; } = replacement;
        public Action<IntPtr> SetTrampoline { get; } = setTrampoline;
    }
}
