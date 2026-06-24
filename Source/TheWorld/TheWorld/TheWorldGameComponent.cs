using Verse;

namespace TheWorld
{
    public sealed class TheWorldGameComponent : GameComponent
    {
        public TheWorldGameComponent(Game game)
        {
        }

        public override void GameComponentUpdate()
        {
            base.GameComponentUpdate();
            TheWorldTimeStopManager.CleanupExpired();
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            TheWorldTimeStopManager.ClearAll();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            TheWorldTimeStopManager.ClearAll();
        }
    }
}
