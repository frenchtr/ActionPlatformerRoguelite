namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// Raised when <see cref="UIController"/> enters or leaves gameplay pause for UI.
    /// </summary>
    public readonly struct UiPauseChangedSignal
    {
        public bool IsPaused { get; init; }
    }
}
