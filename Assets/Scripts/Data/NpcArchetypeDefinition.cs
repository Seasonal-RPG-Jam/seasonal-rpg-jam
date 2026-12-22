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

        public string DisplayName => displayName;
        public BloodType BloodType => bloodType;
        public District District => district;
        public TimeOfDay TimeOfDay => timeOfDay;
        public Emotion Emotion => emotion;
        public string Description => description;
        public IReadOnlyList<string> CareerPhrases => careerPhrases;
        public Sprite Icon => icon;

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
            CombatStats? statsOverride = null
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
            archetype.overrideStats = statsOverride.HasValue;
            if (statsOverride.HasValue)
            {
                archetype.statsOverride = statsOverride.Value;
            }
            return archetype;
        }
    }
}
