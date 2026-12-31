using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingWaves
{
    public sealed class RemainingWaves : MonoBehaviour
    {
        [SerializeField]
        private RemainingWavesView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private RemainingWavesPresenter presenter;

        private void Awake()
        {
            if (this.view == null)
            {
                this.view = this.GetComponent<RemainingWavesView>();
            }

            if (this.view == null)
            {
                Debug.LogError("[RemainingWaves] RemainingWavesView is not assigned.", this);
                return;
            }

            if (this.signalBus == null)
            {
                Debug.LogError("[RemainingWaves] ScriptableSignalBus is not assigned.", this);
                return;
            }

            this.presenter = new RemainingWavesPresenter(this.view, this.signalBus);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
