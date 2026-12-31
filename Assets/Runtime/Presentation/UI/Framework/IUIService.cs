namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// UI framework and shared chrome. Bound at runtime by <see cref="UIRoot"/>.
    /// Pause stays with Runs. Gameplay modules own their widgets and screens and ask UI
    /// only to show, hide, and stack overlays.
    /// </summary>
    public interface IUIService
    {
        bool IsBound { get; }

        UIScreen ActiveScreen { get; }

        int OverlayCount { get; }

        void Show(UIScreen screen);

        void Hide();

        void PushOverlay(UIScreen screen);

        UIScreen PopOverlay();

        bool PopOverlay(UIScreen screen);

        void NotifyOfferingClosed();

        /// <summary>
        /// True when UI can show an Offering Window. Offerings keeps a Hand pending when this is false.
        /// </summary>
        bool CanOpenOfferingWindow { get; }
    }
}
