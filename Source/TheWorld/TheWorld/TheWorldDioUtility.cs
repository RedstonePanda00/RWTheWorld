using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace TheWorld
{
    internal static class TheWorldDioUtility
    {
        private static readonly Color DioHairColor = new Color(1f, 0.86f, 0.05f);
        private static readonly Color JonathanHairColor = new Color(0.12f, 0.34f, 1f);

        public static void ConfigureDioAndJonathan(Pawn dio)
        {
            if (dio == null)
            {
                return;
            }

            ConfigureDio(dio);
            Pawn jonathan = GenerateJonathan(dio);
            if (jonathan == null)
            {
                return;
            }

            PawnRelationDef relationDef = DefDatabase<PawnRelationDef>.GetNamedSilentFail("TW_EternalRivalAndFriend");
            if (relationDef != null && dio.relations != null && !dio.relations.DirectRelationExists(relationDef, jonathan))
            {
                dio.relations.AddDirectRelation(relationDef, jonathan);
            }
        }

        private static void ConfigureDio(Pawn dio)
        {
            dio.Name = new NameTriple("Dio", "Dio", "Brando");
            dio.gender = Gender.Male;

            if (dio.story != null)
            {
                dio.story.HairColor = DioHairColor;
                TraitDef tough = DefDatabase<TraitDef>.GetNamedSilentFail("Tough");
                if (tough != null && dio.story.traits != null && !dio.story.traits.HasTrait(tough))
                {
                    dio.story.traits.GainTrait(new Trait(tough));
                }
            }

            AbilityDef abilityDef = DefDatabase<AbilityDef>.GetNamedSilentFail("TheWorld");
            if (abilityDef != null && dio.abilities != null && dio.abilities.GetAbility(abilityDef) == null)
            {
                dio.abilities.GainAbility(abilityDef);
            }

            ApplySanguophageIfAvailable(dio);
        }

        private static Pawn GenerateJonathan(Pawn dio)
        {
            PawnKindDef kindDef = PawnKindDefOf.Colonist;
            PawnGenerationRequest request = new PawnGenerationRequest(
                kindDef,
                Faction.OfPlayer,
                PawnGenerationContext.NonPlayer,
                dio.MapHeld?.Tile,
                forceGenerateNewPawn: true,
                canGeneratePawnRelations: false,
                fixedGender: Gender.Male,
                forceNoIdeo: true);

            Pawn jonathan = PawnGenerator.GeneratePawn(request);
            if (jonathan == null)
            {
                return null;
            }

            jonathan.Name = new NameTriple("Jonathan", "Jonathan", "Joestar");
            jonathan.gender = Gender.Male;
            if (jonathan.story != null)
            {
                jonathan.story.HairColor = JonathanHairColor;
            }

            if (!jonathan.Dead)
            {
                jonathan.Kill(null);
            }

            if (Find.WorldPawns != null && !Find.WorldPawns.Contains(jonathan))
            {
                Find.WorldPawns.PassToWorld(jonathan, PawnDiscardDecideMode.KeepForever);
            }

            return jonathan;
        }

        private static void ApplySanguophageIfAvailable(Pawn pawn)
        {
            if (!ModsConfig.BiotechActive || pawn.genes == null)
            {
                return;
            }

            XenotypeDef sanguophage = DefDatabase<XenotypeDef>.GetNamedSilentFail("Sanguophage");
            if (sanguophage != null && pawn.genes.Xenotype != sanguophage)
            {
                pawn.genes.SetXenotype(sanguophage);
            }
        }
    }
}
