using System;
using Game;
using Gameplay;
using UI.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UI
{
    public interface IUIRoot
    {
        public Camera GameCamera { get; }
        public void ChangeDriverState(DriverState state);
        public void ReloadLevel(Action onComplete = null);
        public void StartSession();
        public void StopSession();
        public void OpenScreen(SceneKey key);
        /// <summary>
        /// Allows you to access the screen component when load is complete.
        /// </summary>
        /// <typeparam name="T">The specific screen component on the root object.</typeparam>
        public void OpenScreen<T>(SceneKey key, Action<T> loadComplete) where T: IScreen;
        public void CloseScreen(SceneKey key);
        public void ChangeLevel(SceneKey key, Action onComplete);
        public void AssignDevices(InputDevice[] devices);
    }
    
    public class UIRoot : MonoBehaviour, IUIRoot
    {
        [SerializeField] private GameConfiguration _configuration;
        [SerializeField] private DriverState _startState;
        [SerializeField] private Camera _gameCamera;
        [SerializeField] private SceneLoader _sceneLoader;
        
        public Camera GameCamera => _gameCamera;
        private GameDriver _gameDriver;
        private InputManager _inputManager;
        private GameState _gameState;
        private SceneKey? _level;
        private InputDevice[] _devices;
        private AudioManager.Audio _gameAudio;

        public void StartGame()
        {
            _inputManager = new InputManager();
            
            _gameDriver = new GameDriver(this);

#if UNITY_EDITOR //Load MainStage if available. Editor only.
            if (EditorState.TryGetOpeningState(out var state))
            {
                ChangeDriverState(state);
            }
#else
            ChangeDriverState(_startState);
#endif

            AudioManager.PlayMusic(MusicKey.Ambiance);
        }

        public void ChangeDriverState(DriverState state)
        {
            _gameDriver.ChangeState(state);
        }

        public void ReloadLevel(Action onComplete = null)
        {
            if (_level.HasValue)
            {
                _sceneLoader.Reload(_level.Value, onComplete);
            }
        }

        public void StartSession()
        {
            if (MainStage.HasInstance)
            {
                InputManager.InputControl controlLeft;
                InputManager.InputControl controlRight;
                if (_devices is { Length: >= 2 })
                {
                    controlLeft = _inputManager.CreateControl(_devices[0]);
                    controlRight = _inputManager.CreateControl(_devices[1]);
                }
                else if (InputSystem.devices.Count >= 2)
                {
                    controlLeft = _inputManager.CreateControl(InputSystem.devices[0]);
                    controlRight = _inputManager.CreateControl(InputSystem.devices[1]);
                }
                else
                {
                    controlLeft = _inputManager.CreateControl();
                    controlRight = _inputManager.CreateControl();
                }

                _gameAudio = AudioManager.PlayMusic(MusicKey.Game);
                MainStage.Instance.StartSession(this, controlLeft, controlRight, _gameCamera, _configuration);
            }
        }

        public void StopSession()
        {
            _inputManager.Clear();
            _gameAudio.Stop();
        }

        public void OpenScreen(SceneKey key)
        {
            _sceneLoader.LoadScene(key, roots =>
            {
                foreach (var root in roots)
                {
                    if (root.TryGetComponent(out IScreen screen))
                    {
                        screen.OnLoad(this);
                    }
                }
            });
        }

        public void OpenScreen<T>(SceneKey key, Action<T> loadComplete) where T: IScreen
        {
            _sceneLoader.LoadScene(key, roots =>
            {
                foreach (var root in roots)
                {
                    if (root.TryGetComponent(out T screen))
                    {
                        screen.OnLoad(this);
                        loadComplete(screen);
                    }
                }
            });
        }

        public void CloseScreen(SceneKey key)
        {
            _sceneLoader.UnloadScene(key);
        }

        public void ChangeLevel(SceneKey key, Action onComplete = null)
        {
            var old = _level;
            _sceneLoader.LoadScene(key, _ =>
            {
                if (old.HasValue)
                {
                    _sceneLoader.SetSceneVisibility(old.Value, false);
                    if (old != _level)
                    {
                        _sceneLoader.UnloadScene(old.Value);
                    }
                }

                _sceneLoader.SetActiveScene(key);
                onComplete?.Invoke();
            });
            _level = key;
        }

        public void AssignDevices(InputDevice[] devices)
        {
            _devices = devices;
        }
    }
}
