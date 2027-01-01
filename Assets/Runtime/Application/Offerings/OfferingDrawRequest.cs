using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Offerings
{
    /// <summary>
    /// One draw request. Hand open and Reroll use the same request: a Reroll asks
    /// for one card and passes the excluded cards.
    /// </summary>
    public sealed class OfferingDrawRequest
    {
        public IOfferingPool Pool { get; init; }

        public IRunHost Host { get; init; }

        public OfferingEncounter Encounter { get; init; } = OfferingEncounter.Horde;

        public int Count { get; init; } = 3;

        public IReadOnlyCollection<OfferingChoice> Exclude { get; init; }

        public Random Random { get; init; }
    }
}
