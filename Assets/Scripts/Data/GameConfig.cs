using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Run")]
        [SerializeField]
        private DayScenario[] days; // length = numberOfDays

        [SerializeField]
        private int failuresToEndDay = 3;

        [SerializeField]
        private int statTokensPerSuccess = 3;

        [Header("Agents")]
        [SerializeField]
        private AgentDefinition[] agents;

        [Header("NPCs")]
        [SerializeField]
        private CombatStats defaultNpcStats; // 2 / 2 / 2

        [SerializeField]
        private int minNpcsPerBloodType = 1;

        [SerializeField]
        private int maxNpcsPerBloodType = 10;

        [Header("Combat")]
        [SerializeField]
        private int advantageAttackBonus = 1;

        [SerializeField]
        private int disadvantageAttackPenalty = 1;

        [SerializeField]
        private int maxCombatRounds = 20; // stalemate guard

        [Header("Endings")]
        [SerializeField]
        private int goodEndingMinSuccesses = 3;

        [SerializeField]
        private int badEndingMaxSuccesses = 0;

        public IReadOnlyList<DayScenario> Days => days;
        public int NumberOfDays => days.Length;
        public int FailuresToEndDay => failuresToEndDay;

        // warns on min > max, missing days, missing agents
        private void OnValidate()
        {
            if (minNpcsPerBloodType >= maxNpcsPerBloodType)
            {
                Debug.LogWarning($"GameConfig | Min NPCs must be less than max");
            }

            if (days.Contains(null))
            {
                Debug.LogWarning($"GameConfig | Days must not be null");
            }

            if (agents.Contains(null))
            {
                Debug.LogWarning($"GameConfig | Agents must not be null");
            }

            var duplicateBloodTypes = agents
                .GroupBy(a => a.Specialty)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);
            if (duplicateBloodTypes.Any())
            {
                Debug.LogWarning(
                    $"GameConfig | There should only be exactly one agent per blood type"
                );
            }
        }
    }
}
