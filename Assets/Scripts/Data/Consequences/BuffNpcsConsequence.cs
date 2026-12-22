using UnityEngine;
using VampireService.Model;

namespace VampireService.Data.Consequences
{
    [CreateAssetMenu(
        menuName = "Vampire Service/Consequences/Buff NPCs",
        fileName = "New NPC Buff"
    )]
    public sealed class BuffNpcsConsequence : ConsequenceDefinition
    {
        [SerializeField]
        private StatModifier bonus = new StatModifier(0, 1, 0);

        // Takes effect from the next day's spawn and stacks with earlier buffs.
        public override void Apply(RunState run)
        {
            run.AddNpcStatBonus(bonus);
        }
    }
}
