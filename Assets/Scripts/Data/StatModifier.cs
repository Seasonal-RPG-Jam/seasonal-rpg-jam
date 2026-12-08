using System;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    /// <summary>
    /// A change to CombatStats. Unlike CombatStats, values are never clamped:
    /// zero and negative deltas are valid. Clamping happens only when a modifier
    /// is applied with CombatStats + StatModifier.
    /// </summary>
    [Serializable]
    public struct StatModifier : IEquatable<StatModifier>
    {
        [SerializeField]
        private int maxHp;

        [SerializeField]
        private int attack;

        [SerializeField]
        private int defense;

        public static readonly StatModifier Zero = new StatModifier(0, 0, 0);

        public int MaxHp => maxHp;
        public int Attack => attack;
        public int Defense => defense;

        public bool IsZero => maxHp == 0 && attack == 0 && defense == 0;

        public StatModifier(int maxHp, int attack, int defense)
        {
            this.maxHp = maxHp;
            this.attack = attack;
            this.defense = defense;
        }

        /// <summary>A modifier that changes a single stat, e.g. StatModifier.Of(StatKind.Attack, 1).</summary>
        public static StatModifier Of(StatKind stat, int delta)
        {
            return stat switch
            {
                StatKind.MaxHp => new StatModifier(delta, 0, 0),
                StatKind.Attack => new StatModifier(0, delta, 0),
                StatKind.Defense => new StatModifier(0, 0, delta),
                _ => throw new ArgumentOutOfRangeException(nameof(stat)),
            };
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

        public bool Equals(StatModifier other)
        {
            return maxHp == other.maxHp && attack == other.attack && defense == other.defense;
        }

        public override bool Equals(object obj)
        {
            return obj is StatModifier other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(maxHp, attack, defense);
        }

        public override string ToString()
        {
            return $"{Signed(maxHp)} HP / {Signed(attack)} ATK / {Signed(defense)} DEF";
        }

        #region OPERATORS

        /// <summary>Stacks two modifiers, e.g. when a second failure buffs NPCs again.</summary>
        public static StatModifier operator +(StatModifier a, StatModifier b)
        {
            return new StatModifier(a.MaxHp + b.MaxHp, a.Attack + b.Attack, a.Defense + b.Defense);
        }

        public static StatModifier operator -(StatModifier modifier)
        {
            return new StatModifier(-modifier.MaxHp, -modifier.Attack, -modifier.Defense);
        }

        public static bool operator ==(StatModifier left, StatModifier right) => left.Equals(right);

        public static bool operator !=(StatModifier left, StatModifier right) =>
            !left.Equals(right);

        #endregion

        private static string Signed(int value)
        {
            return value >= 0 ? $"+{value}" : value.ToString();
        }
    }
}
