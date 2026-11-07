using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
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

        private void OnLevelUp(LevelUpSignal signal)
        {
            this.PushOffering();
        }
    }
}
