using System.Collections.Generic;
using VampireService.Data.Consequences;
using VampireService.Data.Enums;

namespace VampireService.Model
{
    public sealed class DayOutcome
    {
        public int DayNumber { get; }
        public DayEndReason Reason { get; }
        public DayRating Rating { get; }

        // Correct blood types collected, out of MaxScore (the number of requests).
        public int Score { get; }
        public int MaxScore { get; }

        public IReadOnlyList<(BloodRequest request, bool met)> Breakdown { get; }
        public int StatTokens { get; }

        // Null unless the day was rated Bad and the scenario has one.
        public ConsequenceDefinition Consequence { get; }

        public DayOutcome(
            int dayNumber,
            DayEndReason reason,
            DayRating rating,
            int score,
            int maxScore,
            IReadOnlyList<(BloodRequest request, bool met)> breakdown,
            int statTokens,
            ConsequenceDefinition consequence
        )
        {
            DayNumber = dayNumber;
            Reason = reason;
            Rating = rating;
            Score = score;
            MaxScore = maxScore;
            Breakdown = breakdown;
            StatTokens = statTokens;
            Consequence = consequence;
        }

        public override string ToString()
        {
            return $"Day {DayNumber}: {Score}/{MaxScore}, {Rating} ({Reason})";
        }
    }
}
