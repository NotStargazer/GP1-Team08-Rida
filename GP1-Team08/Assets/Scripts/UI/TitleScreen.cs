using System;
using Global;
using UnityEngine;

namespace UI
{
    public class TitleScreen : SingletonBehaviour<TitleScreen>
    {
        [SerializeField] private AnimationClip _clip;
        [SerializeField] private GameObject _lights;
        private Transition _exitScreen;
        
        public override void Instantiate()
        {
            _exitScreen = new Transition(t => _clip.SampleAnimation(gameObject, t));
        }

        private void Update()
        {
            _exitScreen.Update();
        }

        public static void PlayTitleExitSequence(Action onComplete)
        {
            Instance._lights.SetActive(false);
            Instance._exitScreen.StartTransition(Instance._clip.length, 0, Instance._clip.length,
                onComplete: onComplete);
        }
    }
}