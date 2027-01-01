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
        [Tooltip("When set, the caster damage stat replaces the authored damage. Turn off for abilities that tune their own per-hit damage.")]
        private bool useCasterDamage = true;

        [SerializeField]
        [Tooltip("Damage type asset. Empty uses Physical.")]
        private DamageType damageType;

        public float Damage
        {
            get => this.damage;
            set => this.damage = Mathf.Max(0f, value);
        }

        public bool UseCasterDamage
        {
            get => this.useCasterDamage;
            set => this.useCasterDamage = value;
        }

        public IDamageType Type
        {
            get => DamageTypes.Resolve(this.damageType);
            set => this.damageType = value as DamageType;
        }

        public void Apply(AbilityContext context)
        {
            var rules = context?.Owner != null
                ? context.Owner.GetComponent<BoonRulesBehaviour>() ?? context.Owner.GetComponentInParent<BoonRulesBehaviour>()
                : null;
            var shaped = rules != null && rules.HandlesAbilities;
            if (context?.Targets == null || (!shaped && this.damage <= 0f))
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
                this.ApplyShaped(context, rules, source);
                return;
            }

            var amount = this.damage * Mathf.Max(0f, context.FalloffMultiplier);
            IHasHealth self = null;
            if (context.Owner != null)
            {
                self = context.Owner.GetComponent<IHasHealth>()
                    ?? context.Owner.GetComponentInParent<IHasHealth>();
            }

            SignatureAbilityPulse.ApplyHits(source, self, context.Targets, amount, this.Type);
        }

        private void ApplyShaped(AbilityContext context, BoonRulesBehaviour rules, IDamageSource source)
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

            var baseDamage = this.damage * Mathf.Max(0f, context.FalloffMultiplier);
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
