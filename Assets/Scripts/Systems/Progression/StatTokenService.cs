using VampireService.Data;
using VampireService.Data.Enums;
using VampireService.Model;

namespace VampireService.Systems.Progression
{
    // Tokens are granted by DayController; this is where the player spends them.
    public sealed class StatTokenService
    {
        private readonly GameEvents events;

        public StatTokenService(GameEvents events)
        {
            this.events = events;
        }

        public bool TrySpend(RunState run, AgentState agent, StatKind stat)
        {
            if (run.UnspentStatTokens.Value <= 0)
            {
                return false;
            }

            run.UnspentStatTokens.Value--;
            agent.ModifyStats(StatModifier.Of(stat, 1));
            events.RaiseStatUpgraded(agent, stat);
            return true;
        }
    }
}
