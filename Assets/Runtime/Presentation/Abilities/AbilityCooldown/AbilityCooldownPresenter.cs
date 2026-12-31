using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown
{
    public class AbilityCooldownPresenter
    {
        private readonly IAbilityCooldownIndicatorView indicatorView;
        private readonly ISignalBus signalBus;
        private readonly IHasAbilityCooldown entity;

        public AbilityCooldownPresenter(IAbilityCooldownIndicatorView indicatorView, ISignalBus signalBus, IHasAbilityCooldown entity)
        {
            this.indicatorView = indicatorView;
            this.signalBus = signalBus;
            this.entity = entity;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<AbilityCastSignal>(this.OnAbilityCast);
            this.signalBus.Subscribe<AbilityCooldownChangedSignal>(this.OnAbilityCooldownChanged);
            this.signalBus.Subscribe<AbilityChargesChangedSignal>(this.OnAbilityChargesChanged);
            this.Refresh();
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<AbilityCastSignal>(this.OnAbilityCast);
            this.signalBus.Unsubscribe<AbilityCooldownChangedSignal>(this.OnAbilityCooldownChanged);
            this.signalBus.Unsubscribe<AbilityChargesChangedSignal>(this.OnAbilityChargesChanged);
        }

        public void Refresh()
        {
            this.ApplyStage();
            var charges = (this.entity as IHasAbilityCharges)?.AbilityCharges;
            if (charges != null)
            {
                this.ApplyCharges(charges);
                return;
            }

            this.indicatorView.SetChargeCountVisible(false);
            this.indicatorView.SetClockDim(AbilityClockDim.Cooldown);
            var cooldown = this.entity?.AbilityCooldown;
            this.indicatorView.SetTo(cooldown != null ? cooldown.GetReadyPercentage() : 1f);
        }

        private void ApplyStage()
        {
            if (this.entity is IHasAbilityStage stage)
            {
                this.indicatorView.SetStageIcon(stage.AbilityStage);
            }
        }

        private void OnAbilityCast(AbilityCastSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.Refresh();
        }

        private void OnAbilityCooldownChanged(AbilityCooldownChangedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            // Snap each tick so the radial fill tracks cooldown without fighting short tweens.
            this.Refresh();
        }

        private void OnAbilityChargesChanged(AbilityChargesChangedSignal signal)
        {
            if (!ReferenceEquals(signal.Target, this.entity))
            {
                return;
            }

            this.Refresh();
        }

        private void ApplyCharges(IAbilityCharges charges)
        {
            this.indicatorView.SetChargeCountVisible(true);
            this.indicatorView.SetChargeCount(charges.Charges);

            if (charges.Charges >= charges.MaxCharges)
            {
                this.indicatorView.SetClockDim(AbilityClockDim.None);
                this.indicatorView.SetTo(1f);
                return;
            }

            this.indicatorView.SetClockDim(
                charges.Charges >= 1 ? AbilityClockDim.Slight : AbilityClockDim.Cooldown);
            this.indicatorView.SetTo(charges.GetRechargeReadyPercentage());
        }
    }
}
