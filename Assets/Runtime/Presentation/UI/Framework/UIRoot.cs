using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.SignatureAbility;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.StartingWeapon;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.EndlessContinue;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Layer host and concrete implementation behind <see cref="IUIService"/> / <see cref="UIService"/>.
    /// Domain and gameplay callers must use a SerializeField <see cref="UIService"/> /
    /// <see cref="IUIService"/> reference, not these methods on <see cref="UIRoot"/> directly.
    /// <see cref="UIService"/> binds this root on Awake and forwards overlay navigation,
    /// <see cref="CanOpenOfferingWindow"/>, and offering window commands here.
    /// Offerings owns Pending Offering policy; this root shows the Offering Window.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour, IOfferingWindow, IShopWindow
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

        public bool CanOpenOfferingWindow =>
            this.controller != null
            && this.offeringScreen != null
            && !this.IsOfferingWindowOpen;

        public bool IsOfferingWindowOpen
        {
            get
            {
                if (this.offeringScreen == null || !this.offeringScreen.gameObject.activeSelf)
                {
                    return false;
                }

                return this.offeringScreen is not OfferingScreen offering || offering.IsShowingChoices;
            }
        }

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
            ShopsAccess.Current?.BindWindow(this);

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

        private void OnEnable()
        {
            ShopsAccess.Current?.BindWindow(this);
        }

        private void OnDestroy()
        {
            ShopsAccess.Current?.UnbindWindow(this);
            this.uiService?.Dispose(this);
        }

        [ContextMenu("Push Offering Overlay")]
        public void PushOffering()
        {
            this.ResolveOfferings()?.EarnHand(OfferingHandKind.LevelUp);
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.NotifyOfferingClosed"/>. Prefer the service facade.
        /// </summary>
        public void NotifyOfferingClosed()
        {
            this.ResolveOfferings()?.NotifyHandClosed();
        }

        /// <summary>
        /// Shows a Hand of <paramref name="kind"/>. Offerings calls this; UI owns overlay stacking.
        /// </summary>
        public bool TryShowHand(OfferingHandKind kind)
        {
            if (this.controller == null || this.offeringScreen == null)
            {
                return false;
            }

            if (this.offeringScreen is OfferingScreen offering)
            {
                switch (kind)
                {
                    case OfferingHandKind.Boss:
                        if (offering.BossRewardPool == null)
                        {
                            return false;
                        }

                        offering.PrepareBossReward();
                        break;
                    case OfferingHandKind.Elite:
                        if (offering.EliteRewardPool == null)
                        {
                            return false;
                        }

                        offering.PrepareEliteReward();
                        break;
                    case OfferingHandKind.Horde:
                    case OfferingHandKind.LevelUp:
                        break;
                }
            }

            this.controller.PushOverlay(this.offeringScreen);

            // Empty draws (or missing host) self-close during OnShown; treat as push failure
            // so Offerings does not mark the Hand open / drop LevelUps incorrectly.
            if (this.offeringScreen is OfferingScreen shownOffering
                && !shownOffering.IsShowingChoices)
            {
                this.controller.PopOverlay(this.offeringScreen);
                return false;
            }

            return true;
        }

        public bool TryCommitChoice(int index)
        {
            return this.offeringScreen is OfferingScreen offering && offering.TryPickChoice(index);
        }

        public bool TryReroll(int index)
        {
            return this.offeringScreen is OfferingScreen offering && offering.TryRerollChoice(index);
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.PushBossOffering"/>. Prefer the service facade.
        /// </summary>
        public bool PushBossOffering()
        {
            return this.ResolveOfferings()?.EarnHand(OfferingHandKind.Boss) ?? false;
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
        /// Implementation for <see cref="IShopWindow.ShowShop"/>. Shops calls this after it
        /// opens a visit; the screen only renders the open state.
        /// </summary>
        public bool ShowShop(string shopId)
        {
            return this.PushShop(shopId);
        }

        /// <summary>
        /// Implementation for <see cref="IShopWindow.HideShop"/>. Shops calls this after it
        /// closes the visit.
        /// </summary>
        public void HideShop()
        {
            if (this.controller == null || this.shopScreen == null)
            {
                return;
            }

            this.controller.PopOverlay(this.shopScreen);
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
            return this.ResolveOfferings()?.EarnHand(OfferingHandKind.Elite) ?? false;
        }

        /// <summary>
        /// Implementation for <see cref="IUIService.TryOpenPendingLevelUpOffering"/>. Prefer the service facade.
        /// </summary>
        public bool TryOpenPendingLevelUpOffering()
        {
            return this.ResolveOfferings()?.OpenNextLevelUp() ?? false;
        }

        public int PendingLevelUpOfferingCount =>
            this.ResolveOfferings()?.PendingLevelUpCount ?? 0;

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

        private IOfferings ResolveOfferings()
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
