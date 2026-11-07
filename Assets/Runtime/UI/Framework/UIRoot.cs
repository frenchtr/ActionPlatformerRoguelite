using System.Collections.Generic;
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
        [Tooltip("Prototype helper: push the Offering overlay once on start until LevelUpSignal exists.")]
        private bool pushOfferingOnStart;

        private UIController controller;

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

            if (this.offeringScreen != null)
            {
                this.offeringScreen.gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            if (this.pushOfferingOnStart && this.offeringScreen != null)
            {
                this.PushOffering();
            }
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
    }
}
