using System;
using UI;
using UnityEngine;
using Utility;

namespace Game
{
    public partial class GameState
    {
        private struct StageTracker
        {
            public StageTracker(int[] stages)
            {
                Bag = new BagRandomizer<int>(stages);
                Bag.Shuffle(1);
                LastStage = 0;
            }
            
            public readonly BagRandomizer<int> Bag;
            public int LastStage;
        }
        
        public delegate void SwitchStageEvent(int oldIndex, int nextIndex, bool rightSide);
        public delegate void GoalEvent(int side, int score, bool doRef);
        public delegate void FinishGameEvent(int winnerSide);
        
        private StageTracker _left;
        private StageTracker _right;

        public GameConfiguration Configuration { get; }
        public ObservableValue<int> Side { get; }
        public ObservableValue<int> MostRecentSideHit { get; }
        public ObservableValue<int> Passes { get; }
        public ObservableValue<int> PassesInRound { get; }
        public ObservableValue<int> Score { get; }
        public ObservableValue<int> GoalsScored { get; }
        public SwitchStageEvent OnSwitchStage { get; set; }
        public GoalEvent OnGoal { get; set; }
        public FinishGameEvent OnFinishGame { get; set; }
        public int SimulatedStageIndex
        {
            get
            {
                if (Configuration.SwitchRule == GoalSwitchRule.BothSynced)
                {
                    return _left.LastStage;
                }
                return Side > 0 ? _right.LastStage : _left.LastStage;
            }
        }

        public int LeftStageIndex => _left.LastStage;
        public int RightStageIndex => _right.LastStage;

        private bool _switchRightSideNext;
        private int _goalLimit;

        public GameState(int totalStages, GameConfiguration configuration)
        {
#if UNITY_EDITOR
            Debug = new DebugState();
#endif
            
            Configuration = configuration;
            var stages = new int[totalStages];
            for (var i = 0; i < totalStages; i++)
            {
                stages[i] = i;
            }

            _left = new  StageTracker(stages);
            _right = new StageTracker(stages);
            
            Side = new ObservableValue<int>(0);
            MostRecentSideHit = new ObservableValue<int>(0);
            //Must start at -1 to avoid the start of the game adding one.
            Passes = new ObservableValue<int>(-1);
            PassesInRound = new ObservableValue<int>(-1);
            Score = new ObservableValue<int>(0);
            GoalsScored = new ObservableValue<int>(0);
            _goalLimit = Configuration.BaseGoalSwitchCount;
        }

        public void UpdateGameState(int side)
        {
            if (side == 0 || Side == side)
            {
                return;
            }
            
            Side.Value = side;
            
#if UNITY_EDITOR
            if (Debug.DisablePassUpdates)
            {
                return;
            }
#endif
            
            Passes.Value++;
            PassesInRound.Value++;
        }

        public void OnHit(int side)
        {
            MostRecentSideHit.Value = side;
        }

        public void ScoreGoal()
        {
            Score.Value -= Side;
            GoalsScored.Value++;
            PassesInRound.Value = -1;

            if (Math.Abs(Score) == Configuration.GameWinScore)
            {
                OnFinishGame?.Invoke(Math.Sign(Score));
                return;
            }
            
            if (GoalsScored >= _goalLimit)
            {
                switch (Configuration.SwitchRule)
                {
                    case GoalSwitchRule.BothPlayers:
                    {
                        var oldLeft = _left.LastStage;
                        var oldRight = _right.LastStage;
                        var nextLeft = GrabNext(ref _left);
                        var nextRight = GrabNext(ref _right);
                        OnSwitchStage?.Invoke(oldLeft, nextLeft, false);
                        OnSwitchStage?.Invoke(oldRight, nextRight, true);
                        break;
                    }
                    default:
                    case GoalSwitchRule.OneAtATime:
                    {
                        var old = _switchRightSideNext ? _right.LastStage : _left.LastStage;
                        var next = _switchRightSideNext ? GrabNext(ref _right) : GrabNext(ref _left);
                        OnSwitchStage?.Invoke(old, next, _switchRightSideNext);
                        _switchRightSideNext = !_switchRightSideNext;
                        break;
                    }
                    case GoalSwitchRule.BothSynced:
                    {
                        var old = _left.LastStage;
                        var next = GrabNext(ref _left);
                        OnSwitchStage?.Invoke(old, next, true);
                        OnSwitchStage?.Invoke(old, next, false);
                        break;
                    }
                }

                _goalLimit += Configuration.GoalSwitchIncrement;
                OnGoal?.Invoke(Side, Score, false);
            }
            else
            {
                OnGoal?.Invoke(Side, Score, true);
            }
        }

        private int GrabNext(ref StageTracker tracker)
        {
            //Ensures we can never get the same mode twice.
            if (tracker.Bag.PeekNext() == tracker.LastStage && tracker.Bag.Count <= 2)
            {
                tracker.Bag.SwapEnds();
            }

            tracker.LastStage = tracker.Bag.GrabNext();
            return tracker.LastStage;
        }
    }
}