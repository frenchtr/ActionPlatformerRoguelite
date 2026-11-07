using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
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
        private HealthBarPresenter presenter;

        private void Awake()
        {
            if (this.entity == null)
            {
                this.entity = this.ResolvePlayerHealth();
            }

            if (this.entity == null)
            {
                Debug.LogError("[HealthBar] No HealthBehaviour assigned or found on the player.", this);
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
            var player = FindFirstObjectByType<PlayerCharacterInput>();
            return player != null ? player.GetComponent<HealthBehaviour>() : null;
        }
    }
}
