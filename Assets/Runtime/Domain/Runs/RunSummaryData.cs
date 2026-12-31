using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    public readonly struct RunSummaryData
    {
        public RunOutcome Outcome { get; init; }
        public float DurationSeconds { get; init; }
        public int Level { get; init; }
        public int Kills { get; init; }
        public IReadOnlyList<RunChoiceSummary> Build { get; init; }
        public int CurrencyEarned { get; init; }

        public static RunSummaryData Empty(RunOutcome outcome) => new()
        {
            Outcome = outcome,
            DurationSeconds = 0f,
            Level = 1,
            Kills = 0,
            Build = Array.Empty<RunChoiceSummary>(),
            CurrencyEarned = 0,
        };
    }
}
