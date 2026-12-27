using RimWorld;
using Verse;
using Verse.AI;

namespace AnimalfoxRandomSeeds;

public class JobDriver_RandomSeedsSow : JobDriver_PlantSow
{
    protected override IEnumerable<Toil> MakeNewToils()
    {
        foreach (Toil toil in base.MakeNewToils())
        {
            if (toil.debugName == "MakeNewToils" && toil.initAction != null)
            {
                Action original = toil.initAction;
                toil.initAction = () =>
                {
                    if (!RandomSeedsHooks.TryRollSowPlant(this))
                    {
                        EndJobWith(JobCondition.Incompletable);
                        return;
                    }

                    original();
                };
            }

            yield return toil;
        }
    }
}
