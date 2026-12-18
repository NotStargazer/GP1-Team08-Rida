using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PaperConfettiPuff))]
public class PaperConfettiPuffEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PaperConfettiPuff puff = (PaperConfettiPuff)target;

        EditorGUILayout.Space(8);
        GUI.backgroundColor = new Color(0.75f, 0.95f, 1f);
        if (GUILayout.Button("Fire All Confetti Puffs", GUILayout.Height(30)))
        {
            puff.FireConfetti();
            SceneView.RepaintAll();
        }
        GUI.backgroundColor = Color.white;

        if (GUILayout.Button("Clear / Stop All", GUILayout.Height(22)))
        {
            puff.StopAllConfetti(clearParticles: true);
            SceneView.RepaintAll();
        }
    }
}