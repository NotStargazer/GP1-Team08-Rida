using System;
using UnityEngine;

namespace UI
{
    //Exclusively for setting the state when the project starts. Does nothing in production builds.
    public class EditorState : MonoBehaviour
    {
        private static EditorState _instance;

        [field: SerializeField] public DriverState OpenState;

        private void Awake()
        {
            if (_instance)
            {
                Destroy(gameObject);
            }

            _instance = this;
        }

        public static bool TryGetOpeningState(out DriverState state)
        {
            state = 0;

            if (_instance)
            {
                state = _instance.OpenState;
            }

            return _instance;
        }
    }
}