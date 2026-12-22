using System.Collections.Generic;
using VampireService.Data.Enums;

namespace VampireService.Systems.Combat
{
    public sealed class CombatResult
    {
        public Combatant Agent { get; }
        public Combatant Npc { get; }

        // From the agent's point of view, for UI hints.
        public Matchup Matchup { get; }

        public CombatEndReason EndReason { get; }
        public IReadOnlyList<CombatTurn> Turns { get; }
        public int AgentHpRemaining { get; }
        public int NpcHpRemaining { get; }

        public bool AgentWon => EndReason == CombatEndReason.NpcDowned;

        public CombatResult(
            Combatant agent,
            Combatant npc,
            Matchup matchup,
            CombatEndReason endReason,
            IReadOnlyList<CombatTurn> turns,
            int agentHpRemaining,
            int npcHpRemaining
        )
        {
            Agent = agent;
            Npc = npc;
            Matchup = matchup;
            EndReason = endReason;
            Turns = turns;
            AgentHpRemaining = agentHpRemaining;
            NpcHpRemaining = npcHpRemaining;
        }

        public override string ToString()
        {
            return $"{Agent.Name} vs {Npc.Name}: {EndReason} after {Turns.Count} turns";
        }
    }
}
