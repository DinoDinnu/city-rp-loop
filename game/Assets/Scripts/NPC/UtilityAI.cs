using System.Collections.Generic;
using UnityEngine;
using MobileRP.City;
using MobileRP.Native;

namespace MobileRP.NPC
{
    /// <summary>
    /// Utility AI: scores possible actions based on NPC needs, personality, and context.
    /// Returns the highest-scoring action each decision tick. Scoring runs through
    /// NativeBridge (optional Rust helper) with an identical pure-C# fallback.
    /// </summary>
    public sealed class UtilityAI
    {
        private readonly NPCData _data;
        private readonly NPCActions _actions;
        private readonly List<UtilityOption> _options = new List<UtilityOption>();
        private readonly float[] _scores = new float[NativeAbi.ActionCount];

        public UtilityAI(NPCData data, NPCActions actions)
        {
            _data = data;
            _actions = actions;
            BuildOptions();
        }

        private void BuildOptions()
        {
            // Order must match NativeAbi action indices (Walk..Gossip).
            _options.Clear();
            _options.Add(new UtilityOption("Walk", _actions.Walk));
            _options.Add(new UtilityOption("Sit", _actions.Sit));
            _options.Add(new UtilityOption("Work", _actions.Work));
            _options.Add(new UtilityOption("Shop", _actions.Shop));
            _options.Add(new UtilityOption("Talk", _actions.Talk));
            _options.Add(new UtilityOption("Eat", _actions.Eat));
            _options.Add(new UtilityOption("Drive", _actions.Drive));
            _options.Add(new UtilityOption("Flee", _actions.Flee));
            _options.Add(new UtilityOption("CallPolice", _actions.CallPolice));
            _options.Add(new UtilityOption("Fight", _actions.Fight));
            _options.Add(new UtilityOption("Complain", _actions.Complain));
            _options.Add(new UtilityOption("Laugh", _actions.Laugh));
            _options.Add(new UtilityOption("Gossip", _actions.Gossip));
        }

        /// <summary>Selects and executes the best action. Returns true if an action ran.</summary>
        public bool DecideAndAct()
        {
            NpcScoreInput input = BuildScoreInput();
            NativeBridge.ScoreNpc(ref input, _scores);

            float bestScore = float.MinValue;
            int bestIndex = -1;
            int count = _options.Count < _scores.Length ? _options.Count : _scores.Length;
            for (int i = 0; i < count; i++)
            {
                float score = _scores[i];
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0 && bestScore > 0.1f)
            {
                _options[bestIndex].Execute();
                return true;
            }
            return false;
        }

        private NpcScoreInput BuildScoreInput()
        {
            return new NpcScoreInput
            {
                hunger = _data.needs.hunger,
                energy = _data.needs.energy,
                social = _data.needs.social,
                extraversion = _data.personality.extraversion,
                honesty = _data.personality.honesty,
                bravery = _data.personality.bravery,
                curiosity = _data.personality.curiosity,
                hour = TimeManager.CurrentHour,
                mood = (int)_data.mood,
                job = (int)_data.job
            };
        }

        private sealed class UtilityOption
        {
            public readonly string Name;
            public readonly System.Action Execute;

            public UtilityOption(string name, System.Action execute)
            {
                Name = name;
                Execute = execute;
            }
        }
    }
}
