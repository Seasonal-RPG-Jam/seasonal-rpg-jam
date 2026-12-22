using System;
using System.Linq;
using VampireService.Data;
using VampireService.Model;
using VampireService.Systems.Dispatch;
using VampireService.Systems.Spawning;

namespace VampireService.Systems.Day
{
    public sealed class DayController
    {
        private readonly GameConfig config;
        private readonly NpcSpawner spawner;
        private readonly DispatchService dispatch;
        private readonly DayEvaluator evaluator;
        private readonly GameEvents events;

        public RunState Run { get; private set; }
        public DayState Current { get; private set; }

        public DayController(
            GameConfig config,
            NpcSpawner spawner,
            DispatchService dispatch,
            DayEvaluator evaluator,
            GameEvents events
        )
        {
            this.config = config;
            this.spawner = spawner;
            this.dispatch = dispatch;
            this.evaluator = evaluator;
            this.events = events;
        }

        public DayState BeginDay(RunState run)
        {
            Run = run;
            var scenario = config.Days[run.CurrentDayIndex];

            foreach (var agent in run.Agents)
            {
                agent.ResetForNewDay();
            }

            // All of the day's riddles are handed out at once (Game Flow, Day 1 step 1).
            int dayNumber = run.CurrentDayIndex + 1;
            var requests = scenario
                .Requests.Select((spec, i) => new BloodRequest(spec.target, spec.amount, spec.GetRiddleNode(dayNumber, i + 1)))
                .ToList();

            var npcs = spawner.SpawnForDay(requests, run);
            Current = new DayState(dayNumber, scenario, requests, npcs);

            events.RaiseDayStarted(Current);
            return Current;
        }

        public DispatchCheck Check(AgentState agent, NpcInstance npc)
        {
            return dispatch.Check(agent, npc, Current);
        }

        public DispatchResult Dispatch(AgentState agent, NpcInstance npc)
        {
            var result = dispatch.Dispatch(agent, npc, Current);

            if (TryGetAutoEndReason(out var reason))
            {
                EndDay(reason);
            }

            return result;
        }

        // The player reporting back to the Overlord early.
        public DayOutcome Deliver()
        {
            return EndDay(DayEndReason.Delivered);
        }

        private bool TryGetAutoEndReason(out DayEndReason reason)
        {
            if (Current.AllRequestsMet)
                reason = DayEndReason.AllRequestsMet;
            else if (Current.Failures.Value >= config.FailuresToEndDay)
                reason = DayEndReason.TooManyFailures;
            else if (!Run.Agents.Any(a => a.CanBeDispatched))
                reason = DayEndReason.NoAgentsLeft;
            else if (!Current.AvailableNpcs.Any())
                reason = DayEndReason.NoNpcsLeft;
            else
            {
                reason = default;
                return false;
            }

            return true;
        }

        private DayOutcome EndDay(DayEndReason reason)
        {
            if (Current == null || Current.IsOver)
            {
                throw new InvalidOperationException("No day in progress.");
            }

            Current.Close();

            var outcome = evaluator.Evaluate(Current, reason);
            Run.RecordOutcome(outcome);
            Run.UnspentStatTokens.Value += outcome.StatTokens;

            if (outcome.Consequence != null)
            {
                outcome.Consequence.Apply(Run);
            }

            events.RaiseDayEnded(outcome);
            return outcome;
        }
    }
}
