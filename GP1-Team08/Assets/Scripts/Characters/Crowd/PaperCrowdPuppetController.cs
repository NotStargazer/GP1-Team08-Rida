using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design.Serialization;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI.MessageBox;

public enum CrowdPuppetState
{
    Idle,
    Cheering
}

[Serializable]
public class HappyCrowdStyle
{
    public string styleName = "Bouncy Hop";

    [Header("Happy Wiggle Motion")]
    [Range(2f, 45f)] public float wiggleSpeed = 18f;
    [Range(0f, 45f)] public float tiltAngle = 12f;
    [Range(0f, 0.3f)] public float hopHeight = 0.04f;
    [Range(0f, 0.35f)] public float scalePunch = 0.1f;

    [Header("Axis & Paper Feel")]
    [Tooltip("Rotation axes for happy wiggle (Z = side-to-side paper tilt, X = forward/back cardboard nod).")]
    public Vector3 rotationAxis = new Vector3(0.15f, 0f, 1f);

    [Tooltip("Position axes for bounce/shimmy (Y = hop up, X = side shimmy).")]
    public Vector3 positionAxis = new Vector3(0.25f, 1f, 0f);

    [Tooltip("Extra rapid paper flutter on top of the main cheer motion.")]
    [Range(0f, 20f)] public float extraPaperFlutterAngle = 4f;
    [Range(5f, 60f)] public float extraFlutterFrequency = 36f;

    [Header("Crowd Variation (Prevents Looking Identical)")]
    [Tooltip("Randomly varies each puppet's speed and motion size by +/- this amount.")]
    [Range(0f, 0.6f)] public float perPuppetVariation = 0.25f;
}

[Serializable]
public class CrowdPuppetEntry
{
    public string puppetName = "Little Puppet";

    [Tooltip("Drag the little puppet visual/quad here (defaults to this entry's transform if left empty).")]
    public Transform puppetTransform;

    [Tooltip("Optional: restrict this puppet to specific Happy Crowd Style indices. Leave empty to pick from all styles.")]
    public List<int> allowedStyleIndices = new List<int>();

    [Header("Live State")]
    public CrowdPuppetState state = CrowdPuppetState.Idle;
    [Tooltip("0 or less = cheer until told to sit idle. Greater than 0 = automatically returns to idle after this many seconds.")]
    [Min(0f)] public float cheerDuration = 0f;

    // Runtime & preview state
    [HideInInspector] public Vector3 restLocalPos;
    [HideInInspector] public Quaternion restLocalRot;
    [HideInInspector] public Vector3 restLocalScale;
    [HideInInspector] public bool hasCapturedRest;

    [HideInInspector] public int activeStyleIndex;
    [HideInInspector] public float phase;
    [HideInInspector] public float flutterPhase;
    [HideInInspector] public float punchTimer;
    [HideInInspector] public float remainingCheerTimer;
    [HideInInspector] public float personalSpeedScale = 1f;
    [HideInInspector] public float personalAmpScale = 1f;
}

public class PaperCrowdPuppetController : MonoBehaviour
{
    [Header("Happy Crowd Animation Styles (Use + to Add More)")]
    public List<HappyCrowdStyle> happyCrowdStyles = new List<HappyCrowdStyle>
    {
        new HappyCrowdStyle
        {
            styleName = "Bouncy Hop",
            wiggleSpeed = 18f,
            tiltAngle = 10f,
            hopHeight = 0.045f,
            scalePunch = 0.10f,
            rotationAxis = new Vector3(0.1f, 0f, 1f),
            positionAxis = new Vector3(0f, 1f, 0f),
            extraPaperFlutterAngle = 3f,
            extraFlutterFrequency = 32f,
            perPuppetVariation = 0.25f
        },
        new HappyCrowdStyle
        {
            styleName = "Side Shimmy",
            wiggleSpeed = 22f,
            tiltAngle = 16f,
            hopHeight = 0.02f,
            scalePunch = 0.08f,
            rotationAxis = new Vector3(0f, 0f, 1f),
            positionAxis = new Vector3(1f, 0.5f, 0f),
            extraPaperFlutterAngle = 5f,
            extraFlutterFrequency = 40f,
            perPuppetVariation = 0.25f
        },
        new HappyCrowdStyle
        {
            styleName = "Excited Pop",
            wiggleSpeed = 15f,
            tiltAngle = 8f,
            hopHeight = 0.055f,
            scalePunch = 0.16f,
            rotationAxis = new Vector3(0.25f, 0f, 0.8f),
            positionAxis = new Vector3(0.15f, 1f, 0f),
            extraPaperFlutterAngle = 2.5f,
            extraFlutterFrequency = 28f,
            perPuppetVariation = 0.2f
        }
    };

    [Header("Little Crowd Puppets (Use + to Add More)")]
    public List<CrowdPuppetEntry> crowdPuppets = new List<CrowdPuppetEntry>();

    [Header("Crowd Timing & Defaults")]
    [Tooltip("Default cheer duration when calling CheerAll/CheerPuppet with a duration (0 = stays cheering until SitIdle).")]
    [Min(0f)] public float defaultCheerDuration = 2.5f;

    [Tooltip("Stagger delay between puppets when cheering together so they don't start in unison.")]
    [Range(0f, 0.35f)] public float staggerDelay = 0.06f;

    [Tooltip("How smoothly puppets return to their sitting/idle rest pose.")]
    [Range(1f, 30f)] public float idleSettleSpeed = 12f;

    private Coroutine _staggerRoutine;

    void Awake()
    {
        List<Transform> transforms = new List<Transform>();
        int children = transform.childCount;
        for (int i = 0; i < children; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.childCount != 0)
            {
                for (int j = 0; j < child.childCount; j++)
                {
                    Transform child2 = child.GetChild(j);
                    CrowdPuppetEntry entry = new CrowdPuppetEntry();
                    entry.puppetTransform = child2;
                    transforms.Add(child2);
                    crowdPuppets.Add(entry);
                }
            }
            else
            {
                CrowdPuppetEntry entry = new CrowdPuppetEntry();
                entry.puppetTransform = child;
                transforms.Add(child);
                crowdPuppets.Add(entry);
            }
        }


        for (int i = 0; i < crowdPuppets.Count; i++)
        {
            if (transforms.Contains(crowdPuppets[i].puppetTransform))
            {
                transforms.Remove(crowdPuppets[i].puppetTransform);
            }
            else
            {
                crowdPuppets.RemoveAt(i);
                i--;
            }
        }

        CaptureAllRestPoses();
        AssignRandomStyles(avoidImmediateRepeat: true);
    }

    void Update()
    {
        StepAllPuppets(Time.deltaTime, allowAutoStopTimer: true);
    }

    public void CaptureAllRestPoses()
    {
        foreach (var puppet in crowdPuppets)
        {
            CapturePuppetRestPose(puppet);
        }
    }

    public void CapturePuppetRestPose(CrowdPuppetEntry puppet)
    {
        if (puppet == null) return;
        Transform target = GetVisualTransform(puppet);
        if (target == null) return;

        puppet.restLocalPos = target.localPosition;
        puppet.restLocalRot = target.localRotation;
        puppet.restLocalScale = target.localScale;
        puppet.hasCapturedRest = true;
    }

    public void ResetAllToIdlePoseImmediate()
    {
        if (_staggerRoutine != null)
        {
            StopCoroutine(_staggerRoutine);
            _staggerRoutine = null;
        }

        foreach (var puppet in crowdPuppets)
        {
            if (puppet == null) continue;
            puppet.state = CrowdPuppetState.Idle;
            puppet.remainingCheerTimer = 0f;
            puppet.phase = 0f;
            puppet.flutterPhase = 0f;
            puppet.punchTimer = 0f;

            Transform target = GetVisualTransform(puppet);
            if (target != null)
            {
                if (!puppet.hasCapturedRest) CapturePuppetRestPose(puppet);
                target.localPosition = puppet.restLocalPos;
                target.localRotation = puppet.restLocalRot;
                target.localScale = puppet.restLocalScale;
            }
        }
    }

    /// <summary>
    /// Makes all crowd puppets cheer with varied happy styles and staggered timing.
    /// </summary>
    public void CheerAll(float durationOverride = -1f)
    {
        StartCheerForList(crowdPuppets, durationOverride, staggerDelay);
    }

    /// <summary>
    /// Makes a random subset of puppets cheer (great for partial crowd reactions).
    /// </summary>
    public void CheerRandomSubset(int count, float durationOverride = -1f)
    {
        if (crowdPuppets.Count == 0 || count <= 0) return;

        List<CrowdPuppetEntry> pool = new List<CrowdPuppetEntry>(crowdPuppets);
        List<CrowdPuppetEntry> chosen = new List<CrowdPuppetEntry>();

        int take = Mathf.Min(count, pool.Count);
        for (int i = 0; i < take; i++)
        {
            int idx = UnityEngine.Random.Range(0, pool.Count);
            chosen.Add(pool[idx]);
            pool.RemoveAt(idx);
        }

        StartCheerForList(chosen, durationOverride, staggerDelay);
    }

    /// <summary>
    /// Makes a single puppet cheer by list index.
    /// </summary>
    public void CheerPuppet(int index, float durationOverride = -1f)
    {
        if (index < 0 || index >= crowdPuppets.Count) return;
        BeginPuppetCheer(crowdPuppets[index], durationOverride);
    }

    /// <summary>
    /// Makes a single puppet cheer by its Inspector name.
    /// </summary>
    public void CheerPuppetByName(string puppetName, float durationOverride = -1f)
    {
        CrowdPuppetEntry puppet = crowdPuppets.Find(p => p != null && string.Equals(p.puppetName, puppetName, StringComparison.OrdinalIgnoreCase));
        if (puppet != null)
            BeginPuppetCheer(puppet, durationOverride);
    }

    /// <summary>
    /// Returns all crowd puppets to their idle sitting state.
    /// </summary>
    public void SitIdleAll()
    {
        if (_staggerRoutine != null)
        {
            StopCoroutine(_staggerRoutine);
            _staggerRoutine = null;
        }

        foreach (var puppet in crowdPuppets)
        {
            if (puppet == null) continue;
            puppet.state = CrowdPuppetState.Idle;
            puppet.remainingCheerTimer = 0f;
        }
    }

    /// <summary>
    /// Returns a single puppet to its idle sitting state by index.
    /// </summary>
    public void SitIdlePuppet(int index)
    {
        if (index < 0 || index >= crowdPuppets.Count) return;
        crowdPuppets[index].state = CrowdPuppetState.Idle;
        crowdPuppets[index].remainingCheerTimer = 0f;
    }

    /// <summary>
    /// Returns a single puppet to its idle sitting state by name.
    /// </summary>
    public void SitIdlePuppetByName(string puppetName)
    {
        CrowdPuppetEntry puppet = crowdPuppets.Find(p => p != null && string.Equals(p.puppetName, puppetName, StringComparison.OrdinalIgnoreCase));
        if (puppet != null)
        {
            puppet.state = CrowdPuppetState.Idle;
            puppet.remainingCheerTimer = 0f;
        }
    }

    private void StartCheerForList(List<CrowdPuppetEntry> targets, float durationOverride, float delayBetween)
    {
        if (_staggerRoutine != null)
        {
            StopCoroutine(_staggerRoutine);
            _staggerRoutine = null;
        }

        if (delayBetween <= 0f)
        {
            foreach (var p in targets)
                BeginPuppetCheer(p, durationOverride);
        }
        else
        {
            _staggerRoutine = StartCoroutine(StaggerCheerRoutine(targets, durationOverride, delayBetween));
        }
    }

    private IEnumerator StaggerCheerRoutine(List<CrowdPuppetEntry> targets, float durationOverride, float delayBetween)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            BeginPuppetCheer(targets[i], durationOverride);
            if (i < targets.Count - 1)
                yield return new WaitForSeconds(delayBetween);
        }
        _staggerRoutine = null;
    }

    public void BeginPuppetCheer(CrowdPuppetEntry puppet, float durationOverride = -1f)
    {
        if (puppet == null) return;
        if (!puppet.hasCapturedRest) CapturePuppetRestPose(puppet);

        HappyCrowdStyle style = PickStyleForPuppet(puppet, out int chosenIndex);
        puppet.activeStyleIndex = chosenIndex;

        float variation = style != null ? style.perPuppetVariation : 0.2f;
        puppet.personalSpeedScale = UnityEngine.Random.Range(1f - variation, 1f + variation);
        puppet.personalAmpScale = UnityEngine.Random.Range(1f - variation * 0.8f, 1f + variation * 0.8f);

        // Random starting phase so neighboring puppets don't wiggle in sync
        puppet.phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        puppet.flutterPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        puppet.punchTimer = 0f;

        float dur = durationOverride >= 0f ? durationOverride : (puppet.cheerDuration > 0f ? puppet.cheerDuration : defaultCheerDuration);
        puppet.remainingCheerTimer = dur;
        puppet.state = CrowdPuppetState.Cheering;
    }

    private HappyCrowdStyle PickStyleForPuppet(CrowdPuppetEntry puppet, out int styleIndex)
    {
        styleIndex = 0;
        if (happyCrowdStyles == null || happyCrowdStyles.Count == 0)
            return null;

        if (puppet.allowedStyleIndices != null && puppet.allowedStyleIndices.Count > 0)
        {
            List<int> valid = puppet.allowedStyleIndices.FindAll(idx => idx >= 0 && idx < happyCrowdStyles.Count);
            if (valid.Count > 0)
            {
                styleIndex = valid[UnityEngine.Random.Range(0, valid.Count)];
                return happyCrowdStyles[styleIndex];
            }
        }

        // Avoid picking the exact same style twice in a row when multiple styles exist
        int nextIndex = UnityEngine.Random.Range(0, happyCrowdStyles.Count);
        if (happyCrowdStyles.Count > 1 && nextIndex == puppet.activeStyleIndex)
            nextIndex = (nextIndex + 1) % happyCrowdStyles.Count;

        styleIndex = nextIndex;
        return happyCrowdStyles[styleIndex];
    }

    private void AssignRandomStyles(bool avoidImmediateRepeat)
    {
        if (happyCrowdStyles == null || happyCrowdStyles.Count == 0) return;
        for (int i = 0; i < crowdPuppets.Count; i++)
        {
            if (crowdPuppets[i] == null) continue;
            crowdPuppets[i].activeStyleIndex = i % happyCrowdStyles.Count;
        }
    }

    public void StepAllPuppets(float dt, bool allowAutoStopTimer)
    {
        if (dt <= 0f) return;

        for (int i = 0; i < crowdPuppets.Count; i++)
        {
            CrowdPuppetEntry puppet = crowdPuppets[i];
            if (puppet == null) continue;

            Transform target = GetVisualTransform(puppet);
            if (target == null) continue;
            if (!puppet.hasCapturedRest) CapturePuppetRestPose(puppet);

            if (puppet.state == CrowdPuppetState.Cheering)
            {
                if (allowAutoStopTimer && puppet.remainingCheerTimer > 0f)
                {
                    puppet.remainingCheerTimer -= dt;
                    if (puppet.remainingCheerTimer <= 0f)
                    {
                        puppet.remainingCheerTimer = 0f;
                        puppet.state = CrowdPuppetState.Idle;
                    }
                }
            }

            if (puppet.state == CrowdPuppetState.Cheering)
            {
                HappyCrowdStyle style = GetStyleSafe(puppet.activeStyleIndex);
                if (style == null) continue;

                puppet.phase += dt * style.wiggleSpeed * puppet.personalSpeedScale;
                puppet.flutterPhase += dt * style.extraFlutterFrequency * puppet.personalSpeedScale;
                puppet.punchTimer += dt * 11f;

                ApplyHappyPose(puppet, style, target, blend: Mathf.Min(1f, dt * 24f));
            }
            else
            {
                HappyCrowdStyle style = GetStyleSafe(puppet.activeStyleIndex);
                if (style == null) continue;

                puppet.phase += dt * (style.wiggleSpeed / 5) * (puppet.personalSpeedScale / 5);
                puppet.flutterPhase += dt * (style.extraFlutterFrequency / 5) * (puppet.personalSpeedScale / 5);
                puppet.punchTimer += dt * 22f;

                ApplyHappyPose(puppet, style, target, blend: Mathf.Min(1f, dt * 12f));
                /*puppet.phase = 0f;
                puppet.flutterPhase = 0f;
                puppet.punchTimer = 0f;

                float settleBlend = Mathf.Min(1f, dt * idleSettleSpeed);
                target.localPosition = Vector3.Lerp(target.localPosition, puppet.restLocalPos, settleBlend);
                target.localRotation = Quaternion.Slerp(target.localRotation, puppet.restLocalRot, settleBlend);
                target.localScale = Vector3.Lerp(target.localScale, puppet.restLocalScale, settleBlend);*/
            }
        }
    }

    public void ApplyHappyPose(CrowdPuppetEntry puppet, HappyCrowdStyle style, Transform target, float blend = 1f)
    {
        if (puppet == null || style == null || target == null) return;
        if (!puppet.hasCapturedRest) CapturePuppetRestPose(puppet);

        float wave = Mathf.Sin(puppet.phase);
        float hopWave = Mathf.Abs(Mathf.Sin(puppet.phase));
        float flutterWave = Mathf.Sin(puppet.flutterPhase);
        float punch = Mathf.Exp(-puppet.punchTimer * 0.65f) * Mathf.Sin(puppet.punchTimer * 2.2f) * style.scalePunch;

        float amp = puppet.personalAmpScale;
        Vector3 posDelta =
            (Vector3.Scale(style.positionAxis, new Vector3(wave * style.hopHeight * 0.5f, hopWave * style.hopHeight, 0f))) * amp;

        Vector3 rotEuler =
            (style.rotationAxis * (wave * style.tiltAngle * amp)) +
            new Vector3(0f, 0f, flutterWave * style.extraPaperFlutterAngle * amp);

        Vector3 targetPos = puppet.restLocalPos + posDelta;
        Quaternion targetRot = puppet.restLocalRot * Quaternion.Euler(rotEuler);
        Vector3 targetScale = puppet.restLocalScale * (1f + punch);

        if (blend >= 1f)
        {
            target.localPosition = targetPos;
            target.localRotation = targetRot;
            target.localScale = targetScale;
        }
        else
        {
            target.localPosition = Vector3.Lerp(target.localPosition, targetPos, blend);
            target.localRotation = Quaternion.Slerp(target.localRotation, targetRot, blend);
            target.localScale = Vector3.Lerp(target.localScale, targetScale, blend);
        }
    }

    private HappyCrowdStyle GetStyleSafe(int index)
    {
        if (happyCrowdStyles == null || happyCrowdStyles.Count == 0) return null;
        int clamped = Mathf.Clamp(index, 0, happyCrowdStyles.Count - 1);
        return happyCrowdStyles[clamped];
    }

    public Transform GetVisualTransform(CrowdPuppetEntry puppet)
    {
        if (puppet == null) return null;
        return puppet.puppetTransform != null ? puppet.puppetTransform : transform;
    }
}