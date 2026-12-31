using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.SignatureAbility;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.StartingWeapon;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EndlessContinue;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Offering;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Shop;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Layer host and concrete implementation behind <see cref="IUIService"/> / <see cref="UIService"/>.
    /// Domain and gameplay callers must use a SerializeField <see cref="UIService"/> /
    /// <see cref="IUIService"/> reference, not these methods on <see cref="UIRoot"/> directly.
    /// <see cref="UIService"/> binds this root on Awake and forwards PushBossOffering /
    /// PushEliteOffering / PushShop / ShowMetaShop / HideMetaShop /
    /// ShowSignatureAbilities / HideSignatureAbilities / ShowStartingWeapon / HideStartingWeapon /
    /// NotifyOfferingClosed here.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        [SerializeField]
        private UILayer backgroundLayer;
        [SerializeField]
        private UILayer hudLayer;
        [SerializeField]
        private UILayer screensLayer;
        [SerializeField]
        private UILayer overlaysLayer;
        [SerializeField]
        private UILayer systemLayer;
        [SerializeField]
        private UIScreen offeringScreen;
        [SerializeField]
        private UIScreen shopScreen;
        [SerializeField]
        private UIScreen eventDialogScreen;
        [SerializeField]
        private MetaShopScreen metaShopScreen;

        [SerializeField]
        private SignatureAbilityScreen signatureAbilityScreen;
        [SerializeField]
        private StartingWeaponScreen startingWeaponScreen;
        [SerializeField]
        private UIService uiService;
        [SerializeField]
        private GameplayInputGate inputGate;
        [SerializeField]
        private RunUiCoordinator runUiCoordinator;
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptableTimeService timeService;

        [SerializeField]
        private EndlessContinueScreen endlessContinueScreen;

        private UIController controller;

        public UIController Controller => this.controller;

        /// <summary>
        /// Parents developer UI onto the System layer so it draws and raycasts with that layer
        /// instead of living on a DontDestroyOnLoad canvas of its own.
        /// </summary>
        public void AttachSystemContent(RectTransform content)
        {
            if (content == null || this.systemLayer == null)
            {
                return;
            }

            this.systemLayer.Attach(content);
        }

        public MetaShopScreen MetaShopScreen => this.metaShopScreen;

        public StartingWeaponScreen StartingWeaponScreen => this.startingWeaponScreen;

        private void Awake()
        {
            var layers = new Dictionary<UILayerId, UILayer>
            {
                [UILayerId.Background] = this.backgroundLayer,
                [UILayerId.HUD] = this.hudLayer,
                [UILayerId.Screens] = this.screensLayer,
                [UILayerId.Overlays] = this.overlaysLayer,
                [UILayerId.System] = this.systemLayer,
            };

            this.timeService?.Initialize();
            this.controller = new UIController(
                layers,
                this.timeService != null ? this.timeService.Gameplay : null,
                this.inputGate,
                this.PublishUiPauseChanged);
            this.uiService?.Initialize(this);

            if (this.offeringScreen != null)
            {
                this.offeringScreen.gameObject.SetActive(false);
            }

            if (this.shopScreen != null)
            {
                this.shopScreen.gameObject.SetActive(false);
            }

            if (this.eventDialogScreen != null)
            {
                this.eventDialogScreen.gameObject.SetActive(false);
            }

            if (this.metaShopScreen != null)
            {
                this.metaShopScreen.gameObject.SetActive(false);
            }

            if (this.signatureAbilityScreen != null)
            {
                this.signatureAbilityScreen.gameObject.SetActive(false);
            }

            if (this.startingWeaponScreen != null)
            {
                this.startingWeaponScreen.gameObject.SetActive(false);
            }

            if (this.endlessContinueScreen != null)
            {
                this.endlessContinueScreen.gameObject.SetActive(false);
            }
        }

        private void PublishUiPauseChanged(bool isPaused)
        {
            ISignalBus bus = this.signalBus;
            bus?.Publish(new UiPauseChangedSignal { IsPaused = isPaused });
        }

        private void OnDestroy()
        {
            this.uiService?.Dispose(this);
        }

        [ContextMenu("Push Offering Overlay")]
        public void PushOffering()
        {
            this.ResolveCoordinator()?.EnqueueOffering();
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.NotifyOfferingClosed"/>. Prefer the service facade.
        /// </summary>
        public void NotifyOfferingClosed()
        {
            this.ResolveCoordinator()?.NotifyOfferingClosed();
        }

        /// <summary>
        /// Used by <see cref="RunUiCoordinator"/> to push a queued offering overlay of the given kind.
        /// </summary>
        public bool TryPushQueuedOffering(OfferingQueueKind kind)
        {
            if (this.controller == null || this.offeringScreen == null)
            {
                return false;
            }

            if (this.offeringScreen is OfferingScreen offering)
            {
                switch (kind)
                {
                    case OfferingQueueKind.Boss:
                        if (offering.BossRewardPool == null)
                        {
                            return false;
                        }

                        offering.PrepareBossReward();
                        break;
                    case OfferingQueueKind.Elite:
                        if (offering.EliteRewardPool == null)
                        {
                            return false;
                        }

                        offering.PrepareEliteReward();
                        break;
                }
            }

            this.controller.PushOverlay(this.offeringScreen);

            // Empty draws (or missing host) self-close during OnShown; treat as push failure
            // so the coordinator does not mark the overlay open / drop LevelUps incorrectly.
            if (this.offeringScreen is OfferingScreen shownOffering
                && !shownOffering.IsShowingChoices)
            {
                this.controller.PopOverlay(this.offeringScreen);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.PushBossOffering"/>. Prefer the service facade.
        /// </summary>
        public bool PushBossOffering()
        {
            var coordinator = this.ResolveCoordinator();
            if (coordinator == null)
            {
                return false;
            }

            return coordinator.EnqueueAndOpen(OfferingQueueKind.Boss);
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.PushEndlessContinue"/>. Prefer the service facade.
        /// </summary>
        public bool PushEndlessContinue()
        {
            if (this.controller == null || this.endlessContinueScreen == null)
            {
                return false;
            }

            this.controller.PushOverlay(this.endlessContinueScreen);
            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.PushShop"/>. Prefer the service facade.
        /// </summary>
        public bool PushShop(string shopId = null)
        {
            if (this.controller == null || this.shopScreen == null)
            {
                return false;
            }

            if (this.shopScreen is ShopScreen shop)
            {
                shop.PrepareVisit(shopId);
            }
            else
            {
                Debug.LogWarning("[UIRoot] shopScreen is assigned but is not a ShopScreen.", this);
            }

            this.controller.PushOverlay(this.shopScreen);

            // Empty stock / missing deps self-close during OnShown; treat as push failure
            // so callers (shop counter SFX) do not report success when nothing is visible.
            if (this.shopScreen is ShopScreen shownShop && !shownShop.IsShowingShop)
            {
                this.controller.PopOverlay(this.shopScreen);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.PushEventDialog"/>. Prefer the service facade.
        /// </summary>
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
            if (this.controller == null || this.eventDialogScreen == null)
            {
                return false;
            }

            var content = new EventDialogContent(line, options, speaker, role, verb, trade);
            if (!content.IsComplete)
            {
                return false;
            }

            if (this.eventDialogScreen is not EventDialogScreen dialog)
            {
                Debug.LogWarning(
                    "[UIRoot] eventDialogScreen is assigned but is not an EventDialogScreen.",
                    this);
                return false;
            }

            dialog.Prepare(content, onChosen, replies);
            this.controller.PushOverlay(dialog);
            if (!dialog.IsOpen)
            {
                this.controller.PopOverlay(dialog);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.PushEliteOffering"/>. Prefer the service facade.
        /// </summary>
        public bool PushEliteOffering()
        {
            var coordinator = this.ResolveCoordinator();
            if (coordinator == null)
            {
                return false;
            }

            return coordinator.EnqueueAndOpen(OfferingQueueKind.Elite);
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.TryOpenPendingLevelUpOffering"/>. Prefer the service facade.
        /// </summary>
        public bool TryOpenPendingLevelUpOffering()
        {
            return this.ResolveCoordinator()?.TryOpenNextLevelUp() ?? false;
        }

        public int PendingLevelUpOfferingCount =>
            this.ResolveCoordinator()?.PendingLevelUpCount ?? 0;

        /// <summary>
        /// Implementation for <see cref="IUIService.ShowMetaShop"/>. Prefer the service facade.
        /// </summary>
        public bool ShowMetaShop()
        {
            if (this.controller == null || this.metaShopScreen == null)
            {
                return false;
            }

            this.controller.Show(this.metaShopScreen);
            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.HideMetaShop"/>. Prefer the service facade.
        /// </summary>
        public bool HideMetaShop()
        {
            if (this.controller == null
                || this.metaShopScreen == null
                || this.controller.ActiveScreen != this.metaShopScreen)
            {
                return false;
            }

            this.controller.Hide();
            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.ShowSignatureAbilities"/>. Prefer the service facade.
        /// </summary>
        public bool ShowSignatureAbilities()
        {
            if (this.controller == null || this.signatureAbilityScreen == null)
            {
                return false;
            }

            this.controller.Show(this.signatureAbilityScreen);
            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.HideSignatureAbilities"/>. Prefer the service facade.
        /// </summary>
        public bool HideSignatureAbilities()
        {
            if (this.controller == null
                || this.signatureAbilityScreen == null
                || this.controller.ActiveScreen != this.signatureAbilityScreen)
            {
                return false;
            }

            this.controller.Hide();
            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.ShowStartingWeapon"/>. Prefer the service facade.
        /// </summary>
        public bool ShowStartingWeapon()
        {
            if (this.controller == null || this.startingWeaponScreen == null)
            {
                return false;
            }

            this.controller.Show(this.startingWeaponScreen);
            return true;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.HideStartingWeapon"/>. Prefer the service facade.
        /// </summary>
        public bool HideStartingWeapon()
        {
            if (this.controller == null
                || this.startingWeaponScreen == null
                || this.controller.ActiveScreen != this.startingWeaponScreen)
            {
                return false;
            }

            this.controller.Hide();
            return true;
        }

        private RunUiCoordinator ResolveCoordinator()
        {
            if (this.runUiCoordinator != null)
            {
                return this.runUiCoordinator;
            }

            this.runUiCoordinator = this.GetComponent<RunUiCoordinator>()
                ?? this.GetComponentInChildren<RunUiCoordinator>(true);
            return this.runUiCoordinator;
        }
    }
}
