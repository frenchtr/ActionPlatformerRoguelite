using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Snapshot of offerings taken in the current run. Published when that list changes.
    /// Starter-kit rows are summary-only and are not included.
    /// </summary>
    public readonly struct OfferingBuildChangedSignal
    {
        public IReadOnlyList<RunChoiceSummary> Build { get; init; }
    }
}
