using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CurtainState
{
    Unfolded,
    Folding,
    Folded,
    Unfolding
}

[Serializable]
public class CurtainChildEntry
{
    public string curtainName = "Curtain Panel";

    [Tooltip("Child transform under this parent base that moves into the parent when folded.")]
    public Transform curtainChild;

    [Header("Speed & Hold")]
    [Min(0.05f)] public float foldSpeed = 2.2f;
    [Min(0.05f)] public float unfoldSpeed = 2.2f;
    [Tooltip("Seconds to hold once folded into the parent or unfolded back out.")]
    [Min(0f)] public float holdDuration = 1.0f;

    [Header("Folded Pose (Relative to Parent Base)")]
    [Tooltip("Local position inside the parent base when folded (0,0,0 = exact parent pivot).")]
    public Vector3 foldedLocalPositionInParent = Vector3.zero;

    [Tooltip("Scale multiplier when folded (e.g. X=0.12, Y=1, Z=1 to bunch up like gathered paper).")]
    public Vector3 foldedLocalScale = new Vector3(0.12f, 1f, 1f);

    [Tooltip("Optional local rotation tweak when folded.")]
    public Vector3 foldedLocalEulerOffset = Vector3.zero;

    [Tooltip("Easing curve for moving into the parent and unfolding out.")]
    public AnimationCurve motionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Puppeteer Paper Wiggle (While Moving)")]
    [Tooltip("How much the paper flutters/wiggles mid-fold as a puppeteer tugs it.")]
    [Range(0f, 35f)] public float paperWiggleAngle = 10f;

    [Tooltip("How fast the paper ripples during the fold/unfold stroke.")]
    [Range(1f, 45f)] public float paperWiggleFrequency = 22f;

    [Tooltip("Which local axes flutter while folding (Z = paper wave tilt, X = cardboard curl).")]
    public Vector3 paperWiggleRotationAxis = new Vector3(0.25f, 0f, 1f);

    [Tooltip("Subtle extra position flutter while being pulled/folded.")]
    [Range(0f, 0.25f)] public float paperWigglePositionAmount = 0.02f;

    [Tooltip("Which local axes get the extra position flutter.")]
    public Vector3 paperWigglePositionAxis = new Vector3(0f, 1f, 0f);

    [Tooltip("Optional tiny paper breath/settle while holding at rest or folded.")]
    [Range(0f, 5f)] public float idleHoldFlutterAngle = 1.2f;

    // Cached unfolded (resting) local transform under the parent
    [HideInInspector] public Vector3 unfoldedLocalPos;
    [HideInInspector] public Quaternion unfoldedLocalRot;
    [HideInInspector] public Vector3 unfoldedLocalScale;
    [HideInInspector] public bool hasCapturedRest;
    [HideInInspector] public float foldProgress; // 0 = unfolded, 1 = folded into parent base
    [HideInInspector] public float wigglePhase;

    public void CopySettingsFrom(CurtainChildEntry source)
    {
        if (source == null) return;

        foldSpeed = source.foldSpeed;
        unfoldSpeed = source.unfoldSpeed;
        holdDuration = source.holdDuration;

        foldedLocalPositionInParent = source.foldedLocalPositionInParent;
        foldedLocalScale = source.foldedLocalScale;
        foldedLocalEulerOffset = source.foldedLocalEulerOffset;
        motionCurve = source.motionCurve != null
            ? new AnimationCurve(source.motionCurve.keys)
            : AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        paperWiggleAngle = source.paperWiggleAngle;
        paperWiggleFrequency = source.paperWiggleFrequency;
        paperWiggleRotationAxis = source.paperWiggleRotationAxis;
        paperWigglePositionAmount = source.paperWigglePositionAmount;
        paperWigglePositionAxis = source.paperWigglePositionAxis;
        idleHoldFlutterAngle = source.idleHoldFlutterAngle;
    }
}

public class PaperTheaterCurtainController : MonoBehaviour
{
    [Header("Shared Settings (Apply to All Children at Once)")]
    [Tooltip("Configure speeds, hold time, fold shape, and paper wiggle here, then click 'Apply Template to All Children'.")]
    public CurtainChildEntry batchTemplate = new CurtainChildEntry { curtainName = "Shared Curtain Template" };

    [Header("Curtain Children (Use + to Add More)")]
    public List<CurtainChildEntry> curtains = new List<CurtainChildEntry>();

    [Header("Playback Behavior")]
    [Tooltip("If true, automatically cycles Fold into Parent -> Hold -> Unfold -> Hold in Play Mode.")]
    public bool autoCycle = false;

    [Tooltip("Optional delay between child curtains starting their fold/unfold.")]
    [Min(0f)] public float staggerDelay = 0.08f;

    [Header("Live State")]
    [SerializeField] private CurtainState _currentState = CurtainState.Unfolded;
    public CurtainState CurrentState => _currentState;

    private Coroutine _activeRoutine;

    void Awake()
    {
        CaptureAllRestPoses(force: true);
    }

    void Start()
    {
        if (autoCycle && curtains.Count > 0)
        {
            StartCycleLoop();
        }
    }

    public void ApplyTemplateToAllCurtains()
    {
        if (batchTemplate == null) return;

        foreach (var entry in curtains)
        {
            if (entry == null) continue;
            entry.CopySettingsFrom(batchTemplate);
        }
    }

    public void PopulateFromDirectChildren(bool clearExisting = false)
    {
        if (clearExisting)
            curtains.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            bool alreadyListed = curtains.Exists(c => c != null && c.curtainChild == child);
            if (alreadyListed) continue;

            CurtainChildEntry newEntry = new CurtainChildEntry
            {
                curtainName = child.name,
                curtainChild = child
            };
            newEntry.CopySettingsFrom(batchTemplate);
            curtains.Add(newEntry);
        }

        CaptureAllRestPoses(force: true);
    }

    public void CaptureAllRestPoses(bool force = false)
    {
        foreach (var entry in curtains)
        {
            CaptureEntryRestPose(entry, force);
        }
    }

    public void CaptureEntryRestPose(CurtainChildEntry entry, bool force = false)
    {
        if (entry == null || entry.curtainChild == null) return;
        if (entry.hasCapturedRest && !force) return;

        entry.unfoldedLocalPos = entry.curtainChild.localPosition;
        entry.unfoldedLocalRot = entry.curtainChild.localRotation;
        entry.unfoldedLocalScale = entry.curtainChild.localScale;
        entry.hasCapturedRest = true;
    }

    public void SetFoldAmountImmediate(float amount, bool allowIdleFlutter = false)
    {
        StopActiveRoutine();
        CaptureMissingRestPoses();

        float clamped = Mathf.Clamp01(amount);
        if (Mathf.Approximately(clamped, 0f))
            _currentState = CurtainState.Unfolded;
        else if (Mathf.Approximately(clamped, 1f))
            _currentState = CurtainState.Folded;
        else
            _currentState = CurtainState.Folding;

        foreach (var entry in curtains)
        {
            if (entry == null || entry.curtainChild == null) continue;
            entry.foldProgress = clamped;
            if (!allowIdleFlutter)
                entry.wigglePhase = 0f;

            ApplyFoldAmount(entry, clamped, isActivelyMoving: false, allowIdleFlutter: allowIdleFlutter);
        }
    }

    public void SnapToFoldedPreset()
    {
        SetFoldAmountImmediate(1f, allowIdleFlutter: false);
    }

    public void SnapToUnfoldedPreset()
    {
        SetFoldAmountImmediate(0f, allowIdleFlutter: false);
    }

    public void ResetAllToRestPose()
    {
        SnapToUnfoldedPreset();
    }

    public void FoldIntoParent()
    {
        StopActiveRoutine();
        _activeRoutine = StartCoroutine(TransitionAllRoutine(targetFold: 1f, holdAfter: true, loop: false));
    }

    public void UnfoldFromParent()
    {
        StopActiveRoutine();
        _activeRoutine = StartCoroutine(TransitionAllRoutine(targetFold: 0f, holdAfter: true, loop: false));
    }

    public void StartCycleLoop()
    {
        StopActiveRoutine();
        _activeRoutine = StartCoroutine(TransitionAllRoutine(targetFold: 1f, holdAfter: true, loop: true));
    }

    public void StopActiveRoutine()
    {
        if (_activeRoutine != null)
        {
            StopCoroutine(_activeRoutine);
            _activeRoutine = null;
        }
    }

    private IEnumerator TransitionAllRoutine(float targetFold, bool holdAfter, bool loop)
    {
        CaptureMissingRestPoses();
        float currentTarget = targetFold;

        do
        {
            bool folding = currentTarget > 0.5f;
            _currentState = folding ? CurtainState.Folding : CurtainState.Unfolding;

            for (int i = 0; i < curtains.Count; i++)
            {
                CurtainChildEntry entry = curtains[i];
                if (entry == null || entry.curtainChild == null) continue;

                StartCoroutine(AnimateSingleCurtain(entry, currentTarget, folding));

                if (staggerDelay > 0f && i < curtains.Count - 1)
                    yield return new WaitForSeconds(staggerDelay);
            }

            while (!AllCurtainsAtTarget(currentTarget))
            {
                yield return null;
            }

            _currentState = folding ? CurtainState.Folded : CurtainState.Unfolded;

            if (holdAfter || loop)
            {
                float maxHold = GetMaxHoldDuration();
                if (maxHold > 0f)
                {
                    float elapsed = 0f;
                    while (elapsed < maxHold)
                    {
                        elapsed += Time.deltaTime;
                        foreach (var entry in curtains)
                        {
                            if (entry != null && entry.curtainChild != null)
                            {
                                entry.wigglePhase += Time.deltaTime * 4f;
                                ApplyFoldAmount(entry, entry.foldProgress, isActivelyMoving: false, allowIdleFlutter: true);
                            }
                        }
                        yield return null;
                    }
                }
            }

            if (loop)
            {
                currentTarget = Mathf.Approximately(currentTarget, 1f) ? 0f : 1f;
            }
        }
        while (loop);

        _activeRoutine = null;
    }

    private IEnumerator AnimateSingleCurtain(CurtainChildEntry entry, float targetFold, bool folding)
    {
        float speed = folding ? entry.foldSpeed : entry.unfoldSpeed;

        while (!Mathf.Approximately(entry.foldProgress, targetFold))
        {
            entry.foldProgress = Mathf.MoveTowards(entry.foldProgress, targetFold, Time.deltaTime * speed);
            entry.wigglePhase += Time.deltaTime * entry.paperWiggleFrequency;
            ApplyFoldAmount(entry, entry.foldProgress, isActivelyMoving: true, allowIdleFlutter: true);
            yield return null;
        }

        entry.foldProgress = targetFold;
        ApplyFoldAmount(entry, entry.foldProgress, isActivelyMoving: false, allowIdleFlutter: true);
    }

    private bool AllCurtainsAtTarget(float targetFold)
    {
        foreach (var entry in curtains)
        {
            if (entry == null || entry.curtainChild == null) continue;
            if (!Mathf.Approximately(entry.foldProgress, targetFold))
                return false;
        }
        return true;
    }

    private float GetMaxHoldDuration()
    {
        float maxHold = 0f;
        foreach (var entry in curtains)
        {
            if (entry != null && entry.holdDuration > maxHold)
                maxHold = entry.holdDuration;
        }
        return maxHold;
    }

    private void CaptureMissingRestPoses()
    {
        foreach (var entry in curtains)
        {
            if (entry != null && entry.curtainChild != null && !entry.hasCapturedRest)
                CaptureEntryRestPose(entry, force: false);
        }
    }

    /// <summary>
    /// 0 = unfolded child resting pose; 1 = folded into parent base.
    /// </summary>
    public void ApplyFoldAmount(CurtainChildEntry entry, float rawProgress, bool isActivelyMoving = false, bool allowIdleFlutter = true)
    {
        if (entry == null || entry.curtainChild == null) return;
        if (!entry.hasCapturedRest) CaptureEntryRestPose(entry, force: false);

        float t = Mathf.Clamp01(rawProgress);
        float curvedT = entry.motionCurve != null ? entry.motionCurve.Evaluate(t) : t;

        Vector3 foldedPos = entry.foldedLocalPositionInParent;
        Quaternion foldedRot = entry.unfoldedLocalRot * Quaternion.Euler(entry.foldedLocalEulerOffset);
        Vector3 foldedScale = Vector3.Scale(entry.unfoldedLocalScale, entry.foldedLocalScale);

        Vector3 basePos = Vector3.Lerp(entry.unfoldedLocalPos, foldedPos, curvedT);
        Quaternion baseRot = Quaternion.Slerp(entry.unfoldedLocalRot, foldedRot, curvedT);
        Vector3 baseScale = Vector3.Lerp(entry.unfoldedLocalScale, foldedScale, curvedT);

        float strokeEnvelope = isActivelyMoving ? Mathf.Sin(t * Mathf.PI) : 0f;
        float idleFlutter = allowIdleFlutter ? entry.idleHoldFlutterAngle : 0f;
        float wave = Mathf.Sin(entry.wigglePhase);

        float activeAngle = (strokeEnvelope * entry.paperWiggleAngle) + idleFlutter;
        float activePosFlutter = strokeEnvelope * entry.paperWigglePositionAmount;

        Vector3 wiggleEuler = entry.paperWiggleRotationAxis * (wave * activeAngle);
        Vector3 wigglePos = entry.paperWigglePositionAxis * (wave * activePosFlutter);

        entry.curtainChild.localPosition = basePos + wigglePos;
        entry.curtainChild.localRotation = baseRot * Quaternion.Euler(wiggleEuler);
        entry.curtainChild.localScale = baseScale;
    }
}