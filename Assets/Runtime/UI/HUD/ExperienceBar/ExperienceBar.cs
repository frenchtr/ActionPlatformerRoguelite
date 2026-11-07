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
        private ScriptableSignalBus signalBus;
        private ExperienceBarPresenter presenter;

        private void Awake()
        {
            this.presenter = new ExperienceBarPresenter(this.view, this.signalBus, this.entity);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter.Dispose();
        }
    }
}
