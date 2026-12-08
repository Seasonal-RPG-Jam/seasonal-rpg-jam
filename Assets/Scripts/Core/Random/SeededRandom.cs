using System;

namespace VampireService.Core
{
    /// <summary>
    /// IRandom backed by System.Random. Unlike UnityEngine.Random, it has no
    /// global state, so other code cannot disturb its sequence.
    /// </summary>
    public sealed class SeededRandom : IRandom
    {
        private readonly Random random;

        /// <summary>Log this when a run starts so a bug can be replayed with the same seed.</summary>
        public int Seed { get; }

        public SeededRandom(int seed)
        {
            Seed = seed;
            random = new Random(seed);
        }

        /// <summary>Seeds from the system clock.</summary>
        public SeededRandom()
            : this(Environment.TickCount) { }

        public int Range(int minInclusive, int maxExclusive)
        {
            // System.Random returns min when min == max, which would hide an
            // empty-list bug (picking from zero options). Fail loudly instead.
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive),
                    $"Range({minInclusive}, {maxExclusive}) is empty."
                );
            }

            return random.Next(minInclusive, maxExclusive);
        }
    }
}
