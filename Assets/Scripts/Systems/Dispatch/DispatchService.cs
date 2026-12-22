using System;
using VampireService.Data;
using VampireService.Model;
using VampireService.Systems.Combat;

namespace VampireService.Systems.Dispatch
{
    public sealed class DispatchService
    {
        private readonly CombatResolver resolver;
        private readonly GameConfig config;
        private readonly GameEvents events;
        private Func<AgentState, NpcInstance, bool> guard;

        public DispatchService(CombatResolver resolver, GameConfig config, GameEvents events)
        {
            this.resolver = resolver;
            this.config = config;
            this.events = events;
        }

        // Lets the tutorial limit which pairings the player can send.
        public void SetGuard(Func<AgentState, NpcInstance, bool> allow)
        {
            guard = allow;
        }

        public void ClearGuard()
        {
            guard = null;
        }

        public DispatchCheck Check(AgentState agent, NpcInstance npc, DayState day)
        {
            if (day.IsOver)
                return DispatchCheck.DayOver;
            if (agent.IsDowned)
                return DispatchCheck.AgentDowned;
            if (agent.Energy.Value <= 0)
                return DispatchCheck.NoEnergy;
            if (!npc.IsAvailable)
                return DispatchCheck.NpcUnavailable;
            if (guard != null && !guard(agent, npc))
                return DispatchCheck.BlockedByTutorial;

            return DispatchCheck.Ok;
        }

        public DispatchResult Dispatch(AgentState agent, NpcInstance npc, DayState day)
        {
            var check = Check(agent, npc, day);
            if (check != DispatchCheck.Ok)
            {
                throw new InvalidOperationException(
                    $"Can't send {agent.Name} to {npc.Name}: {check}"
                );
            }

            int energyBefore = agent.Energy.Value;
            var combat = resolver.Resolve(agent.ToCombatant(), npc.ToCombatant());

            agent.SetHp(combat.AgentHpRemaining);

            if (combat.AgentWon)
            {
                day.RecordWin(npc);

                if (config.AgentRestsAfterWin)
                    agent.Exhaust();
                else
                    agent.SpendEnergy(1);
            }
            else
            {
                // Losing (or a stalemate) costs all remaining energy; the agent needs a day to recover.
                day.RecordLoss(npc);
                agent.Exhaust();
            }

            var result = new DispatchResult(agent, npc, combat, energyBefore, agent.Energy.Value);
            events.RaiseDispatchResolved(result);
            return result;
        }
    }
}
