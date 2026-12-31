using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// ScriptableObject intermediary for UI push/pop — the primary <see cref="IUIService"/>
    /// implementation for gameplay callers. <see cref="UIRoot"/> binds itself on Awake and
    /// clears the bind on destroy so domain reload / scene unload cannot leave a stale root.
    /// PushBossOffering / PushEliteOffering / PushShop / ShowMetaShop / HideMetaShop /
    /// ShowSignatureAbilities / HideSignatureAbilities / ShowStartingWeapon / HideStartingWeapon /
    /// NotifyOfferingClosed forward to the bound root.
    /// </summary>
    [CreateAssetMenu(menuName = "Scriptables/Services/UI Service")]
    public sealed class UIService : ScriptableObject, IUIService
    {
        private UIRoot boundRoot;

        public bool IsBound => this.boundRoot != null && this.boundRoot.Controller != null;

        public UIScreen ActiveScreen => this.Controller?.ActiveScreen;

        public int OverlayCount => this.Controller?.OverlayCount ?? 0;

        public void Initialize(UIRoot root)
        {
            this.boundRoot = root;
        }

        public void Dispose()
        {
            this.boundRoot = null;
        }

        /// <summary>
        /// Clears the bind only when <paramref name="root"/> is the currently bound instance.
        /// </summary>
        public void Dispose(UIRoot root)
        {
            if (this.boundRoot == root)
            {
                this.boundRoot = null;
            }
        }

        public void Show(UIScreen screen)
        {
            this.Controller?.Show(screen);
        }

        public void Hide()
        {
            this.Controller?.Hide();
        }

        public void PushOverlay(UIScreen screen)
        {
            this.Controller?.PushOverlay(screen);
        }

        public UIScreen PopOverlay()
        {
            return this.Controller?.PopOverlay();
        }

        public bool PopOverlay(UIScreen screen)
        {
            return this.Controller != null && this.Controller.PopOverlay(screen);
        }

        public void NotifyOfferingClosed()
        {
            this.boundRoot?.NotifyOfferingClosed();
        }

        public bool CanOpenOfferingWindow =>
            this.boundRoot != null && this.boundRoot.CanOpenOfferingWindow;

        public bool PushBossOffering()
        {
            return this.boundRoot != null && this.boundRoot.PushBossOffering();
        }

        public bool PushEndlessContinue()
        {
            return this.boundRoot != null && this.boundRoot.PushEndlessContinue();
        }

        public bool PushEliteOffering()
        {
            return this.boundRoot != null && this.boundRoot.PushEliteOffering();
        }

        public bool TryOpenPendingLevelUpOffering()
        {
            return this.boundRoot != null && this.boundRoot.TryOpenPendingLevelUpOffering();
        }

        public int PendingLevelUpOfferingCount =>
            this.boundRoot != null ? this.boundRoot.PendingLevelUpOfferingCount : 0;

        public bool PushShop(string shopId = null)
        {
            return this.boundRoot != null && this.boundRoot.PushShop(shopId);
        }

        public bool PushEventDialog(
            string line,
            string optionA,
            string optionB,
            string optionC,
            Action<int> onChosen,
            IReadOnlyList<string> replies = null)
        {
            return this.PushEventDialog(line, new[] { optionA, optionB, optionC }, onChosen, replies);
        }

        public bool PushEventDialog(
            string line,
            IReadOnlyList<string> options,
            Action<int> onChosen,
            IReadOnlyList<string> replies = null,
            string speaker = null,
            string role = null,
            string verb = null,
            EventDialogTrade trade = default)
        {
            return this.boundRoot != null
                && this.boundRoot.PushEventDialog(line, options, onChosen, replies, speaker, role, verb, trade);
        }

        public bool ShowMetaShop()
        {
            return this.boundRoot != null && this.boundRoot.ShowMetaShop();
        }

        public bool HideMetaShop()
        {
            return this.boundRoot != null && this.boundRoot.HideMetaShop();
        }

        public bool ShowSignatureAbilities()
        {
            return this.boundRoot != null && this.boundRoot.ShowSignatureAbilities();
        }

        public bool HideSignatureAbilities()
        {
            return this.boundRoot != null && this.boundRoot.HideSignatureAbilities();
        }

        public bool ShowStartingWeapon()
        {
            return this.boundRoot != null && this.boundRoot.ShowStartingWeapon();
        }

        public bool HideStartingWeapon()
        {
            return this.boundRoot != null && this.boundRoot.HideStartingWeapon();
        }

        private UIController Controller => this.boundRoot != null ? this.boundRoot.Controller : null;
    }
}
