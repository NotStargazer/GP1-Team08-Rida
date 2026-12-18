using Game;
using UI;
using UnityEngine;
using UnityEngine.UIElements.Experimental;

public class SteppingPlayer : Player
{
    [SerializeField] private int _positionCount;
    [SerializeField] private float _extraOuterMargin;
    [SerializeField] private float _stepHeight = 1f;
    [SerializeField] private float _stepTime = 0.5f;
    [Range(0, 0.999f)][SerializeField] private float _queueWindow = 0.3f; //Note to self: queue window is how many percentage a transition is left before it starts accepting queues

    private Vector2 _leftEnd;
    private Vector2 _rightEnd;

    private Vector2[] _positions;
    private int _currentPosition;

    private float _oldX;
    private float _currentX;
    private float _targetX;
    private float _currentY;
    private Transition _stepTransition;
    private Direction? _queuedDirection;

    protected override void ButtonA()
    {
        Step(Direction.Left);
        PlayHit();
    }

    protected override void ButtonB()
    {
        Step(Direction.Right);
        PlayHit();
    }

    public override void Initialize(in StageBounds bounds, Direction direction)
    {
        base.Initialize(in bounds, direction);

        float halfScaleX = bounds.Scale.x * 0.5f;
        bool rightSide = direction == Direction.Right;

        float leftX = rightSide ? bounds.InnerMargin : -(halfScaleX - bounds.OuterMargin + _extraOuterMargin);
        float rightX = rightSide ? halfScaleX - bounds.OuterMargin + _extraOuterMargin : -(bounds.InnerMargin);
        
        _leftEnd = new Vector2(leftX, 0);
        _rightEnd = new Vector2(rightX, 0);
    }

    public override void ResetPosition()
    {
         _positions = new Vector2[_positionCount];

        for (int i = 0; i < _positionCount; i++)
        {
            _positions[i] = SetJumpPositions(i, _leftEnd, _rightEnd);
        }

        _currentPosition = _positionCount / 2;
        transform.localPosition = _positions[_currentPosition];
        _targetX = _positions[_currentPosition].x;

        _stepTransition = new Transition(StepTick);
    }

    void Start()
    {
       ResetPosition();
    }

    protected override void Update()
    {
        base.Update();
        _stepTransition.Update();
    }

    //METHODS

    private Vector2 SetJumpPositions(int position, Vector2 leftEnd, Vector2 rightEnd)
    {
        //btw position cannot be more than _positionCount, otherwise character goes out of bounds
        Vector2 gap = (rightEnd - leftEnd) / (_positionCount - 1);
        
        return leftEnd + position * gap;
    }

    private void StepTick(float time)
    {
        _currentX = Mathf.Lerp(_oldX, _targetX, Easing.OutQuad(time));
        _currentY = (1 - (1 - 2 * time) * (1 - 2 * time)) * _stepHeight;

        transform.localPosition = new Vector2(_currentX, _currentY);
    }

    private void Step(Direction direction)
    {
        if (_stepTransition.Active)
        {
            if (_stepTransition.RemainingTime > _queueWindow * _stepTime)
            {
                return;
            }

            _queuedDirection = direction;
            return;
        }

        _oldX = _targetX;

        _currentPosition = Mathf.Clamp(_currentPosition + (int)direction, 0, _positionCount - 1);
        _targetX = _positions[_currentPosition].x;

        _stepTransition.StartTransition(_stepTime, 0, 1, onComplete: () =>
        {
            if (_queuedDirection.HasValue)
            {
                Step(_queuedDirection.Value);
                _queuedDirection = null;
            }
        });
    }

}