using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Facade for exclusive-screen and overlay navigation. Bound at runtime by <see cref="UIRoot"/>.
    /// Domain and gameplay code should depend on this interface (or <see cref="UIService"/>),
    /// not call <see cref="UIRoot"/> push/notify APIs directly.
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

        bool PushBossOffering();

        bool PushEndlessContinue();

        bool PushEliteOffering();

        bool TryOpenPendingLevelUpOffering();

        int PendingLevelUpOfferingCount { get; }

        bool PushShop(string shopId = null);

        bool PushEventDialog(
            string line,
            string optionA,
            string optionB,
            string optionC,
            Action<int> onChosen,
            IReadOnlyList<string> replies = null);

        bool PushEventDialog(
            string line,
            IReadOnlyList<string> options,
            Action<int> onChosen,
            IReadOnlyList<string> replies = null,
            string speaker = null,
            string role = null,
            string verb = null,
            EventDialogTrade trade = default);

        bool ShowMetaShop();

        bool HideMetaShop();

        bool ShowSignatureAbilities();

        bool HideSignatureAbilities();

        bool ShowStartingWeapon();

        bool HideStartingWeapon();
    }
}
