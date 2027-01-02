using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public sealed class DamageEffect : MonoBehaviour, IAbilityEffect
    {
        [SerializeField]
        private float damage = 40f;

        [SerializeField]
        [Tooltip("Damage type asset. Empty uses DamageType.None.")]
        private DamageType damageType;

        public float Damage
        {
            get => this.damage;
            set => this.damage = Mathf.Max(0f, value);
        }

        public IDamageType Type
        {
            get => this.damageType != null ? this.damageType : DamageType.None;
            set => this.damageType = value as DamageType;
        }

        public void Apply(AbilityContext context)
        {
            var amount = this.ResolveHitDamage(context);
            var rules = context?.Owner != null
                ? context.Owner.GetComponent<BoonRulesBehaviour>() ?? context.Owner.GetComponentInParent<BoonRulesBehaviour>()
                : null;
            var shaped = rules != null && rules.HandlesAbilities;
            if (context?.Targets == null || (!shaped && amount <= 0f))
            {
                return;
            }

            IDamageSource source = context.Caster;
            if (source == null)
            {
                return;
            }

            if (shaped)
            {
                this.ApplyShaped(context, rules, source, amount);
                return;
            }

            var hitAmount = amount * Mathf.Max(0f, context.FalloffMultiplier);
            IHasHealth self = null;
            if (context.Owner != null)
            {
                self = context.Owner.GetComponent<IHasHealth>()
                    ?? context.Owner.GetComponentInParent<IHasHealth>();
            }

            SignatureAbilityPulse.ApplyHits(source, self, context.Targets, hitAmount, this.Type);
        }

        private float ResolveHitDamage(AbilityContext context)
        {
            var scaling = AbilityScaling.Find(this);
            if (scaling != null
                && context?.Owner != null
                && scaling.TryResolveDamage(context.Owner, out var scaled))
            {
                return scaled;
            }

            return this.damage;
        }

        private void ApplyShaped(
            AbilityContext context,
            BoonRulesBehaviour rules,
            IDamageSource source,
            float damageAmount)
        {
            var mana = context.Owner.GetComponent<IHasMana>()?.Mana
                ?? context.Owner.GetComponentInParent<IHasMana>()?.Mana;
            var fraction = mana != null ? mana.GetPercentage() : 0f;
            rules.BeginAbility(fraction);
            var count = 0;
            for (var i = 0; i < context.Targets.Count; i++)
            {
                if (context.Targets[i]?.Health != null)
                {
                    count++;
                }
            }

            var baseDamage = damageAmount * Mathf.Max(0f, context.FalloffMultiplier);
            var sameBeat = rules.State.SameBeatAsWeapon;
            for (var i = 0; i < context.Targets.Count; i++)
            {
                var target = context.Targets[i];
                if (target?.Health == null)
                {
                    continue;
                }

                var amount = rules.ModifyAbilityHit(baseDamage, count, context.ChargeLevel, fraction, target, sameBeat);
                if (amount > 0f)
                {
                    target.Health.TakeDamage(source, amount, this.Type);
                }
            }
        }
    }
}
