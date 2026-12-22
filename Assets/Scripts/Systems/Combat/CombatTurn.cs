using VampireService.Data.Enums;

namespace VampireService.Systems.Combat
{
    public readonly struct CombatTurn
    {
        public int Round { get; }
        public CombatSide Attacker { get; }

        // Attack after the prevail/weakness modifier, before defense.
        // Matches the "attacked for X damage" half of the battle text.
        public int Attack { get; }

        // What actually came off the defender's HP ("took Y damage").
        public int Damage { get; }

        public int DefenderHpAfter { get; }

        public CombatSide Defender =>
            Attacker == CombatSide.Agent ? CombatSide.Npc : CombatSide.Agent;

        public CombatTurn(
            int round,
            CombatSide attacker,
            int attack,
            int damage,
            int defenderHpAfter
        )
        {
            Round = round;
            Attacker = attacker;
            Attack = attack;
            Damage = damage;
            DefenderHpAfter = defenderHpAfter;
        }

        public override string ToString()
        {
            return $"R{Round} {Attacker}: {Attack} atk, {Damage} dmg, {Defender} at {DefenderHpAfter}";
        }
    }
}
