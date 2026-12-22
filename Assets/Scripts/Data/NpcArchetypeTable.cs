using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/NPC Archetype Table")]
    public sealed class NpcArchetypeTable : ScriptableObject
    {
        [SerializeField]
        private List<NpcArchetypeDefinition> archetypes;

        public IReadOnlyList<NpcArchetypeDefinition> All => archetypes;

        public NpcArchetypeDefinition Find(District district, TimeOfDay time, Emotion emotion)
        {
            return archetypes.First(x =>
                x.District == district && x.TimeOfDay == time && x.Emotion == emotion
            );
            ;
        }

        public IEnumerable<NpcArchetypeDefinition> WithBloodType(BloodType type)
        {
            return archetypes.Where(x => x.BloodType == type);
        }

        // warn on duplicate (district, time, emotion) cells or count != 40
        private void OnValidate()
        {
            // TODO
        }
    }
}
