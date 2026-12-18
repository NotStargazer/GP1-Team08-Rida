using Gameplay;
using UI.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UI.Screens
{
    public class EndScreen : MonoBehaviour, IScreen, PlayerInputActions.IPlayerActions
    {
        [SerializeField] private GameObject _left;
        [SerializeField] private GameObject _right;

        private float _delay;
        private bool _loading;
        private IUIRoot _root;
        
        public void OnLoad(IUIRoot root)
        {
            _root = root;
            _delay = Time.time + 2;
        }

        public void SetWinner(int side)
        {
            (side > 0 ? _right : _left).SetActive(true);
        }

        public void OnMoveNegative(InputAction.CallbackContext context)
        {
            if (Time.time >= _delay && context.performed && !_loading)
            {
                _loading = true;
                _root.CloseScreen(SceneKey.EndScreen);
                _root.StopSession();
                _root.ReloadLevel(() =>
                {
                    _root.StartSession();
                });
            }
        }
        
        public void OnMovePositive(InputAction.CallbackContext context)
        {
            if (Time.time >= _delay && context.performed && !_loading)
            {
                _loading = true;
                _root.CloseScreen(SceneKey.EndScreen);
                _root.ChangeDriverState(DriverState.MainMenu);
            }
        }

        public void OnStart(InputAction.CallbackContext context) { }

        public void OnSelect(InputAction.CallbackContext context) { }
    }
}