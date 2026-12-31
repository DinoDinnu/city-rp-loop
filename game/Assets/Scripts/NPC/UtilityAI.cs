using System;
using System.Collections.Generic;
using UnityEngine;
using MobileRP.City;
using MobileRP.NPC;

namespace MobileRP.NPC
{
    /// <summary>
    /// Utility AI: scores possible actions based on NPC needs, personality, and context.
    /// Returns the highest-scoring action each decision tick.
    /// </summary>
    public sealed class UtilityAI
    {
        private readonly NPCData _data;
        private readonly NPCActions _actions;
        private readonly List<UtilityOption> _options = new List<UtilityOption>();

        public UtilityAI(NPCData data, NPCActions actions)
        {
            _data = data;
            _actions = actions;
            BuildOptions();
        }

        private void BuildOptions()
        {
            _options.Clear();
            _options.Add(new UtilityOption("Walk", ScoreWalk, _actions.Walk));
            _options.Add(new UtilityOption("Sit", ScoreSit, _actions.Sit));
            _options.Add(new UtilityOption("Work", ScoreWork, _actions.Work));
            _options.Add(new UtilityOption("Shop", ScoreShop, _actions.Shop));
            _options.Add(new UtilityOption("Talk", ScoreTalk, _actions.Talk));
            _options.Add(new UtilityOption("Eat", ScoreEat, _actions.Eat));
            _options.Add(new UtilityOption("Drive", ScoreDrive, _actions.Drive));
            _options.Add(new UtilityOption("Flee", ScoreFlee, _actions.Flee));
            _options.Add(new UtilityOption("CallPolice", ScoreCallPolice, _actions.CallPolice));
            _options.Add(new UtilityOption("Fight", ScoreFight, _actions.Fight));
            _options.Add(new UtilityOption("Complain", ScoreComplain, _actions.Complain));
            _options.Add(new UtilityOption("Laugh", ScoreLaugh, _actions.Laugh));
            _options.Add(new UtilityOption("Gossip", ScoreGossip, _actions.Gossip));
        }

        /// <summary>Selects and executes the best action. Returns true if an action ran.</summary>
        public bool DecideAndAct()
        {
            float bestScore = float.MinValue;
            UtilityOption bestOption = null;

            foreach (var opt in _options)
            {
                float score = opt.Score();
                if (score > bestScore)
                {
                    bestScore = score;
                    bestOption = opt;
                }
            }

            if (bestOption != null && bestScore > 0.1f)
            {
                bestOption.Execute();
                return true;
            }
            return false;
        }

        // Scoring functions (0-1 range, higher = more urgent)
        private float ScoreWalk() => _data.needs.social < 30f ? 0.3f : 0.1f;
        private float ScoreSit() => _data.needs.energy < 40f ? 0.5f : 0.05f;
        private float ScoreWork() => IsWorkTime() ? 0.8f : 0f;
        private float ScoreShop() => _data.needs.hunger < 30f && !IsWorkTime() ? 0.6f : 0.1f;
        private float ScoreTalk() => _data.needs.social < 40f && _data.personality.extraversion > 0.5f ? 0.4f : 0.1f;
        private float ScoreEat() => _data.needs.hunger < 25f ? 0.9f : 0f;
        private float ScoreDrive() => _data.job == JobType.TaxiDriver && IsWorkTime() ? 0.7f : 0f;
        private float ScoreFlee() => _data.mood == Mood.Scared ? 0.95f : 0f;
        private float ScoreCallPolice() => _data.mood == Mood.Scared && _data.personality.honesty > 0.6f ? 0.7f : 0f;
        private float ScoreFight() => _data.mood == Mood.Angry && _data.personality.bravery > 0.7f ? 0.6f : 0f;
        private float ScoreComplain() => _data.mood == Mood.Annoyed ? 0.5f : 0f;
        private float ScoreLaugh() => _data.mood == Mood.Happy && _data.personality.extraversion > 0.5f ? 0.3f : 0f;
        private float ScoreGossip() => _data.needs.social < 50f && _data.personality.curiosity > 0.5f ? 0.35f : 0f;

        private bool IsWorkTime()
        {
            float hour = TimeManager.CurrentHour;
            float workStart = _data.job == JobType.TaxiDriver ? 6f : 9f;
            float workEnd = workStart + 8f;
            return hour >= workStart && hour < workEnd;
        }

        private sealed class UtilityOption
        {
            public readonly string Name;
            public readonly Func<float> Score;
            public readonly Action Execute;

            public UtilityOption(string name, Func<float> score, Action execute)
            {
                Name = name;
                Score = score;
                Execute = execute;
            }
        }
    }
}
