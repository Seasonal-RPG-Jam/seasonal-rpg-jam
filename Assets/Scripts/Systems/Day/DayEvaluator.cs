using System.Linq;
using VampireService.Data;
using VampireService.Data.Enums;
using VampireService.Model;

namespace VampireService.Systems.Day
{
    public sealed class DayEvaluator
    {
        private readonly GameConfig config;

        public DayEvaluator(GameConfig config)
        {
            this.config = config;
        }

        public DayOutcome Evaluate(DayState day, DayEndReason reason)
        {
            var breakdown = day.Requests.Select(r => (request: r, met: r.IsMetBy(day.Collected))).ToList();
            int score = breakdown.Count(b => b.met);
            int maxScore = day.Requests.Count;
            var rating = Rate(score, maxScore);

            return new DayOutcome(
                day.DayNumber,
                reason,
                rating,
                score,
                maxScore,
                breakdown,
                rating == DayRating.Good ? config.StatTokensPerSuccess : 0,
                rating == DayRating.Bad ? day.Scenario.FailureConsequence : null
            );
        }

        // 3/3 is a thumbs up, 0 is a thumbs down, anything in between is "ok".
        public static DayRating Rate(int score, int maxScore)
        {
            if (maxScore > 0 && score >= maxScore)
                return DayRating.Good;
            if (score == 0)
                return DayRating.Bad;

            return DayRating.Neutral;
        }
    }
}
