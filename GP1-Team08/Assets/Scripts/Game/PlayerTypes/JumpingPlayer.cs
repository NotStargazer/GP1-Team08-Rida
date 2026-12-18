using Game;
using UnityEngine;
using UnityEngine.UIElements;

public class JumpingPlayer : Player
{
    private float _floorHeight;
    private float _verticalVelocity;
    private float _ceiling;
    [SerializeField] private float _gravity;
    [SerializeField] private float _jumpImpulseForce;
    [SerializeField] private float _bottomMargin;
    [SerializeField] private float _playerHeight;
    [SerializeField] private float _topBounceMultiplier;

    
    protected override void ButtonA()
    {
        _verticalVelocity = _jumpImpulseForce;
    }

    protected override void ButtonB()
    {
        PlayHit();
    }

    public override void Initialize(in StageBounds bounds, Direction direction)
    {
        _floorHeight = bounds.FloorHeight + _bottomMargin;
        base.Initialize(in bounds, direction);
        transform.localPosition = new Vector2((bounds.Scale.x * 0.25f - bounds.OuterMargin) * (int)direction, _floorHeight);
        _ceiling = bounds.Scale.y;
    }


    protected override void Update()
    {
        base.Update();
        var position = transform.localPosition;
        
        if (position.y <= _floorHeight && _verticalVelocity <= 0)
        {
            position.y = _floorHeight;
            transform.localPosition = position;
            return;
        }
        
        if (position.y + _playerHeight >= _ceiling)
        {
            position.y = _ceiling - _playerHeight;
            _verticalVelocity = -_verticalVelocity * _topBounceMultiplier;
        }

        _verticalVelocity -= _gravity * Time.deltaTime;
        _verticalVelocity = Mathf.Max(_verticalVelocity, -_gravity); 

        position.y += _verticalVelocity * Time.deltaTime;
        transform.localPosition = position;
    }

    public override void ResetPosition()
    {
        //No code needed here lol
    }
}