using NUnit.Framework.Interfaces;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    public abstract class ConsequenceDefinition : ScriptableObject
    {
        [SerializeField, TextArea]
        private string summary; // shown on the day result screen
        public string Summary => summary;
        public abstract void Apply(RunState run);
    }

    [CreateAssetMenu(menuName = "Vampire Service/Consequences/Reduce Agent Stat")]
    public sealed class ReduceAgentStatConsequence : ConsequenceDefinition
    {
        [SerializeField]
        private bool allAgents;

        [SerializeField]
        private BloodType agentSpecialty;

        [SerializeField]
        private StatKind stat;

        [SerializeField]
        private int amount = 1;

        public override void Apply(RunState run) { }
    }

    [CreateAssetMenu(menuName = "Vampire Service/Consequences/Buff NPCs")]
    public sealed class BuffNpcsConsequence : ConsequenceDefinition
    {
        [SerializeField]
        private CombatStats _bonus;

        public override void Apply(RunState run) { } // adds to run.NpcStatBonus
    }
}
