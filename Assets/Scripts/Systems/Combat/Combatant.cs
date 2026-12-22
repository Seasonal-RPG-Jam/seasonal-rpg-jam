using System;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.Systems.Combat
{
    // Snapshot of one side going into a fight. Built from AgentState / NpcInstance once those exist.
    public readonly struct Combatant
    {
        public string Name { get; }
        public BloodType Type { get; }
        public CombatStats Stats { get; }
        public int StartingHp { get; }

        public Combatant(string name, BloodType type, CombatStats stats, int? startingHp = null)
        {
            Name = name;
            Type = type;
            Stats = stats;
            StartingHp = Math.Clamp(startingHp ?? stats.MaxHp, 0, stats.MaxHp);
        }

        public override string ToString()
        {
            return $"{Name} ({Type}, {StartingHp}/{Stats.MaxHp} HP)";
        }
    }
}
