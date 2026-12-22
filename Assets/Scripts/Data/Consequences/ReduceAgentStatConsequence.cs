using UnityEngine;
using VampireService.Data.Enums;
using VampireService.Model;

namespace VampireService.Data.Consequences
{
    [CreateAssetMenu(
        menuName = "Vampire Service/Consequences/Reduce Agent Stat",
        fileName = "New Agent Penalty"
    )]
    public sealed class ReduceAgentStatConsequence : ConsequenceDefinition
    {
        [SerializeField]
        private bool allAgents;

        [Tooltip("Ignored when All Agents is ticked.")]
        [SerializeField]
        private BloodType agentSpecialty;

        [SerializeField]
        private StatKind stat;

        [SerializeField, Min(1)]
        private int amount = 1;

        public override void Apply(RunState run)
        {
            var penalty = StatModifier.Of(stat, -amount);

            foreach (var agent in run.Agents)
            {
                if (allAgents || agent.Specialty == agentSpecialty)
                {
                    agent.ModifyStats(penalty);
                }
            }
        }
    }
}
