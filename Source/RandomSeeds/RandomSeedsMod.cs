using Verse;

namespace AnimalfoxRandomSeeds;

public class RandomSeedsMod : Mod
{
    public const string LoadLogLine = "Animalfox Random Seeds: Verse.Mod loaded.";

    public RandomSeedsMod(ModContentPack content) : base(content)
    {
        RandomSeedsHooks.Install();
        Log.Message(LoadLogLine);
    }
}
