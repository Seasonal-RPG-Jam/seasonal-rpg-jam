using System;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [Serializable]
    public struct CombatStats : IEquatable<CombatStats>
    {
        public const int MinMaxHp = 1;
        public const int MinAttackOrDefense = 0;

        [SerializeField, Min(MinMaxHp)]
        private int maxHp;

        [SerializeField, Min(MinAttackOrDefense)]
        private int attack;

        [SerializeField, Min(MinAttackOrDefense)]
        private int defense;

        public int MaxHp => maxHp;
        public int Attack => attack;
        public int Defense => defense;

        public CombatStats(int maxHp, int attack, int defense)
        {
            this.maxHp = Math.Max(MinMaxHp, maxHp);
            this.attack = Math.Max(MinAttackOrDefense, attack);
            this.defense = Math.Max(MinAttackOrDefense, defense);
        }

        public CombatStats With(StatKind stat, int delta)
        {
            return this + StatModifier.Of(stat, delta);
        }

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

        public static CombatStats operator +(CombatStats stats, StatModifier modifier)
        {
            return new CombatStats(
                stats.MaxHp + modifier.MaxHp,
                stats.Attack + modifier.Attack,
                stats.Defense + modifier.Defense
            );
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

        public static bool operator ==(CombatStats left, CombatStats right) => left.Equals(right);

        public static bool operator !=(CombatStats left, CombatStats right) => !left.Equals(right);

        public override string ToString()
        {
            return $"HP {maxHp} / ATK {attack} / DEF {defense}";
        }
    }
}
