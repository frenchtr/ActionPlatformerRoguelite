using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossHealthBar
{
    public class BossHealthBar : MonoBehaviour
    {
        [SerializeField]
        private BossHealthBarView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private BossHealthBarPresenter presenter;

        private void Start()
        {
            if (this.view == null)
            {
                Debug.LogError("[BossHealthBar] BossHealthBarView is not assigned.", this);
                return;
            }

            if (this.signalBus == null)
            {
                Debug.LogError("[BossHealthBar] ScriptableSignalBus is not assigned.", this);
                return;
            }

            this.presenter = new BossHealthBarPresenter(this.view, this.signalBus);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
