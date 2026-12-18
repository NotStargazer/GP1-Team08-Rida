using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PaperCrowdPuppetController))]
public class PaperCrowdPuppetControllerEditor : Editor
{
    private enum CrowdPreviewMode
    {
        None,
        PreviewCheer,
        PreviewIdle
    }

    private CrowdPreviewMode _previewMode = CrowdPreviewMode.None;
    private double _lastTime;

    private void OnEnable() => EditorApplication.update += OnEditorUpdate;

    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        StopPreview();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PaperCrowdPuppetController controller = (PaperCrowdPuppetController)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Crowd Puppet Controls", EditorStyles.boldLabel);

        if (Application.isPlaying)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Cheer All Puppets", GUILayout.Height(28)))
                controller.CheerAll();

            if (GUILayout.Button("Sit Idle All", GUILayout.Height(28)))
                controller.SitIdleAll();
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Cheer Random Half", GUILayout.Height(24)))
                controller.CheerRandomSubset(Mathf.Max(1, controller.crowdPuppets.Count / 2));

            if (controller.crowdPuppets.Count > 0)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("Individual Puppets", EditorStyles.miniBoldLabel);

                for (int i = 0; i < controller.crowdPuppets.Count; i++)
                {
                    var p = controller.crowdPuppets[i];
                    if (p == null) continue;

                    string label = string.IsNullOrEmpty(p.puppetName) ? $"Puppet {i}" : p.puppetName;
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button($"Cheer: {label}", GUILayout.Height(22)))
                        controller.CheerPuppet(i);

                    if (GUILayout.Button("Idle", GUILayout.Width(52), GUILayout.Height(22)))
                        controller.SitIdlePuppet(i);
                    EditorGUILayout.EndHorizontal();
                }
            }
        }
        else
        {
            bool isCheeringPreview = _previewMode == CrowdPreviewMode.PreviewCheer;
            bool isIdlePreview = _previewMode == CrowdPreviewMode.PreviewIdle;

            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = isCheeringPreview ? new Color(1f, 0.55f, 0.55f) : new Color(0.7f, 0.92f, 1f);
            if (GUILayout.Button(isCheeringPreview ? "Stop Cheer Preview" : "Preview Happy Cheer", GUILayout.Height(28)))
            {
                if (isCheeringPreview)
                    StopPreview();
                else
                    StartCheerPreview(controller);
            }

            GUI.backgroundColor = isIdlePreview ? new Color(1f, 0.8f, 0.5f) : new Color(0.85f, 0.95f, 0.85f);
            if (GUILayout.Button(isIdlePreview ? "Stop Idle Preview" : "Preview Sit Idle", GUILayout.Height(28)))
            {
                if (isIdlePreview)
                    StopPreview();
                else
                    StartIdlePreview(controller);
            }

            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Reset Crowd to Resting Pose", GUILayout.Height(24)))
            {
                StopPreview();
                controller.ResetAllToIdlePoseImmediate();
                SceneView.RepaintAll();
            }
        }
    }

    private void StartCheerPreview(PaperCrowdPuppetController controller)
    {
        controller.CaptureAllRestPoses();

        for (int i = 0; i < controller.crowdPuppets.Count; i++)
        {
            var p = controller.crowdPuppets[i];
            if (p == null) continue;
            controller.BeginPuppetCheer(p, durationOverride: 0f);
            // Make sure preview doesn't auto-expire while testing
            p.remainingCheerTimer = 0f;
            p.state = CrowdPuppetState.Cheering;
        }

        _previewMode = CrowdPreviewMode.PreviewCheer;
        _lastTime = EditorApplication.timeSinceStartup;
    }

    private void StartIdlePreview(PaperCrowdPuppetController controller)
    {
        controller.CaptureAllRestPoses();
        controller.SitIdleAll();
        _previewMode = CrowdPreviewMode.PreviewIdle;
        _lastTime = EditorApplication.timeSinceStartup;
    }

    private void StopPreview()
    {
        if (_previewMode == CrowdPreviewMode.None) return;
        _previewMode = CrowdPreviewMode.None;

        if (target is PaperCrowdPuppetController controller)
        {
            controller.ResetAllToIdlePoseImmediate();
            SceneView.RepaintAll();
        }
    }

    private void OnEditorUpdate()
    {
        if (_previewMode == CrowdPreviewMode.None || Application.isPlaying) return;
        if (!(target is PaperCrowdPuppetController controller)) return;

        double now = EditorApplication.timeSinceStartup;
        float dt = Mathf.Min((float)(now - _lastTime), 0.1f);
        _lastTime = now;

        controller.StepAllPuppets(dt, allowAutoStopTimer: false);
        SceneView.RepaintAll();
    }
}