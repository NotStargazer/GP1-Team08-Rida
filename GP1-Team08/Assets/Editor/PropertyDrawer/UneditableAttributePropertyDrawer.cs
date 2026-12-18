using Attributes;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace GameEditor.PropertyDrawer
{
    [CustomPropertyDrawer(typeof(UneditableAttribute))]
    public class UneditableAttributePropertyDrawer : UnityEditor.PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var root = new PropertyField(property);
            root.SetEnabled(false);
            return root;
        }
    }
}