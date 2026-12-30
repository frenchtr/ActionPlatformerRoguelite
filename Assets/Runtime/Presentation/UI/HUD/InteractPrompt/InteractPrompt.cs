using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt
{
    public sealed class InteractPrompt : MonoBehaviour
    {
        [SerializeField]
        private InteractPromptView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GameplayInputGate inputGate;

        private InteractPromptPresenter presenter;

        private void Awake()
        {
            if (this.view == null || this.signalBus == null)
            {
                Debug.LogError("[InteractPrompt] Missing view or signal bus.", this);
                return;
            }

            this.presenter = new InteractPromptPresenter(this.view, this.signalBus, this.inputGate);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
            this.presenter = null;
        }
    }
}
