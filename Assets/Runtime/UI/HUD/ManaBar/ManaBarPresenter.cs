using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ManaBar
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
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<ManaResetSignal>(this.OnManaReset);
            this.signalBus.Unsubscribe<SpentSignal>(this.OnSpent);
            this.signalBus.Unsubscribe<RestoredSignal>(this.OnRestored);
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
    }
}
