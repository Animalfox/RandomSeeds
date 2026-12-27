using RimWorld;
using Verse;
using Verse.AI;

namespace AnimalfoxRandomSeeds;

public class WorkGiver_RandomSeedsSow : WorkGiver_GrowerSow
{
    public override Job JobOnCell(Pawn pawn, IntVec3 c, bool forced = false)
    {
        if (RandomSeeds.IsRandomSeedsGrower(c, pawn.Map))
        {
            wantedPlantDef = RandomSeeds.WantedPlantDefForCell(c, pawn.Map);
        }

        return base.JobOnCell(pawn, c, forced);
    }
}
