using System;
using System.Collections.Generic;
using System.Linq;
using VampireService.Core;
using VampireService.Data;
using VampireService.Model;

namespace VampireService.Systems.Spawning
{
    public sealed class NpcSpawner
    {
        private readonly NpcArchetypeTable table;
        private readonly GameConfig config;
        private readonly IRandom rng;
        private int nextId = 1;

        public NpcSpawner(NpcArchetypeTable table, GameConfig config, IRandom rng)
        {
            this.table = table;
            this.config = config;
            this.rng = rng;
        }

        public List<NpcInstance> SpawnForDay(IReadOnlyList<BloodRequest> requests, RunState run)
        {
            var npcs = new List<NpcInstance>();
            var targets = new HashSet<NpcArchetypeDefinition>();

            // Every requested NPC always spawns, so every day is solvable.
            foreach (var request in requests)
            {
                targets.Add(request.Target);

                for (int i = 0; i < request.Amount; i++)
                {
                    npcs.Add(Create(request.Target, run));
                }
            }

            // Decoys: a different archetype each, never one of today's targets.
            var pool = table.All.Where(a => a != null && !targets.Contains(a)).ToList();
            int extra = Math.Min(
                rng.Range(config.MinExtraNpcs, config.MaxExtraNpcs + 1),
                pool.Count
            );

            for (int i = 0; i < extra; i++)
            {
                int index = rng.Range(0, pool.Count);
                npcs.Add(Create(pool[index], run));
                pool.RemoveAt(index);
            }

            // Otherwise the targets are always first in any list built from this.
            Shuffle(npcs);
            return npcs;
        }

        private NpcInstance Create(NpcArchetypeDefinition archetype, RunState run)
        {
            var stats = archetype.GetBaseStats(config) + run.NpcStatBonus;
            return new NpcInstance(nextId++, archetype, stats);
        }

        private void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
