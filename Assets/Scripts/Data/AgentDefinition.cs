using System.Collections.Generic;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/Agent", fileName = "New Agent")]
    public sealed class AgentDefinition : ScriptableObject
    {
        [SerializeField]
        private string displayName;

        [SerializeField]
        private BloodType specialty;

        [SerializeField]
        private CombatStats baseStats = new CombatStats(3, 2, 1);

        [SerializeField, Min(1)]
        private int baseEnergy = 3;

        [SerializeField]
        private Sprite portrait;

        [SerializeField]
        private string yarnCharacterName;

        [SerializeField, TextArea(2, 4)]
        private string description;
        public string Description => description;


        public string DisplayName => displayName;
        public BloodType Specialty => specialty;
        public CombatStats BaseStats => baseStats;
        public int BaseEnergy => baseEnergy;
        public Sprite Portrait => portrait;
        public string YarnCharacterName => yarnCharacterName;

        internal List<string> Validate()
        {
            var problems = new List<string>();

            if (string.IsNullOrWhiteSpace(displayName))
            {
                problems.Add("Display name is empty.");
            }

            if (baseEnergy < 1)
            {
                problems.Add("Base energy must be at least 1.");
            }

            return problems;
        }

        private void OnValidate()
        {
            ValidationLog.Report(this, Validate());
        }

        internal static AgentDefinition CreateForTests(
            string displayName,
            BloodType specialty,
            CombatStats baseStats,
            int baseEnergy = 3
        )
        {
            var agent = CreateInstance<AgentDefinition>();
            agent.name = displayName;
            agent.displayName = displayName;
            agent.specialty = specialty;
            agent.baseStats = baseStats;
            agent.baseEnergy = baseEnergy;
            return agent;
        }
    }
}
