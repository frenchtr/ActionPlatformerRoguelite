using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.HealthBar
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
        private ScriptablePlayerService playerService;
        private HealthBarPresenter presenter;

        private void Start()
        {
            // Resolve in Start so the player's HealthBehaviour.Awake has created Health.
            if (this.entity == null)
            {
                this.entity = VitalsAccess.PlayerHealth(this.playerService);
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
    }
}
