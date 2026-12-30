using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.InteractPrompt;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt
{
    public sealed class InteractPromptPresenter
    {
        private readonly IInteractPromptView view;
        private readonly ISignalBus signalBus;
        private readonly IGameplayInputGate inputGate;

        private object activeSource;
        private string activeLabel = string.Empty;
        private bool wantsVisible;

        public InteractPromptPresenter(
            IInteractPromptView view,
            ISignalBus signalBus,
            IGameplayInputGate inputGate = null)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.inputGate = inputGate;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<InteractPromptSignal>(this.OnPromptChanged);
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged += this.OnLockChanged;
            }

            this.RefreshView();
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<InteractPromptSignal>(this.OnPromptChanged);
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged -= this.OnLockChanged;
            }

            this.activeSource = null;
            this.wantsVisible = false;
            this.view.Hide();
        }

        private void OnPromptChanged(InteractPromptSignal signal)
        {
            if (signal.Source == null)
            {
                return;
            }

            if (signal.Visible)
            {
                this.activeSource = signal.Source;
                this.activeLabel = signal.Label ?? string.Empty;
                this.wantsVisible = true;
            }
            else if (ReferenceEquals(this.activeSource, signal.Source))
            {
                this.activeSource = null;
                this.activeLabel = string.Empty;
                this.wantsVisible = false;
            }

            this.RefreshView();
        }

        private void OnLockChanged(bool locked)
        {
            this.RefreshView();
        }

        private void RefreshView()
        {
            var locked = this.inputGate != null && this.inputGate.IsLocked;
            if (this.wantsVisible && !locked)
            {
                this.view.Show(this.activeLabel);
            }
            else
            {
                this.view.Hide();
            }
        }
    }
}
