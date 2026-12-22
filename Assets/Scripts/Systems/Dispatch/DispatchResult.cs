using VampireService.Model;
using VampireService.Systems.Combat;

namespace VampireService.Systems.Dispatch
{
    public sealed class DispatchResult
    {
        public AgentState Agent { get; }
        public NpcInstance Npc { get; }
        public CombatResult Combat { get; }

        // For the "Agent 1's energy: 3 -> 2" line.
        public int EnergyBefore { get; }
        public int EnergyAfter { get; }

        public bool BloodCollected => Combat.AgentWon;

        public DispatchResult(
            AgentState agent,
            NpcInstance npc,
            CombatResult combat,
            int energyBefore,
            int energyAfter
        )
        {
            Agent = agent;
            Npc = npc;
            Combat = combat;
            EnergyBefore = energyBefore;
            EnergyAfter = energyAfter;
        }
    }
}
