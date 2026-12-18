using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Global
{
    public class Bootloader : MonoBehaviour
    {
        public const string BOOTLOADER_EDITOR_SCENE_PREF = "initialScene";

        [SerializeField] private MainEntryPoint _entryPoint;
        
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            gameObject.name = "[Bootloader]";

#if UNITY_EDITOR
            //If we're in the Editor we want to load the active scene, not just hop into main menu.
            var path = EditorPrefs.GetString(BOOTLOADER_EDITOR_SCENE_PREF, null);
            path = string.IsNullOrEmpty(path) ? EditorBuildSettings.scenes[1].path : path;
            var sceneLoadOp = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
#else 
            var sceneLoadOp = SceneManager.LoadSceneAsync(1, LoadSceneMode.Additive);
#endif
            yield return new WaitUntil(() => sceneLoadOp is { progress: >= 1 });
            Instantiate(_entryPoint);

            Destroy(gameObject);
        }
    }
}
