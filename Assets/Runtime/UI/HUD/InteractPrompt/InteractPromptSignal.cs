namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt
{
    /// <summary>
    /// Domain → HUD: interactables request show/hide of the shared screen-space prompt.
    /// </summary>
    public readonly struct InteractPromptSignal
    {
        public object Source { get; init; }

        public bool Visible { get; init; }

        public string Label { get; init; }
    }
}
