using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Run")]
        [SerializeField]
        private DayScenario[] days = Array.Empty<DayScenario>();

        [SerializeField, Min(1)]
        private int failuresToEndDay = 3;

        // Granted on a thumbs-up day (every request met).
        [SerializeField, Min(0)]
        private int statTokensPerSuccess = 3;

        [Header("Agents")]
        [SerializeField]
        private AgentDefinition[] agents = Array.Empty<AgentDefinition>();

        // The GDD has both "spend 1 energy on a win" and "sit out the rest of the day on a win".
        // Off follows the energy rule.
        [SerializeField]
        private bool agentRestsAfterWin;

        [Header("NPCs")]
        [SerializeField]
        private CombatStats defaultNpcStats = new CombatStats(2, 2, 2);

        // How many NPCs spawn on top of the riddle targets.
        [SerializeField, Min(0)]
        private int minExtraNpcs = 3;

        [SerializeField, Min(0)]
        private int maxExtraNpcs = 10;

        [Header("Combat")]
        [SerializeField]
        private CombatSide firstAttacker = CombatSide.Agent;

        [SerializeField, Min(0)]
        private int advantageAttackBonus = 1;

        [SerializeField, Min(0)]
        private int disadvantageAttackPenalty = 1;

        [SerializeField, Min(1)]
        private int maxCombatRounds = 20;

        [Header("Endings")]
        [Tooltip("Total correct blood types across the run needed for the good ending.")]
        [SerializeField, Min(0)]
        private int goodEndingMinScore = 7;

        [Tooltip("At or below this total gives the bad ending. Anything between is neutral.")]
        [SerializeField, Min(0)]
        private int badEndingMaxScore = 2;

        public IReadOnlyList<DayScenario> Days => days;
        public int NumberOfDays => days?.Length ?? 0;
        public int FailuresToEndDay => failuresToEndDay;
        public int StatTokensPerSuccess => statTokensPerSuccess;

        public IReadOnlyList<AgentDefinition> Agents => agents;
        public bool AgentRestsAfterWin => agentRestsAfterWin;

        public CombatStats DefaultNpcStats => defaultNpcStats;
        public int MinExtraNpcs => minExtraNpcs;
        public int MaxExtraNpcs => maxExtraNpcs;

        public CombatSide FirstAttacker => firstAttacker;
        public int AdvantageAttackBonus => advantageAttackBonus;
        public int DisadvantageAttackPenalty => disadvantageAttackPenalty;
        public int MaxCombatRounds => maxCombatRounds;

        public int GoodEndingMinScore => goodEndingMinScore;
        public int BadEndingMaxScore => badEndingMaxScore;

        public int MaxScore =>
            days == null ? 0 : days.Where(d => d != null).Sum(d => d.Requests.Count);

        public AgentDefinition GetAgent(BloodType specialty)
        {
            return agents?.FirstOrDefault(a => a != null && a.Specialty == specialty);
        }

        internal List<string> Validate()
        {
            var problems = new List<string>();

            if (days == null || days.Length == 0)
            {
                problems.Add("No days assigned.");
            }
            else if (days.Contains(null))
            {
                problems.Add("Days list has an empty slot.");
            }

            ValidateAgents(problems);

            if (minExtraNpcs > maxExtraNpcs)
            {
                problems.Add($"Min extra NPCs ({minExtraNpcs}) is above max ({maxExtraNpcs}).");
            }

            // Skipped until days have requests, otherwise a fresh config always warns.
            if (MaxScore > 0 && goodEndingMinScore > MaxScore)
            {
                problems.Add(
                    $"Good ending needs {goodEndingMinScore} but the days only have {MaxScore} requests."
                );
            }

            if (badEndingMaxScore >= goodEndingMinScore)
            {
                problems.Add("Bad ending threshold overlaps the good ending threshold.");
            }

            return problems;
        }

        private void ValidateAgents(List<string> problems)
        {
            if (agents == null || agents.Length == 0)
            {
                problems.Add("No agents assigned.");
                return;
            }

            if (agents.Contains(null))
            {
                problems.Add("Agents list has an empty slot.");
            }

            var assigned = agents.Where(a => a != null).ToList();

            foreach (BloodType type in Enum.GetValues(typeof(BloodType)))
            {
                int count = assigned.Count(a => a.Specialty == type);

                if (count == 0)
                {
                    problems.Add($"No {type} agent.");
                }
                else if (count > 1)
                {
                    problems.Add($"More than one {type} agent.");
                }
            }
        }

        private void OnValidate()
        {
            ValidationLog.Report(this, Validate());
        }

        internal static GameConfig CreateForTests(
            DayScenario[] days,
            AgentDefinition[] agents,
            CombatStats? defaultNpcStats = null,
            int minExtraNpcs = 3,
            int maxExtraNpcs = 10
        )
        {
            var config = CreateInstance<GameConfig>();
            config.name = "Test Config";
            config.days = days;
            config.agents = agents;
            config.defaultNpcStats = defaultNpcStats ?? new CombatStats(2, 2, 2);
            config.minExtraNpcs = minExtraNpcs;
            config.maxExtraNpcs = maxExtraNpcs;
            return config;
        }
    }
}
