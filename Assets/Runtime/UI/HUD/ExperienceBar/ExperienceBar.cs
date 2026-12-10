using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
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

        private ExperienceBarPresenter presenter;

        private void Awake()
        {
            if (this.flight == null)
            {
                this.flight = this.GetComponent<XpOrbFlight>();
            }

            this.presenter = new ExperienceBarPresenter(this.view, this.signalBus, this.entity, this.flight);
            this.presenter.Initialize();
        }

        private void Start()
        {
            if (this.entity == null || this.entity.Experience == null || this.view == null)
            {
                return;
            }

            IExperience experience = this.entity.Experience;
            this.view.SetLevel(experience.Level);
            this.view.SetTo(experience.GetPercentage());
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
