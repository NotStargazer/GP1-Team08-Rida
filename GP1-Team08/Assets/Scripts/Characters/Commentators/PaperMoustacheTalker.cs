using UnityEngine;

public class PaperMoustacheTalker : MonoBehaviour
{
    [Header("Commentator Link")]
    [Tooltip("Auto-finds PaperPuppetCommentator on parent if left empty.")]
    public PaperPuppetCommentator commentator;

    [Header("Moustache Wiggle Settings")]
    [Range(5f, 60f)] public float wiggleSpeed = 28f;
    [Range(0f, 35f)] public float tiltAngle = 12f;
    [Range(0f, 0.1f)] public float bounceHeight = 0.012f;

    [Tooltip("Extra fast cardboard flutter on the moustache tips.")]
    [Range(0f, 15f)] public float flutterAngle = 4f;
    [Range(10f, 80f)] public float flutterSpeed = 45f;

    [Header("Settle Speed")]
    [Range(1f, 30f)] public float settleSpeed = 16f;

    private Vector3 _restLocalPos;
    private Quaternion _restLocalRot;
    private Vector3 _restLocalScale;
    private bool _hasCapturedRest;
    private float _wigglePhase;

    void Awake()
    {
        if (commentator == null)
            commentator = GetComponentInParent<PaperPuppetCommentator>();

        CaptureRestPose();
    }

    public void CaptureRestPose()
    {
        _restLocalPos = transform.localPosition;
        _restLocalRot = transform.localRotation;
        _restLocalScale = transform.localScale;
        _hasCapturedRest = true;
    }

    public void ResetToRestPose()
    {
        if (!_hasCapturedRest) CaptureRestPose();
        _wigglePhase = 0f;
        transform.localPosition = _restLocalPos;
        transform.localRotation = _restLocalRot;
        transform.localScale = _restLocalScale;
    }

    void Update()
    {
        if (!_hasCapturedRest) CaptureRestPose();

        // IsTalking is true ONLY during active talking bursts (and false during NeutralTalk pauses)
        bool shouldMove = commentator != null && commentator.IsTalking;

        if (shouldMove)
        {
            float intensity = commentator.CurrentMoustacheMultiplier;
            _wigglePhase += Time.deltaTime * wiggleSpeed * intensity;
            ApplyWiggleAtTime(_wigglePhase, intensity, Time.deltaTime * 24f);
        }
        else
        {
            _wigglePhase = 0f;
            float blend = Mathf.Min(1f, Time.deltaTime * settleSpeed);
            transform.localPosition = Vector3.Lerp(transform.localPosition, _restLocalPos, blend);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _restLocalRot, blend);
            transform.localScale = Vector3.Lerp(transform.localScale, _restLocalScale, blend);
        }
    }

    public void ApplyWiggleAtTime(float phase, float intensity = 1f, float blend = 1f)
    {
        if (!_hasCapturedRest) CaptureRestPose();

        float wave = Mathf.Sin(phase);
        float hop = Mathf.Abs(Mathf.Sin(phase)) * bounceHeight * intensity;
        float flutter = Mathf.Sin(phase * (flutterSpeed / Mathf.Max(1f, wiggleSpeed))) * flutterAngle * intensity;

        Vector3 targetPos = _restLocalPos + new Vector3(0f, hop, 0f);
        Quaternion targetRot = _restLocalRot * Quaternion.Euler(0f, 0f, (wave * tiltAngle * intensity) + flutter);

        if (blend >= 1f)
        {
            transform.localPosition = targetPos;
            transform.localRotation = targetRot;
        }
        else
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, blend);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, blend);
        }
    }
}