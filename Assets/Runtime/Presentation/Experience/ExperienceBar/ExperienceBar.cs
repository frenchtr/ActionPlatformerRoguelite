using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Experience.ExperienceBar
{
    public class ExperienceBar : MonoBehaviour
    {
        [SerializeField]
        private ExperienceBehaviour entity;
        [SerializeField]
        private ExperienceBarView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private ExperienceBarPresenter presenter;

        private void Awake()
        {
            this.presenter = new ExperienceBarPresenter(this.view, this.signalBus, this.entity);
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
