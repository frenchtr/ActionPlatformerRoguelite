using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings
{
    public class ActiveOfferings : MonoBehaviour
    {
        [SerializeField]
        private ActiveOfferingsView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private ActiveOfferingsPresenter presenter;

        private void Awake()
        {
            if (this.view == null || this.signalBus == null)
            {
                Debug.LogError("[ActiveOfferings] View or signal bus is not assigned.", this);
                return;
            }

            this.presenter = new ActiveOfferingsPresenter(this.view, this.signalBus);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
