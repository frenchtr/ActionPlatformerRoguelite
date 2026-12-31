using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.HealthBar
{
    public class HealthBarPresenter
    {
        private readonly IHealthBarView view;
        private readonly ISignalBus signalBus;
        private readonly IHasHealth entity;

        public HealthBarPresenter(IHealthBarView view, ISignalBus signalBus, IHasHealth entity)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.entity = entity;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<HealthResetSignal>(this.OnHealthReset);
            this.signalBus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Subscribe<HealthSpentSignal>(this.OnHealthSpent);
            this.signalBus.Subscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Subscribe<HealthDeniedSignal>(this.OnDenied);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<HealthResetSignal>(this.OnHealthReset);
            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Unsubscribe<HealthSpentSignal>(this.OnHealthSpent);
            this.signalBus.Unsubscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Unsubscribe<HealthDeniedSignal>(this.OnDenied);
        }
        
        private void OnHealthReset(HealthResetSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.view.SetTo(1f);
        }
        
        private void OnDamaged(DamagedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            var percentage = signal.Target.Health.GetPercentage();
            this.view.AnimateTo(percentage);
        }

        private void OnHealthSpent(HealthSpentSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            var percentage = signal.Target.Health.GetPercentage();
            this.view.AnimateTo(percentage);
        }
        
        private void OnHealed(HealedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            var percentage = signal.Target.Health.GetPercentage();
            this.view.AnimateTo(percentage);
        }

        private void OnDenied(HealthDeniedSignal signal)
        {
            if (signal.Target != this.entity || signal.Target?.Health == null)
            {
                return;
            }

            this.view.FlashDenied(signal.Target.Health.GetPercentage());
        }
    }
}
