using System.Collections.Generic;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/NPC Archetype", fileName = "New NPC Archetype")]
    public sealed class NpcArchetypeDefinition : ScriptableObject
    {
        [SerializeField]
        private string displayName;

        [SerializeField]
        private BloodType bloodType;

        [SerializeField]
        private District district;

        [SerializeField]
        private TimeOfDay timeOfDay;

        [SerializeField]
        private Emotion emotion;

        [SerializeField, TextArea]
        private string description;

        [SerializeField]
        private string[] careerPhrases;

        [SerializeField]
        private Sprite icon;

        [SerializeField]
        private bool overrideStats;

        [SerializeField]
        private CombatStats statsOverride = new CombatStats(2, 2, 2);

        // 0 to 1 across the map image, from the stat sheet X/Y columns.
        [SerializeField]
        private Vector2 mapPosition = new Vector2(0.5f, 0.5f);

        public string DisplayName => displayName;
        public BloodType BloodType => bloodType;
        public District District => district;
        public TimeOfDay TimeOfDay => timeOfDay;
        public Emotion Emotion => emotion;
        public string Description => description;
        public IReadOnlyList<string> CareerPhrases => careerPhrases;
        public Sprite Icon => icon;
        public Vector2 MapPosition => mapPosition;

        public CombatStats GetBaseStats(GameConfig config)
        {
            return overrideStats ? statsOverride : config.DefaultNpcStats;
        }

        public bool IsIn(District district, TimeOfDay time)
        {
            return this.district == district && timeOfDay == time;
        }

        internal List<string> Validate()
        {
            var problems = new List<string>();

            if (string.IsNullOrWhiteSpace(displayName))
            {
                problems.Add("Display name is empty.");
            }

            if (careerPhrases == null || careerPhrases.Length == 0)
            {
                problems.Add("No career phrases.");
            }
            else if (System.Array.Exists(careerPhrases, string.IsNullOrWhiteSpace))
            {
                problems.Add("A career phrase is empty.");
            }

            if (
                mapPosition.x < 0f
                || mapPosition.x > 1f
                || mapPosition.y < 0f
                || mapPosition.y > 1f
            )
            {
                problems.Add($"Map position {mapPosition} is outside 0 to 1.");
            }

            return problems;
        }

        private void OnValidate()
        {
            ValidationLog.Report(this, Validate());
        }

        internal static NpcArchetypeDefinition CreateForTests(
            string displayName,
            BloodType bloodType,
            District district,
            TimeOfDay timeOfDay,
            Emotion emotion,
            string[] careerPhrases = null,
            CombatStats? statsOverride = null,
            Vector2? mapPosition = null
        )
        {
            var archetype = CreateInstance<NpcArchetypeDefinition>();
            archetype.name = displayName;
            archetype.displayName = displayName;
            archetype.bloodType = bloodType;
            archetype.district = district;
            archetype.timeOfDay = timeOfDay;
            archetype.emotion = emotion;
            archetype.careerPhrases = careerPhrases ?? new[] { $"works as a {displayName}" };
            archetype.mapPosition = mapPosition ?? new Vector2(0.5f, 0.5f);
            archetype.overrideStats = statsOverride.HasValue;
            if (statsOverride.HasValue)
            {
                archetype.statsOverride = statsOverride.Value;
            }
            return archetype;
        }
    }
}
