using UnityEngine;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(fileName = "NewAgent", menuName = "Vampire Service/Agent Definition")]
    public class AgentDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string AgentId;
        public string AgentName;
        public BloodType Specialty;
        public bool IsNewHire;

        [Header("Visuals")]
        public Sprite Portrait;

        [Header("Availability & Stats")]
        public int DayAvailable = 1;
        public CombatStats Stats = new CombatStats(12, 6, 4);
    }
}
