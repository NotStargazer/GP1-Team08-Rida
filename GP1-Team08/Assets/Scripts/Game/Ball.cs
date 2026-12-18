using System.Collections.Generic;
using Game;
using UnityEngine;

public class Ball : MonoBehaviour
{
    private static readonly int HIT_ANIM = Animator.StringToHash("Hit");
    private static readonly int LEFT = Shader.PropertyToID("_Left");
    private static readonly int RIGHT = Shader.PropertyToID("_Right");
    [SerializeField] private Animator _animator;
    [SerializeField] private MeshRenderer _meshRenderer;
    [SerializeField] private CircleCollider2D _ballCollider;
    [SerializeField] private AnimationCurve _speedStretchCurve;

    private MaterialPropertyBlock _propertyBlock;

    public Texture LeftTexture
    {
        set
        {
            if (!value)
            {
                return;
            }
            _propertyBlock.SetTexture(LEFT, value);
            _meshRenderer.SetPropertyBlock(_propertyBlock);
        }
    }

    public Texture RightTexture
    {
        set
        {
            if (!value)
            {
                return;
            }
            _propertyBlock.SetTexture(RIGHT, value);
            _meshRenderer.SetPropertyBlock(_propertyBlock);
        }
        
    }

    public enum SimResult
    {
        None,
        Wall,
        Player,
        Goal,
    }
    
    public Vector2 Position
    {
        get => transform.position;
        set => transform.position = value;
    }
    [HideInInspector] public Vector2 Velocity;
    [HideInInspector] public float SmoothingVelocity;

    private StageBounds _bounds;
    private float _ceilingHeight;
    private float _halfHeight;
    private float _halfWidth;
    private float _leftBodyTime;
    private float _rightBodyTime;
    private float _leftHitTime;
    private float _rightHitTime;
    
    public void Initialize(in StageBounds bounds)
    {
        _bounds = bounds;
        _ceilingHeight = bounds.FloorHeight + bounds.Scale.y;
        _halfHeight = _bounds.FloorHeight + _bounds.Scale.y * 0.5f;
        _halfWidth = bounds.Scale.x * 0.5f;
        _propertyBlock = new MaterialPropertyBlock();
    }

    private static readonly ContactFilter2D BODY_FILTER = new()
    {
        useLayerMask = true,
        layerMask = 1 << 6,
    };
    private static readonly ContactFilter2D APPENDAGE_FILTER = new()
    {
        useLayerMask = true,
        layerMask = 1 << 7,
    };
    private static readonly List<RaycastHit2D> HITS = new();

    public SimResult Simulate(GameState gameState, Player player, float direction,
        BallRule ballRule, float simulationSpeed)
    {
        var simulatedDeltaTime = Time.deltaTime * simulationSpeed;
        var distanceTraveled = Velocity * simulatedDeltaTime;
        var playerPos = player.transform.position;
        var ballPosition = Position;
        var previousBallPosition = Position - distanceTraveled;
        var ballRadius = ballRule.Radius;
        _ballCollider.radius = ballRadius;

        ref var lastBodyTime = ref ballPosition.x > 0 ? ref _rightBodyTime : ref _leftBodyTime;
        ref var lastHitTime = ref ballPosition.x > 0 ? ref _rightHitTime : ref _leftHitTime;
        
        if (player.IsSwinging)
        {
            if (Time.time >= lastHitTime)
            {
                var appendageCollision = Physics2D.CircleCast(                    
                    previousBallPosition,
                    ballRadius,
                    distanceTraveled.normalized,
                    APPENDAGE_FILTER,
                    HITS, distanceTraveled.magnitude);
                if (appendageCollision > 0)
                {
                    ballRule.Hit(this, gameState, HitType.PlayerHit, new Vector2(direction, 0), playerPos);
                    lastHitTime = Time.time + ballRule.HitGracePeriod;

                    _animator.SetTrigger(HIT_ANIM);
                    
                    return SimResult.Player;
                }
            }
        }

        if (Time.time >= lastBodyTime)
        {
            var bodyCollision = Physics2D.CircleCast(                    
                previousBallPosition,
                ballRadius,
                distanceTraveled.normalized,
                BODY_FILTER,
                HITS, distanceTraveled.magnitude);
            if (bodyCollision > 0)
            {
                var hitDirection = new Vector2(previousBallPosition.x < 0 ? 1 : -1, 0);
                ballRule.Hit(this, gameState, HitType.Player, hitDirection, playerPos);
                lastBodyTime = Time.time + ballRule.BodyGracePeriod;
                return SimResult.Player;
            }
        }
        
        if (ballRule.IsVertical)
        {
            if (ballPosition.y > _halfHeight && Vector2.Dot(Vector2.down, Velocity) < 0
                && ballPosition.y + ballRadius >= _ceilingHeight)
            {
                ballRule.Hit(this, gameState, HitType.Wall, Vector2.down, playerPos);
                return SimResult.Wall;
            }
            if (ballPosition.y - ballRadius <= _bounds.FloorHeight && Vector2.Dot(Vector2.up, Velocity) < 0)
            {
                ballRule.Hit(this, gameState, HitType.Wall, Vector2.up, playerPos);
                return SimResult.Wall;
            }

            if (Mathf.Abs(ballPosition.x) > _halfWidth)
            {
                return SimResult.Goal;
            }
        }
        else
        {
            var ceilingHit = false;
            if (ballPosition.y + ballRadius >= _ceilingHeight)
            {
                ceilingHit = true;
                ballRule.Hit(this, gameState, HitType.Wall, Vector2.down, playerPos);
            }
                
            if (ballPosition.x > 0  && Vector2.Dot(Vector2.left, Velocity) < 0
                && ballPosition.x + ballRadius >= _halfWidth)
            {
                ballRule.Hit(this, gameState, HitType.Wall, Vector2.left, playerPos);
                return SimResult.Wall;
            }
            if (ballPosition.x - ballRadius <= -_halfWidth && Vector2.Dot(Vector2.right, Velocity) < 0)
            {
                ballRule.Hit(this, gameState, HitType.Wall, Vector2.right, playerPos);
                return SimResult.Wall;
            }
            
            if (ceilingHit)
            {
                return SimResult.Wall;
            }
            
            if (ballPosition.y < _bounds.FloorHeight)
            {
                return SimResult.Goal;
            }
        }

        return SimResult.None;
    }

    void Update()
    {
        Vector2 velocityNormal = Velocity.normalized;
        float angle = Mathf.Atan2(velocityNormal.y, velocityNormal.x) * Mathf.Rad2Deg;
        float stretch =  _speedStretchCurve.Evaluate(Velocity.magnitude);

        transform.rotation = Quaternion.Euler(0, 0, angle);
        transform.localScale = new Vector3(1 + stretch, 1, 1);
    }
}
