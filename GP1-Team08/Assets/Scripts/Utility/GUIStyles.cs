#if UNITY_EDITOR
using UnityEngine;

namespace Utility
{
    public static class GUIStyles
    {
        public static readonly GUIStyle Header = new()
        {
            fontStyle = FontStyle.Bold,
            fontSize = 50,
            normal = new GUIStyleState {textColor = Color.white}
        };
        public static readonly GUIStyle BoxLabel = new("Box")
        {
            fontStyle = FontStyle.Bold,
            fontSize = 30,
        };
        public static readonly GUIStyle BoxLabelSmallText = new("Box")
        {
            fontStyle = FontStyle.Bold,
            fontSize = 15,
        };
        public static readonly GUIStyle ToggleRight = new("Toggle")
        {
            fontSize = 30,
        };
    }
}
#endif
