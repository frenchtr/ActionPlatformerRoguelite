using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.EliteVictoryBanner
{
    public sealed class EliteVictoryBanner : MonoBehaviour
    {
        [SerializeField]
        private EliteVictoryBannerView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private EliteVictoryBannerPresenter presenter;

        private void Awake()
        {
            if (this.view == null || this.signalBus == null)
            {
                Debug.LogError("[EliteVictoryBanner] Missing view or signal bus.", this);
                return;
            }

            this.presenter = new EliteVictoryBannerPresenter(this.view, this.signalBus);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
            this.presenter = null;
        }
    }
}
