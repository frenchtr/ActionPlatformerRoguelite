using TravisRFrench.ActionPlatformerRoguelite.Application.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.BossHealthBar
{
    public class BossHealthBarPresenter
    {
        private readonly IBossHealthBarView view;
        private readonly ISignalBus signalBus;
        private IHasHealth boss;

        public BossHealthBarPresenter(IBossHealthBarView view, ISignalBus signalBus)
        {
            this.view = view;
            this.signalBus = signalBus;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<BossEncounterStartedSignal>(this.OnEncounterStarted);
            this.signalBus.Subscribe<HealthResetSignal>(this.OnHealthReset);
            this.signalBus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Subscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Subscribe<DiedSignal>(this.OnDied);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<BossEncounterStartedSignal>(this.OnEncounterStarted);
            this.signalBus.Unsubscribe<HealthResetSignal>(this.OnHealthReset);
            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Unsubscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Unsubscribe<DiedSignal>(this.OnDied);
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void OnEncounterStarted(BossEncounterStartedSignal signal)
        {
            if (signal.Boss == null)
            {
                return;
            }

            this.boss = signal.Boss;
            this.view.SetName(signal.BossName);
            this.view.SetTo(signal.Boss.Health.GetPercentage());
            this.view.Show(true);
        }

        private void OnHealthReset(HealthResetSignal signal)
        {
            if (!this.IsBoss(signal.Target))
            {
                return;
            }

            this.view.SetTo(1f);
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (!this.IsBoss(signal.Target))
            {
                return;
            }

            this.view.AnimateTo(signal.Target.Health.GetPercentage());
        }

        private void OnHealed(HealedSignal signal)
        {
            if (!this.IsBoss(signal.Target))
            {
                return;
            }

            this.view.AnimateTo(signal.Target.Health.GetPercentage());
        }

        private void OnDied(DiedSignal signal)
        {
            if (!this.IsBoss(signal.Target))
            {
                return;
            }

            this.boss = null;
            this.view.Show(false);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            if (this.boss == null)
            {
                return;
            }

            this.boss = null;
            this.view.Show(false);
        }

        private bool IsBoss(IHasHealth target)
        {
            return this.boss != null && target == this.boss;
        }
    }
}
