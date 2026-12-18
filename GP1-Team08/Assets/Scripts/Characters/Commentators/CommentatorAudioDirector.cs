using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CommentatorSlot
{
    CommentatorA,
    CommentatorB
}

[Serializable]
public class EventSoundPool
{
    public CommentatorEmotion emotion = CommentatorEmotion.GoalCelebration;
    [Tooltip("Add multiple clips for variety; one is chosen at random.")]
    public List<AudioClip> clips = new List<AudioClip>();
    [Range(0f, 1f)] public float volume = 1f;
    [Range(0.8f, 1.3f)] public float pitch = 1f;
}

[Serializable]
public class CommentatorProfile
{
    public string commentatorName = "Commentator A";
    public PaperPuppetCommentator puppetCommentator;
    public AudioSource audioSource;

    [Header("Match Event Sounds")]
    public List<EventSoundPool> eventSounds = new List<EventSoundPool>();

    public EventSoundPool GetPool(CommentatorEmotion emotion)
    {
        return eventSounds.Find(p => p.emotion == emotion);
    }
}

[Serializable]
public class BanterExchange
{
    public string exchangeName = "Banter 01";

    [Header("1. Starter Line")]
    public CommentatorSlot starter = CommentatorSlot.CommentatorA;
    public AudioClip starterClip;
    public CommentatorEmotion starterEmotion = CommentatorEmotion.NeutralTalk;

    [Header("2. Co-Commentator Reaction")]
    [Range(0f, 1.5f)] public float responseDelay = 0.25f;
    public AudioClip responseClip;
    public CommentatorEmotion responseEmotion = CommentatorEmotion.NeutralTalk;
}

public class CommentatorAudioDirector : MonoBehaviour
{
    [Header("Commentator Profiles")]
    public CommentatorProfile commentatorA = new CommentatorProfile { commentatorName = "Commentator A" };
    public CommentatorProfile commentatorB = new CommentatorProfile { commentatorName = "Commentator B" };

    [Header("Event Co-Commentator Follow-Up")]
    [Tooltip("When a match event fires (like Goal!), should the second commentator also react right after?")]
    public bool secondCommentatorReactsToEvents = true;
    [Range(0f, 1f)] public float eventFollowUpDelay = 0.2f;

    [Header("Random Banter (Two-Way Conversation)")]
    public bool enableRandomBanter = true;
    [Range(0f, 1f)] public float banterChance = 0.65f;
    [Min(1f)] public float minBanterInterval = 5f;
    [Min(1f)] public float maxBanterInterval = 12f;
    public List<BanterExchange> banterExchanges = new List<BanterExchange>();

    [Header("Live State (Inspectable)")]
    [SerializeField] private bool _isDialogueActive;
    public float nextBanterCountdown;

    private Coroutine _activeSequence;

    void Start()
    {
        ScheduleNextBanter();
    }

    void Update()
    {
        if (!_isDialogueActive && enableRandomBanter && banterExchanges.Count > 0)
        {
            nextBanterCountdown -= Time.deltaTime;
            if (nextBanterCountdown <= 0f)
            {
                ScheduleNextBanter();
                if (UnityEngine.Random.value <= banterChance)
                {
                    TriggerRandomBanter();
                }
            }
        }
    }

    public void ScheduleNextBanter()
    {
        float min = Mathf.Min(minBanterInterval, maxBanterInterval);
        float max = Mathf.Max(minBanterInterval, maxBanterInterval);
        nextBanterCountdown = UnityEngine.Random.Range(min, max);
    }

    /// <summary>
    /// Call from match events (Goal, Start, End, Lost, Crazy). Interrupts idle banter immediately.
    /// </summary>
    public void TriggerMatchEvent(CommentatorEmotion emotion)
    {
        StopCurrentDialogue();
        ScheduleNextBanter();
        _activeSequence = StartCoroutine(PlayMatchEventRoutine(emotion));
    }

    public void TriggerRandomBanter()
    {
        if (banterExchanges.Count == 0) return;
        BanterExchange exchange = banterExchanges[UnityEngine.Random.Range(0, banterExchanges.Count)];
        PlayBanterExchange(exchange);
    }

    public void PlayBanterExchange(BanterExchange exchange)
    {
        StopCurrentDialogue();
        _activeSequence = StartCoroutine(PlayBanterRoutine(exchange));
    }

    private IEnumerator PlayMatchEventRoutine(CommentatorEmotion emotion)
    {
        _isDialogueActive = true;

        bool aFirst = UnityEngine.Random.value > 0.5f;
        CommentatorProfile first = aFirst ? commentatorA : commentatorB;
        CommentatorProfile second = aFirst ? commentatorB : commentatorA;

        yield return PlaySingleEventLine(first, emotion);

        if (secondCommentatorReactsToEvents)
        {
            yield return new WaitForSeconds(eventFollowUpDelay);
            yield return PlaySingleEventLine(second, emotion);
        }

        _isDialogueActive = false;
        _activeSequence = null;
    }

    private IEnumerator PlayBanterRoutine(BanterExchange exchange)
    {
        _isDialogueActive = true;

        CommentatorProfile speaker1 = exchange.starter == CommentatorSlot.CommentatorA ? commentatorA : commentatorB;
        CommentatorProfile speaker2 = exchange.starter == CommentatorSlot.CommentatorA ? commentatorB : commentatorA;

        if (exchange.starterClip != null)
        {
            yield return PlayClipOnCommentator(speaker1, exchange.starterClip, exchange.starterEmotion, 1f, 1f);
        }

        if (exchange.responseClip != null)
        {
            yield return new WaitForSeconds(exchange.responseDelay);
            yield return PlayClipOnCommentator(speaker2, exchange.responseClip, exchange.responseEmotion, 1f, 1f);
        }

        _isDialogueActive = false;
        _activeSequence = null;
    }

    private IEnumerator PlaySingleEventLine(CommentatorProfile profile, CommentatorEmotion emotion)
    {
        EventSoundPool pool = profile.GetPool(emotion);
        AudioClip chosenClip = null;
        float volume = 1f;
        float pitch = 1f;

        if (pool != null && pool.clips.Count > 0)
        {
            chosenClip = pool.clips[UnityEngine.Random.Range(0, pool.clips.Count)];
            volume = pool.volume;
            pitch = pool.pitch;
        }

        yield return PlayClipOnCommentator(profile, chosenClip, emotion, volume, pitch);
    }

    private IEnumerator PlayClipOnCommentator(CommentatorProfile profile, AudioClip clip, CommentatorEmotion emotion, float volume, float pitch)
    {
        if (profile == null) yield break;

        if (clip != null && profile.audioSource != null)
        {
            profile.audioSource.Stop();
            profile.audioSource.clip = clip;
            profile.audioSource.volume = volume;
            profile.audioSource.pitch = pitch;
            profile.audioSource.Play();

            if (profile.puppetCommentator != null)
                profile.puppetCommentator.TriggerEmotion(emotion);

            while (profile.audioSource.isPlaying)
                yield return null;
        }
        else
        {
            if (profile.puppetCommentator != null)
                profile.puppetCommentator.TriggerEmotion(emotion);

            yield return new WaitForSeconds(1.5f);
        }

        if (profile.puppetCommentator != null)
            profile.puppetCommentator.StopTalking();
    }

    public void StopCurrentDialogue()
    {
        if (_activeSequence != null)
        {
            StopCoroutine(_activeSequence);
            _activeSequence = null;
        }

        if (commentatorA.audioSource != null) commentatorA.audioSource.Stop();
        if (commentatorB.audioSource != null) commentatorB.audioSource.Stop();

        if (commentatorA.puppetCommentator != null) commentatorA.puppetCommentator.StopTalking();
        if (commentatorB.puppetCommentator != null) commentatorB.puppetCommentator.StopTalking();

        _isDialogueActive = false;
    }
}