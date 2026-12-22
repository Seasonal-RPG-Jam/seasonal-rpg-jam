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

        [SerializeField, Min(0)]
        private int statTokensPerSuccess = 3;

        [Header("Agents")]
        [SerializeField]
        private AgentDefinition[] agents = Array.Empty<AgentDefinition>();

        [Header("NPCs")]
        [SerializeField]
        private CombatStats defaultNpcStats = new CombatStats(2, 2, 2);

        [SerializeField, Min(0)]
        private int minNpcsPerBloodType = 1;

        [SerializeField, Min(1)]
        private int maxNpcsPerBloodType = 10;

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
        [SerializeField, Min(0)]
        private int goodEndingMinSuccesses = 3;

        [SerializeField, Min(0)]
        private int badEndingMaxSuccesses = 0;

        public IReadOnlyList<DayScenario> Days => days;
        public int NumberOfDays => days?.Length ?? 0;
        public int FailuresToEndDay => failuresToEndDay;
        public int StatTokensPerSuccess => statTokensPerSuccess;

        public IReadOnlyList<AgentDefinition> Agents => agents;

        public CombatStats DefaultNpcStats => defaultNpcStats;
        public int MinNpcsPerBloodType => minNpcsPerBloodType;
        public int MaxNpcsPerBloodType => maxNpcsPerBloodType;

        public CombatSide FirstAttacker => firstAttacker;
        public int AdvantageAttackBonus => advantageAttackBonus;
        public int DisadvantageAttackPenalty => disadvantageAttackPenalty;
        public int MaxCombatRounds => maxCombatRounds;

        public int GoodEndingMinSuccesses => goodEndingMinSuccesses;
        public int BadEndingMaxSuccesses => badEndingMaxSuccesses;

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

            if (minNpcsPerBloodType > maxNpcsPerBloodType)
            {
                problems.Add(
                    $"Min NPCs per blood type ({minNpcsPerBloodType}) is above max ({maxNpcsPerBloodType})."
                );
            }

            if (goodEndingMinSuccesses > NumberOfDays)
            {
                problems.Add(
                    $"Good ending needs {goodEndingMinSuccesses} successes but there are only {NumberOfDays} days."
                );
            }

            if (badEndingMaxSuccesses >= goodEndingMinSuccesses)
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
            int minNpcsPerBloodType = 1,
            int maxNpcsPerBloodType = 10
        )
        {
            var config = CreateInstance<GameConfig>();
            config.name = "Test Config";
            config.days = days;
            config.agents = agents;
            config.defaultNpcStats = defaultNpcStats ?? new CombatStats(2, 2, 2);
            config.minNpcsPerBloodType = minNpcsPerBloodType;
            config.maxNpcsPerBloodType = maxNpcsPerBloodType;
            config.goodEndingMinSuccesses = days?.Length ?? 0;
            return config;
        }
    }
}
