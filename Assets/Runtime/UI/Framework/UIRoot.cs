using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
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
        private ScriptableSignalBus signalBus;
        [SerializeField]
        [Tooltip("Push the Offering overlay once on Start. Enable in Run; leave off in Hub.")]
        private bool pushOfferingOnStart;

        private UIController controller;
        private ISignalBus bus;

        public UIController Controller => this.controller;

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

            this.controller = new UIController(layers);
            this.bus = this.signalBus;

            if (this.offeringScreen != null)
            {
                this.offeringScreen.gameObject.SetActive(false);
            }

            this.bus?.Subscribe<LevelUpSignal>(this.OnLevelUp);
        }

        private void Start()
        {
            if (this.pushOfferingOnStart && this.offeringScreen != null)
            {
                this.PushOffering();
            }
        }

        private void OnDestroy()
        {
            this.bus?.Unsubscribe<LevelUpSignal>(this.OnLevelUp);
        }

        [ContextMenu("Push Offering Overlay")]
        public void PushOffering()
        {
            if (this.controller == null || this.offeringScreen == null)
            {
                return;
            }

            this.controller.PushOverlay(this.offeringScreen);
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

        private void OnLevelUp(LevelUpSignal signal)
        {
            this.PushOffering();
        }
    }
}
