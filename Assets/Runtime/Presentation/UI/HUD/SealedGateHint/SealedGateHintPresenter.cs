using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.SealedGateHint;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.SealedGateHint
{
    public sealed class SealedGateHintPresenter
    {
        private readonly ISealedGateHintView view;
        private readonly ISignalBus signalBus;
        private readonly IGameplayInputGate inputGate;

        private object activeSource;
        private bool wantsVisible;

        public SealedGateHintPresenter(
            ISealedGateHintView view,
            ISignalBus signalBus,
            IGameplayInputGate inputGate = null)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.inputGate = inputGate;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<SealedGateHintSignal>(this.OnHintChanged);
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged += this.OnLockChanged;
            }

            this.RefreshView();
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<SealedGateHintSignal>(this.OnHintChanged);
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged -= this.OnLockChanged;
            }

            this.activeSource = null;
            this.wantsVisible = false;
            this.view.Hide();
        }

        private void OnHintChanged(SealedGateHintSignal signal)
        {
            if (signal.Source == null)
            {
                return;
            }

            if (signal.Visible)
            {
                this.activeSource = signal.Source;
                this.wantsVisible = true;
            }
            else if (ReferenceEquals(this.activeSource, signal.Source))
            {
                this.activeSource = null;
                this.wantsVisible = false;
            }

            this.RefreshView();
        }

        private void OnLockChanged(bool locked)
        {
            _ = locked;
            this.RefreshView();
        }

        private void RefreshView()
        {
            var locked = this.inputGate != null && this.inputGate.IsLocked;
            if (this.wantsVisible && !locked)
            {
                this.view.Show();
            }
            else
            {
                this.view.Hide();
            }
        }
    }
}
