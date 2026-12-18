using Gameplay;

namespace UI.Driver_States
{
    public class StateMainMenu : IDriverState
    {
        public void Enter(IUIRoot root, DriverState? from)
        {
            root.ChangeLevel(SceneKey.Opening, () =>
            {
                root.OpenScreen(SceneKey.Menu);
            });
        }

        public void Exit(IUIRoot root, DriverState to)
        {
            root.CloseScreen(SceneKey.Menu);
        }
    }
}