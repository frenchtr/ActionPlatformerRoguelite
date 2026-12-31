using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown
{
    /// <summary>
    /// Composition root for the ability cooldown HUD widget.
    /// Entity may remain unassigned in the prefab until scene/player wiring.
    /// </summary>
    public class AbilityCooldownIndicator : MonoBehaviour
    {
        [SerializeField]
        private AbilityCasterModule entity;
        [SerializeField]
        private AbilityCooldownIndicatorView indicatorView;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private AbilityCooldownPresenter presenter;

        private void Awake()
        {
            this.presenter = new AbilityCooldownPresenter(this.indicatorView, this.signalBus, this.entity);
            this.presenter.Initialize();
        }

        private void Start()
        {
            if (this.entity == null || this.entity.AbilityCooldown == null || this.indicatorView == null)
            {
                return;
            }

            this.indicatorView.SetTo(this.entity.AbilityCooldown.GetReadyPercentage());
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
