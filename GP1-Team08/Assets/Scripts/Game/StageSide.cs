using System;
using System.Collections.Generic;
using UI;
using UnityEngine;

namespace Game
{
    public class StageSide : MonoBehaviour, IAnimationClipSource
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private AnimationClip _inAnimation;
        [SerializeField] private AnimationClip _outAnimation;
        [field: SerializeField] public Player Player { get; private set; }
        
        private Transition _stageTransition;
        private AnimationClip _currentClip;
        
        private void Awake()
        {
            _inAnimation.SampleAnimation(_root, 0);
            _stageTransition = new Transition(AnimationTick);
        }
        
        public void ShowSide(Action onComplete)
        {
            _root.SetActive(true);
            _currentClip = _inAnimation;
            StartAnimation(onComplete);
        }
        
        public void HideSide(Action onComplete)
        {
            if (onComplete == null)
            {
                onComplete = () => { _root.SetActive(false); };
            }
            else
            {
                onComplete += () => { _root.SetActive(false); };
            }
            
            _currentClip = _outAnimation;
            StartAnimation(onComplete);
        }

        private void StartAnimation(Action onComplete)
        {
            if (!_currentClip)
            {
                onComplete?.Invoke();
                return;
            }
            
            _stageTransition.StartTransition(_currentClip.length, 0, _currentClip.length,
                onComplete: () => { onComplete?.Invoke(); });
        }

        private void Update()
        {
            _stageTransition.Update();
        }

        private void OnValidate()
        {
            _root = gameObject;
            if (_root.TryGetComponent(out Animation animComp))
            {
                animComp.hideFlags = HideFlags.HideAndDontSave | HideFlags.HideInInspector;
            }
            else
            {
                var newAnim = _root.AddComponent<Animation>();
                newAnim.hideFlags = HideFlags.HideAndDontSave | HideFlags.HideInInspector;
            }

#if UNITY_EDITOR
            if (_inAnimation && !_inAnimation.legacy)
            {
                ChangeLegacy(ref _inAnimation);
            }
            
            if (_outAnimation && !_outAnimation.legacy)
            {
                ChangeLegacy(ref _outAnimation);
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
            results.Add(_inAnimation);
            results.Add(_outAnimation);
        }
        
        private void AnimationTick(float t)
        {
            _currentClip.SampleAnimation(_root, t);
        }

        public void SetActive(bool active)
        {
            _root.SetActive(active);
        }
    }
}