namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Raised when Hub chrome (meta shop entry, etc.) should appear or disappear.
    /// Available at Hub boot and after re-entering Hub post-run; unavailable once a run begins.
    /// </summary>
    public readonly struct HubChromeAvailabilityChangedSignal
    {
        public bool IsAvailable { get; init; }
    }
}
