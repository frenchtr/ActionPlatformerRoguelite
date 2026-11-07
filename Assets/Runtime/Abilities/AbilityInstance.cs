using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    public sealed class AbilityInstance
    {
        public AbilityInstance(IAbility ability)
        {
            this.Ability = ability ?? throw new ArgumentNullException(nameof(ability));
        }

        public IAbility Ability { get; }

        public float CooldownRemaining { get; private set; }

        public bool IsReady => this.CooldownRemaining <= 0f;

        public float CooldownProgress
        {
            get
            {
                var duration = this.Ability.Cooldown;
                if (duration <= 0f)
                {
                    return 1f;
                }

                return 1f - Mathf.Clamp01(this.CooldownRemaining / duration);
            }
        }

        public void Tick(float deltaTime)
        {
            if (this.CooldownRemaining <= 0f)
            {
                return;
            }

            this.CooldownRemaining = Mathf.Max(0f, this.CooldownRemaining - deltaTime);
        }

        public void BeginCooldown()
        {
            this.CooldownRemaining = Mathf.Max(0f, this.Ability.Cooldown);
        }

        public void ClearCooldown()
        {
            this.CooldownRemaining = 0f;
        }
    }
}
