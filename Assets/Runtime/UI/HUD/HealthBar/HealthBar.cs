using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar
{
    public class HealthBar : MonoBehaviour
    {
        [SerializeField]
        private HealthBehaviour entity;
        [SerializeField]
        private HealthBarView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private ApplicationService applicationService;
        private HealthBarPresenter presenter;

        private void Start()
        {
            // Resolve in Start so the player's HealthBehaviour.Awake has created Health.
            if (this.entity == null)
            {
                this.entity = this.ResolvePlayerHealth();
            }

            if (this.entity == null || this.entity.Health == null)
            {
                Debug.LogError("[HealthBar] No HealthBehaviour/Health available for the player.", this);
                return;
            }

            if (this.signalBus == null)
            {
                Debug.LogError("[HealthBar] ScriptableSignalBus is not assigned.", this);
                return;
            }

            this.presenter = new HealthBarPresenter(this.view, this.signalBus, this.entity);
            this.presenter.Initialize();
            this.view?.SetTo(((IHealth)this.entity.Health).GetPercentage());
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        private HealthBehaviour ResolvePlayerHealth()
        {
            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            return this.applicationService?.PlayerHealth;
        }
    }
}
