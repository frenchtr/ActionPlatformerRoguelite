using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.OfferingMenu
{
    public class OfferingMenu : MonoBehaviour
    {
        [SerializeField]
        private HealthBehaviour recipient;
        [SerializeField]
        private OfferingMenuView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private OfferingPool pool;
        [SerializeField]
        [Tooltip("Prototype helper: open the menu once on start so the flow is playable before LevelUpSignal exists.")]
        private bool openOnStart;

        private OfferingMenuPresenter presenter;

        private void Awake()
        {
            this.presenter = new OfferingMenuPresenter(this.view, this.signalBus, this.pool, this.recipient);
            this.presenter.Initialize();
            this.view.Hide();
        }

        private void Start()
        {
            // Prototype seam until LevelUpSignal opens this menu.
            if (this.openOnStart)
            {
                this.Open();
            }
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        [ContextMenu("Open Offering Menu")]
        public void Open()
        {
            this.presenter?.Open();
        }
    }
}
