namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt
{
    /// <summary>
    /// Published when the player accepts an interact prompt (opens shop, etc.).
    /// </summary>
    public readonly struct InteractAcceptedSignal
    {
        public object Source { get; init; }
    }
}
