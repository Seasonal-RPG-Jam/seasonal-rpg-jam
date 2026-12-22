using System.Collections.Generic;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/NPC Archetype")]
    public sealed class NpcArchetypeDefinition : ScriptableObject
    {
        [SerializeField]
        private string displayName; // "Bouncer"

        [SerializeField]
        private BloodType bloodType; // Brute

        [SerializeField]
        private District district; // Entertainment

        [SerializeField]
        private TimeOfDay timeOfDay; // Night

        [SerializeField]
        private Emotion emotion; // Neutral

        [SerializeField, TextArea]
        private string description;

        [SerializeField]
        private string[] careerPhrases; // riddle fragments unique to this job

        [SerializeField]
        private Sprite icon;

        [SerializeField]
        private bool overrideStats;

        [SerializeField]
        private CombatStats statsOverride;

        public string DisplayName => displayName;
        public BloodType BloodType => bloodType;
        public District District => district;
        public TimeOfDay TimeOfDay => timeOfDay;
        public Emotion Emotion => emotion;
        public string Description => description;
        public IReadOnlyList<string> CareerPhrases => careerPhrases;
        public Sprite Icon => icon;

        // override or config default
        public CombatStats GetBaseStats(GameConfig config)
        {
            return statsOverride;
        }
    }
}
