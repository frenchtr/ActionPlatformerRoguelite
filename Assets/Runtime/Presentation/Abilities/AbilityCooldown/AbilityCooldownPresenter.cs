using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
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
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<AbilityCastSignal>(this.OnAbilityCast);
            this.signalBus.Unsubscribe<AbilityCooldownChangedSignal>(this.OnAbilityCooldownChanged);
        }

        private void OnAbilityCast(AbilityCastSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            this.indicatorView.SetTo(signal.Target.AbilityCooldown.GetReadyPercentage());
        }

        private void OnAbilityCooldownChanged(AbilityCooldownChangedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            // Snap each tick so the radial fill tracks cooldown without fighting short tweens.
            this.indicatorView.SetTo(signal.Target.AbilityCooldown.GetReadyPercentage());
        }
    }
}
