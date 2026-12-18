using System;
using System.Collections.Generic;
using UnityEngine;



[Serializable]
public class EmotionPreset
{
    public string label = "Goal!";
    public CommentatorEmotion emotion = CommentatorEmotion.GoalCelebration;

    [Header("Puppet Body Wiggle")]
    [Range(1f, 35f)] public float bodyWiggleSpeed = 16f;
    [Range(0f, 45f)] public float bodyTiltAngle = 10f;
    [Range(0f, 0.2f)] public float bodyBounceHeight = 0.03f;
    [Tooltip("Extra scale punch when the emotion first fires.")]
    [Range(0f, 0.3f)] public float popScalePunch = 0.08f;

    [Header("Moustache Multiplier")]
    [Tooltip("1 = normal moustache wiggle, 1.5 = frantic excited moustache, 0.5 = sad slow moustache.")]
    [Range(0.2f, 2.5f)] public float moustacheIntensity = 1.2f;
}

public class PaperPuppetCommentator : MonoBehaviour
{
    [Header("Puppet Visual")]
    [Tooltip("Drag the main character Quad here so the puppet body animates.")]
    public Transform puppetVisual;

    [Header("Early Stage Play Mode Demo")]
    [Tooltip("When true, starts in NeutralTalk on Play so commentators simulate a conversation.")]
    public bool startInNeutralTalkOnPlay = true;

    [Header("Neutral Talk Conversation Cadence")]
    [Tooltip("Delay in seconds before starting NeutralTalk (offset this between two commentators to stagger turns).")]
    [Min(0f)] public float neutralStartDelay = 0f;

    [Tooltip("Min/Max duration (seconds) of each moving/talking burst during NeutralTalk.")]
    public Vector2 neutralTalkDuration = new Vector2(1.2f, 2.4f);

    [Tooltip("Min/Max duration (seconds) of each pause/listening beat during NeutralTalk.")]
    public Vector2 neutralPauseDuration = new Vector2(0.8f, 1.8f);

    [Header("Commentator Emotion Presets")]
    public List<EmotionPreset> emotionPresets = new List<EmotionPreset>
    {
        new EmotionPreset { label = "Neutral Talk", emotion = CommentatorEmotion.NeutralTalk, bodyWiggleSpeed = 10f, bodyTiltAngle = 4f, bodyBounceHeight = 0.01f, popScalePunch = 0.02f, moustacheIntensity = 1.0f },
        new EmotionPreset { label = "Neutral Actually Talking", emotion = CommentatorEmotion.NeutralSpeak, bodyWiggleSpeed = 10f, bodyTiltAngle = 4f, bodyBounceHeight = 0.01f, popScalePunch = 0.02f, moustacheIntensity = 1.0f },
        new EmotionPreset { label = "Beginning of Game!", emotion = CommentatorEmotion.BeginningOfGame, bodyWiggleSpeed = 18f, bodyTiltAngle = 10f, bodyBounceHeight = 0.03f, popScalePunch = 0.10f, moustacheIntensity = 1.3f },
        new EmotionPreset { label = "End of Game!", emotion = CommentatorEmotion.EndOfGame, bodyWiggleSpeed = 16f, bodyTiltAngle = 11f, bodyBounceHeight = 0.025f, popScalePunch = 0.09f, moustacheIntensity = 1.25f },
        new EmotionPreset { label = "WAW GOAL!", emotion = CommentatorEmotion.GoalCelebration, bodyWiggleSpeed = 24f, bodyTiltAngle = 16f, bodyBounceHeight = 0.05f, popScalePunch = 0.14f, moustacheIntensity = 1.6f },
        new EmotionPreset { label = "Oh No They Lost...", emotion = CommentatorEmotion.OhNoLost, bodyWiggleSpeed = 5f, bodyTiltAngle = 8f, bodyBounceHeight = 0.005f, popScalePunch = 0.0f, moustacheIntensity = 0.5f },
        new EmotionPreset { label = "Oh That's Crazy!", emotion = CommentatorEmotion.ThatsCrazy, bodyWiggleSpeed = 20f, bodyTiltAngle = 14f, bodyBounceHeight = 0.035f, popScalePunch = 0.12f, moustacheIntensity = 1.4f },
        new EmotionPreset { label = "Ooh Close Call!", emotion = CommentatorEmotion.CloseCall, bodyWiggleSpeed = 18f, bodyTiltAngle = 11f, bodyBounceHeight = 0.025f, popScalePunch = 0.08f, moustacheIntensity = 1.25f },
        new EmotionPreset { label = "Hyped Intro!", emotion = CommentatorEmotion.HypedIntro, bodyWiggleSpeed = 17f, bodyTiltAngle = 9f, bodyBounceHeight = 0.03f, popScalePunch = 0.10f, moustacheIntensity = 1.3f },
        new EmotionPreset { label = "What Was That Ref?!", emotion = CommentatorEmotion.AngryRef, bodyWiggleSpeed = 26f, bodyTiltAngle = 15f, bodyBounceHeight = 0.02f, popScalePunch = 0.11f, moustacheIntensity = 1.5f }
    };

    [Header("Live State (Read-Only)")]
    [SerializeField] private bool _isTalking;
    [SerializeField] private bool _isNeutralSpeaking;
    [SerializeField] private CommentatorEmotion _currentEmotion;

    public bool IsTalking => _isTalking && _isNeutralSpeaking;
    public bool IsNeutralSpeaking => _isNeutralSpeaking;
    public CommentatorEmotion CurrentEmotion => _currentEmotion;
    public AudioSource VoiceSource { get; private set; }
    public float CurrentMoustacheMultiplier => _activePreset != null ? _activePreset.moustacheIntensity : 1f;

    private EmotionPreset _activePreset;
    private Vector3 _restLocalPos;
    private Quaternion _restLocalRot;
    private Vector3 _restLocalScale;
    private float _wiggleTimer;
    private float _punchTimer;

    private float _neutralDelayTimer;
    private float _neutralPhaseTimer;
    private bool _neutralHasStarted;

    void Awake()
    {
        if (puppetVisual == null)
            puppetVisual = transform;

        CaptureRestPose();
    }

    void Start()
    {
        if (startInNeutralTalkOnPlay)
        {
            EnterNeutralTalkDemo();
        }
    }

    public void EnterNeutralTalkDemo()
    {
        EmotionPreset neutral = emotionPresets != null
            ? emotionPresets.Find(p => p != null && p.emotion == CommentatorEmotion.NeutralTalk)
            : null;

        if (neutral == null && emotionPresets != null && emotionPresets.Count > 0)
            neutral = emotionPresets[0];

        if (neutral != null)
        {
            PlayPreset(neutral);
        }
        else
        {
            _currentEmotion = CommentatorEmotion.NeutralTalk;
            ResetNeutralConversationState(useStartDelay: true);
            _isTalking = true;
        }
    }

    public void CaptureRestPose()
    {
        if (puppetVisual == null) return;
        _restLocalPos = puppetVisual.localPosition;
        _restLocalRot = puppetVisual.localRotation;
        _restLocalScale = puppetVisual.localScale;
    }

    private void ResetNeutralConversationState(bool useStartDelay)
    {
        float delay = useStartDelay ? Mathf.Max(0f, neutralStartDelay) : 0f;
        _neutralDelayTimer = delay;
        _neutralHasStarted = delay <= 0f;

        if (_neutralHasStarted)
        {
            _isNeutralSpeaking = true;
            _neutralPhaseTimer = GetRandomDuration(neutralTalkDuration, 1.5f);
            _punchTimer = 0f;
        }
        else
        {
            _isNeutralSpeaking = false;
            _neutralPhaseTimer = 0f;
        }
    }

    private void StepNeutralConversation(float dt)
    {
        if (!_neutralHasStarted)
        {
            _neutralDelayTimer -= dt;
            if (_neutralDelayTimer > 0f)
            {
                _isNeutralSpeaking = false;
                return;
            }

            _neutralHasStarted = true;
            _isNeutralSpeaking = true;
            _neutralPhaseTimer = GetRandomDuration(neutralTalkDuration, 1.5f);
            _punchTimer = 0f;
            return;
        }

        _neutralPhaseTimer -= dt;
        if (_neutralPhaseTimer <= 0f)
        {
            _isNeutralSpeaking = !_isNeutralSpeaking;
            if (_isNeutralSpeaking)
            {
                _neutralPhaseTimer = GetRandomDuration(neutralTalkDuration, 1.5f);
                _punchTimer = 0f;
            }
            else
            {
                _neutralPhaseTimer = GetRandomDuration(neutralPauseDuration, 1.2f);
            }
        }
    }

    private float GetRandomDuration(Vector2 range, float fallback)
    {
        float min = Mathf.Max(0.05f, Mathf.Min(range.x, range.y));
        float max = Mathf.Max(min, Mathf.Max(range.x, range.y));
        if (max <= 0.05f) return fallback;
        return UnityEngine.Random.Range(min, max);
    }

    void Update()
    {
        if (_isTalking)
        {
            if (_activePreset == null && emotionPresets != null && emotionPresets.Count > 0)
            {
                _activePreset = emotionPresets.Find(p => p != null && p.emotion == CommentatorEmotion.NeutralTalk) ?? emotionPresets[0];
                _currentEmotion = _activePreset.emotion;
                if (_currentEmotion == CommentatorEmotion.NeutralTalk)
                    ResetNeutralConversationState(useStartDelay: true);
            }

            if (_activePreset != null && puppetVisual != null)
            {
                bool isNeutralMode = _currentEmotion == CommentatorEmotion.NeutralTalk;
                if (isNeutralMode)
                {
                    StepNeutralConversation(Time.deltaTime);
                }
                else
                {
                    _isNeutralSpeaking = true;
                }

                if (_isNeutralSpeaking)
                {
                    _wiggleTimer += Time.deltaTime * _activePreset.bodyWiggleSpeed;
                    _punchTimer += Time.deltaTime * 10f;

                    ApplyBodyPose(_activePreset, _wiggleTimer, _punchTimer, Time.deltaTime * 20f);
                    return;
                }
            }
        }
        else
        {
            _isNeutralSpeaking = false;
        }

        SettleToRestPose(Time.deltaTime);
    }

    private void SettleToRestPose(float dt)
    {
        _wiggleTimer = 0f;
        if (puppetVisual != null)
        {
            puppetVisual.localPosition = Vector3.Lerp(puppetVisual.localPosition, _restLocalPos, dt * 12f);
            puppetVisual.localRotation = Quaternion.Slerp(puppetVisual.localRotation, _restLocalRot, dt * 12f);
            puppetVisual.localScale = Vector3.Lerp(puppetVisual.localScale, _restLocalScale, dt * 12f);
        }
    }

    public void ApplyBodyPose(EmotionPreset preset, float phase, float punchPhase, float blend = 1f)
    {
        if (puppetVisual == null || preset == null) return;

        float zTilt = Mathf.Sin(phase) * preset.bodyTiltAngle;
        float yHop = Mathf.Abs(Mathf.Sin(phase)) * preset.bodyBounceHeight;

        float punch = Mathf.Exp(-punchPhase * 0.6f) * Mathf.Sin(punchPhase * 2f) * preset.popScalePunch;

        Vector3 targetPos = _restLocalPos + new Vector3(0f, yHop, 0f);
        Quaternion targetRot = _restLocalRot * Quaternion.Euler(0f, 0f, zTilt);
        Vector3 targetScale = _restLocalScale * (1f + punch);

        if (blend >= 1f)
        {
            puppetVisual.localPosition = targetPos;
            puppetVisual.localRotation = targetRot;
            puppetVisual.localScale = targetScale;
        }
        else
        {
            puppetVisual.localPosition = Vector3.Lerp(puppetVisual.localPosition, targetPos, blend);
            puppetVisual.localRotation = Quaternion.Slerp(puppetVisual.localRotation, targetRot, blend);
            puppetVisual.localScale = Vector3.Lerp(puppetVisual.localScale, targetScale, blend);
        }
    }

    public void ResetToRestPose()
    {
        if (puppetVisual == null) return;
        _wiggleTimer = 0f;
        puppetVisual.localPosition = _restLocalPos;
        puppetVisual.localRotation = _restLocalRot;
        puppetVisual.localScale = _restLocalScale;
    }

    public void TriggerEmotion(CommentatorEmotion emotion, AudioSource activeAudioSource = null)
    {
        EmotionPreset preset = emotionPresets.Find(p => p.emotion == emotion);
        if (preset == null)
        {
            Debug.LogWarning($"{name}: No EmotionPreset found for {emotion}.", this);
            return;
        }

        PlayPreset(preset, activeAudioSource);
    }

    public void TriggerEmotionByLabel(string label, AudioSource activeAudioSource = null)
    {
        EmotionPreset preset = emotionPresets.Find(p => string.Equals(p.label, label, StringComparison.OrdinalIgnoreCase));
        if (preset != null)
            PlayPreset(preset, activeAudioSource);
    }

    public void PlayPreset(EmotionPreset preset, AudioSource activeAudioSource = null)
    {
        _activePreset = preset;
        _currentEmotion = preset.emotion;
        VoiceSource = activeAudioSource;
        _wiggleTimer = 0f;
        _punchTimer = 0f;
        _isTalking = true;

        if (_currentEmotion == CommentatorEmotion.NeutralTalk)
        {
            ResetNeutralConversationState(useStartDelay: true);
        }
        else
        {
            _neutralHasStarted = true;
            _neutralDelayTimer = 0f;
            _isNeutralSpeaking = true;
        }
    }

    public void StopTalking()
    {
        _isTalking = false;
        _isNeutralSpeaking = false;
        VoiceSource = null;
    }
}