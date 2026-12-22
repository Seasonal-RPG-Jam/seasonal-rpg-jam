using System;
using System.Collections.Generic;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.Systems.Combat
{
    // Resolves a whole fight instantly and returns the turn log for the battle screen to play back.
    public sealed class CombatResolver
    {
        private readonly GameConfig config;

        public CombatResolver(GameConfig config)
        {
            this.config = config;
        }

        public CombatResult Resolve(Combatant agent, Combatant npc)
        {
            int agentHp = agent.StartingHp;
            int npcHp = npc.StartingHp;

            int agentAttack = EffectiveAttack(agent, npc);
            int npcAttack = EffectiveAttack(npc, agent);
            int agentDamage = CalculateDamage(agentAttack, npc.Stats.Defense);
            int npcDamage = CalculateDamage(npcAttack, agent.Stats.Defense);

            var turns = new List<CombatTurn>();

            CombatResult Finish(CombatEndReason reason)
            {
                return new CombatResult(
                    agent,
                    npc,
                    TypeChart.GetMatchup(agent.Type, npc.Type),
                    reason,
                    turns,
                    agentHp,
                    npcHp
                );
            }

            // Stats can't change mid-fight, so if neither side can do damage it would loop forever.
            // Stalemates count as a loss for the agent.
            if (agentDamage == 0 && npcDamage == 0)
            {
                return Finish(CombatEndReason.Stalemate);
            }

            CombatSide first = config.FirstAttacker;
            CombatSide[] order = { first, Opponent(first) };

            for (int round = 1; round <= config.MaxCombatRounds; round++)
            {
                foreach (CombatSide side in order)
                {
                    if (side == CombatSide.Agent)
                    {
                        npcHp = Math.Max(0, npcHp - agentDamage);
                        turns.Add(new CombatTurn(round, side, agentAttack, agentDamage, npcHp));

                        if (npcHp == 0)
                        {
                            return Finish(CombatEndReason.NpcDowned);
                        }
                    }
                    else
                    {
                        agentHp = Math.Max(0, agentHp - npcDamage);
                        turns.Add(new CombatTurn(round, side, npcAttack, npcDamage, agentHp));

                        if (agentHp == 0)
                        {
                            return Finish(CombatEndReason.AgentDowned);
                        }
                    }
                }
            }

            // Only reachable with very high HP and very low damage. Treated like any other stalemate.
            return Finish(CombatEndReason.Stalemate);
        }

        // The chart applies both ways: a Brute NPC also gets the bonus when hitting the Charmer agent.
        public int EffectiveAttack(Combatant attacker, Combatant defender)
        {
            int modifier = TypeChart.GetMatchup(attacker.Type, defender.Type) switch
            {
                Matchup.Advantage => config.AdvantageAttackBonus,
                Matchup.Disadvantage => -config.DisadvantageAttackPenalty,
                _ => 0,
            };

            return Math.Max(0, attacker.Stats.Attack + modifier);
        }

        public static int CalculateDamage(int attack, int defense)
        {
            return Math.Max(0, attack - defense);
        }

        private static CombatSide Opponent(CombatSide side)
        {
            return side == CombatSide.Agent ? CombatSide.Npc : CombatSide.Agent;
        }
    }
}
