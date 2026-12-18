using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PaperTheaterCurtainController))]
public class PaperTheaterCurtainControllerEditor : Editor
{
    private enum EditPreviewPhase
    {
        None,
        Folding,
        HoldingFolded,
        Unfolding,
        HoldingUnfolded
    }

    private EditPreviewPhase _previewPhase = EditPreviewPhase.None;
    private double _lastTime;
    private float _holdTimer;
    private float _editScrubValue;

    private void OnEnable()
    {
        EditorApplication.update += OnEditorUpdate;
        if (target is PaperTheaterCurtainController controller)
            controller.CaptureAllRestPoses(force: false);
    }

    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        StopPreviewWithoutReset();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        PaperTheaterCurtainController controller = (PaperTheaterCurtainController)target;
        controller.CaptureAllRestPoses(force: false);

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Batch & Curtain Base Controls", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (!Application.isPlaying && GUILayout.Button("Auto-Add Direct Children", GUILayout.Height(24)))
        {
            Undo.RecordObject(controller, "Auto-Add Curtain Children");
            controller.PopulateFromDirectChildren(clearExisting: false);
            EditorUtility.SetDirty(controller);
        }

        GUI.backgroundColor = new Color(0.75f, 1f, 0.78f);
        if (GUILayout.Button("Apply Template to All", GUILayout.Height(24)))
        {
            Undo.RecordObject(controller, "Apply Curtain Template to All");
            controller.ApplyTemplateToAllCurtains();
            EditorUtility.SetDirty(controller);
        }
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Presets (Instant Snap)", EditorStyles.miniBoldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Preset: Unfolded", GUILayout.Height(24)))
        {
            RecordCurtainChildrenUndo(controller, "Snap Curtains Unfolded");
            StopPreviewWithoutReset();
            _editScrubValue = 0f;
            controller.SnapToUnfoldedPreset();
            SceneView.RepaintAll();
        }

        if (GUILayout.Button("Preset: Folded", GUILayout.Height(24)))
        {
            RecordCurtainChildrenUndo(controller, "Snap Curtains Folded");
            StopPreviewWithoutReset();
            _editScrubValue = 1f;
            controller.SnapToFoldedPreset();
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);

        if (Application.isPlaying)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Fold Into Parent & Hold", GUILayout.Height(28)))
                controller.FoldIntoParent();

            if (GUILayout.Button("Unfold & Hold", GUILayout.Height(28)))
                controller.UnfoldFromParent();
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Cycle (Fold <-> Hold <-> Unfold)", GUILayout.Height(26)))
                controller.StartCycleLoop();
        }
        else
        {
            bool isPlayingPreview = _previewPhase != EditPreviewPhase.None;
            GUI.backgroundColor = isPlayingPreview ? new Color(1f, 0.55f, 0.55f) : new Color(0.7f, 0.92f, 1f);

            string previewBtnLabel = isPlayingPreview
                ? "Stop Curtain Preview"
                : "Preview Curtain Fold & Hold";

            if (GUILayout.Button(previewBtnLabel, GUILayout.Height(28)))
            {
                if (isPlayingPreview)
                    StopPreviewAndReset();
                else
                    StartPreview(controller);
            }

            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(4);
            EditorGUI.BeginChangeCheck();
            float nextScrub = EditorGUILayout.Slider("Manual Fold Scrub", _editScrubValue, 0f, 1f);
            if (EditorGUI.EndChangeCheck())
            {
                StopPreviewWithoutReset();
                RecordCurtainChildrenUndo(controller, "Scrub Curtain Fold");
                _editScrubValue = nextScrub;
                controller.SetFoldAmountImmediate(_editScrubValue, allowIdleFlutter: false);
                SceneView.RepaintAll();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset to Unfolded Rest", GUILayout.Height(24)))
            {
                RecordCurtainChildrenUndo(controller, "Reset Curtains to Unfolded");
                StopPreviewWithoutReset();
                _editScrubValue = 0f;
                controller.ResetAllToRestPose();
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("Re-Capture Rest Poses", GUILayout.Height(24)))
            {
                Undo.RecordObject(controller, "Re-Capture Curtain Rest Poses");
                _editScrubValue = 0f;
                controller.CaptureAllRestPoses(force: true);
                EditorUtility.SetDirty(controller);
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void RecordCurtainChildrenUndo(PaperTheaterCurtainController controller, string actionName)
    {
        if (controller == null || controller.curtains == null) return;
        foreach (var entry in controller.curtains)
        {
            if (entry != null && entry.curtainChild != null)
                Undo.RecordObject(entry.curtainChild, actionName);
        }
    }

    private void StartPreview(PaperTheaterCurtainController controller)
    {
        controller.CaptureAllRestPoses(force: false);
        foreach (var entry in controller.curtains)
        {
            if (entry == null) continue;
            entry.foldProgress = 0f;
            entry.wigglePhase = 0f;
        }

        _editScrubValue = 0f;
        _holdTimer = 0f;
        _previewPhase = EditPreviewPhase.Folding;
        _lastTime = EditorApplication.timeSinceStartup;
    }

    private void StopPreviewWithoutReset()
    {
        _previewPhase = EditPreviewPhase.None;
        _holdTimer = 0f;
    }

    private void StopPreviewAndReset()
    {
        if (_previewPhase == EditPreviewPhase.None) return;

        _previewPhase = EditPreviewPhase.None;
        _holdTimer = 0f;

        if (target is PaperTheaterCurtainController controller)
        {
            controller.ResetAllToRestPose();
            _editScrubValue = 0f;
            SceneView.RepaintAll();
        }
    }

    private void OnEditorUpdate()
    {
        if (_previewPhase == EditPreviewPhase.None || Application.isPlaying) return;

        if (!(target is PaperTheaterCurtainController controller)) return;

        double now = EditorApplication.timeSinceStartup;
        float dt = Mathf.Min((float)(now - _lastTime), 0.1f);
        _lastTime = now;

        if (controller.curtains == null || controller.curtains.Count == 0) return;

        switch (_previewPhase)
        {
            case EditPreviewPhase.Folding:
                StepCurtainsToward(controller, targetFold: 1f, folding: true, dt);
                if (AllCurtainsAtTarget(controller, 1f))
                {
                    _holdTimer = GetMaxHoldDuration(controller);
                    _previewPhase = EditPreviewPhase.HoldingFolded;
                }
                break;

            case EditPreviewPhase.HoldingFolded:
                _holdTimer -= dt;
                StepIdleFlutter(controller, dt);
                if (_holdTimer <= 0f)
                {
                    _previewPhase = EditPreviewPhase.Unfolding;
                }
                break;

            case EditPreviewPhase.Unfolding:
                StepCurtainsToward(controller, targetFold: 0f, folding: false, dt);
                if (AllCurtainsAtTarget(controller, 0f))
                {
                    _holdTimer = GetMaxHoldDuration(controller);
                    _previewPhase = EditPreviewPhase.HoldingUnfolded;
                }
                break;

            case EditPreviewPhase.HoldingUnfolded:
                _holdTimer -= dt;
                StepIdleFlutter(controller, dt);
                if (_holdTimer <= 0f)
                {
                    _previewPhase = EditPreviewPhase.Folding;
                }
                break;
        }

        if (controller.curtains.Count > 0 && controller.curtains[0] != null)
            _editScrubValue = controller.curtains[0].foldProgress;

        SceneView.RepaintAll();
    }

    private void StepCurtainsToward(PaperTheaterCurtainController controller, float targetFold, bool folding, float dt)
    {
        foreach (var entry in controller.curtains)
        {
            if (entry == null || entry.curtainChild == null) continue;

            float speed = folding ? entry.foldSpeed : entry.unfoldSpeed;
            entry.foldProgress = Mathf.MoveTowards(entry.foldProgress, targetFold, dt * speed);
            entry.wigglePhase += dt * entry.paperWiggleFrequency;
            controller.ApplyFoldAmount(entry, entry.foldProgress, isActivelyMoving: true, allowIdleFlutter: true);
        }
    }

    private void StepIdleFlutter(PaperTheaterCurtainController controller, float dt)
    {
        foreach (var entry in controller.curtains)
        {
            if (entry == null || entry.curtainChild == null) continue;

            entry.wigglePhase += dt * 4f;
            controller.ApplyFoldAmount(entry, entry.foldProgress, isActivelyMoving: false, allowIdleFlutter: true);
        }
    }

    private bool AllCurtainsAtTarget(PaperTheaterCurtainController controller, float targetFold)
    {
        foreach (var entry in controller.curtains)
        {
            if (entry == null || entry.curtainChild == null) continue;
            if (!Mathf.Approximately(entry.foldProgress, targetFold))
                return false;
        }
        return true;
    }

    private float GetMaxHoldDuration(PaperTheaterCurtainController controller)
    {
        float maxHold = 0f;
        foreach (var entry in controller.curtains)
        {
            if (entry != null && entry.holdDuration > maxHold)
                maxHold = entry.holdDuration;
        }
        return maxHold;
    }
}