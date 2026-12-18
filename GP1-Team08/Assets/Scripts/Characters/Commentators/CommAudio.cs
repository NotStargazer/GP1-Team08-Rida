using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;
using System;
using System.Collections;

[Serializable]
public class EventSounds
{
    public CommentatorEmotion emotion;
    public AudioSource source;
}

[Serializable]
public class Commentator
{
    public List<EventSounds> eventSounds;
    public PaperPuppetCommentator commentatorVisual;
    public EventSounds GetSound(CommentatorEmotion emotion)
    {
        return eventSounds.Find(p => p.emotion == emotion);
    }
}

[Serializable]
public class CommentatorConversation
{
    public AudioSource source;

    public bool erikStarting;

    public CommentatorEmotion emotion1;
    public CommentatorEmotion emotion2;
    public AudioClip startingClip;
    [Range(0f, 1.5f)] public float exchangeDelay;
    public AudioClip endingClip;
}

public class CommAudio : MonoBehaviour
{
    [SerializeField] Commentator commentatorErik;
    [SerializeField] Commentator commentatorFabian;

    [SerializeField] List<CommentatorConversation> conversations;

    float timeToNextBanter;

    private void Start()
    {
        timeToNextBanter = 2.5f;
    }
    private void Update()
    {
        timeToNextBanter -= Time.deltaTime;
        if (timeToNextBanter <= 0)
        {
            PlayRandomConversation();
            timeToNextBanter = 30;
        }
    }

    public void PlayAudio(CommentatorEmotion emotion, int commInt)
    {
        Commentator comm = commentatorErik;
        if (commInt > 0)
        {
            comm = commentatorFabian;
        }
        StopAllSound();
        timeToNextBanter = 30;
        EventSounds sound = comm.GetSound(emotion);

        sound.source.Play();
        StartCoroutine(MovePuppet(comm.commentatorVisual, emotion, 1.5f));
    }

    public void PlayRandomConversation()
    {
        if (conversations.Count == 0) 
        { 
            return;
        }
        CommentatorConversation conv = conversations[UnityEngine.Random.Range(0, conversations.Count)];

        if (conv.erikStarting == true)
        {
            StartCoroutine(PlayConversation(conv, commentatorErik, commentatorFabian));
        }
        else
        {
            StartCoroutine(PlayConversation(conv, commentatorFabian, commentatorErik));
        }
    }

    IEnumerator MovePuppet(PaperPuppetCommentator commentator, CommentatorEmotion emotion, float duration)
    {
        commentator.TriggerEmotion(emotion);
        yield return new WaitForSeconds(duration);
        commentator.StopTalking();
    }

    IEnumerator PlayConversation(CommentatorConversation conversation, Commentator starter, Commentator ender)
    {       
        conversation.source.clip = conversation.startingClip;
        conversation.source.Play();
        StartCoroutine(MovePuppet(starter.commentatorVisual, conversation.emotion1, conversation.source.clip.length));
        yield return new WaitForSeconds(conversation.exchangeDelay);
        conversation.source.clip = conversation.endingClip;
        conversation.source.Play();
        StartCoroutine(MovePuppet(ender.commentatorVisual, conversation.emotion2, conversation.source.clip.length));
        yield return new WaitForSeconds(conversation.exchangeDelay);
    }

    public void StopAllSound()
    {
        StopAllCoroutines();
        foreach (var events in commentatorErik.eventSounds)
        {
            events.source.Stop();
        }
        foreach (var events in commentatorFabian.eventSounds)
        {
            events.source.Stop();
        }
    }
}
