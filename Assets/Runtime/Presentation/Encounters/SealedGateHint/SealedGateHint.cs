using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.SealedGateHint
{
    public sealed class SealedGateHint : MonoBehaviour
    {
        [SerializeField]
        private SealedGateHintView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GameplayInputGate inputGate;

        private SealedGateHintPresenter presenter;

        private void Awake()
        {
            if (this.view == null || this.signalBus == null)
            {
                Debug.LogError("[SealedGateHint] Missing view or signal bus.", this);
                return;
            }

            this.presenter = new SealedGateHintPresenter(this.view, this.signalBus, this.inputGate);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
            this.presenter = null;
        }
    }
}
