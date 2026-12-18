using System.Collections.Generic;
using Game;
using UI;
using UnityEngine;
using UnityEngine.InputSystem;

public abstract class Player : MonoBehaviour, UI.Input.PlayerInputActions.IPlayerActions, IAnimationClipSource
{
    public enum Direction : int
    {
        Left = -1,
        Right = 1
    }

    [SerializeField] protected AnimationClip _hitClip;
    [SerializeField] private float _idleSwayFrequency;
    [SerializeField] private float _idleSwayAmplitude;


    [field: SerializeField] public Collider2D BodyCollider { get; private set; }
    [field: SerializeField] public Collider2D AppendageCollider { get; private set; }

    public bool IsSwinging => _hitAnimation.RemainingTime > _hitClip.length * 0.9f;

    private Transition _hitAnimation;
    private FastNoiseLite _noise;

    public void OnMoveNegative(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            ButtonA();
        }
    }

    public void OnMovePositive(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            ButtonB();
        }
    }

    public void OnSelect(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnStart(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    protected abstract void ButtonA();
    protected abstract void ButtonB();
    public abstract void ResetPosition();
    public virtual void Initialize(in StageBounds bounds, Direction direction)
    {
        _hitAnimation = new Transition(HitAnimTick);
        _noise = new FastNoiseLite(Random.Range(0, int.MaxValue));
        _noise.SetFrequency(_idleSwayFrequency);

        if (direction == Direction.Right)
        {
            var scale = transform.localScale;
            scale.x = -1;
            transform.localScale = scale;
        }
    }

    private void OnEnable()
    {
        
    }
    private void OnDisable()
    {
        
    }

    private void HitAnimTick(float time)
    {
        _hitClip.SampleAnimation(gameObject, time);
    }

    protected virtual void Update()
    {
        _hitAnimation.Update();
        var rotation = transform.rotation.eulerAngles;
        rotation.z = _noise.GetNoise(Time.time, 0) * _idleSwayAmplitude;
        transform.rotation = Quaternion.Euler(rotation);
    }

    protected void PlayHit()
    {
        if (!_hitAnimation.Active)
        {
            _hitAnimation.StartTransition(_hitClip.length, 0, _hitClip.length);
        }
    }

    private void OnValidate()
    {
        if (gameObject.TryGetComponent(out Animation animComp))
        {
            animComp.hideFlags = HideFlags.HideAndDontSave | HideFlags.HideInInspector;
        }
        else
        {
            var newAnim = gameObject.AddComponent<Animation>();
            newAnim.hideFlags = HideFlags.HideAndDontSave | HideFlags.HideInInspector;
        }

#if UNITY_EDITOR
        if (_hitClip && !_hitClip.legacy)
        {
            ChangeLegacy(ref _hitClip);
        }

        return;
            
        void ChangeLegacy(ref AnimationClip clip)
        {
            var wantsLegacy = UnityEditor.EditorUtility.DisplayDialog($"{clip.name} is not legacy",
                "Animation clips placed into the stage sides are required to be legacy." +
                " Do you want to turn this clip into a legacy clip?", "Change", "Cancel");
            if (wantsLegacy)
            {
                UnityEditor.EditorUtility.SetDirty(clip);
                clip.legacy = true;
                UnityEditor.AssetDatabase.SaveAssetIfDirty(clip);
                return;
            }

            clip = null;
        }
#endif
    }
    
    public void GetAnimationClips(List<AnimationClip> results)
    {
        results.Add(_hitClip);
    }
}


//Needs animation slots for interacts
//Implements interface IPlayer
//Enum that determines player type