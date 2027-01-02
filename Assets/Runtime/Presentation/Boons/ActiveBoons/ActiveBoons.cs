using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons
{
    public class ActiveBoons : MonoBehaviour
    {
        [SerializeField]
        private ActiveBoonsView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private ActiveBoonsPresenter presenter;

        private void Awake()
        {
            if (this.view == null || this.signalBus == null)
            {
                Debug.LogError("[ActiveBoons] View or signal bus is not assigned.", this);
                return;
            }

            this.presenter = new ActiveBoonsPresenter(this.view, this.signalBus);
            this.presenter.Initialize();
            if (this.GetComponent<ActiveBoonsInteraction>() == null)
            {
                this.gameObject.AddComponent<ActiveBoonsInteraction>();
            }
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
