using HarmonyLib;
using Verse;

namespace TheWorld
{
    [StaticConstructorOnStartup]
    public static class HarmonyInitial
    {
        static HarmonyInitial()
        {
            var harmony = new Harmony("RedstonePanda.TheWorld");
            harmony.PatchAll();
            TheWorldTimeStopManager.ClearAll();
        }
    }
}
