using RimWorld;
using Verse;

namespace TheWorld
{
    public sealed class CompProperties_AbilityEffect_TheWorld : CompProperties_AbilityEffect
    {
        public float durationSeconds = 5f;

        public CompProperties_AbilityEffect_TheWorld()
        {
            compClass = typeof(CompAbilityEffect_TheWorld);
        }
    }

    public sealed class CompAbilityEffect_TheWorld : CompAbilityEffect
    {
        private new CompProperties_AbilityEffect_TheWorld Props => (CompProperties_AbilityEffect_TheWorld)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            Pawn caster = parent?.pawn;
            if (caster?.Map == null || caster.Dead)
            {
                return;
            }

            TheWorldTimeStopManager.Start(caster, Props.durationSeconds);
        }
    }
}
