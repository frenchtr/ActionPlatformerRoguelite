namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.SealedGateHint
{
    /// <summary>
    /// Domain → HUD: the sealed-gate hint should show or hide for one door.
    /// </summary>
    public readonly struct SealedGateHintSignal
    {
        public object Source { get; init; }

        public bool Visible { get; init; }
    }
}
