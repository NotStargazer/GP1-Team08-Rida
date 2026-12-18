using System;
using UI;
using UnityEngine;

namespace Global
{
    public sealed class MainEntryPoint : MonoBehaviour
    {
        [SerializeField] private UIRoot _uiRootPrefab;
        
        private UIRoot _uiRootInstance;

        public void Awake()
        {
            if (!_uiRootPrefab)
            {
                throw new ArgumentNullException(nameof(_uiRootPrefab));
            }
            
            _uiRootInstance = Instantiate(_uiRootPrefab);
            var uiGameObject = _uiRootInstance.gameObject;
            uiGameObject.name = "[Game UI Root]";
            DontDestroyOnLoad(uiGameObject);
            
            _uiRootInstance.StartGame();
            Destroy(gameObject);
        }
    }
}
