using VampireService.Data;
using VampireService.Data.Enums;
using VampireService.Model;

namespace VampireService.Systems.Progression
{
    public sealed class EndingEvaluator
    {
        private readonly GameConfig config;

        public EndingEvaluator(GameConfig config)
        {
            this.config = config;
        }

        public EndingType Evaluate(RunState run)
        {
            int score = run.TotalScore;

            if (score >= config.GoodEndingMinScore)
                return EndingType.Good;
            if (score <= config.BadEndingMaxScore)
                return EndingType.Bad;

            return EndingType.Neutral;
        }
    }
}
