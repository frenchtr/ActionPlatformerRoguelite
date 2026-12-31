using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class ReduceAbilityCooldownEffect : Effect
    {
        public const float MinimumDuration = AbilityCasterModule.MinimumCooldownDuration;

        private readonly float amount;

        public ReduceAbilityCooldownEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var loadout = EffectStatResolver.Resolve<IAbilityLoadout>(this.Situation.Subject);
            if (loadout == null)
            {
                return;
            }

            var next = Mathf.Max(MinimumDuration, loadout.CooldownDuration - this.amount);
            loadout.SetCooldownDuration(next);
        }
    }
}
