using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.ManaBar
{
    public class ManaBarPresenter
    {
        private readonly IManaBarView view;
        private readonly ISignalBus signalBus;
        private readonly IHasMana entity;

        public ManaBarPresenter(IManaBarView view, ISignalBus signalBus, IHasMana entity)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.entity = entity;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<ManaResetSignal>(this.OnManaReset);
            this.signalBus.Subscribe<SpentSignal>(this.OnSpent);
            this.signalBus.Subscribe<RestoredSignal>(this.OnRestored);
            this.signalBus.Subscribe<ManaDeniedSignal>(this.OnDenied);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<ManaResetSignal>(this.OnManaReset);
            this.signalBus.Unsubscribe<SpentSignal>(this.OnSpent);
            this.signalBus.Unsubscribe<RestoredSignal>(this.OnRestored);
            this.signalBus.Unsubscribe<ManaDeniedSignal>(this.OnDenied);
        }

        private void OnManaReset(ManaResetSignal signal)
        {
            this.view.SetTo(1f);
        }

        private void OnSpent(SpentSignal signal)
        {
            var percentage = signal.Target.Mana.GetPercentage();
            this.view.AnimateTo(percentage);
        }

        private void OnRestored(RestoredSignal signal)
        {
            var percentage = signal.Target.Mana.GetPercentage();
            this.view.AnimateTo(percentage);
        }

        private void OnDenied(ManaDeniedSignal signal)
        {
            if (signal.Target != this.entity || signal.Target?.Mana == null)
            {
                return;
            }

            this.view.FlashDenied(signal.Target.Mana.GetPercentage());
        }
    }
}
