using Game;
using Gameplay;

namespace UI.Driver_States
{
    public class StatePlaying : IDriverState
    {
        public void Enter(IUIRoot root, DriverState? from)
        {
            root.ChangeLevel(SceneKey.Game, root.StartSession);
        }

        public void Exit(IUIRoot root, DriverState to)
        {
            root.StopSession();
        }
    }
}