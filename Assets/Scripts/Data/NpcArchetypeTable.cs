using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(
        menuName = "Vampire Service/NPC Archetype Table",
        fileName = "NpcArchetypeTable"
    )]
    public sealed class NpcArchetypeTable : ScriptableObject
    {
        [SerializeField]
        private List<NpcArchetypeDefinition> archetypes = new List<NpcArchetypeDefinition>();

        public IReadOnlyList<NpcArchetypeDefinition> All => archetypes;

        public static int CellCount =>
            Enum.GetValues(typeof(District)).Length
            * Enum.GetValues(typeof(TimeOfDay)).Length
            * Enum.GetValues(typeof(Emotion)).Length;

        public NpcArchetypeDefinition Find(District district, TimeOfDay time, Emotion emotion)
        {
            return archetypes.FirstOrDefault(a =>
                a != null && a.IsIn(district, time) && a.Emotion == emotion
            );
        }

        public IEnumerable<NpcArchetypeDefinition> WithBloodType(BloodType type)
        {
            return archetypes.Where(a => a != null && a.BloodType == type);
        }

        public IEnumerable<NpcArchetypeDefinition> In(District district, TimeOfDay time)
        {
            return archetypes.Where(a => a != null && a.IsIn(district, time));
        }

        internal List<string> Validate()
        {
            var problems = new List<string>();

            if (archetypes == null)
            {
                problems.Add("Archetype list is missing.");
                return problems;
            }

            if (archetypes.Contains(null))
            {
                problems.Add("Archetype list has an empty slot.");
            }

            var cells = archetypes
                .Where(a => a != null)
                .GroupBy(a => (a.TimeOfDay, a.District, a.Emotion));

            foreach (var cell in cells.Where(g => g.Count() > 1))
            {
                var (time, district, emotion) = cell.Key;
                string names = string.Join(", ", cell.Select(a => a.name));
                problems.Add($"{time} {district} {emotion} has more than one archetype ({names}).");
            }

            int filled = cells.Count();
            if (filled < CellCount)
            {
                problems.Add($"{CellCount - filled} of {CellCount} cells have no archetype.");
            }

            return problems;
        }

        private void OnValidate()
        {
            ValidationLog.Report(this, Validate());
        }

        internal static NpcArchetypeTable CreateForTests(params NpcArchetypeDefinition[] archetypes)
        {
            var table = CreateInstance<NpcArchetypeTable>();
            table.name = "Test Archetype Table";
            table.archetypes = new List<NpcArchetypeDefinition>(archetypes);
            return table;
        }
    }
}
