namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// Facade for exclusive-screen and overlay navigation. Bound at runtime by <see cref="UIRoot"/>.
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

        bool PushBossOffering();

        bool PushEliteOffering();

        bool PushShop(string shopId = null);
    }
}
