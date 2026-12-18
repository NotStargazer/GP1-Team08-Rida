using System;
using UI.Input;
using UnityEngine;

namespace Game
{
    public class Stage : MonoBehaviour
    {
        [SerializeField] private StageSide _leftSide;
        [SerializeField] private StageSide _rightSide;
        [SerializeField] private BallRule _ballRule;
        [SerializeField] private bool _verticalGoal;
        public bool VerticalGoal => _verticalGoal;

        private bool _leftActive;
        private bool _rightActive;

        private StageSide GetSide(bool rightSide) => rightSide ? _rightSide : _leftSide;

        public void ShowSide(Ball ball, bool rightSide, Action onComplete)
        {
            GetSide(rightSide).Player.ResetPosition();
            SetBallTexture(ball, rightSide);
            GetSide(rightSide).ShowSide(onComplete);
        }

        public void HideSide(bool rightSide, Action onComplete)
        {
            GetSide(rightSide).HideSide(onComplete);
        }

        public void AssignControl(InputManager.InputControl control, bool rightSide)
        {
            var player = GetSide(rightSide).Player;
            
            if (player)
            {
                control.SetPlayerControl(player);
            }
        }

        private void SetBallTexture(Ball ball, bool rightSide)
        {
            if (rightSide)
            {
                ball.RightTexture = _ballRule.BallTex;
                return;
            }

            ball.LeftTexture = _ballRule.BallTex;
        }

        public void SimulateBall(GameState gameState, Ball ball, float simulationSpeed)
        {
            var isRightSide = ball.Position.x > 0;
            _ballRule.Simulate(ball, gameState, simulationSpeed);
            var hitResult = ball.Simulate(
                gameState: gameState,
                player: GetSide(isRightSide).Player,
                direction: isRightSide ? -1 : 1,
                ballRule: _ballRule,
                simulationSpeed: simulationSpeed);

            if (hitResult is Ball.SimResult.Player or Ball.SimResult.Wall)
            {
                AudioManager.PlaySound(SoundEffectKey.BallBounce);
            }
            
            if (hitResult == Ball.SimResult.Goal)
            {
                AudioManager.PlaySound(SoundEffectKey.CrowdReaction);
                gameState.ScoreGoal();
            }

            var ballSign = Math.Sign(ball.Position.x);
            if (hitResult == Ball.SimResult.Player)
            {
                gameState.OnHit(ballSign);
            }

            gameState.UpdateGameState(ballSign);
        }

        public void Initialize(in StageBounds bounds)
        {
            _leftSide.SetActive(false);
            _rightSide.SetActive(false);
            _leftSide.Player.Initialize(bounds, Player.Direction.Left);
            _rightSide.Player.Initialize(bounds, Player.Direction.Right);
        }

        public void ResetBall(Ball ball, int side, in StageBounds bounds)
        {
            _ballRule.ResetBall(ball, side, bounds);
        }
    }
}