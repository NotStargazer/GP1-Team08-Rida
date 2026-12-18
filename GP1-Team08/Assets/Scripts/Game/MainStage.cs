using System;
using Gameplay;
using Global;
using UI;
using UI.Input;
using UI.Screens;
using UnityEngine;
using Utility;

namespace Game
{
    public class MainStage : SingletonBehaviour<MainStage>
    {
        [Serializable]
        private struct CameraProperties
        {
            public Transform Transform;
            [Range(1, 360)] public float FOV;
            public float NearPlane;
            public float FarPlane;
        }

        [SerializeField] private StageBounds _stageBounds;
        [SerializeField] private CameraProperties _cameraProperties;
        [SerializeField] private Stage[] _stagePrefabs;
        [SerializeField] private Ball _ball;
        [SerializeField] private VisualManager _visualManager;
        [SerializeField] private Referee _referee;

        private InputManager.InputControl _leftInput;
        private InputManager.InputControl _rightInput;
        private Stage[] _stages;
        private GameState _gameState;
        private Camera _camera;
        private float _simulationSpeed;
        private Transition _simSpeedEase;
        private IUIRoot _root;

        public int StageCount => _stagePrefabs.Length;

        public override void Instantiate()
        {
            _stages = new Stage[_stagePrefabs.Length];
            _ball.Initialize(in _stageBounds);
            for (var i = 0; i < _stagePrefabs.Length; i++)
            {
                _stages[i] = Instantiate(_stagePrefabs[i], transform);
                _stages[i].name = $"Stage {i + 1}";
                _stages[i].Initialize(in _stageBounds);
            }
        }

        public GameState StartSession(
            IUIRoot root,
            InputManager.InputControl left,
            InputManager.InputControl right,
            Camera gameCamera,
            GameConfiguration configuration)
        {
            _root = root;
            _simSpeedEase = new Transition(t => _simulationSpeed = t);
            _simulationSpeed = 1;
            _leftInput = left;
            _rightInput = right;
            _camera = gameCamera;
            
            var camTransform = _camera.transform;
            var targetTransform = _cameraProperties.Transform;
            camTransform.position = targetTransform.position;
            camTransform.rotation = targetTransform.rotation;
            camTransform.localScale = targetTransform.localScale;
            
            _camera.fieldOfView = _cameraProperties.FOV;
            _camera.nearClipPlane = _cameraProperties.NearPlane;
            _camera.farClipPlane = _cameraProperties.FarPlane;
            
            _gameState = new GameState(_stagePrefabs.Length, configuration)
            {
                OnSwitchStage = SwitchStageSequence,
                OnGoal = OnGoal,
                OnFinishGame = OnFinishGame,
            };
            
            _ball.gameObject.SetActive(false);
            AudioManager.PlaySound(SoundEffectKey.BackgroundSliding);
            SetStage(0, rightSide: false);
            SetStage(0, rightSide: true, DoRefereeSequence);
            _visualManager.StartGame(configuration.GameWinScore);
            return _gameState;
        }

        private void OnFinishGame(int winnerSide)
        {
            _visualManager.Victory();
            _root.OpenScreen(SceneKey.EndScreen, (EndScreen screen) =>
            {
                screen.SetWinner(winnerSide);
                _leftInput.SetPlayerControl(null);
                _rightInput.SetPlayerControl(null);
                _leftInput.SetPlayerControl(screen);
                _rightInput.SetPlayerControl(screen);
            });
            _ball.gameObject.SetActive(false);
        }

        public void SwitchStageSequence(int oldIndex, int nextIndex, bool rightSide)
        {
            AudioManager.PlaySound(SoundEffectKey.BackgroundSliding);
            _simulationSpeed = 0;
            _ball.gameObject.SetActive(false);
            var input = rightSide ? _rightInput : _leftInput;
            input.SetPlayerControl(null);
            _stages[oldIndex].HideSide(rightSide, () =>
            {
                var nextStage = _stages[nextIndex];
                nextStage.ShowSide(_ball, rightSide, () =>
                {
                    nextStage.AssignControl(input, rightSide);
                    DoRefereeSequence();
                });

            });
        }

        public void OnGoal(int side, int score, bool doRef)
        {
            _visualManager.Goal(side, score);
            if (doRef)
            {
                DoRefereeSequence();
            }
        }

        private void DoRefereeSequence()
        {
            if (_referee.Playing)
            {
                return;
            }
            _simulationSpeed = 0;
            _ball.gameObject.SetActive(false);
            var stageIndex = -_gameState.Side > 0 ? _gameState.LeftStageIndex : _gameState.RightStageIndex;
            _stages[stageIndex].ResetBall(_ball, _gameState.Side, in _stageBounds);

            _referee.PlaySequence(() => _ball.gameObject.SetActive(true), () =>
            {
                _simSpeedEase.StartTransition(_gameState.Configuration.BallSpeedEase, 0, 1);
                AudioManager.PlaySound(SoundEffectKey.Referee);
            });
        }
        
        public void SetStage(int index, bool rightSide, Action onComplete = null)
        {
            var input = rightSide ? _rightInput : _leftInput;
            _stages[index].AssignControl(input, rightSide);
            _stages[index].ShowSide(_ball, rightSide, onComplete);
        }

        private void Update()
        {
            _simSpeedEase.Update();
            if (_gameState != null && _ball && _ball.gameObject.activeSelf && _simulationSpeed > 0)
            {
                _stages[_gameState.SimulatedStageIndex].SimulateBall(_gameState, _ball, _simulationSpeed);
            }
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            
            if (!_cameraProperties.Transform)
            {
                var props = _cameraProperties;
                props.Transform = new GameObject("Camera Transform").transform;
                props.Transform.SetParent(transform);
                _cameraProperties = props;
            }
        }

        private void OnDrawGizmos()
        {
            if (!_cameraProperties.Transform)
            {
                return;
            }
            
            var res = Screen.currentResolution;
            var aspect = (float)res.width / res.height;
            Gizmos.DrawFrustum(
                _cameraProperties.Transform.position,
                _cameraProperties.FOV,
                _cameraProperties.FarPlane,
                _cameraProperties.NearPlane,
                aspect);
            
            var halfX = _stageBounds.Scale.x * 0.5f;
            Gizmos.color = Color.red;
            Gizmos.DrawCube(
                center: new Vector3((halfX + _stageBounds.InnerMargin - _stageBounds.OuterMargin) * 0.5f, _stageBounds.FloorHeight),
                size: new Vector3(halfX - _stageBounds.InnerMargin - _stageBounds.OuterMargin, 0, 1));
            Gizmos.DrawCube(
                center: new Vector3((-halfX - _stageBounds.InnerMargin + _stageBounds.OuterMargin) * 0.5f, _stageBounds.FloorHeight),
                size: new Vector3(halfX - _stageBounds.InnerMargin - _stageBounds.OuterMargin, 0, 1));
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(
                center: new Vector3(0, _stageBounds.FloorHeight + _stageBounds.Scale.y * 0.5f),
                size: new Vector3(_stageBounds.Scale.x, _stageBounds.Scale.y, 1));
        }

#if UNITY_EDITOR
        private void OnGUI()
        {
            if (_gameState == null)
            {
                return;
            }
            
            var score = "0 Even";
            var side = "Left";
            if (_gameState.Side > 0)
            {
                side = "Right";
            }
            if (_gameState.Score > 0)
            {
                score = $"{_gameState.Score} Right";
            }
            if (_gameState.Score < 0)
            {
                score = $"{-_gameState.Score} Left";
            }
            GUILayout.Label("Debug Menu", GUIStyles.Header);
            GUILayout.Box(
                $"Passes: {_gameState.Passes}\n" + 
                $"Score: {score}\n" +
                $"Current Side: {side}\n" +
                $"Simulated Stage: {_gameState.SimulatedStageIndex}\n" +
                $"Stages: {_gameState.LeftStageIndex} | {_gameState.RightStageIndex}",
                GUIStyles.BoxLabel);

            _gameState.Debug.DisablePassUpdates = 
                GUILayout.Toggle(
                    _gameState.Debug.DisablePassUpdates,
                    "Disable Pass Updates");
            GUILayout.BeginVertical("Switch Stage", GUIStyles.BoxLabelSmallText);
            GUILayout.Space(17);
            for (var i = 0; i < _stagePrefabs.Length; i++)
            {
                var stagePrefab = _stagePrefabs[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(stagePrefab.name, GUILayout.Width(110));
                if (GUILayout.Button("Left"))
                {
                    _gameState.Debug_SetStage(i, false);
                }
                if (GUILayout.Button("Right"))
                {
                    _gameState.Debug_SetStage(i, true);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.EndVertical();
        }
#endif
    }
}