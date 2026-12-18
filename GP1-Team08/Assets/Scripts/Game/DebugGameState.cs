using UnityEngine;

#if UNITY_EDITOR
namespace Game
{
    public partial class GameState
    {
        public class DebugState
        {
            public bool DisablePassUpdates { get; set; }
        }

        public DebugState Debug { get; set; }

        public void Debug_SetStage(int index, bool rightSide)
        {
            var old = _left.LastStage;
            if (rightSide)
            {
                old = _right.LastStage;
                _right.LastStage = index;
            }
            else
            {
                _left.LastStage = index;
            }

            if (old == index)
            {
                return;
            }
            OnSwitchStage?.Invoke(old, index, rightSide);
        }
    }
}
#endif
