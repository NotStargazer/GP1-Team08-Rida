using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace UI.Screens
{
    public class MainMenu : MonoBehaviour, IScreen
    {
        [Serializable]
        private struct DeviceIcons
        {
            public Device[] Left;
            public Device[] Right;
        }
        [Serializable]
        private struct Device
        {
            public GameObject Object;
            public string Name;
        }
        
        [SerializeField] private GameObject _startPrompt;
        [SerializeField] private DeviceIcons _deviceIcons;

        private InputDevice _deviceLeft;
        private InputDevice _deviceRight;
        private IDisposable _anyKeyDisposable;
        private Dictionary<string, GameObject> _deviceIconsLeft;
        private Dictionary<string, GameObject> _deviceIconsRight;
        private bool _canPlay;
        private bool _wantsToPlay;
        private IUIRoot _root;
        
        private void Awake()
        {
            _startPrompt.SetActive(false);
            _deviceIconsLeft = new Dictionary<string, GameObject>();
            foreach (var device in _deviceIcons.Left)
            {
                _deviceIconsLeft.Add(device.Name, device.Object);
            }
            _deviceIconsRight = new Dictionary<string, GameObject>();
            foreach (var device in _deviceIcons.Right)
            {
                _deviceIconsRight.Add(device.Name, device.Object);
            }
        }

        public void OnLoad(IUIRoot root)
        {
            root.GameCamera.transform.position = Vector3.zero;
            _root = root;
            _anyKeyDisposable = InputSystem.onAnyButtonPress.Call(control =>
            {
                if (control.name is "start" or "escape")
                {
#if UNITY_EDITOR
                    EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif

                    return;
                }

                
                if (_deviceLeft != control.device && _deviceRight != control.device)
                {
                    if (_deviceLeft == null)
                    {
                        _deviceLeft = control.device;
                    }
                    else if (_deviceRight == null)
                    {
                        _deviceRight = control.device;
                    }
                    
                    UpdateDeviceNames(_deviceLeft != null ? _deviceLeft.displayName : "None",
                        _deviceRight != null ? _deviceRight.displayName : "None");
                }
                else if (control.device == _deviceLeft || control.device == _deviceRight)
                {
                    if (control.name is "leftArrow" or "buttonSouth")
                    {
                        StartGame();
                    }
                    if (control.name is "rightArrow" or "buttonEast")
                    {
                        if (control.device == _deviceLeft)
                        {
                            _deviceLeft = null;
                        }
                        if (control.device == _deviceRight)
                        {
                            _deviceRight = null;
                        }
                        UpdateDeviceNames(_deviceLeft != null ? _deviceLeft.displayName : "None",
                            _deviceRight != null ? _deviceRight.displayName : "None");
                    }
                }
                
                _canPlay = _deviceLeft != null && _deviceRight != null;
                _startPrompt.SetActive(_canPlay);
            });
        }

        private void StartGame()
        {
            if (!_canPlay || _wantsToPlay)
            {
                return;
            }

            _wantsToPlay = true;
            TitleScreen.PlayTitleExitSequence(() =>
            {
                _anyKeyDisposable.Dispose();
                _root.AssignDevices(new[] { _deviceLeft, _deviceRight });
                _root.ChangeDriverState(DriverState.Game);
            });
        }

        private void UpdateDeviceNames(string left, string right)
        {
            foreach (var (_, go) in _deviceIconsLeft)
            {
                go.SetActive(false);
            }
            foreach (var (_, go) in _deviceIconsRight)
            {
                go.SetActive(false);
            }
            
            _deviceIconsLeft[left].SetActive(true);
            _deviceIconsRight[right].SetActive(true);
        }

        private void OnDestroy()
        {
            _anyKeyDisposable.Dispose();
        }
    }
}