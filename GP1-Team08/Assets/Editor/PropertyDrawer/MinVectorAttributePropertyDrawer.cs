using Attributes;
using UnityEditor;
using UnityEngine;

namespace GameEditor.PropertyDrawer
{
    [CustomPropertyDrawer(typeof(MinVectorAttribute))]
    public class MinVectorAttributePropertyDrawer : UnityEditor.PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (!property.type.Contains("Vector"))
            {
                EditorGUI.LabelField(position, $"\"{property.name}\" is not a Vector type");
            }
            var min = ((MinVectorAttribute)attribute).Min;
            EditorGUI.PropertyField(position, property, label);
            switch (property.type)
            {
                case "Vector2":
                    var v2 = property.vector2Value;
                    property.vector2Value = new Vector2(Mathf.Max(min, v2.x), Mathf.Max(min, v2.y));
                    break;
                case "Vector2Int":
                    var v2I = property.vector2IntValue;
                    property.vector2Value = new Vector2Int(Mathf.Max((int)min, v2I.x), Mathf.Max((int)min, v2I.y));
                    break;
                case "Vector3":
                    var v3 = property.vector2Value;
                    property.vector3Value = new Vector3(Mathf.Max(min, v3.x), Mathf.Max(min, v3.y));
                    break;
                case "Vector3Int":
                    var v3I = property.vector2IntValue;
                    property.vector3Value = new Vector3Int(Mathf.Max((int)min, v3I.x), Mathf.Max((int)min, v3I.y));
                    break;
                case "Vector4":
                    var v4 = property.vector4Value;
                    property.vector3Value = new Vector3(Mathf.Max(min, v4.x), Mathf.Max(min, v4.y));
                    break;
            }
        }
    }
}