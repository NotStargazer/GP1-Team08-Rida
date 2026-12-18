using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    public class Referee : MonoBehaviour, IAnimationClipSource
    {
        [SerializeField] private AnimationClip _inClip;
        [SerializeField] private AnimationClip _outClip;

        private AnimationClip _clip;
        private Transition _animation;
        public bool Playing { get; private set; }

        private void Awake()
        {
            _animation = new Transition(t => _clip.SampleAnimation(gameObject, t));
        }

        private void Update()
        {
            _animation.Update();
        }

        public void PlaySequence(Action onHalfWay, Action onDone)
        {
            Playing = true;
            _clip = _inClip;
            _animation.StartTransition(_clip.length, 0, _clip.length, onComplete: () =>
            {
                onHalfWay?.Invoke();
                _clip = _outClip;
                _animation.StartTransition(_clip.length, 0, _clip.length, onComplete: () =>
                {
                    Playing = false;
                    onDone?.Invoke();
                });
            });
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
            if (_inClip && !_inClip.legacy)
            {
                ChangeLegacy(ref _inClip);
            }
            
            if (_outClip && !_outClip.legacy)
            {
                ChangeLegacy(ref _outClip);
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
            results.Add(_inClip);
            results.Add(_outClip);
        }
    }
}