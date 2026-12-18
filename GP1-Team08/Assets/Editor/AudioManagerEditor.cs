using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameEditor
{
    [CustomEditor(typeof(AudioManager))]
    public class AudioManagerEditor : Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            
            serializedObject.Update();
            var sfx = serializedObject.FindProperty("_sfx");
            var music = serializedObject.FindProperty("_music");
            FixArrayToEnum<SoundEffectKey>(sfx);
            FixArrayToEnum<MusicKey>(music);
            serializedObject.ApplyModifiedProperties();

            var monoScript = MonoScript.FromMonoBehaviour((MonoBehaviour)target);
            var button = new Button(() => { AssetDatabase.OpenAsset(monoScript); })
            {
                text = "Add Keys (Opens Code Editor)",
            };
            root.Add(new VisualElement { style = { height = 10 }});
            root.Add(button);
            root.Add(new VisualElement { style = { height = 10 }});
            root.Add(CreateResourceCollection(sfx, "Sound Effects"));
            root.Add(new VisualElement { style = { height = 10 }});
            root.Add(CreateResourceCollection(music, "Music"));
            root.Add(new VisualElement { style = { height = 10 }});
            root.Add(new PropertyField(serializedObject.FindProperty("_channels")));
            
            return root;
        }

        private VisualElement CreateResourceCollection(SerializedProperty property, string title)
        {
            var root = new Box();
            var label = new Label(title)
            {
                style =
                {
                    unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.Bold),
                    paddingLeft = 5, paddingTop = 5, paddingBottom = 5,
                    fontSize = 15,
                }
            };
            root.Add(label);
            
            for (var i = 0; i < property.arraySize; i++)
            {
                var element = property.GetArrayElementAtIndex(i);
                var resource = element.FindPropertyRelative("Resource");
                var key = element.FindPropertyRelative("Key");
                root.Add(new PropertyField(resource, key.enumDisplayNames[i]));
            }

            return root;
        }

        private void FixArrayToEnum<T>(SerializedProperty property) where T : Enum
        {
            var enumCollection = (T[])Enum.GetValues(typeof(T));

            while (property.arraySize > enumCollection.Length)
            {
                property.DeleteArrayElementAtIndex(property.arraySize - 1);
            }
            while (property.arraySize < enumCollection.Length)
            {
                var index = property.arraySize;
                property.InsertArrayElementAtIndex(index);
            }
            
            for (var i = 0; i < enumCollection.Length; i++)
            {
                var last = property.GetArrayElementAtIndex(i);
                last.FindPropertyRelative("Key").enumValueIndex = Convert.ToInt32(enumCollection[i]);
            }
        }
    }
}