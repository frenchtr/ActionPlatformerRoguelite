using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Snapshot of boons taken in the current run. Published when that list changes.
    /// Starter-kit rows are summary-only and are not included.
    /// </summary>
    public readonly struct BoonBuildChangedSignal
    {
        public IReadOnlyList<RunChoiceSummary> Build { get; init; }
    }
}
