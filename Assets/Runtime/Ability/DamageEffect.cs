using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public sealed class DamageEffect : MonoBehaviour, IAbilityEffect
    {
        [SerializeField]
        private float damage = 40f;

        public float Damage
        {
            get => this.damage;
            set => this.damage = Mathf.Max(0f, value);
        }

        public void Apply(AbilityContext context)
        {
            if (context?.Targets == null || this.damage <= 0f)
            {
                return;
            }

            IDamageSource source = context.Caster;
            if (source == null)
            {
                return;
            }

            var amount = this.damage * Mathf.Max(0f, context.FalloffMultiplier);
            IHasHealth self = null;
            if (context.Owner != null)
            {
                self = context.Owner.GetComponent<IHasHealth>()
                    ?? context.Owner.GetComponentInParent<IHasHealth>();
            }

            SignatureAbilityPulse.ApplyHits(source, self, context.Targets, amount);
        }
    }
}
