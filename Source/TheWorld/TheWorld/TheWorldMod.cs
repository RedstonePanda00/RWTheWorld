using UnityEngine;
using Verse;

namespace TheWorld
{
    public sealed class TheWorldMod : Mod
    {
        private readonly TheWorldSettings settings;

        public TheWorldMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<TheWorldSettings>();
            TheWorldSettings.Instance = settings;
        }

        public override string SettingsCategory()
        {
            return "TheWorld";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled(
                "Replace vanilla man in black",
                ref settings.replaceStrangerInBlack,
                "When enabled, the vanilla man in black event generates Dio Brando with TheWorld instead.");
            listing.End();
        }
    }
}
