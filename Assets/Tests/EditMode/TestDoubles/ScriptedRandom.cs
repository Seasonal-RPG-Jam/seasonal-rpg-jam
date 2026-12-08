using System;
using System.Collections.Generic;
using VampireService.Core;

namespace VampireService.Tests.TestDoubles
{
    /// <summary>
    /// Test double that returns pre-scripted values in order, so spawner and
    /// riddle tests are deterministic. Fails loudly if it runs out or a value
    /// falls outside the requested range, which usually means the system under
    /// test made a different number of calls than the test expected.
    /// </summary>
    public sealed class ScriptedRandom : IRandom
    {
        private readonly Queue<int> values;

        /// <summary>How many times Range has been called.</summary>
        public int CallCount { get; private set; }

        /// <summary>How many scripted values have not been used yet.</summary>
        public int Remaining => values.Count;

        public ScriptedRandom(params int[] values)
        {
            this.values = new Queue<int>(values);
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            CallCount++;

            if (values.Count == 0)
            {
                throw new InvalidOperationException(
                    $"ScriptedRandom ran out of values on call {CallCount}."
                );
            }

            int value = values.Dequeue();

            if (value < minInclusive || value >= maxExclusive)
            {
                throw new InvalidOperationException(
                    $"Scripted value {value} is outside [{minInclusive}, {maxExclusive}) on call {CallCount}."
                );
            }

            return value;
        }
    }
}
