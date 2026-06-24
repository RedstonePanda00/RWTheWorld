using HarmonyLib;
using Verse;

namespace TheWorld
{
    [HarmonyPatch(typeof(Thing), nameof(Thing.DoTick))]
    internal static class Patch_Thing_DoTick
    {
        [HarmonyPrefix]
        private static bool Prefix(Thing __instance)
        {
            return TheWorldTimeStopManager.ShouldAllowTick(__instance);
        }
    }
}
