using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossVictoryBanner
{
    public sealed class BossVictoryBanner : MonoBehaviour
    {
        [SerializeField]
        private BossVictoryBannerView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private BossVictoryBannerPresenter presenter;

        private void Awake()
        {
            if (this.view == null || this.signalBus == null)
            {
                Debug.LogError("[BossVictoryBanner] Missing view or signal bus.", this);
                return;
            }

            this.presenter = new BossVictoryBannerPresenter(this.view, this.signalBus);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
            this.presenter = null;
        }
    }
}
