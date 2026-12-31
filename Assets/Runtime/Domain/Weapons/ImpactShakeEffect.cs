using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.ScreenShake;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Ability effect that kicks the camera when the swing connects.
    /// Force comes from the equipped starting weapon. Zero stays quiet.
    /// </summary>
    public sealed class ImpactShakeEffect : MonoBehaviour, IAbilityEffect
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private float force;

        private ISignalBus busOverride;

        public ScriptableSignalBus SignalBus
        {
            get => this.signalBus;
            set => this.signalBus = value;
        }

        public float Force
        {
            get => this.force;
            set => this.force = Mathf.Max(0f, value);
        }

        public void UseBus(ISignalBus bus)
        {
            this.busOverride = bus;
        }

        public ISignalBus Bus => this.busOverride ?? this.signalBus;

        public void Apply(AbilityContext context)
        {
            var bus = this.busOverride ?? (ISignalBus)this.signalBus;
            if (bus == null || this.force <= 0f || context?.Targets == null)
            {
                return;
            }

            var source = context.Owner != null
                ? context.Owner.GetComponent<WeaponModule>() ?? context.Owner.GetComponentInParent<WeaponModule>()
                : null;

            for (var i = 0; i < context.Targets.Count; i++)
            {
                var target = context.Targets[i];
                if (target == null)
                {
                    continue;
                }

                bus.Publish(new WeaponImpactShakeSignal
                {
                    Source = source,
                    Target = target,
                    Force = this.force,
                });
            }
        }
    }
}
