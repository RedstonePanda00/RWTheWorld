using Verse;

namespace TheWorld
{
    public sealed class TheWorldSettings : ModSettings
    {
        public static TheWorldSettings Instance;

        public bool replaceStrangerInBlack = true;

        public static bool ReplaceStrangerInBlack => Instance?.replaceStrangerInBlack ?? true;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref replaceStrangerInBlack, "replaceStrangerInBlack", true);
        }
    }
}
