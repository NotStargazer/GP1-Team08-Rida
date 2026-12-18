using Game;
using UnityEngine;

public enum HitType { Player, Wall, PlayerHit }

public abstract class BallRule : ScriptableObject
{
    [field: SerializeField] public Texture BallTex { get; private set; }
    [field: SerializeField] public float HitGracePeriod { get; private set; }
    [field: SerializeField] public float BodyGracePeriod { get; private set; }
    
    [field: SerializeField] public float Radius { get; private set; }
    [field: SerializeField] public float PassMultiplier { get; private set; }
    [field: SerializeField] public bool IsVertical { get; private set; }
    
    [SerializeField] protected float _maxSpeedX;

    [SerializeField] protected float _impactX;
    [SerializeField] protected float _baseX;

    [SerializeField] protected float _impactY;
    [SerializeField] protected float _minY;
    [SerializeField] protected float _maxY;

    [SerializeField] protected float _smoothTime;
    [SerializeField] protected float _gravity;

    [SerializeField] protected float _rangeMax;
    [SerializeField] protected float _bounciness;
    [Range(0, 1)] [SerializeField] protected float _XtoYCritRatio; //0 = fully x, 1 = fully y
    [SerializeField] protected AnimationCurve _critCurve;

    [SerializeField] protected Vector2 _initialSpeed;

    public abstract void Simulate(Ball ball, GameState gameState, float simulationSpeed);
    public abstract void Hit(Ball ball, GameState gameState, HitType hitType, Vector2 normal, Vector2 playerPosition);
    public abstract void ResetBall(Ball ball, int side, in StageBounds bounds);
}
