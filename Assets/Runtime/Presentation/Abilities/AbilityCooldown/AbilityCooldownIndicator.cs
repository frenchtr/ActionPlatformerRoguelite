using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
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
        [SerializeField]
        private ScriptablePlayerService playerService;
        [SerializeField]
        private SignatureAbilityCatalog catalog;
        private AbilityCooldownPresenter presenter;

        private void Start()
        {
            this.ResolveEntity();
            if (this.indicatorView == null || this.signalBus == null)
            {
                return;
            }

            this.presenter = new AbilityCooldownPresenter(this.indicatorView, this.signalBus, this.entity, this.catalog);
            this.presenter.Initialize();
            var interaction = this.GetComponent<AbilityCooldownInteraction>()
                ?? this.gameObject.AddComponent<AbilityCooldownInteraction>();
            interaction.Bind(this.catalog, this.entity, this.indicatorView);
            var smiteHud = this.GetComponent<SmiteHudFeedback>()
                ?? this.gameObject.AddComponent<SmiteHudFeedback>();
            smiteHud.Bind(this.entity, this.indicatorView);
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        private void ResolveEntity()
        {
            if (this.entity != null)
            {
                return;
            }

            var root = this.playerService != null ? this.playerService.Player?.Root : null;
            if (root == null)
            {
                return;
            }

            this.entity = root.GetComponent<AbilityCasterModule>()
                ?? root.GetComponentInChildren<AbilityCasterModule>(true);
        }
    }
}
