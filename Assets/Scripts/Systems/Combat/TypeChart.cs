using System;
using VampireService.Data.Enums;

namespace VampireService.Systems.Combat
{
    // Charmer beats Techie, Techie beats Brute, Brute beats Charmer.
    public static class TypeChart
    {
        public static BloodType Beats(BloodType type)
        {
            return type switch
            {
                BloodType.Charmer => BloodType.Techie,
                BloodType.Techie => BloodType.Brute,
                BloodType.Brute => BloodType.Charmer,
                _ => throw new ArgumentOutOfRangeException(nameof(type)),
            };
        }

        public static BloodType CounterOf(BloodType type)
        {
            return type switch
            {
                BloodType.Charmer => BloodType.Brute,
                BloodType.Techie => BloodType.Charmer,
                BloodType.Brute => BloodType.Techie,
                _ => throw new ArgumentOutOfRangeException(nameof(type)),
            };
        }

        public static Matchup GetMatchup(BloodType attacker, BloodType defender)
        {
            if (attacker == defender)
            {
                return Matchup.Neutral;
            }

            return Beats(attacker) == defender ? Matchup.Advantage : Matchup.Disadvantage;
        }
    }
}
