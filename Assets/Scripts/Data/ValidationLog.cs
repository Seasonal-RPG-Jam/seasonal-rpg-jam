using System.Collections.Generic;
using UnityEngine;

namespace VampireService.Data
{
    internal static class ValidationLog
    {
        public static void Report(Object context, List<string> problems)
        {
            if (problems.Count == 0)
            {
                return;
            }

            Debug.LogWarning($"{context.name}:\n- {string.Join("\n- ", problems)}", context);
        }
    }
}
