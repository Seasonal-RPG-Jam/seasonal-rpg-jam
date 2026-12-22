using VampireService.Core;
using VampireService.Data;
using VampireService.Data.Enums;
using VampireService.Systems.Combat;

namespace VampireService.Model
{
    // One NPC on today's map. Gone for the day after a single encounter, win or lose.
    public sealed class NpcInstance
    {
        public int Id { get; }
        public NpcArchetypeDefinition Archetype { get; }
        public CombatStats Stats { get; }
        public ObservableValue<NpcStatus> Status { get; } =
            new ObservableValue<NpcStatus>(NpcStatus.Available);

        public string Name => Archetype.DisplayName;
        public BloodType BloodType => Archetype.BloodType;
        public bool IsAvailable => Status.Value == NpcStatus.Available;

        public NpcInstance(int id, NpcArchetypeDefinition archetype, CombatStats stats)
        {
            Id = id;
            Archetype = archetype;
            Stats = stats;
        }

        public void MarkDrained()
        {
            Status.Value = NpcStatus.Drained;
        }

        public void MarkRepelled()
        {
            Status.Value = NpcStatus.Repelled;
        }

        public Combatant ToCombatant()
        {
            return new Combatant(Name, BloodType, Stats);
        }

        public override string ToString()
        {
            return $"#{Id} {Name} ({Status.Value})";
        }
    }
}
