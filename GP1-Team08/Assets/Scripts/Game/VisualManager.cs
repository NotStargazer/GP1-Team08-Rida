using System;
using UnityEngine;

public class VisualManager : MonoBehaviour
{
    [SerializeField] PaperConfettiPuff paperConfettiPuff;
    [SerializeField] PaperCrowdPuppetController crowdController;
    [SerializeField] PointTrackerVisual pointTracker;
    [SerializeField] CommVisual commVisual;

    public void StartGame(int gameScore)
    {
        pointTracker.SetTracker(gameScore);
        if (commVisual != null)
        {
            commVisual.MovePuppet(1, CommentatorEmotion.BeginningOfGame, 1.5f, SoundEffectKey.OpeningCountDown);
        }
    }

    public void Goal(int playerScoring, int currentScore)
    {
        paperConfettiPuff.FireConfettiCannon(playerScoring);
        crowdController.CheerAll();
        pointTracker.PointTrackVisual(currentScore);
        if (commVisual != null )
        {
            commVisual.MovePuppet(1, CommentatorEmotion.GoalCelebration, 1.5f,SoundEffectKey.Goal);
        }
    }

    public void Victory()
    {
        paperConfettiPuff.FireConfetti();
        crowdController.CheerAll();
        if (commVisual != null)
        {
            commVisual.MovePuppet(1, CommentatorEmotion.EndOfGame, 3f, SoundEffectKey.CommentatorSaneEnd);
        }
    }
}
