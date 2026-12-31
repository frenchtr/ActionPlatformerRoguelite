using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.RunSummary
{
    /// <summary>
    /// View-ready run summary strings and choice rows. Built by <see cref="RunSummaryPresenter"/>.
    /// </summary>
    public readonly struct RunSummaryPresentation
    {
        public string Title { get; init; }

        public string DetailsText { get; init; }

        public IReadOnlyList<RunChoiceSummary> Build { get; init; }

        /// <summary>
        /// Scripted boss clear. The summary offers ending the run or continuing into endless mode.
        /// </summary>
        public bool OfferEndlessContinue { get; init; }

        public static RunSummaryPresentation Empty { get; } = new()
        {
            Title = string.Empty,
            DetailsText = string.Empty,
            Build = Array.Empty<RunChoiceSummary>(),
        };
    }
}
