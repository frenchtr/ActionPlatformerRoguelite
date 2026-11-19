using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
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
        private MetaShopScreen metaShopScreen;
        [SerializeField]
        private UIService uiService;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private GameplayInputGate inputGate;
        [SerializeField]
        private ExperienceBehaviour playerExperience;
        [SerializeField]
        [Tooltip("Push the Offering overlay once on Start. Enable in Run; leave off in Hub.")]
        private bool pushOfferingOnStart;

        private UIController controller;
        private ISignalBus bus;
        private int pendingOfferingCount;
        private bool isOfferingOpen;

        public UIController Controller => this.controller;

        public MetaShopScreen MetaShopScreen => this.metaShopScreen;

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

            this.controller = new UIController(layers, this.inputGate);
            this.bus = this.signalBus;
            this.uiService?.Initialize(this);

            if (this.offeringScreen != null)
            {
                this.offeringScreen.gameObject.SetActive(false);
            }

            if (this.shopScreen != null)
            {
                this.shopScreen.gameObject.SetActive(false);
            }

            if (this.metaShopScreen != null)
            {
                this.metaShopScreen.gameObject.SetActive(false);
            }

            this.bus?.Subscribe<LevelUpSignal>(this.OnLevelUp);
        }

        private void Start()
        {
            this.ResolvePlayerExperience();

            if (this.pushOfferingOnStart && this.offeringScreen != null)
            {
                this.pendingOfferingCount++;
                this.TryPushOffering();
            }
        }

        private void ResolvePlayerExperience()
        {
            if (this.playerExperience != null)
            {
                return;
            }

            if (GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                var health = context.PlayerHealth;
                if (health != null)
                {
                    this.playerExperience = health.GetComponent<ExperienceBehaviour>();
                }
            }
        }

        private void OnDestroy()
        {
            this.bus?.Unsubscribe<LevelUpSignal>(this.OnLevelUp);
            this.uiService?.Dispose(this);
        }

        [ContextMenu("Push Offering Overlay")]
        public void PushOffering()
        {
            this.pendingOfferingCount++;
            this.TryPushOffering();
        }

        public void NotifyOfferingClosed()
        {
            this.isOfferingOpen = false;
            if (this.pendingOfferingCount > 0)
            {
                this.pendingOfferingCount--;
            }

            this.TryPushOffering();
        }

        /// <summary>
        /// Pushes the offering overlay using the boss reward pool when available.
        /// Returns false when the offering UI cannot be shown.
        /// </summary>
        public bool PushBossOffering()
        {
            if (this.controller == null || this.offeringScreen == null)
            {
                return false;
            }

            if (this.offeringScreen is OfferingScreen offering)
            {
                if (offering.BossRewardPool == null)
                {
                    return false;
                }

                offering.PrepareBossReward();
            }

            this.controller.PushOverlay(this.offeringScreen);
            return true;
        }

        /// <summary>
        /// Opens the shop overlay for the given shop room id. Returns false when unwired.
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
            return true;
        }

        /// <summary>
        /// Pushes the offering overlay using the elite reward pool when available.
        /// Returns false when the offering UI cannot be shown.
        /// </summary>
        public bool PushEliteOffering()
        {
            if (this.controller == null || this.offeringScreen == null)
            {
                return false;
            }

            if (this.offeringScreen is OfferingScreen offering)
            {
                if (offering.EliteRewardPool == null)
                {
                    return false;
                }

                offering.PrepareEliteReward();
            }

            this.controller.PushOverlay(this.offeringScreen);
            return true;
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            this.ResolvePlayerExperience();

            if (this.playerExperience != null
                && !ReferenceEquals(signal.Target, this.playerExperience))
            {
                return;
            }

            this.pendingOfferingCount++;
            this.TryPushOffering();
        }

        private void TryPushOffering()
        {
            if (this.isOfferingOpen
                || this.pendingOfferingCount <= 0
                || this.controller == null
                || this.offeringScreen == null)
            {
                return;
            }

            this.isOfferingOpen = true;
            this.controller.PushOverlay(this.offeringScreen);
        }
    }
}
