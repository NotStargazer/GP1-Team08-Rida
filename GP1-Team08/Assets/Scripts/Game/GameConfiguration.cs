using UnityEngine;

namespace Game
{
    public enum GoalSwitchRule
    {
        BothPlayers,
        OneAtATime,
        BothSynced,
    }
    
    [CreateAssetMenu(fileName = "Game Configuration", menuName = "Game Configuration")]
    public class GameConfiguration : ScriptableObject
    {
        [field: SerializeField] public int BaseGoalSwitchCount { get; private set; }
        [field: SerializeField] public int GoalSwitchIncrement { get; private set; }
        [field: SerializeField] public int BallSpeedEase { get; private set; }
        [field: SerializeField] public int GameWinScore { get; private set; }
        [field: SerializeField] public GoalSwitchRule SwitchRule { get; private set; }
    }
}