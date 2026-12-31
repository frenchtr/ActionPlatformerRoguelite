using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RoomClearedBanner
{
    public sealed class RoomClearedBanner : MonoBehaviour
    {
        [SerializeField]
        private RoomClearedBannerView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private RoomClearedBannerPresenter presenter;

        private void Awake()
        {
            if (this.view == null || this.signalBus == null)
            {
                Debug.LogError("[RoomClearedBanner] Missing view or signal bus.", this);
                return;
            }

            this.presenter = new RoomClearedBannerPresenter(this.view, this.signalBus);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
            this.presenter = null;
        }
    }
}
