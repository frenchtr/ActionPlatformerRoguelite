using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.BloodVignette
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
            this.signalBus.Subscribe<DiedSignal>(this.OnDied);
            this.signalBus.Subscribe<HeartbeatBeatSignal>(this.OnHeartbeat);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<HealthResetSignal>(this.OnHealthReset);
            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Unsubscribe<HealthSpentSignal>(this.OnHealthSpent);
            this.signalBus.Unsubscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Unsubscribe<DiedSignal>(this.OnDied);
            this.signalBus.Unsubscribe<HeartbeatBeatSignal>(this.OnHeartbeat);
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

        private void OnDied(DiedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.view.PulseOut();
        }

        private void OnHeartbeat(HeartbeatBeatSignal signal)
        {
            if (signal.Beat == HeartbeatBeat.In)
            {
                this.view.PulseIn();
                return;
            }

            this.view.PulseOut();
        }
    }
}
