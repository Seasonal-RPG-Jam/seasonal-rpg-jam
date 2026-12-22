using System.Linq;
using VampireService.Core;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.Model
{
    public sealed class BloodInventory
    {
        // One entry per vial, in the order they were collected.
        public ObservableList<NpcArchetypeDefinition> Vials { get; } = new ObservableList<NpcArchetypeDefinition>();

        public int Count => Vials.Count;

        public void Add(NpcArchetypeDefinition source)
        {
            Vials.Add(source);
        }

        public int CountOf(NpcArchetypeDefinition archetype)
        {
            return Vials.Count(v => v == archetype);
        }

        public int CountOf(BloodType type)
        {
            return Vials.Count(v => v.BloodType == type);
        }
    }
}
