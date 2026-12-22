using System.Collections.Generic;
using System.Linq;
using VampireService.Core;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.Model
{
    // Everything that carries over between days.
    public sealed class RunState
    {
        private readonly List<AgentState> agents;
        private readonly List<DayOutcome> history = new List<DayOutcome>();

        public IReadOnlyList<AgentState> Agents => agents;
        public IReadOnlyList<DayOutcome> History => history;
        public int CurrentDayIndex { get; private set; }
        public ObservableValue<int> UnspentStatTokens { get; } = new ObservableValue<int>(0);

        // Added to every NPC at spawn. Grows when a failure consequence buffs NPCs.
        public StatModifier NpcStatBonus { get; private set; } = StatModifier.Zero;

        public int TotalScore => history.Sum(o => o.Score);

        public RunState(IEnumerable<AgentState> agents)
        {
            this.agents = agents.ToList();
        }

        public static RunState CreateNew(GameConfig config)
        {
            return new RunState(config.Agents.Where(a => a != null).Select(a => new AgentState(a)));
        }

        public AgentState GetAgent(BloodType specialty)
        {
            return agents.FirstOrDefault(a => a.Specialty == specialty);
        }

        public void RecordOutcome(DayOutcome outcome)
        {
            history.Add(outcome);
        }

        public void AdvanceDay()
        {
            CurrentDayIndex++;
        }

        public void AddNpcStatBonus(StatModifier bonus)
        {
            NpcStatBonus += bonus;
        }
    }
}
