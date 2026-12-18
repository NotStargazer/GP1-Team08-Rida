using System.Collections;
using UnityEngine;

public enum CommentatorEmotion
{
    NeutralTalk,
    NeutralSpeak,
    BeginningOfGame,
    EndOfGame,
    GoalCelebration,
    OhNoLost,
    ThatsCrazy,
    CloseCall,
    HypedIntro,
    AngryRef
}

public class CommVisual : MonoBehaviour
{
    [SerializeField] PaperPuppetCommentator commentatorErik;
    [SerializeField] PaperPuppetCommentator commentatorCrazy;

    float timeToNextBanter;
    int numberOfBanters;

    private void Start()
    {
        timeToNextBanter = 15f;
        numberOfBanters = 0;
    }

    private void Update()
    {
        timeToNextBanter -= Time.deltaTime;
        if (timeToNextBanter <= 0)
        {
            StartCoroutine(playBanter(numberOfBanters % 2 == 0, CommentatorEmotion.NeutralSpeak, 4f));
            timeToNextBanter = 30f;
            numberOfBanters++;
        }
    }

    IEnumerator playBanter(bool ErikStarting, CommentatorEmotion emotion, float cooldown)
    {
        if (ErikStarting)
        {
            StartCoroutine(movePuppet(commentatorErik, emotion, 4f));
            AudioManager.PlaySound(SoundEffectKey.CommentatorSane);
            yield return new WaitForSeconds(cooldown);
            StartCoroutine(movePuppet(commentatorCrazy, emotion, 4f));
            AudioManager.PlaySound(SoundEffectKey.CommentatorGibberish);
        }
        else
        {
            StartCoroutine(movePuppet(commentatorCrazy, emotion, 4f));
            yield return AudioManager.PlaySound(SoundEffectKey.CommentatorGibberish);
            yield return new WaitForSeconds(cooldown);
            StartCoroutine(movePuppet(commentatorErik, emotion, 2f));
            yield return AudioManager.PlaySound(SoundEffectKey.CommentatorSaneEnd);
        }
    }

    public void MovePuppet(int commentator, CommentatorEmotion emotion, float duration, SoundEffectKey soundType)
    {
        StopAllCoroutines();
        StopMovingPuppets();
        if (commentator == 1)
        {
            AudioManager.PlaySound(soundType);
            StartCoroutine(movePuppet(commentatorErik, emotion, duration));
        }
        else
        {
            AudioManager.PlaySound(SoundEffectKey.CommentatorGibberish);
            StartCoroutine(movePuppet(commentatorCrazy, emotion, duration));
        }
        if (timeToNextBanter <= 5f)
        {
            timeToNextBanter = 15f;
        }
    }

    public void StopMovingPuppets()
    {
        commentatorErik.StopTalking();
        commentatorCrazy.StopTalking();
    }


    IEnumerator movePuppet(PaperPuppetCommentator commentator, CommentatorEmotion emotion, float duration)
    {
        commentator.TriggerEmotion(emotion);
        yield return new WaitForSeconds(duration);
        commentator.StopTalking();
    }
}
