using System;
using VampireService.Data.Enums;
using VampireService.Model;
using VampireService.Systems.Dispatch;

namespace VampireService
{
    // Passed around by constructor, not static, so tests and scene reloads get a clean one.
    public sealed class GameEvents
    {
        public event Action<DayState> DayStarted;
        public event Action<DispatchResult> DispatchResolved;
        public event Action<DayOutcome> DayEnded;
        public event Action<AgentState, StatKind> StatUpgraded;
        public event Action<EndingType> RunEnded;

        public void RaiseDayStarted(DayState day) => DayStarted?.Invoke(day);

        public void RaiseDispatchResolved(DispatchResult result) =>
            DispatchResolved?.Invoke(result);

        public void RaiseDayEnded(DayOutcome outcome) => DayEnded?.Invoke(outcome);

        public void RaiseStatUpgraded(AgentState agent, StatKind stat) =>
            StatUpgraded?.Invoke(agent, stat);

        public void RaiseRunEnded(EndingType ending) => RunEnded?.Invoke(ending);
    }
}
