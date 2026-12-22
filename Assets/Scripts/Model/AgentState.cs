using System;
using VampireService.Core;
using VampireService.Data;
using VampireService.Data.Enums;
using VampireService.Systems.Combat;

namespace VampireService.Model
{
    public sealed class AgentState
    {
        public AgentDefinition Definition { get; }
        public ObservableValue<CombatStats> Stats { get; }
        public ObservableValue<int> CurrentHp { get; }
        public ObservableValue<int> Energy { get; }

        public string Name => Definition.DisplayName;
        public BloodType Specialty => Definition.Specialty;
        public bool IsDowned => CurrentHp.Value <= 0;
        public bool CanBeDispatched => Energy.Value > 0 && !IsDowned;

        public AgentState(AgentDefinition definition)
            : this(definition, definition.BaseStats) { }

        // Stats are separate so a save can restore upgrades.
        public AgentState(AgentDefinition definition, CombatStats stats)
        {
            Definition = definition;
            Stats = new ObservableValue<CombatStats>(stats);
            CurrentHp = new ObservableValue<int>(stats.MaxHp);
            Energy = new ObservableValue<int>(definition.BaseEnergy);
        }

        public void ResetForNewDay()
        {
            CurrentHp.Value = Stats.Value.MaxHp;
            Energy.Value = Definition.BaseEnergy;
        }

        public void SetHp(int hp)
        {
            CurrentHp.Value = Math.Clamp(hp, 0, Stats.Value.MaxHp);
        }

        public void SpendEnergy(int amount)
        {
            Energy.Value = Math.Max(0, Energy.Value - amount);
        }

        public void Exhaust()
        {
            Energy.Value = 0;
        }

        public void ModifyStats(StatModifier modifier)
        {
            Stats.Value += modifier;

            // Losing max HP can't leave current HP above it. Gaining max HP doesn't heal; the next day does.
            if (CurrentHp.Value > Stats.Value.MaxHp)
            {
                CurrentHp.Value = Stats.Value.MaxHp;
            }
        }

        public Combatant ToCombatant()
        {
            return new Combatant(Name, Specialty, Stats.Value, CurrentHp.Value);
        }

        public override string ToString()
        {
            return $"{Name} {CurrentHp.Value}/{Stats.Value.MaxHp} HP, {Energy.Value} energy";
        }
    }
}
