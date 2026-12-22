using System;
using System.Collections.Generic;

namespace VampireService.Core
{
    public static class RandomExtensions
    {
        public static T Pick<T>(this IRandom rng, IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0)
            {
                throw new InvalidOperationException("Cannot pick from an empty list.");
            }

            return items[rng.Range(0, items.Count)];
        }
    }
}
