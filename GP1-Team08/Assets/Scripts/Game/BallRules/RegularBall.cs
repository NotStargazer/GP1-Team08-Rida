using Game;
using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "RegularBall", menuName = "BallRule/RegularBall", order = 1)]
public class RegularBall : BallRule
{

    public override void Simulate(Ball ball, GameState gameState, float simulationSpeed)
    {
        float magnitudeX = Mathf.Abs(ball.Velocity.x);
        float directionX = Mathf.Sign(ball.Velocity.x);

        var simulatedDeltaTime = Time.deltaTime * simulationSpeed;
        
        ball.Velocity.y -= _gravity * simulatedDeltaTime;

        //ball.Velocity.y = Mathf.Max(ball.Velocity.y, -_minY);

        if (magnitudeX <= _baseX)
        {
            magnitudeX = _baseX;
        }
        
        if (magnitudeX >= _maxSpeedX)
        {
            magnitudeX = Mathf.SmoothDamp(magnitudeX, _maxSpeedX, ref ball.SmoothingVelocity, _smoothTime);
        }

        ball.Velocity.x = magnitudeX * directionX;

        ball.Position += ball.Velocity * simulatedDeltaTime;
    }
    public override void Hit(Ball ball, GameState gameState, HitType hitType, Vector2 normal, Vector2 playerPosition)
    {
        switch (hitType)
        {
            case HitType.Player:

                if (!IsVertical)
                {
                    ball.Velocity.y = Mathf.Abs(ball.Velocity.y);
                    ball.Velocity.x = (ball.Position.x > 0? Mathf.Abs(ball.Velocity.x) * -1 : Mathf.Abs(ball.Velocity.x))
                    * (1 + gameState.PassesInRound * PassMultiplier * 0.1f) 
                    * 0.8f;
                }
                else
                {
                    ball.Velocity.y *= 0.85f;
                    ball.Velocity.x = Mathf.Abs(ball.Velocity.x) 
                    * (1 + gameState.PassesInRound * PassMultiplier * 0.2f) 
                    * 0.85f
                    * normal.x;
                }

                break;

            case HitType.Wall:
                var direction = ball.Velocity.normalized;
                var speed = ball.Velocity.magnitude;
                
                var reflectedDirection = Vector2.Reflect(direction, normal);
                reflectedDirection.y = reflectedDirection.y * _bounciness;

                ball.Velocity = reflectedDirection * speed;

                if (normal == Vector2.up)
                {
                    ball.Velocity.y = Mathf.Max(ball.Velocity.y, _minY);
                }

                break;

            case HitType.PlayerHit:
                float impactXCap = 
                    _impactX 
                    * (1 + gameState.PassesInRound * PassMultiplier) 
                    * (1 + GetDistanceMultiplier(ball.Position, playerPosition) * (1 - _XtoYCritRatio));

                float impactYCap =
                    _impactY
                    * (1 + gameState.PassesInRound * PassMultiplier) 
                    * (1 + GetDistanceMultiplier(ball.Position, playerPosition) * _XtoYCritRatio);

                ball.Velocity = new Vector2(impactXCap, impactYCap);
                if (normal.x <= 0)
                {
                    ball.Velocity.x = Mathf.Abs(ball.Velocity.x) * -1;
                }
                break;

            default:
                break;
        }
    }

    public override void ResetBall(Ball ball, int side, in StageBounds bounds)
    {
        ball.Position = new Vector2(0, bounds.FloorHeight + bounds.Scale.y * 0.5f);
        ball.Velocity = new Vector2(_initialSpeed.x * -side, _initialSpeed.y);
    }

    private float GetDistanceMultiplier(Vector2 ballPosition, Vector2 playerPosition)
    {
        float distance = Mathf.Clamp((ballPosition - playerPosition).magnitude, 0, _rangeMax);

        float mod = (_rangeMax - distance) / _rangeMax;

        mod = _critCurve.Evaluate(mod);

        return mod;
    }
}
