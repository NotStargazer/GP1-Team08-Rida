using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace UI.Input
{
    public enum InputChannel
    {
        //The top element is the default, keep this in mind when adding more.
        Player,
        UI
    }

    public sealed class InputManager
    {
        public readonly struct InputControl
        {
            /// <summary>
            /// !!! Use InputManager.AddControl !!!
            /// </summary>
            public InputControl(Guid guid, InputManager manager)
            {
                _guid = guid;
                _manager = manager;
            }
            
            private readonly Guid _guid;
            private readonly InputManager _manager;

            public void SwitchChannel(InputChannel channel) => _manager.SwitchChannel(_guid, channel);
            public void Remove() => _manager.RemoveControl(_guid);
            public void SetPlayerControl(PlayerInputActions.IPlayerActions control) =>
                _manager._controllers[_guid].Player.SetCallbacks(control);
            public void SetUIControl(PlayerInputActions.IUIActions control) =>
                _manager._controllers[_guid].UI.SetCallbacks(control);
        }

        private readonly Dictionary<Guid, PlayerInputActions> _controllers = new();

        public InputControl CreateControl(params InputDevice[] inputDevice)
        {
            var guid = Guid.NewGuid();
            var inputActions = new PlayerInputActions();
            inputActions.devices = inputDevice;
            _controllers.Add(guid, inputActions);
            SwitchChannel(guid, 0);
            return new InputControl(guid, this);
        }

        private void SwitchChannel(Guid guid, InputChannel channel)
        {
            var controller = _controllers[guid];
            controller.Player.Disable();
            controller.UI.Disable();

            switch (channel)
            {
                case InputChannel.Player:
                    controller.Player.Enable();
                    break;
                case InputChannel.UI:
                    controller.UI.Enable();
                    break;
            }
        }
        
        private void RemoveControl(Guid guid)
        {            
            _controllers[guid].Dispose();
            _controllers.Remove(guid);
        }

        public void Clear()
        {
            foreach (var (_, input) in _controllers)
            {
                input.Dispose();
            }
            _controllers.Clear();
        }
    }
}
