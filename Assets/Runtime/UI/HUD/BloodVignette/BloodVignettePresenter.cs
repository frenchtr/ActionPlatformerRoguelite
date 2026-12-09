using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BloodVignette
{
    public class BloodVignettePresenter
    {
        private readonly IBloodVignetteView view;
        private readonly ISignalBus signalBus;
        private readonly IHasHealth entity;

        public BloodVignettePresenter(IBloodVignetteView view, ISignalBus signalBus, IHasHealth entity)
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
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<HealthResetSignal>(this.OnHealthReset);
            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Unsubscribe<HealthSpentSignal>(this.OnHealthSpent);
            this.signalBus.Unsubscribe<HealedSignal>(this.OnHealed);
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

            this.view.AnimateTo(signal.Target.Health.GetPercentage());
        }

        private void OnHealthSpent(HealthSpentSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.view.AnimateTo(signal.Target.Health.GetPercentage());
        }

        private void OnHealed(HealedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.view.AnimateTo(signal.Target.Health.GetPercentage());
        }
    }
}
