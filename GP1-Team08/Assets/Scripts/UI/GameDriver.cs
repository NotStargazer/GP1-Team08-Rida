using System.Collections.Generic;
using UI.Driver_States;

namespace UI
{
    public interface IDriverState
    {
        public void Enter(IUIRoot root, DriverState? from);
        public void Exit(IUIRoot root, DriverState to);
    }
    
    public enum DriverState
    {
        MainMenu,
        Game,
    }
    
    public class GameDriver
    {
        private readonly IUIRoot _uiRoot;
        private DriverState? _currentState;
        
        private readonly Dictionary<DriverState, IDriverState> _states;
        
        public GameDriver(UIRoot uiRoot)
        {
            _uiRoot = uiRoot;
            _states = new Dictionary<DriverState, IDriverState>
            {
                { DriverState.MainMenu, new StateMainMenu() },
                { DriverState.Game, new StatePlaying() },
            };
        }

        public void ChangeState(DriverState state)
        {
            if (_currentState.HasValue)
            {
                var current = _states[_currentState.Value];
                current.Exit(_uiRoot, state);
            }

            _states[state].Enter(_uiRoot, _currentState);
            _currentState = state;
        }
    }
}