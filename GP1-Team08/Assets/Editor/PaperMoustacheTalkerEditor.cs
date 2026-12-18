using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PaperPuppetCommentator))]
public class PaperPuppetCommentatorEditor : Editor
{
    private EmotionPreset _previewPreset;
    private double _lastTime;
    private float _phase;
    private float _punchPhase;

    private void OnEnable() => EditorApplication.update += OnEditorUpdate;
    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        StopPreview();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PaperPuppetCommentator commentator = (PaperPuppetCommentator)target;
        PaperMoustacheTalker moustache = commentator.GetComponentInChildren<PaperMoustacheTalker>();

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("Test Commentator Emotions", EditorStyles.boldLabel);

        foreach (EmotionPreset preset in commentator.emotionPresets)
        {
            bool isThisPreviewing = _previewPreset == preset;
            GUI.backgroundColor = isThisPreviewing ? new Color(1f, 0.55f, 0.55f) : new Color(0.7f, 0.92f, 1f);

            string btnText = Application.isPlaying
                ? $"Fire Event: {preset.label}"
                : (isThisPreviewing ? $"Stop Preview: {preset.label}" : $"Preview: {preset.label}");

            if (GUILayout.Button(btnText, GUILayout.Height(26)))
            {
                if (Application.isPlaying)
                {
                    commentator.PlayPreset(preset);
                }
                else
                {
                    if (isThisPreviewing)
                        StopPreview();
                    else
                        StartPreview(commentator, moustache, preset);
                }
            }
        }

        GUI.backgroundColor = Color.white;
    }

    private void StartPreview(PaperPuppetCommentator commentator, PaperMoustacheTalker moustache, EmotionPreset preset)
    {
        if (_previewPreset == null)
        {
            commentator.CaptureRestPose();
            if (moustache != null) moustache.CaptureRestPose();
        }

        _previewPreset = preset;
        _phase = 0f;
        _punchPhase = 0f;
        _lastTime = EditorApplication.timeSinceStartup;
    }

    private void StopPreview()
    {
        if (_previewPreset == null) return;
        _previewPreset = null;

        if (target is PaperPuppetCommentator commentator)
        {
            commentator.ResetToRestPose();
            PaperMoustacheTalker moustache = commentator.GetComponentInChildren<PaperMoustacheTalker>();
            if (moustache != null) moustache.ResetToRestPose();
            SceneView.RepaintAll();
        }
    }

    private void OnEditorUpdate()
    {
        if (_previewPreset == null || Application.isPlaying) return;

        if (target is PaperPuppetCommentator commentator)
        {
            double now = EditorApplication.timeSinceStartup;
            float dt = (float)(now - _lastTime);
            _lastTime = now;

            _phase += dt * _previewPreset.bodyWiggleSpeed;
            _punchPhase += dt * 10f;

            commentator.ApplyBodyPose(_previewPreset, _phase, _punchPhase, 1f);

            PaperMoustacheTalker moustache = commentator.GetComponentInChildren<PaperMoustacheTalker>();
            if (moustache != null)
            {
                float mPhase = _phase * (moustache.wiggleSpeed / Mathf.Max(1f, _previewPreset.bodyWiggleSpeed)) * _previewPreset.moustacheIntensity;
                moustache.ApplyWiggleAtTime(mPhase, _previewPreset.moustacheIntensity, 1f);
            }

            SceneView.RepaintAll();
        }
    }
}