using System.Reflection;
using RimWorld;
using Verse;

namespace AnimalfoxRandomSeeds;

public static class RandomSeeds
{
    public const string DefName = "Animalfox_RandomSeeds";

    public static ThingDef? SentinelDef => DefDatabase<ThingDef>.GetNamedSilentFail(DefName);

    public static bool IsSentinel(ThingDef? plantDef) => plantDef != null && plantDef.defName == DefName;

    private static readonly FieldInfo? PlantDefToGrowField =
        typeof(Zone_Growing).GetField("plantDefToGrow", BindingFlags.Instance | BindingFlags.NonPublic);

    public static void AssignDefaultIfUnset(Zone_Growing zone)
    {
        ThingDef? sentinel = SentinelDef;
        if (sentinel == null || PlantDefToGrowField == null)
        {
            return;
        }

        if (PlantDefToGrowField.GetValue(zone) != null)
        {
            return;
        }

        PlantDefToGrowField.SetValue(zone, sentinel);
    }

    public static ThingDef? WantedPlantDefForCell(IntVec3 cell, Map map)
    {
        ThingDef? wanted = cell.GetPlantToGrowSettable(map)?.GetPlantDefToGrow();
        if (!IsSentinel(wanted))
        {
            return wanted;
        }

        Plant? plant = cell.GetPlant(map);
        IPlantToGrowSettable? grower = cell.GetPlantToGrowSettable(map);
        if (plant != null && grower != null && ShouldKeepPlant(plant, grower))
        {
            return plant.def;
        }

        return wanted;
    }

    public static bool ShouldKeepPlant(Plant plant, IPlantToGrowSettable grower)
    {
        if (!plant.sown || IsSentinel(plant.def))
        {
            return false;
        }

        return AvailableSeedsFor(grower).Contains(plant.def);
    }

    public static bool IsRandomSeedsGrower(IntVec3 cell, Map map) =>
        IsSentinel(cell.GetPlantToGrowSettable(map)?.GetPlantDefToGrow());

    public static List<ThingDef> AvailableSeedsFor(IPlantToGrowSettable grower)
    {
        List<IPlantToGrowSettable> settables = [grower];
        List<ThingDef> available = [];
        foreach (ThingDef plantDef in PlantUtility.ValidPlantTypesForGrowers(settables))
        {
            if (IsSentinel(plantDef))
            {
                continue;
            }

            if (Command_SetPlantToGrow.IsPlantAvailable(plantDef, grower.Map))
            {
                available.Add(plantDef);
            }
        }

        return available;
    }

    public static bool TryPickSowPlant(Pawn pawn, IntVec3 cell, Map map, out ThingDef? plantDef)
    {
        plantDef = null;
        IPlantToGrowSettable? grower = cell.GetPlantToGrowSettable(map);
        if (grower == null)
        {
            return false;
        }

        List<ThingDef> legal = [];
        foreach (ThingDef candidate in AvailableSeedsFor(grower))
        {
            if (CanSowCandidate(pawn, cell, map, candidate))
            {
                legal.Add(candidate);
            }
        }

        if (legal.Count == 0)
        {
            return false;
        }

        plantDef = legal[Rand.Range(0, legal.Count)];
        return plantDef != null && !IsSentinel(plantDef);
    }

    public static bool CanSowCandidate(Pawn pawn, IntVec3 cell, Map map, ThingDef plantDef)
    {
        if (plantDef.plant == null || IsSentinel(plantDef))
        {
            return false;
        }

        if (!plantDef.CanNowPlantAt(cell, map))
        {
            return false;
        }

        if (!PlantUtility.GrowthSeasonNow(cell, map, plantDef))
        {
            return false;
        }

        if (plantDef.plant.sowMinSkill > 0)
        {
            if (pawn.skills != null && pawn.skills.GetSkill(SkillDefOf.Plants).Level < plantDef.plant.sowMinSkill)
            {
                return false;
            }

            if (pawn.IsColonyMech && pawn.RaceProps.mechFixedSkillLevel < plantDef.plant.sowMinSkill)
            {
                return false;
            }
        }

        if (plantDef.plant.diesToLight)
        {
            if (!cell.Roofed(map) && !map.GameConditionManager.IsAlwaysDarkOutside)
            {
                return false;
            }

            if (map.glowGrid.GroundGlowAt(cell, ignoreCavePlants: true) > 0f)
            {
                return false;
            }
        }

        if (plantDef.plant.interferesWithRoof && cell.Roofed(map))
        {
            return false;
        }

        return PlantUtility.AdjacentSowBlocker(plantDef, cell, map) == null;
    }
}
