using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/Agent")]
    public sealed class AgentDefinition : ScriptableObject
    {
        [SerializeField]
        private string displayName;

        [SerializeField]
        private BloodType specialty;

        [SerializeField]
        private CombatStats baseStats;

        [SerializeField]
        private int baseEnergy = 3;

        [SerializeField]
        private Sprite portrait;

        [SerializeField]
        private string yarnCharacterName;

        public string DisplayName => displayName;
        public BloodType Specialty => specialty;
        public CombatStats BaseStats => baseStats;
        public int BaseEnergy => baseEnergy;
        public Sprite Portrait => portrait;
        public string YarnCharacterName => yarnCharacterName;
    }
}
