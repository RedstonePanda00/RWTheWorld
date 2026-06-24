using HarmonyLib;
using RimWorld;
using Verse;

namespace TheWorld
{
    [HarmonyPatch(typeof(IncidentWorker_WandererJoin), nameof(IncidentWorker_WandererJoin.GeneratePawn))]
    internal static class Patch_StrangerInBlackJoin
    {
        private sealed class PatchState
        {
            public PawnKindDef originalPawnKind;
            public bool replaced;
        }

        private static void Prefix(IncidentWorker_WandererJoin __instance, ref PatchState __state)
        {
            if (!ShouldReplace(__instance))
            {
                return;
            }

            PawnKindDef dioKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("TW_ManInBlack");
            if (dioKind == null)
            {
                Log.ErrorOnce("[TheWorld] Missing PawnKindDef TW_ManInBlack; cannot replace the man in black event.", 14392001);
                return;
            }

            __state = new PatchState
            {
                originalPawnKind = __instance.def.pawnKind,
                replaced = true
            };
            __instance.def.pawnKind = dioKind;
        }

        private static void Postfix(IncidentWorker_WandererJoin __instance, PatchState __state, Pawn __result)
        {
            bool wasReplaced = __state?.replaced == true;
            Restore(__instance, __state);
            if (wasReplaced && __result != null)
            {
                TheWorldDioUtility.ConfigureDioAndJonathan(__result);
            }
        }

        private static void Finalizer(IncidentWorker_WandererJoin __instance, PatchState __state)
        {
            Restore(__instance, __state);
        }

        private static bool ShouldReplace(IncidentWorker_WandererJoin worker)
        {
            return TheWorldSettings.ReplaceStrangerInBlack
                && worker?.def != null
                && worker.def.defName == "StrangerInBlackJoin";
        }

        private static void Restore(IncidentWorker_WandererJoin worker, PatchState state)
        {
            if (state?.replaced == true && worker?.def != null)
            {
                worker.def.pawnKind = state.originalPawnKind;
                state.replaced = false;
            }
        }
    }
}
