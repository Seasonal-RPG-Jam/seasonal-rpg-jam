using System;
using VampireService.Data;
using VampireService.Data.Enums;
using VampireService.Model;
using VampireService.Systems.Day;
using VampireService.Systems.Progression;

namespace VampireService.Core
{
    // (intro -> dispatching -> result -> upgrades) x days -> ending.
    // The Finish/Continue calls will come from Yarn and the UI; the debug harness drives them for now.
    public sealed class GameFlowController
    {
        private readonly GameConfig config;
        private readonly DayController days;
        private readonly EndingEvaluator endings;
        private readonly GameEvents events;

        public ObservableValue<GamePhase> Phase { get; } =
            new ObservableValue<GamePhase>(GamePhase.NotStarted);
        public RunState Run { get; private set; }
        public DayOutcome LastOutcome { get; private set; }
        public EndingType? FinalEnding { get; private set; }

        public DayState CurrentDay => days.Current;
        public bool IsLastDay => Run != null && Run.CurrentDayIndex >= config.NumberOfDays - 1;

        public GameFlowController(
            GameConfig config,
            DayController days,
            EndingEvaluator endings,
            GameEvents events
        )
        {
            this.config = config;
            this.days = days;
            this.endings = endings;
            this.events = events;

            events.DayEnded += OnDayEnded;
        }

        public void StartNewRun()
        {
            Run = RunState.CreateNew(config);
            LastOutcome = null;
            FinalEnding = null;
            BeginDay();
        }

        public void FinishIntro()
        {
            Require(GamePhase.DayIntro);
            Phase.Value = GamePhase.Dispatching;
        }

        public void ContinueFromResult()
        {
            Require(GamePhase.DayResult);

            // Tokens left over after the last day have nothing to buy.
            if (Run.UnspentStatTokens.Value > 0 && !IsLastDay)
                Phase.Value = GamePhase.StatUpgrade;
            else
                Advance();
        }

        public void FinishStatUpgrade()
        {
            Require(GamePhase.StatUpgrade);
            Advance();
        }

        private void Advance()
        {
            if (IsLastDay)
            {
                FinishRun();
                return;
            }

            Run.AdvanceDay();
            BeginDay();
        }

        private void BeginDay()
        {
            days.BeginDay(Run);
            Phase.Value = GamePhase.DayIntro;
        }

        private void OnDayEnded(DayOutcome outcome)
        {
            LastOutcome = outcome;
            Phase.Value = GamePhase.DayResult;
        }

        private void FinishRun()
        {
            var ending = endings.Evaluate(Run);
            FinalEnding = ending;
            Phase.Value = GamePhase.Ending;
            events.RaiseRunEnded(ending);
        }

        private void Require(GamePhase expected)
        {
            if (Phase.Value != expected)
            {
                throw new InvalidOperationException(
                    $"Expected phase {expected} but was {Phase.Value}."
                );
            }
        }
    }
}
