using System;
using System.Collections.Generic;
using System.IO;
using Attributes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gameplay
{
    public enum SceneKey
    {
        //Always add a new key to the bottom of the list so that the order doesn't get shifted in the scene loader
        Opening,
        Game,
        Menu,
        HUD,
        EndScreen
    }
    
    public class SceneLoader : MonoBehaviour
    {
        [Serializable]
        private struct SceneReference
        {
#if UNITY_EDITOR
            public UnityEditor.SceneAsset SceneAsset;
#endif
            public SceneKey SceneKey;
            [Tooltip("Displays to ensure the index aligns with the BuildIndex found in File -> Build Profiles -> Scene List")]
            [Uneditable] public int SceneIndex;
        }

        [SerializeField] private SceneReference[] _levelReferences;
        private Dictionary<SceneKey, int> _levels;
        private AsyncOperation _loadOp;

        private void Awake()
        {
            _levels = new Dictionary<SceneKey, int>();
            foreach (var levelReference in _levelReferences)
            {
                _levels.Add(levelReference.SceneKey, levelReference.SceneIndex);
            }
        }

        public void LoadScene(SceneKey sceneKey, Action<GameObject[]> completed = null)
        {
            var levelIndex = _levels[sceneKey];
            var scene = SceneManager.GetSceneByBuildIndex(levelIndex);
            
            if (scene.isLoaded)
            {
                completed?.Invoke(null);
                return;
            }
            
            _loadOp = SceneManager.LoadSceneAsync(levelIndex, LoadSceneMode.Additive);
            _loadOp!.allowSceneActivation = true;
            _loadOp.completed += _ =>
            {
                scene = SceneManager.GetSceneByBuildIndex(levelIndex);
                completed?.Invoke(scene.GetRootGameObjects());
            };
        }

        public void UnloadScene(SceneKey sceneKey, Action completed = null)
        {
            var levelIndex = _levels[sceneKey];

            var scene = SceneManager.GetSceneByBuildIndex(levelIndex);
            
            if (!scene.IsValid() || !scene.isLoaded)
            {
                completed?.Invoke();
                return;
            }
            
            _loadOp = SceneManager.UnloadSceneAsync(levelIndex);
            _loadOp!.allowSceneActivation = true;
            _loadOp.completed += _ =>
            {
                completed?.Invoke();
            };
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (_levelReferences == null)
            {
                return;
            }
            for (var index = 0; index < _levelReferences.Length; index++)
            {
                var level = _levelReferences[index];
                if (level.SceneAsset)
                {
                    for (var i = 0; i < UnityEditor.EditorBuildSettings.scenes.Length; i++)
                    {
                        var buildScene = UnityEditor.EditorBuildSettings.scenes[i];
                        var sceneName = Path.GetFileNameWithoutExtension(buildScene.path);
                        if (sceneName == level.SceneAsset.name)
                        {
                            _levelReferences[index].SceneIndex = i;
                        }
                    }
                }
            }
#endif
        }

        public void Reload(SceneKey sceneKey, Action onComplete = null)
        {
            var levelIndex = _levels[sceneKey];

            var scene = SceneManager.GetSceneByBuildIndex(levelIndex);

            if (!scene.IsValid() || !scene.isLoaded)
            {
                onComplete?.Invoke();
                return;
            }

            if (SceneManager.loadedSceneCount == 1)
            {
                var loader = SceneManager.CreateScene("Loader Scene");
                SceneManager.UnloadSceneAsync(scene);
                var preOp = SceneManager.LoadSceneAsync(levelIndex, LoadSceneMode.Additive);
                preOp!.completed += _ =>
                {
                    var op = SceneManager.UnloadSceneAsync(loader);
                    op!.completed += _ =>
                    {
                        onComplete?.Invoke();
                    };
                };
                return;
            }
            
            SceneManager.UnloadSceneAsync(scene);
            var loadOp = SceneManager.LoadSceneAsync(levelIndex, LoadSceneMode.Additive);
            loadOp!.completed += _ =>
            {
                onComplete?.Invoke();
            };
        }

        public void SetSceneVisibility(SceneKey sceneKey, bool visible)
        {
            var levelIndex = _levels[sceneKey];
            var scene = SceneManager.GetSceneByBuildIndex(levelIndex);
            if (scene.IsValid() || scene.isLoaded)
            {
                foreach (var rootGameObject in scene.GetRootGameObjects())
                {
                    rootGameObject.SetActive(visible);
                }
            }
        }

        public void SetActiveScene(SceneKey sceneKey)
        {
            var levelIndex = _levels[sceneKey];
            SceneManager.SetActiveScene(SceneManager.GetSceneByBuildIndex(levelIndex));
        }
    }
}
