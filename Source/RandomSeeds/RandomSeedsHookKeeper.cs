using RimWorld;
using Verse;
using Verse.AI;

namespace AnimalfoxRandomSeeds;

public class RandomSeedsHookKeeper : GameComponent
{
    public RandomSeedsHookKeeper(Game game)
    {
    }

    public override void GameComponentTick()
    {
        RandomSeedsHooks.Refresh();
    }

    public override void LoadedGame()
    {
        ClearSavedKeptCropCuts();
    }

    private static void ClearSavedKeptCropCuts()
    {
        Map? map = Find.CurrentMap;
        if (map == null)
        {
            return;
        }

        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned.ToArray())
        {
            Job? job = pawn.CurJob;
            if (job == null || job.playerForced || job.def != JobDefOf.CutPlant)
            {
                continue;
            }

            if (job.workGiverDef?.defName != "GrowerSow")
            {
                continue;
            }

            if (job.targetA.Thing is not Plant plant || !plant.Spawned)
            {
                continue;
            }

            IPlantToGrowSettable? grower = plant.Position.GetPlantToGrowSettable(plant.Map);
            if (grower != null
                && RandomSeeds.IsSentinel(grower.GetPlantDefToGrow())
                && RandomSeeds.ShouldKeepPlant(plant, grower))
            {
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        }
    }
}
