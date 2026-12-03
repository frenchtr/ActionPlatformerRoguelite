using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BossHealthBar
{
    public class BossHealthBarPresenter
    {
        private readonly IBossHealthBarView view;
        private readonly ISignalBus signalBus;
        private readonly IHasHealth entity;
        private readonly string displayName;

        public BossHealthBarPresenter(IBossHealthBarView view, ISignalBus signalBus, IHasHealth entity, string displayName)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.entity = entity;
            this.displayName = displayName;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<HealthResetSignal>(this.OnHealthReset);
            this.signalBus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Subscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Subscribe<DiedSignal>(this.OnDied);

            this.view.SetName(this.displayName);
            this.view.Show(true);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<HealthResetSignal>(this.OnHealthReset);
            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Unsubscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Unsubscribe<DiedSignal>(this.OnDied);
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

        private void OnHealed(HealedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            var percentage = signal.Target.Health.GetPercentage();
            this.view.AnimateTo(percentage);
        }

        private void OnDied(DiedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.view.Show(false);
        }
    }
}
