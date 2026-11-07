using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown
{
    public class AbilityCooldownPresenter
    {
        private readonly IAbilityCooldownView view;
        private readonly ISignalBus signalBus;
        private readonly IHasAbilityCooldown entity;

        public AbilityCooldownPresenter(IAbilityCooldownView view, ISignalBus signalBus, IHasAbilityCooldown entity)
        {
            this.view = view;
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

            this.view.SetTo(signal.Target.AbilityCooldown.GetReadyPercentage());
        }

        private void OnAbilityCooldownChanged(AbilityCooldownChangedSignal signal)
        {
            if (signal.Target != this.entity)
            {
                return;
            }

            var readyPercentage = signal.Target.AbilityCooldown.GetReadyPercentage();
            if (signal.IsReady)
            {
                this.view.SetTo(readyPercentage);
            }
            else
            {
                this.view.AnimateTo(readyPercentage);
            }
        }
    }
}
