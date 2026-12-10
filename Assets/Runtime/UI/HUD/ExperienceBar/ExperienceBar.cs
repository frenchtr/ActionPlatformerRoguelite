using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    public class ExperienceBar : MonoBehaviour
    {
        [SerializeField]
        private ExperienceBehaviour entity;
        [SerializeField]
        private ExperienceBarView view;
        [SerializeField]
        private XpOrbFlight flight;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private ScriptablePlayerService playerService;

        private ExperienceBarPresenter presenter;

        private void Awake()
        {
            if (this.flight == null)
            {
                this.flight = this.GetComponent<XpOrbFlight>();
            }

            if (this.view == null)
            {
                this.view = this.GetComponent<ExperienceBarView>();
            }
        }

        private void Start()
        {
            // The player binds in Awake. Resolve here so a kill can reach this bar
            // even when the scene never assigned entity.
            this.ResolveEntity();
            if (this.entity == null || this.signalBus == null)
            {
                Debug.LogError("[ExperienceBar] No player experience available.", this);
                return;
            }

            this.presenter = new ExperienceBarPresenter(this.view, this.signalBus, this.entity, this.flight);
            this.presenter.Initialize();
            if (this.entity.Experience == null || this.view == null)
            {
                return;
            }

            IExperience experience = this.entity.Experience;
            this.view.SetLevel(experience.Level);
            this.view.SetTo(experience.GetPercentage());
        }

        private void ResolveEntity()
        {
            if (this.entity != null)
            {
                return;
            }

            var health = this.playerService?.Player?.Health;
            if (health != null)
            {
                this.entity = health.GetComponent<ExperienceBehaviour>();
            }

            if (this.entity != null)
            {
                return;
            }

            var root = this.playerService?.Player?.Root;
            if (root == null)
            {
                return;
            }

            this.entity = root.GetComponent<ExperienceBehaviour>()
                ?? root.GetComponentInChildren<ExperienceBehaviour>(true);
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
