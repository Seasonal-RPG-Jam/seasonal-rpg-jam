using System;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [Serializable]
    public struct CombatStats
    {
        private const int MinMaxHp = 1;
        private const int MinAtkAndDef = 0;

        [SerializeField]
        [Min(MinMaxHp)]
        private int maxHp;

        [SerializeField]
        [Min(MinAtkAndDef)]
        private int attack;

        [SerializeField]
        [Min(MinAtkAndDef)]
        private int defense;

        public int MaxHp => maxHp;
        public int Attack => attack;
        public int Defense => defense;

        public CombatStats(int maxHp, int attack, int defense)
        {
            this.maxHp = Math.Max(MinMaxHp, maxHp);
            this.attack = Math.Max(MinAtkAndDef, attack);
            this.defense = Math.Max(MinAtkAndDef, defense);
        }

        public CombatStats With(StatKind stat, int delta)
        {
            return stat switch
            {
                StatKind.MaxHp => new CombatStats(MaxHp + delta, Attack, Defense),
                StatKind.Attack => new CombatStats(MaxHp, Attack + delta, Defense),
                StatKind.Defense => new CombatStats(MaxHp, Attack, Defense + delta),
                _ => throw new ArgumentOutOfRangeException(nameof(stat)),
            };
        }

        // UI can use this to display stats
        public int Get(StatKind stat)
        {
            return stat switch
            {
                StatKind.MaxHp => MaxHp,
                StatKind.Attack => Attack,
                StatKind.Defense => Defense,
                _ => throw new ArgumentOutOfRangeException(nameof(stat)),
            };
        }

        public bool Equals(CombatStats other)
        {
            return maxHp == other.maxHp && attack == other.attack && defense == other.defense;
        }

        public override bool Equals(object obj)
        {
            return obj is CombatStats other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(maxHp, attack, defense);
        }

        public override string ToString()
        {
            return $"CombatStat | HP {MaxHp} / ATK {Attack} / DEF {Defense}";
        }

        #region OPERATORS

        public static bool operator ==(CombatStats left, CombatStats right) => left.Equals(right);

        public static bool operator !=(CombatStats left, CombatStats right) => !left.Equals(right);

        public static CombatStats operator +(CombatStats a, CombatStats b)
        {
            return new CombatStats(a.MaxHp + b.MaxHp, a.Attack + b.Attack, a.Defense + b.Defense);
        }

        public static CombatStats operator +(CombatStats stats, StatModifier modifier)
        {
            return new CombatStats(
                stats.MaxHp + modifier.MaxHp,
                stats.Attack + modifier.Attack,
                stats.Defense + modifier.Defense
            );
        }

        #endregion
    }
}
